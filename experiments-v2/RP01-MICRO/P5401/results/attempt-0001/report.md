# P54-PRIMARY-01 (subcase P54.1): the greedy choice of a split takes the first piece from the left and loses an obligatory word, while an enumeration of the learned spans keeps it

Domain: translation, direction EN→RU, the general topic.
Executor: Claude Opus 5 (`claude-opus-5`), the default mode of the session, without an override.
Checker: the check was not performed (an independent check by another executor was neither assigned nor carried out).
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT. The trainable unit is the executor of the translation English→Russian (`executor-en_ru`). Before the lessons the memory is empty and the ordinary consumer answers all four rows of the panel by the fallback path `bootstrap-en_ru`; after three lessons the fingerprint of the state changed from `cfee431c5320…` to `ae569381bf4a…`, 3 records are assigned: the trainer reported 3, and the memory is observed to hold 3 phrase mappings, 3 records of the exact memory and 9 records of the associative memory, and the same consumer answers with the learned text. The full snapshots before and after are in `before.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC. The guess of the card "the choice of a split does not read the learned phrase mappings as a set but takes the first fitting piece from the left" **was confirmed**: on the independent exam the greedy reader covered 2 source words of 3 and refused because of the coverage threshold, the enumeration covered 3 of 3 and assembled the correct translation. The conclusion is limited to this pair of indicators and to this set.
Sources: the passport of the card P54-PRIMARY-01 (subcase P54.1); the execution contract 34; the common input "Translation DTO" of set 35. The raw data: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json` next to this report. The logs: `experiments-v2/_runners/P54-PHRASE-COMPOSITION-attempt-0001/`.

## What was changed

One factor: **how a split of the source row into learned phrases is chosen**.

The source code that is checked: `27.TranslationDomain/TranslationTrainedUnits.cs`, the method `ExecutorUnit.TryComposeFromPhraseMappings` (lines 798–857). A lesson writes a phrase mapping into the memory through `ExecutorUnit.TrainOnExample` (line 404) and `AddPhraseMapping` (line 756); this memory is read by the ordinary consumer, `GetOrchestratorAsync` and the translation flow, through `ExecutorUnit.Execute` (line 264), where the order is as follows: the exact memory, then the assembly of a phrase, then the dictionary of words, then the associative memory.

**Arm A is the greedy choice from left to right, as in the product.** The assembler sorts the phrases by decreasing length and at every position takes the first fitting piece:

```csharp
var phrase = phraseEntries.FirstOrDefault(entry => MatchesAt(sourceTokens, i, entry.SourceTokens));
if (phrase.SourceTokens is { Length: > 0 })
{
    parts.Add(phrase.Target);
    matchedTokens += phrase.SourceTokens.Length;
    i += phrase.SourceTokens.Length;
    continue;
}
```

It does not consider other splits: having taken a piece, it can no longer give it back.

**Arm B is an edit of only the experimental copy of the assembler.** With no more than eight meaningful words all the non-overlapping sets of spans of learned phrases are enumerated; the greatest number of covered source words is chosen, then the smallest number of spans, then the smallest ordinal numbers of the mappings in the order of their appearance in the source row. The ordinal numbers are assigned in advance by the order of the lessons: `close user` = 1, `user session` = 2, `close` = 3. The candidate translation is glued together from the actually learned target strings. The limit of the enumeration is 2^8 = 256 splits per request. With more than eight meaningful words the behaviour of arm A is kept without a single change.

Everything else in the copy is repeated word for word: the normalization of the keys, the fallback path by words (together with its index shift: this is a separate subcase P54.2, it is not mended here), the coverage threshold 0.85, the relaxation for two or more repeating phrases, the check of the composition of the target for the direction. The product code was not changed.

## What it was checked on

Three lessons, the direction English → Russian, each with a phrase mapping:

| Lesson | Source | Translation | Phrase mapping |
|---|---|---|---|
| `P54-t01` | `close user` | «закрой пользователя» ("close the user") | `close user → закрой пользователя` |
| `P54-t02` | `user session` | «сеанс пользователя» ("the user session") | `user session → сеанс пользователя` |
| `P54-t03` | `close` | «закрой» ("close") | `close → закрой` |

The main panel is four rows: the independent exam `close user session` (the reference is «закрой сеанс пользователя» ("close the user session")) and the three training rows as positive exact controls. The edge cases are two rows: `close user session now please again today safely` (eight meaningful words) and the same row plus `tomorrow` (nine). **The reference for the edge rows is not invented**: only the coverage of the source words and the chosen route are measured on them.

The initial state is an empty memory; one run of the lessons, there is no repeated training; both arms read one and the same learned state.

The reference was not substituted into the answer: the actual text was compared. The limit of a constant answer is 1 of 4 (all four references are different).

The budget. The plan of the card: 3 lessons and 16 readings (4 cold + 4 on arm A + 4 on arm B on the main panel, plus 2 edge rows × 2 readers). The fact: **3 lessons and 26 readings**, an excess of +10. The breakdown of the excess:

| Work beyond the plan | Readings | What for |
|---|---:|---|
| The copy with the factor switched off on the main panel | 4 | The obligatory control of the fidelity of the copy from the work order |
| The copy with the factor switched off on the edge rows | 2 | The same control on the edges |
| The built-in triple sensitivity probe | 4 | The obligatory guard of the work order; it adds no training |

The planned part: 4 calls of the ordinary consumer on the cold state, 4 on arm A, 4 calls of the copy with the enumeration on arm B, 2 calls of the consumer and 2 calls of the copy with the enumeration on the edges.

## What came out

The main table. **The coverage of the source words and the correctness of the translation are separate columns**: a greater coverage by itself does not equal a correct translation.

| Row, kind | Reference | A: words covered | A: translation correct | B: words covered | B: translation correct |
|---|---|---:|---|---:|---|
| `r1` `close user session`, independent exam | «закрой сеанс пользователя» ("close the user session") | **2 of 3** | **no** | **3 of 3** | **yes** |
| `c1` `close user`, training control | «закрой пользователя» ("close the user") | 2 of 2 | yes | 2 of 2 | yes |
| `c2` `user session`, training control | «сеанс пользователя» ("the user session") | 2 of 2 | yes | 2 of 2 | yes |
| `c3` `close`, training control | «закрой» ("close") | 1 of 1 | yes | 1 of 1 | yes |
| Exact answers of the panel in total | — | — | **3 of 4** | — | **4 of 4** |

The cold state: 0 of 4, all four answers are the fallback path `bootstrap-en_ru` with low confidence. The limit of a constant answer is 1 of 4; both arms exceeded it.

What exactly happened on the independent exam:

| Indicator | Arm A (the product) | Arm B (the copy with the enumeration) |
|---|---|---|
| Chosen spans | `[0..1] close user → закрой пользователя` | `[0..0] close → закрой` + `[1..2] user session → сеанс пользователя` |
| Ordinal numbers of the mappings | 1 | 3, 2 |
| Source words covered | 2 of 3 (the word `session` is lost) | 3 of 3 |
| Assembly of the phrase | **a refusal: the coverage is below the threshold 0.85** | took place |
| Final answer | «закрой пользователя» ("close the user") | «закрой сеанс пользователя» ("close the user session") |
| Address of the route | `executor-en_ru-ordinary-source-knn` | the branch of the phrase assembly (`-phrase-map`) |
| Confidence and verdict | 0.99, `TRANSLATED` | — |
| Outcome | **a false acceptance**: the obligatory word `session` disappeared, while the answer is accepted with confidence 0.99 | correct |

The greedy choice did not simply give a worse translation: it **led the request away from the branch of the phrase assembly altogether**. The coverage 2 of 3 is below the threshold 0.85, the assembly refused, and the answer came from the associative memory, as the lesson of another row, with high confidence and without a sign of a loss.

Acquired: `r1`: it was «закрой пользователя» ("close the user"), it became «закрой сеанс пользователя» ("close the user session"). Lost: nothing.

The refusals by kind: the greedy reader has "the coverage of the source words is below the threshold" on `r1`, `e1`, `e2`; the reader with the enumeration only on `e1` and `e2`. On the training rows the assembly took place in both (in the product the exact memory intercepts them anyway).

**The control of the fidelity of the copy agreed on all six rows.** The copy with the factor switched off predicted in advance the route and the text of the ordinary product consumer: on `c1`/`c2`/`c3` an interception by the exact memory with the same text; on `r1`, `e1`, `e2` a refusal of the phrase assembly and a departure further along the chain. The actual addresses of the routes matched all six predictions. Therefore the difference A/B may be attributed to one factor, the choice of the split.

### Edge cases, eight and more than eight words (the reference is not invented)

| Row | Meaningful words | Enumeration allowed | A: covered / spans | B: covered / spans | Splits enumerated | Outcome |
|---|---:|---|---|---|---:|---|
| `e1` | 8 | yes | 2 of 8, `close user` | **3 of 8**, `close` + `user session` | 5 | Both readers refused: 3 of 8 is 0.375, below the threshold 0.85, and the relaxation for repeating phrases requires not less than 0.50. The route of the product did not change: `bootstrap-en_ru` |
| `e2` | 9 | no | 2 of 9, `close user` | 2 of 9, `close user` | 0 | Arm B returned to the greedy choice; the result is byte for byte the same as that of A |

That is, on eight words the enumeration finds a route with a greater coverage (3 against 2), but **this does not affect the final translation**: the admission threshold is still not passed. This is exactly the case for the sake of which the card requires the coverage to be measured separately from the correctness.

The limit of the enumeration is not reached anywhere: 5, 3, 2, 2, 5 and 0 splits per row with a limit of 256.

### Sensitivity: the guard is built into the program itself

Three probes, all inside the working process; their failure would have raised the return code 9.

| Probe | What was changed | What it became | Did it fall |
|---|---|---|---|
| Removing a one-word mapping | `close → закрой` was removed from the memory of phrases | the coverage of arm B fell 3 → 2, the assembly refused, the correct answer is lost | yes |
| Substituting a learned value | `user session → СЕАНСЗАМЕНА` ("SESSIONREPLACEMENT") | the answer of arm B became «закрой СЕАНСЗАМЕНА» ("close SESSIONREPLACEMENT"), that is, it is assembled from the learned memory and not from the reference | yes |
| An empty memory of phrases | all the mappings were removed | both readers refused | yes |

### The honest reservation that the card requires

The third mapping `close → закрой` is a **one-word** one. It is exactly what allows arm B to cover all three words of the exam: `close` + `user session` = 1 + 2 = 3. This is **a selection of a split by the number of covered words and not a semantic parse**. Neither the roles, nor the relation "action to object", nor the fact that `session` must be the object and `user` the owner are checked here. Removing this one-word mapping (sensitivity probe 1) immediately returns arm B to the coverage 2 of 3 and to a refusal. A semantic choice among candidates that are equal in coverage is a separate subcase P54.6, it was not performed here.

### The price of the enumeration

| Indicator, the main panel of 4 rows | Arm A (the copy, greedy) | Arm B (the copy, enumeration) | B − A |
|---|---:|---:|---:|
| Bytes allocated | 19 336 | 33 872 | **+14 536** |
| Microseconds | 37 984 | 130 173 | +92 189 |

The limit of the resolution is named honestly: this is **one** measurement on four rows, without a warm-up, and arm B was executed **first**, that is, it also paid for the initial preparation of the code. Therefore the difference in time is not the pure price of the enumeration and is not causally established; only the difference in the allocations of memory is considered stable. The total time of the run is 2 258 ms, the training 100 ms, the peak of the working set 47 MB.

## The gains and the deteriorations

The gain: on the independent exam the coverage of the source words 2 of 3 → 3 of 3, the correctness of the translation 0 → 1, the total of the panel 3 of 4 → 4 of 4, and one false acceptance with confidence 0.99 is removed. This is a success in terms of the indicators "coverage of the obligatory source words" and "accuracy on the independent exam" in the domain of translation, direction EN→RU.

The deteriorations and the price: +14 536 bytes of allocations on four rows; the code of the assembler becomes more complex by an enumeration with a limit of 256; on eight words the enumeration gives a greater coverage but brings no final gain; on nine words there is no gain at all by construction. There are no lost rows: not one answer that was correct before was spoiled.

## The limit of the conclusion and the candidate of a change

### What the experiment does NOT prove

- **It does not prove a semantic parse.** The victory of arm B is arithmetical: more covered words. If two splits covered equally, the rule would choose the smaller number of spans and then the smaller ordinal numbers: neither of these is about meaning. The check of the roles and of the relation "action to object" is a separate subcase P54.6.
- **It does not prove a benefit on natural text.** The set is three lessons and six rows, all the phrases are selected so that they overlap. A carry-over to natural sentences, other topics and other directions (RU→EN, HE, ES) is not checked by this.
- **It does not prove that the final answer of arm B came from the full product route.** Arm B is a component reading: the product code was not changed, the enumeration was executed in a copy of the assembler. The final answer of arm B is taken as follows: when the assembly took place, it is its text (the product chain would have returned it from the address `-phrase-map`, because the assembly stands right after the exact memory); when it refused, it is the actual product answer, because further down the chain the code and the state are the same. This is a conclusion from the observed route and not a performed run of the full flow with arm B.
- **It does not prove that the threshold 0.85 is right.** The experiment showed that with the greedy choice the threshold is not passed; it did not measure which threshold is the right one.
- **It does not measure the pure price of the enumeration in time.** The order of the runs and the absence of a warm-up are named above.
- **It does not check the index shift on the fallback path by words** (subcase P54.2): the dictionaries of separate words are empty in this experiment, which is confirmed by a guard, therefore this path was not executed even once.
- **It does not measure the relative order of phrases of equal length.** In the product the memory of phrases is walked in the order of insertion, in the snapshot of the state alphabetically; on these data both orders give one result, which is confirmed by the control of the fidelity of the copy, which agreed, but in the general case this is not checked.

### A candidate for a change, for Luba's decision

The exact source method: `27.TranslationDomain/TranslationTrainedUnits.cs`, `ExecutorUnit.TryComposeFromPhraseMappings`, lines 824–845 (the greedy loop of the choice of a span).

The proposed edit: with no more than eight meaningful words, enumerate the non-overlapping sets of spans of learned phrases with a limit of 256 splits and choose by the key "the greatest coverage of the source words → the smallest number of spans → the smallest ordinal numbers of the mappings in the order of their appearance in the row". Longer than eight words: leave the former greedy path without changes. Do not touch the admission thresholds, the normalization, the fallback path by words and the check of the composition of the target.

The main code is not changed automatically. No new runs were made for the sake of writing the report.

The return code of the working process: 0 (the list of problems is empty). The logs of the run: `experiments-v2/_runners/P54-PHRASE-COMPOSITION-attempt-0001/build-attempt-01.log`, `run-stdout-attempt-01.log`, `run-stderr-attempt-01.log`, `run-exitcode-attempt-01.txt`.
