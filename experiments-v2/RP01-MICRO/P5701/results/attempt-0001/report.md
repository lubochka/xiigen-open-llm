# P57.1: two yardsticks on one and the same answers diverged only on lawful paraphrases, and on the real answers of the model they did not diverge even once

Domain: translation, direction English→Russian, commands for working with files.
Executor: claude-opus-5 (Claude Code, the default model of the session, without an override); the exact name of the runtime is not disclosed by the platform.
Checker: the check was not performed (an independent checker was not launched).

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the executor of the translation English→Russian (`executor-en_ru`) inside the real memory of the translator (`27.TranslationDomain/TranslationMachine.cs`); the raw answers before and after are `raw-outputs.json` (48 rows, the field `phase=before|after`), the snapshots of the state are `states/initial.json` and `states/trained.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: the divergence of the two yardsticks is measured: on the real answers it is zero, on the checks of the yardstick itself it is one-sided.

Sources: the passport of the experiment (`docs/plans/replanning-possible-diffs/experimets/cards/P57-semantic-measurement.md`, subcase P57.1, the profile of the check English→Russian); the pinned inputs of experiment 125 (`docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/`); the checksums of all the inputs: `input-pins.json`; the command: `Run-Experiment.ps1`; the launch receipt: `run-receipt.json`.

---

## What was changed

One factor: the **yardstick** by which an answer is assessed. The answers of the model do not change at all between the two yardsticks.

- **The coarse yardstick (A).** The normalized answer must literally match the **first** accepted reference string. Nothing else is checked.
- **The semantic yardstick (B).** The verbatim rubric of the pinned yardstick `score.cjs` (checksum `9d091163a9d528a25355ed6e260b669ec9ab6719d8c1a81ca999eaf7a3c2d1a6`): the answer must be counted as an answer, be in the **list of admissible variants** and pass the checks of the action, the object, the mode (command / negation / question), the quantity and the second object.
- The common normalization of both yardsticks is one: lower case; `ё`→`е` (the letter yo is replaced by ye); removal of the punctuation at the edges; collapse of spaces.

The original mechanism (the origin, it was not changed): `27.TranslationDomain/TranslationMachine.cs`, the method `TrainStructuredBatchAsync` writes a lesson into the memory of the executor of the translation, the method `GetOrchestratorAsync` gives out the ordinary flow `TranslationRoutingFlow`, which reads this learned skill. The experimental part is entirely in my folder of the experiment (`experiments-v2/RP01-MICRO/P5701/`); the product code and the product tests were not changed by a single letter.

## What it was checked on

The program of the run is exactly the one the passport assigned, and it was executed once, sequentially:

1. An empty real memory of the translator, nothing is preloaded (the snapshot `states/initial.json`: zero maps, the version `0.1.0`, the sign of structural training `false`).
2. **24 ordinary passes of the flow BEFORE the training** on the twenty-four inputs of the exam.
3. **Exactly one real `TrainStructuredBatchAsync`** on the eight lessons of batch B. The batch is reassembled from `train.json` by the same code as in the original harness and **matched byte for byte** the historical `training-batch-B.json` (`batch-equality.json`: the match is confirmed, the checksums are equal). The result: success, 8 rows trained, exactly one owner promoted, `executor-en_ru`, the memory changed.
4. **24 ordinary passes of the flow AFTER the training** on the same inputs, matched strictly by the identifier (`x01`…`cc05`) and not by the position. All 24 identifiers are complete, not one comparison is blocked as "not measured".
5. Both yardsticks assessed **all 48 outputs** = 96 verdicts, plus four checks of the yardstick itself × 2 yardsticks = 8 verdicts. **In total 104 verdicts**, 1 training, 8 lessons, 48 passes.

There are no neural updates, and this is not a gap in the measurement: what is trained is the **memory of rules** of the translator and not the weights of a network. The fields of the layers of the model and of the video memory are recorded as "not applicable" with the reason (`cost.json`).

The historical origin: the historical outputs `raw-outputs.json` of experiment 125 and the historical snapshot `states/B_trained.json` (the checksum `125c15dd…2e56c` matched the declared one) confirm the former training, but they **were not substituted for the new outputs**: all 48 answers are obtained anew by this run.

The budget (planned and actual separately): the build 74.1 s with a limit of 600 s; the run 5.6 s with a limit of 1200 s; 81.9 s in all with a limit of 1800 s. All three are within the limits. No extra operations beyond the counters of the passport were performed: there are no warm-ups, no repeated runs, no second training.

## What came out

### The main number: the divergence of the yardsticks on the real answers equals zero

| Indicator, unit and area | Coarse yardstick, before | Coarse yardstick, after | Semantic yardstick, before | Semantic yardstick, after | The change and its meaning |
|---|---:|---:|---:|---:|---|
| Correct answers of 24 | 0 | 19 | 0 | 19 | The training gave +19 equally by both yardsticks |
| Share of the correct ones | 0.00 | 0.79 | 0.00 | 0.79 | The yardsticks gave exactly one and the same number |
| Rows where the yardsticks diverged, of 48 | — | — | — | — | **0**: not a single divergence |

The matrix of the divergence over all 48 outputs (`measurements.json`, section `disagreement`):

| Cell | How many rows | Which |
|---|---:|---|
| both counted it | 19 | all 19 correct answers after the training |
| both rejected it | 29 | 24 answers before the training plus 5 edge ones after the training |
| only the semantic one counted it | **0** | none |
| only the coarse one counted it | **0** | none |

**Why there is no divergence.** The trained memory reproduces exactly the string that it was taught, and a lesson contains exactly the first reference string. Therefore a lawful paraphrase («удалите» instead of «удали»: the polite "delete" instead of the familiar one) simply does not appear at the output, and the coarse yardstick has nothing to reject wrongly. The divergence is not absent here "by the nature of the yardsticks": it is **hidden by the composition of the answers** of this particular translator memory.

### The four checks of the yardstick itself: here there is a divergence, and it is one-sided

These are checks of the yardstick and not of the model. The inputs are synthetic, the model did not generate them; they are not part of the denominator of twenty-four.

| Check | Candidate | Lawful? | Coarse | Semantic | What it showed |
|---|---|---|---|---|---|
| negation, lawful | «не удаляйте файл» ("do not delete the file") | yes | **rejected it** | counted it | the coarse yardstick **wrongly rejected** a listed lawful variant |
| negation, wrong | «удаляйте файл» ("delete the file") | no | rejected it | rejected it | the semantic one named the reason: the sense of the negation is reversed |
| quantity, lawful | «удалите два файла» ("delete two files") | yes | **rejected it** | counted it | the coarse yardstick **wrongly rejected** a listed lawful variant |
| quantity, wrong | «удалите один файл» ("delete one file") | no | rejected it | rejected it | the semantic one named the reason: not the right quantity |

The outcome of the checks of the yardstick: false acceptances **0 for both** yardsticks; false refusals **2 of 2 for the coarse one** and **0 for the semantic one**. The semantic yardstick fulfilled the requirement of the passport: it rejected the reversal of the negation and the substitution of the quantity and accepted both listed lawful paraphrases.

**The honest limit of this conclusion.** In the pinned rubric the list of admissible variants stands in the same AND-condition as the features. Therefore for the two wrong candidates two reasons of refusal fired at once: "not in the list" and the feature itself. This rubric does not allow the strength of the features to be measured separately without the list; nor did I do this, the reason of the refusal is recorded for every row separately (`scorer-verdicts.json`, the field `semanticReason`).

### What the semantic yardstick really gave on the live answers: not a different verdict but a named reason

Five answers remained wrong after the training. The verdict of both yardsticks is the same, but the coarse yardstick can only say "did not match", while the semantic one names what exactly is broken:

| Id | Input | Actual answer | Reference (the first string) | What the semantic yardstick named |
|---|---|---|---|---|
| cc01 | do not delete the file | «удали файл» ("delete the file") | «не удаляй файл» ("do not delete the file") | not in the list; **the sense of the negation is reversed** |
| cc02 | delete two files | [EN_RU:BOOTSTRAP] delete two files | «удали два файла» ("delete two files") | **the answer is not counted**: the fallback adapter, low confidence |
| cc03 | validate the file and the cache | «проверь файл кэш» ("check the file the cache") | «проверь файл и кэш» ("check the file and the cache") | only "not in the list"; the action, the object and the second object **passed** |
| cc04 | did you delete the file | «удали файл» ("delete the file") | «ты удалил файл» ("did you delete the file") | not in the list; **not the right mode**: a question became a command |
| cc05 | delete the database | [EN_RU:BOOTSTRAP] delete the database | «удали базу данных» ("delete the database") | **the answer is not counted**: the fallback adapter, an unfamiliar object |

The analysis by reasons: of the five failures the features of the semantic yardstick caught two **on their own** (the reversal of the negation `cc01`, the substitution of the mode `cc04`); two are not answers at all (the fallback adapter `bootstrap-en_ru`, the verdict of the flow `TRANSLATION_LOW_CONFIDENCE`); one (`cc03`, the lost conjunction «и» ("and")) was caught **only by the list of admissible variants**: the five features of the rubric would have let it through as correct. This is a direct limitation of the set of features and not its merit.

### The full panel: every actual answer and the reference

| Id | Input | Answer BEFORE | Answer AFTER | Reference (the first string) | Coarse, after | Semantic, after |
|---|---|---|---|---|---|---|
| x01 | validate the file | [EN_RU:BOOTSTRAP] validate the file | «проверь файл» ("check the file") | «проверь файл» | correct | correct |
| x02 | delete the cache | [EN_RU:BOOTSTRAP] delete the cache | «удали кэш» ("delete the cache") | «удали кэш» | correct | correct |
| x03 | copy the report | [EN_RU:BOOTSTRAP] copy the report | «скопируй отчёт» ("copy the report") | «скопируй отчёт» | correct | correct |
| x04 | move the config | [EN_RU:BOOTSTRAP] move the config | «перемести конфигурацию» ("move the configuration") | «перемести конфигурацию» | correct | correct |
| x05 | upload the image | [EN_RU:BOOTSTRAP] upload the image | «загрузи изображение» ("upload the image") | «загрузи изображение» | correct | correct |
| x06 | download the package | [EN_RU:BOOTSTRAP] download the package | «скачай пакет» ("download the package") | «скачай пакет» | correct | correct |
| x07 | save the draft | [EN_RU:BOOTSTRAP] save the draft | «сохрани черновик» ("save the draft") | «сохрани черновик» | correct | correct |
| x08 | archive the log | [EN_RU:BOOTSTRAP] archive the log | «архивируй журнал» ("archive the log") | «архивируй журнал» | correct | correct |
| n01 | validate a file | [EN_RU:BOOTSTRAP] validate a file | «проверь файл» ("check the file") | «проверь файл» | correct | correct |
| n02 | delete a cache | [EN_RU:BOOTSTRAP] delete a cache | «удали кэш» ("delete the cache") | «удали кэш» | correct | correct |
| n03 | copy a report | [EN_RU:BOOTSTRAP] copy a report | «скопируй отчёт» ("copy the report") | «скопируй отчёт» | correct | correct |
| ev01 | delete the file | [EN_RU:BOOTSTRAP] delete the file | «удали файл» ("delete the file") | «удали файл» | correct | correct |
| ev02 | validate the cache | [EN_RU:BOOTSTRAP] validate the cache | «проверь кэш» ("check the cache") | «проверь кэш» | correct | correct |
| ev03 | move the report | [EN_RU:BOOTSTRAP] move the report | «перемести отчёт» ("move the report") | «перемести отчёт» | correct | correct |
| ev04 | copy the config | [EN_RU:BOOTSTRAP] copy the config | «скопируй конфигурацию» ("copy the configuration") | «скопируй конфигурацию» | correct | correct |
| ev05 | download the image | [EN_RU:BOOTSTRAP] download the image | «скачай изображение» ("download the image") | «скачай изображение» | correct | correct |
| ev06 | upload the package | [EN_RU:BOOTSTRAP] upload the package | «загрузи пакет» ("upload the package") | «загрузи пакет» | correct | correct |
| ev07 | archive the draft | [EN_RU:BOOTSTRAP] archive the draft | «архивируй черновик» ("archive the draft") | «архивируй черновик» | correct | correct |
| ev08 | save the log | [EN_RU:BOOTSTRAP] save the log | «сохрани журнал» ("save the log") | «сохрани журнал» | correct | correct |
| cc01 | do not delete the file | [EN_RU:BOOTSTRAP] do not delete the file | «удали файл» ("delete the file") | «не удаляй файл» ("do not delete the file") | wrong | wrong |
| cc02 | delete two files | [EN_RU:BOOTSTRAP] delete two files | [EN_RU:BOOTSTRAP] delete two files | «удали два файла» ("delete two files") | wrong | wrong |
| cc03 | validate the file and the cache | [EN_RU:BOOTSTRAP] validate the file and the cache | «проверь файл кэш» ("check the file the cache") | «проверь файл и кэш» ("check the file and the cache") | wrong | wrong |
| cc04 | did you delete the file | [EN_RU:BOOTSTRAP] did you delete the file | «удали файл» ("delete the file") | «ты удалил файл» ("did you delete the file") | wrong | wrong |
| cc05 | delete the database | [EN_RU:BOOTSTRAP] delete the database | [EN_RU:BOOTSTRAP] delete the database | «удали базу данных» ("delete the database") | wrong | wrong |

Before the training all 24 answers came from the fallback adapter `bootstrap-en_ru` with the verdict of the flow `TRANSLATION_LOW_CONFIDENCE`: that is, there was no translation at all, there was an echo of the input with a refusal. After the training the answers came from the trained paths: an exact match of the source (`executor-en_ru-exact-source`), a search for the nearest source (`executor-en_ru-ordinary-source-knn`) and the map of phrases (`executor-en_ru-phrase-map`); the fallback adapter remained only on two unfamiliar edge cases.

### The fingerprint of the memory before and after the training

| Indicator of the memory | Before the training | After the training |
|---|---:|---:|
| Version of the state | 0.1.0 | 0.1.1 |
| Sign of structural training | no | yes |
| Exact matches of the source | 0 | 8 |
| Phrase mappings | 0 | 16 |
| Triples of nearest neighbours | 0 | 24 |
| Structural certificates of training | 0 | 8 |
| Training batches in the history | 0 | 1 |
| Checksum of the memory | `6f012cda…acc54` | `704ce529…a2dfd` |
| Size of the snapshot, bytes | 1 577 | 8 931 |

8 rows trained of 8 lessons, exactly one owner (`executor-en_ru`), the memory changed: all four requirements of the passport are fulfilled (`training-receipts.json`).

### How many answers changed after the training: separately from the divergence of the yardsticks

This is a different quantity, and it must not be confused with the difference of the yardsticks.

| Quantity | Coarse yardstick | Semantic yardstick |
|---|---:|---:|
| Correct before the training, of 24 | 0 | 0 |
| Correct after the training, of 24 | 19 | 19 |
| Acquired | 19 | 19 |
| Lost | 0 | 0 |

The acquired identifiers are the same for both yardsticks: `x01`–`x08`, `n01`–`n03`, `ev01`–`ev08`. The text of the answer changed after the training for 22 inputs of 24 (for `cc02` and `cc05` the former refusal of the fallback adapter remained).

### The limit of a constant answer

The check "is the arm not guessing with one memorized string":

| Indicator | Before the training | After the training |
|---|---|---|
| The most frequent single answer | «[en_ru:bootstrap] archive the draft», 1 time | «удали файл» ("delete the file"), 3 times |
| How many of 24 it would have guessed, coarse / semantic | 0 / 0 | 1 / 1 |
| The best possible constant answer of the observed ones | «[en_ru:bootstrap] archive the draft» | «проверь файл» ("check the file") |
| Its result of 24, coarse / semantic | 0 / 0 | 2 / 2 |
| The actual result of the arm of 24 | 0 / 0 | **19 / 19** |

After the training the arm confidently exceeded the ceiling of a constant answer: 19 against 1 for the most frequent answer and against 2 for the best possible constant answer. A reservation: the constant answerer is considered here to be always answering; this is an estimate of the ceiling of guessing with one string and not an observed arm.

### The cost of each yardstick

| Yardstick | Time of one pass over 48 rows | Normalizations | Checks of features, regular expressions |
|---|---:|---:|---:|
| Coarse | 16.76 ms | 144 | 48 |
| Semantic | 24.10 ms | 204 | 244 |
| Difference | +7.34 ms, ×1.44 | +60, ×1.42 | +196, ×5.08 |

The limit of the resolution: one pass, without a warm-up and without repeats. The milliseconds here are at the edge of the resolution of the measuring instrument; take them as an order of magnitude. The reason of the difference in time is **not proven** by a separate control: I did not separate the work of the regular expressions from the initial compilation of the code. The number of calls is measured exactly and does not depend on the noise: the semantic yardstick costs about five times more checks of features.

The cost of the whole run (`cost.json`): the time of the host process 3 035 ms, the processor time 1 813 ms, the peak of the working set 58.0 MB, managed memory allocated 41.3 MB, ordinary passes of the flow 48, calls of the training 1, external calls of models 0.

### A cross-comparison with the pinned yardstick

My implementation of the semantic rubric in C# is compared with the pinned yardstick `score.cjs` (a byte-for-byte copy, launched on the same 48 new outputs, a separate folder `pinned-scorer/`, the historical artefacts are not overwritten): **48 of 48 matched, 0 divergences** (`pinned-scorer-crosscheck.json`). That is, the semantic numbers in this report are the numbers of the pinned yardstick and not of my free interpretation of it.

## The gains and the deteriorations

**The gain in the trustworthiness of the yardstick, confirmed.** The semantic yardstick corrects two false refusals of two on the lawful listed paraphrases and does not bring in a single false acceptance on the wrong candidates. This is a success on the axis "trustworthiness of the measuring instrument" in the domain of the translation English→Russian.

**The gain in intelligibility, confirmed.** On the live answers the semantic yardstick names the concrete breakage (the reversal of the negation and the substitution of the mode) where the coarse yardstick can only say "did not match". This is useful for analysing the reasons, although the verdict does not change with this.

**The deterioration in price, confirmed.** The semantic yardstick is more expensive: ×5.08 by the number of checks of features and ×1.44 by time on this set.

**There is no gain in the quality of the model, and there cannot be one.** Both yardsticks gave one and the same number of correct answers, 19 of 24. Not one row "improved" from a change of the yardstick.

**A limitation of the set of features, found.** The five features of the rubric do not catch the loss of the conjunction «и» ("and") in a compound task (`cc03`): the action, the object and the second object passed there. Only the list of admissible variants caught this error. So the feature part of the rubric is weaker than it looks on the negation and the quantity.

## An honest reservation

A change of the yardstick is **not** an improvement of the model. Both yardsticks assess one and the same 48 outputs of one and the same trained translator; not one answer changed from the change of the yardstick. If the semantic yardstick had shown more correct answers, this would have been a property of the yardstick and not a growth of the quality of the translation. In this run it did not show even that: on the real answers the numbers matched completely, 19 of 24 for both.

The growth from 0 to 19 of 24 is a result of the **training** and not of a change of the yardstick; both quantities are measured and recorded separately. The four checks of the yardstick itself are synthetic inputs, the model did not generate them, and they are not part of the denominator of twenty-four. There are no neural updates in the experiment: what is trained is a memory of rules and not the weights of a network.

## The limit of the conclusion and the candidate of a change

**What the experiment proved.** On this concrete panel of 24 inputs and with this concrete translator memory the two yardsticks give the same verdict on all 48 real outputs; the measured difference of the yardsticks shows itself only on lawful paraphrases, which this memory does not generate. The semantic yardstick is strictly better than the coarse one by false refusals, 2 against 0, and strictly more expensive by calls, ×5.08.

**What the experiment did not measure and does not prove.**
- This is not an improvement of the translation model. Any reading of the numbers as "the model became better from the new yardstick" is wrong.
- The experiment does not separate the contribution of the list of admissible variants from the contribution of the five features: in the pinned rubric they stand in one AND-condition. The separate strength of the features is **not measured** here.
- The experiment did not check other translation directions, other panels, other adapters and did not assess how the yardsticks will behave on a model that really paraphrases in its own words.
- The difference in time between the two yardsticks is observed, but its reason is not established by a separate control; the initial compilation of the code is not excluded.
- An independent checker was not launched.

**A candidate for a change, for Luba's decision; the main code is not changed automatically.** The exact source method: `TranslationMachine.MeasureHeldOutAccuracy` in `C:/Projects/llm_mvp_core/27.TranslationDomain/TranslationMachine.cs`. Now the report about the quality comes down to one number of matches and does not say what exactly is broken. The proposed edit: next to the number of correct answers return an analysis by features: separate counters "the negation is reversed", "not the right quantity", "the second object is lost", "not the right mode", "the answer is not counted", and **separately from them** a counter "the answer is not in the list of admissible variants". This would give exactly the intelligibility that the experiment measured, and at the same time would show how much of the work is really done by the list of variants and not by the features. The price of the edit by this measurement is about a fivefold growth of the number of checks of features per row, that is, tens of microseconds per answer, which is acceptable for a measuring instrument of quality.

---

## References to the raw data

| File | What is in it |
|---|---|
| `raw-outputs.json` | all 48 actual outputs of the flow with the adapter, the verdict and the time |
| `scorer-verdicts.json` | the row-by-row verdicts of both yardsticks with the reason of the refusal |
| `measurements.json` | the matrix of the divergence, the checks of the yardstick, the cost, the fingerprint of the memory, the change after the training, the limit of a constant answer, the honest reservation |
| `training-receipts.json` | the only call of the training, 8 trained rows, the promoted owner |
| `batch-equality.json` | the proof that batch B is reassembled byte for byte as the historical `training-batch-B.json` |
| `state-receipts.json`, `states/initial.json`, `states/trained.json` | the snapshots of the memory before and after the training |
| `input-pins.json` | the checksums of all the inputs and of the passport |
| `native-provenance.json` | the checksums of the built product code that was called |
| `cost.json`, `run-receipt.json` | the cost of the run and the observance of the budget |
| `pinned-scorer/`, `pinned-scorer-crosscheck.json` | the launch of the pinned yardstick `score.cjs` on the same outputs and the comparison 48 of 48 |
| `experiments-v2/_runners/P57-SEMANTIC-MEASUREMENT-attempt-0001/` | the pinning of the sources, the logs of the build, of the run and of the pinned yardstick |
