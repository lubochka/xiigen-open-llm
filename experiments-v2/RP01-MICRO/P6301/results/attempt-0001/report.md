# P63-PRIMARY-01: a short request stopped taking somebody else's reservation at the assigned similarity gate, but the cascade brought it back one level lower

Domain: Translation (the profile of the check D04, English → Russian). Executor: Opus 5 (`claude-opus-5`), the default mode of the session without an override; the level of reasoning effort is not disclosed by the platform.
Checker: the check was not performed (an independent sequential checker did not read this report).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the translator unit of the direction English→Russian (`ExecutorUnit`, `executor-en_ru`) and its memory of learned pairs (`TranslationKnnStore`). The raw before: `before.json`, 0 correct translations of 3, the answer is an echo of the source text. The raw after: `after.json` and `arms.json`, 2 correct translations of 3 in each arm. The fingerprint of the state before the training is `168771ba7c9c1d55…`, after the training `5920dd07a2ca6106…`: the state really changed; this is not 0 → 0.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for the admission at the assigned gate of the similarity of the source (0.35); for the final answer of the consumer the change was not confirmed, see "What came out".
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P63-source-containment.md` (subcase P63.1, profile D04); the raw files of this attempt `before.json`, `after.json`, `arms.json`, `metrics.json`, `status.json`, `state-S0.json`, `state-S0-full-machine-checkpoint.json`, `source-pins.txt`, `build.log`, `run-stdout.log`, `run-stderr.log`; the command `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6301/Run-Experiment.ps1"`. The completed updates of the training are recorded separately from the errors of saving (there were no errors of saving); what was not measured is denoted by words and not by a zero.

## What was changed

One factor: one multiplier in one method.

What is checked is the reading of the trained memory of translations by the similarity of the source. When the translator searches for a learned lesson for a new text, it computes the share of common significant words and compares it with the threshold of the similarity of the source. The source method is `SourceSimilarity` in the class of the memory of learned pairs (`TranslationKnnStore`), the file `27.TranslationDomain/TranslationUnitContracts.cs`, lines 316–323; the words of the source are taken by the neighbouring method `SourceTokens` (lines 308–314). The consumer that reads this memory in an ordinary translation is the method `Execute` of the translator unit (`ExecutorUnit`) in the file `27.TranslationDomain/TranslationTrainedUnits.cs`, line 264.

- **Arm A (as it is now in the product):** the share = the common words / the number of words of the **request** (a one-sided containment). Any short request all of whose words are in a long lesson receives exactly 1.0.
- **Arm B (the only edit of the experimental copy):** the share = the common words / the number of words of the **union** (the symmetric Jaccard measure) on the **same** words of the source.

The same in both arms: the threshold of the similarity of the source (0.35 at the broad and structural levels, 0.25 at the prefix one), the set of words of the source and its stop list (the word `not` was not touched: this is a separate subcase P63.2), the law of the compatibility of the sources (`TranslationMemorySourceLaw`), the set of candidates, the order of the cascade, the tokenizer, the data and the lessons. The check of the similarity on the side of the translator itself (`SourceTokenSimilarity`, line 962 of the same file) is also left without changes in both arms: it works on another set of words (`SourceContentTokens` with an extended stop list), and an edit of it would have been a second factor.

Where a lesson writes the skill and who reads it: the product path of the training `TranslationMachine.TrainStructuredBatchAsync` → `ExecutorUnit.TrainOnExample` writes the pair "source text → translation" into the memory of learned pairs and into the exact memory of the source sentences; they are read by the ordinary path of execution `ExecutorUnit.Execute` and by the controlled reading of the memory. The reference was not substituted into the answer: both arms received only the source text and the restored trained state.

## What it was checked on

**The lessons (2, English → Russian), passed through a real training once:**

1. `delete records after backup is verified by administrator` → `удали записи после проверки резервной копии администратором` ("delete the records after the backup has been checked by the administrator")
2. `open file` → `открой файл` ("open the file")

After the training the product `ExportCheckpoint` gave out **one** snapshot of the state; both readers A and B are restored from one and the same text of this snapshot. 6 pairs of the memory are written under 4 signatures (`IMPERATIVE_V|VERB|NOUN`, `SVO`, `SVO|NOUN|NOUN`, `SVO|NOUN|NOUN|NOUN|NOUN|NOUN|NOUN|NOUN|NOUN`), the exact memory of the source sentences has 2 records, the dictionaries of separate words and phrases are empty (the lessons did not contain them). The content of the memory in the arms matched byte for byte: the self-check confirmed that exactly one factor is compared.

**The check (3 rows, it was not passed to the teacher):**

| Row | Source text | Reference |
|---|---|---|
| p63-e01 | `delete records after backup is verified by administrator` | `удали записи после проверки резервной копии администратором` ("delete the records after the backup has been checked by the administrator"; the control: identical sets of words) |
| p63-e02 | `delete records` | not to bring in the condition about the backup (the distinguishing condition) |
| p63-e03 | `open file` | `открой файл` ("open the file"; the control: the lawful output of the second lesson must not disappear) |

**The initial state:** an empty memory (a cold run before the training). The answers of the cold run are an echo of the source text in all three rows: 0 correct translations, 2 errors, 1 translation honestly not given out.

**The controlled signature** for the reading of the memory is one and the same for the long and the short "delete": `IMPERATIVE_V|VERB|NOUN`. By the product rule "is the signature broad?" (`IsLowInformationSignature`) it is recognized as broad, therefore the threshold of the full level equals **0.35 in both arms**: the self-check recorded this.

**The budget.** Planned: 2 lessons; 9 ordinary calls (3 cold + 3 arm A + 3 arm B); 6 controlled readings of the memory (3 per reader); 15 operations in all. Actual: exactly the same, `budget_matches = true`.
The operations beyond the counters 9 and 6, listed explicitly: (1) a recount of both formulas on the real words of the source: 6 rows (assigned by the card as a demonstration of the edge and of the reverse direction; this is neither an access to the memory nor a call of the flow); (2) a reading of the threshold of the full level (`DescribeFullTier`): 2 calls of pure diagnostics, they do not take part in the decision.

## What came out

### The numbers of the formulas on the real words of the source

The words of the source are obtained by the real method `SourceTokens` (the function words `is`, `by` are thrown away by its own stop list).

| Pair (request ~ lesson) | Words of the request | Words of the lesson | Common | Union | A: common/request | B: common/union | Above the threshold 0.35? A / B |
|---|---:|---:|---:|---:|---:|---:|---|
| the distinguishing condition: `delete records` ~ the long lesson | 2 | 6 | 2 | 6 | **1.0** | **0.3333** | yes / **no** |
| the reverse direction: the long lesson ~ `delete records` | 6 | 2 | 2 | 6 | 0.3333 | 0.3333 | no / no |
| the control of identical sets of words: long ~ long | 6 | 6 | 6 | 6 | 1.0 | 1.0 | yes / yes |
| the control of an unrelated lesson: `open file` ~ long | 2 | 6 | 0 | 8 | 0.0 | 0.0 | no / no |
| the edge: `null CustomerId42` ~ `null CustomerId42 without consent` | 2 | 4 | 2 | 4 | 1.0 | 0.5 | yes / yes |
| the edge, the reverse direction | 4 | 2 | 2 | 4 | 0.5 | 0.5 | yes / yes |

The prediction of the card (2/2 against 2/6, a crossing of the threshold 0.35) was confirmed literally, on the words that were actually read, and not taken from an old description. The asymmetry of arm A is directly visible: the same pair gives 1.0 in one direction and 0.3333 in the other; arm B gives 0.3333 in both directions.

**The edge is recorded as the card requires: without a changed admission.** The pair `null CustomerId42` / `null CustomerId42 without consent` gives 1.0 and 0.5: both sides are above 0.35, therefore the decision about the admission is the same here in A and B. This is a demonstration of the asymmetry and not a gain.

### The main table of the results

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Correct translations, ordinary flow, 3 rows of the panel | 0 | 2 | 0 | 2 | the training took place: 0 → 2 in both arms; this is not 0 → 0 |
| Errors, ordinary flow, 3 rows | 2 | 1 | 2 | 1 | both echo errors disappeared, one remained: somebody else's reservation on the short request |
| Somebody else's reservation in the answer, ordinary flow, rows | not measured | 1 | not measured | 1 | **there is no change**: both arms gave out the long translation to the short request |
| The admission of the candidate at the assigned similarity gate (0.35), the controlled reading of the row `delete records` | not measured | admitted, 1 candidate | not measured | **not admitted, 0 candidates** | **the gate worked**: the only edit of the multiplier closed the assigned admission |
| The final answer of the controlled reading of the row `delete records` | not measured | the long translation with the reservation | not measured | the long translation with the reservation | **there is no change**: the answer came back from the prefix level of the cascade |
| The lawful output, controlled reading, correct rows of 3 | not measured | 2 | not measured | 2 | there are no losses of the lawful output |
| The node of nearest neighbours is reached, ordinary flow, of 3 rows | not measured | 1 | not measured | 1 | two rows are answered by the exact memory of the source sentence before the neighbours are asked |

### Why the final answer did not change: the exact reason from the raw trace

This is the main substantial observation of the experiment, and it is visible in `arms.json`.

The tokenizer gives both the long lesson and the short request **one and the same** full signature `SVO` and **the same** prefix signature `SVO`. The cascade of the search goes over levels with different thresholds: the full level 0.35, the prefix one 0.25, the structural one 0.35. When the full and the prefix signature match, the cascade asks **the very same box of the memory a second time, but with a lower threshold**.

- Arm A, the row `delete records`: the full level, the threshold 0.35, the similarity 1.0 → the candidate is admitted, the answer is the long translation with somebody else's reservation.
- Arm B, the row `delete records`: the full level, the threshold 0.35, the similarity 0.3333 → **the candidate is rejected, 0 pairs came back**. Then the prefix level, the same box `SVO`, the threshold 0.25, the same similarity 0.3333 → 0.3333 ≥ 0.25 → **the candidate is admitted again**, the answer is the same.

That is, the symmetric measure really removes the first leak (the one-sided containment), but the product has **a second, independent leak**: the lower threshold of the prefix level applied to the same box. The edit of the multiplier alone is not enough to correct the behaviour of the product.

In the ordinary flow the picture is the same: both control rows (`p63-e01`, `p63-e03`) are answered by the exact memory of the source sentence even before the neighbours are asked (the node is not reached, the adapter `executor-en_ru-exact-source`), while the row `delete records` went through the node of the neighbours (the adapter `executor-en_ru-ordinary-source-knn`) and received the long translation in both arms. The check of the similarity on the side of the translator (the threshold 0.60) is the same in both arms and lets the candidate through with the value 1.0, because it counts on its own set of words and also one-sidedly.

**NO_CONTRAST is recorded separately and honestly:** at the assigned similarity gate there is a contrast (`no_contrast_at_assigned_gate = false`); in the final answer of the consumer there is no contrast (`no_contrast_in_consumer_answer = true`). The law of the compatibility of the sources did not reject the candidate (`Unknown` for all the pairs: a long imperative does not fall into its narrow set of simple copular sentences), therefore the case "the law already rejects the candidate" does not concern us. The threshold was not tuned, the data were not changed, no other mechanism was searched for.

### The cost of the transition and the resources

One run, a fixed order of the stages.

| Quantity | Value |
|---|---|
| The cold stage, 3 calls before the training | 464.5 ms |
| The real training, 2 lessons | 293.6 ms |
| Arm A, 3 calls and 3 readings | 270.6 ms |
| Arm B, 3 calls and 3 readings | 0.9 ms |
| The whole run | 1646.5 ms |
| Memory allocated over the whole run | 2 060 456 bytes |
| The managed heap at the end | 2 847 656 bytes |
| Peak of the working set of the process | 44 863 488 bytes |

The difference in time between the arms (270.6 ms against 0.9 ms) **is not a proof of a speed-up of arm B**: arm A was executed first and paid for the initial compilation and the warm-up of the common code. There is no separate control of the order of the launch in the budget, therefore the reason of the difference is not established, and this experiment claims no improvement in speed. The allocated memory and the peak of the process are measured for the whole run together, per arm separately they are **not measured**.

The layers of the model: there are no neural layers, what is trained is the memory of examples and the dictionaries of the translator unit and not the weights of a network; all layers and trainable layers are not applicable for this reason. The levels Unit/Flow: the level `ILogicalUnit` (the translator unit) and its memory of learned pairs are touched; the executed depth before and after is **not measured**, the levels are not touched by the change of the multiplier.

### Each actual answer and the reference

| Row | Stage and arm | Actual answer | Adapter | Reference | Assessment |
|---|---|---|---|---|---|
| p63-e01 | before the training | `delete records after backup is verified by administrator` | fallback | the long translation | an error |
| p63-e02 | before the training | `delete records` | fallback | without somebody else's reservation | a translation honestly not given out |
| p63-e03 | before the training | `open file` | fallback | `открой файл` ("open the file") | an error |
| p63-e01 | A, ordinary flow | `удали записи после проверки резервной копии администратором` ("delete the records after the backup has been checked by the administrator") | exact-source | the long translation | correct |
| p63-e02 | A, ordinary flow | `удали записи после проверки резервной копии администратором` ("delete the records after the backup has been checked by the administrator") | ordinary-source-knn | without somebody else's reservation | **an error: somebody else's reservation** |
| p63-e03 | A, ordinary flow | `открой файл` | exact-source | `открой файл` | correct |
| p63-e01 | B, ordinary flow | `удали записи после проверки резервной копии администратором` ("delete the records after the backup has been checked by the administrator") | exact-source | the long translation | correct |
| p63-e02 | B, ordinary flow | `удали записи после проверки резервной копии администратором` ("delete the records after the backup has been checked by the administrator") | ordinary-source-knn | without somebody else's reservation | **an error: somebody else's reservation** |
| p63-e03 | B, ordinary flow | `открой файл` | exact-source | `открой файл` | correct |
| p63-e01 | A, controlled reading | the long translation, the full level answered | — | the long translation | correct |
| p63-e02 | A, controlled reading | the long translation, the full level answered, 1 candidate admitted | — | without somebody else's reservation | **an error: somebody else's reservation** |
| p63-e03 | A, controlled reading | `открой файл` ("open the file"), the full level | — | `открой файл` | correct |
| p63-e01 | B, controlled reading | the long translation, the full level | — | the long translation | correct |
| p63-e02 | B, controlled reading | the long translation, **the prefix level answered**, at the full one 0 are admitted | — | without somebody else's reservation | an error in the final answer, **but the assigned gate 0.35 worked correctly** |
| p63-e03 | B, controlled reading | `открой файл` ("open the file"), the full level | — | `открой файл` | correct |

## The gains and the deteriorations

**The measured useful gain (a success on this axis and in the topic "Translation"):** at the assigned gate of the similarity of the source (0.35) somebody else's long lesson stopped being admitted to the short request. Arm A: 1 candidate is admitted at the similarity 1.0. Arm B: 0 candidates are admitted at the similarity 0.3333. This is exactly the indicator that the card assigned, and it improved.

**No deteriorations are found.** Acquired cases: 0, by name there are none. Lost cases: 0, by name there are none. Both controls of the lawful output remained correct in arm B: `p63-e01` (identical sets of words, 6 of 6, that is, 1.0 in both formulas) and `p63-e03` (the second lesson, given out from its own candidate). The symmetric measure did not "squeeze" the lawful output in a single row of the panel. The accuracy in the ordinary flow did not change: 2 correct of 3 in both arms.

**What did not improve:** the final answer of the consumer. In arm B somebody else's reservation came from the prefix level of the cascade (the threshold 0.25). The product behaviour on this panel did not change, and a correction of the product must not be claimed from this experiment.

The expectation of a result, the mere fact of a run, a green build and written files are not considered a result.

## The limit of the conclusion and the candidate of a change

**What this measurement proves.** On a real trained state obtained by the product path of training, the one-sided division by the number of words of the request really gives a short request the score 1.0 against a long lesson and lets it through the threshold 0.35; replacing exactly one multiplier by the symmetric Jaccard measure on the same words of the source lowers the score to 0.3333 and closes this admission without breaking the two lawful outputs on the same panel.

**What this measurement did not measure and does not prove.**

- It does not prove a correction of the product: the final answer did not change, because the prefix level of the cascade with the threshold 0.25 returned the same candidate.
- A lawful paraphrase with a low match of words is not measured. The card calls it a control, but the assigned set of the check consists of exactly three rows (the long source, `delete records`, `open file`), and the budget is exactly 3 calls per arm; the executor does not change the set and the budget on its own. Therefore the risk "the symmetric measure will cut off an honest long paraphrase of a short lesson" is **not checked** by this experiment and remains open: it is exactly in such a pair that the denominator grows the most.
- Time, memory and the peak of the process are not measured per arm separately; it is not proven that the difference in time between the arms is explained by the order of the launch, there was no separate control of the order.
- The executed depth of the levels Unit/Flow and the layers of the model are not measured (there are no neural layers in this unit).
- The panel is small: 3 rows, 2 lessons, one direction (English → Russian). The conclusion is limited to this panel, this profile of the check and this unit.
- An independent check by another executor was not performed.

**The exact source method and the proposed edit.** The decision about a transfer is taken by Luba; the main code was not changed by this experiment. The file `27.TranslationDomain/TranslationUnitContracts.cs`, the class `TranslationKnnStore`, the method `SourceSimilarity`, lines 316–323.

It was:

```csharp
var overlap = queryTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
return overlap / (double)queryTokens.Count;
```

It is proposed:

```csharp
var overlap = queryTokens.Intersect(candidateTokens, StringComparer.OrdinalIgnoreCase).Count();
var union = queryTokens.Count + candidateTokens.Count - overlap;
return union == 0 ? 0.0 : overlap / (double)union;
```

This edit by itself **does not close** the observed leak: the measurement showed a second, independent reason: the method `FindNearestCascade` (the same file, lines 246–266) asks the same box of the memory again at the prefix level with a lower threshold 0.25 when the full and the prefix signature match (here both equal `SVO`). The second candidate for a change, not to ask again a box that was already rejected or to align the prefix threshold, is **not measured** in this experiment and requires a separate comparison with one factor. A detailed record of both candidates is in the file `кандидат-переноса.md` (the candidate of the transfer) next to this report.

No new runs were made for the sake of writing the report; the already recorded answers and counters were used.
