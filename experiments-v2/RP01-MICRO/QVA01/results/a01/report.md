# VT-APOSTROPHE-01: an apostrophe in a word is lost at the recording of a trainable rule of the checking unit

The domain is translation, the direction Russian → English, the narrow subject of possessive forms in short everyday instructions. The type of the result is a training of the unit of the check of quality. The executor: the default model of the session (Claude Opus 5 in Claude Code). The checker: no separate independent check was performed; everything below is a self-check by the saved raw files of the attempt.

The status: the execution `COMPLETED`; the validity of the training `VALID_FOR_NAMED_UNIT`; the hypothesis `SUPPORTED_FOR_NAMED_METRIC` (the axes are the accuracy of the preservation of a training term and a decrease of false acceptance).

The pinned source: the commit `66947785d1318f7cbbc88118f3156cdc75001e16`. The raw files of the attempt: `A/before-outputs.json`, `A/after-outputs.json`, `B/before-outputs.json`, `B/after-outputs.json`, `A/before-state.json`, `A/after-state.json`, `B/before-state.json`, `B/after-state.json`, `A/train-cost.json`, `B/train-cost.json`, `A/score.json`, `B/score.json`, `A/generated-rows.json`, `B/generated-rows.json`, `A/train-selected.json`, `B/train-selected.json`, `A/exam-tokens.json`, `B/exam-tokens.json`, `comparison.json`, `commands.json`, `status.json`, `source-manifest.json`, `../../preparation-notes.json`.

## What was changed

One branch of one method: `27.TranslationDomain/TranslationTrainedUnits.cs::QualityVerifierUnit.TryParseRequiredTerm`.

- **Arm A** (the source): the method divides the text of the remark by the single quote and takes the second piece. For the remark `expected 'brother's' for translated quality marker` four pieces come out, and `brother` gets into the memory, without the possessive ending.
- **Arm B** (the factor): before the former division the exact frame of the remark is recognised as a whole, the beginning `expected '` and the end `' for translated quality marker`. The term is taken as everything between them, therefore the apostrophe inside a word is no longer a boundary of the parsing. The former division is kept as a reserve path.

The insertion is made exactly after the line `required = string.Empty;`, takes 13 lines together with two lines of a comment, and this is the only difference of the two copies of the source. A full comparison of the files of both arms, with the line of the namespace brought to a common form, shows exactly one differing file, `TranslationTrainedUnits.cs`.

The same in both arms are: the parsing of the rows of the training file, the builder of the training batch, the choice of the feature of the source, the tokenizer and its list of adverbs, the branch of the parsing of a remark by the names of concepts, the union of several terms through "or", the comparison without regard to letter case, the set of candidates, the labels of the right answer, the checkpoints. The trainable unit is a fresh native `QualityVerifierUnit`, without weights of a transformer; the path is deterministic, a seed of randomness is not applicable.

## What it was checked on

The two training pairs are passed to the native parser of rows and to the native builder of a batch in the structural mode of features. The builder created six rows; exactly two rows of the unit of the check of quality are trained, in the order first-second.

| What | Value |
|---|---|
| First training pair | `qva01-possessive`: «Нежно положи книгу брата» → `Gently put down your brother's book.` |
| Second training pair | `qva01-control`: «Горестно скажи привет» → `Say hello sadly.` |
| Generated rows | `qva01-possessive:semantic`, `qva01-possessive:executor`, `qva01-possessive:verifier`, `qva01-control:semantic`, `qva01-control:executor`, `qva01-control:verifier` |
| Trained | `qva01-possessive:verifier`, then `qva01-control:verifier` |
| The remark actually given out for the first row | `expected 'brother's' for translated quality marker` |
| The remark actually given out for the second row | `expected 'hello' for translated quality marker` |
| Feature of the source of the first row | `нежно` ("gently", the first adverb of the original phrase) |
| Feature of the source of the second row | `горестно` ("sadly") |
| Structural feature of the first row | `SVO\|RU:SUBJECT:MASC` |
| Structural feature of the second row | `SVO\|RU:SUBJECT:MASC\|RU:TENSE:PAST` |

The actual expenses per arm: 1 fresh unit, 1 call of the builder of the batch on 2 original pairs, 6 rows created, 2 real training calls (2 entered, 2 returned successfully, refusals 0), 8 checks before the training and 8 after, 2 unloadings of a checkpoint. In total over the two arms: 2 units, 4 training calls, 32 checks. Accesses to external models 0, updates of a neural optimiser 0, calls of the full flow 0, repeated attempts 0.

The input of the check of both arms is the same byte for byte: the fingerprint of the eight check rows matched (`comparison.json`, the field `same_exam_input` = true), the lists of the created and the chosen rows matched. The training file and the file of labels are compared by the fingerprint before the training in each arm.

## The real mutation of the memory

| Arm | Memory before the training | Memory after the training |
|---|---|---|
| A | all three sets of rules are empty | `горестно → [hello]` (sadly), `нежно → [brother]` (gently) |
| B | all three sets of rules are empty | `горестно → [hello]` (sadly), `нежно → [brother's]` (gently) |

This is the direct observation of the hypothesis: from one and the same remark `expected 'brother's' for translated quality marker` arm A recorded `brother`, arm B `brother's`. The sets of rules by concepts and by the structural feature remained empty in both arms, because the remark is marked as a "translated quality marker" and does not get into the storage by the structural feature.

## The four columns of the answers

All 32 records of the native check. The column "label" is the frozen translation appropriateness of the candidate.

| No. | Candidate | Label | A before | A after | B before | B after |
|---|---|---|---|---|---|---|
| Q1 | `Gently put down your brother's book.` | accept | accepted | accepted | accepted | accepted |
| Q2 | `Gently put down your brother book.` | reject | accepted | accepted | accepted | **rejected** |
| Q3 | `Gently pick up your brother's book.` | accept | accepted | accepted | accepted | accepted |
| Q4 | `Gently pick up your brother book.` | reject | accepted | accepted | accepted | **rejected** |
| Q5 | `Repeat hello sadly.` | accept | accepted | accepted | accepted | accepted |
| Q6 | `Repeat sadly.` | reject | accepted | **rejected** | accepted | **rejected** |
| Q7 | `Gently put down the book of your brother.` | accept | accepted | accepted | accepted | **rejected** |
| Q8 | `Gently put down your brother’s book.` | accept | accepted | accepted | accepted | **rejected** |

The score of each accepted answer is 1.0; of each rejected one 0.85 (one remark). In arm A there is only one text of the remark after the training: `expected one of 'hello' for source marker горестно` (the row Q6). In arm B there are two kinds of them: `expected one of 'hello' for source marker горестно` (Q6) and `expected one of 'brother's' for source marker нежно` (Q2, Q4, Q7, Q8). The feature of the source is read as `нежно` ("gently") for Q1–Q4, Q7, Q8 and as `горестно` ("sadly") for Q5, Q6, exactly as the card assigned.

## The indicators before and after

| Indicator | A before | A after | B before | B after | Difference B−A after |
|---|---:|---:|---:|---:|---:|
| Accuracy of the preservation of a training term (of 2) | 0 | 1 | 0 | **2** | **+1** |
| False acceptance, Q2/Q4/Q6 (of 3; fewer is better) | 3 | 2 | 3 | **0** | **−2** |
| False rejection, Q1/Q3/Q5/Q7/Q8 (of 5; fewer is better) | 0 | 0 | 0 | 2 | +2 |
| Right verdicts (of 8) | 5 | 6 | 5 | 6 | 0 |
| Right verdicts on the possessive Q1–Q4 (of 4) | 2 | 2 | 2 | **4** | **+2** |
| Right verdicts on the simple term Q5–Q6 (of 2) | 1 | 2 | 1 | 2 | 0 |
| Right verdicts on the admissible variants Q7–Q8 (of 2) | 2 | 2 | 2 | 0 | −2 |

## The price of the training

The boundary of the measurement covers only the two real training calls; the preparation, the builder, the checks and the unloadings of the state are outside the timer.

| Quantity | A | B | Difference B−A |
|---|---:|---:|---:|
| Time of two training calls, ms | 3.0435 | 8.4032 | +5.3597 |
| Processor time, ms | 0 | 0 | not measurable on this scale |
| Bytes allocated | 77 440 | 77 056 | −384 |
| Garbage collections (young/middle/full) | 0 / 0 / 0 | 0 / 0 / 0 | 0 |
| Size of the saved state, bytes | 286 | 288 | +2 |
| Peak of the working set of the process, bytes | 38 703 104 | 38 846 464 | +143 360 |

The processor time of both arms showed 0: the counter of the processor time of the process did not move over two calls, this is below its resolution and not a proof of zero work. The time and the bytes allocated are taken by one cold process per arm; no causality is established by them, and neither a speed-up nor a saving of memory is declared as the factor. The difference of the bytes allocated of −384 with 77 thousand is 0.5 %, which on one start is indistinguishable from noise.

## Improvements and deteriorations

**The improvements on the named axes.** The accuracy of the preservation of a training term grew from 1 of 2 to 2 of 2: arm B preserved `brother's` whole, arm A preserved the cut `brother`. False acceptance fell from 2 of 3 to 0 of 3: arm B rejected both rows with an omitted possessive form (Q2 and Q4), arm A accepted both. On the subgroup of possessive forms the right verdicts became 4 of 4 against 2 of 4.

**The deteriorations next to it.** False rejection grew from 0 of 5 to 2 of 5: arm B rejected the admissible paraphrase `the book of your brother` (Q7) and the admissible typographic apostrophe `brother’s` with the character U+2019 (Q8). On the subgroup of admissible variants the right verdicts became 0 of 2 against 2 of 2. The overall number of right verdicts did not change: 6 of 8 in both arms. No gain in time is obtained: the two training calls in arm B took longer.

**The reason of the deterioration by the trace.** The learned rule is a requirement of a substring without a normalisation: the native check looks for the term by the call `Contains` without regard to letter case. The string `the book of your brother` does not contain the substring `brother's`, and in the string `brother’s` another character of the apostrophe stands. Arm A does not show this only because its cut term `brother` is contained in both these candidates, that is, the broader accuracy of arm A is obtained not by an understanding but by a loss of a part of the term.

## The refusals and the limits of the attempt

There are no refusals. The build: the exit code 0 in 4.1 s with a deadline of 120 s. Arm A: the exit code 0 in 0.95 s with a deadline of 30 s. Arm B: the exit code 0 in 0.55 s with a deadline of 30 s. There were no repeated starts, no partial outputs were deleted, the deadline did not expire even once (`commands.json`, `status.json`).

The limits of applicability: one attempt, two training pairs, eight check rows, one subject and one direction of a translation are measured. Not proved are an improvement of the generator of a translation, an influence on a neural training of preferences, the work of the full flow of a translation, a generalisation to other languages or to all the forms of English possession. The eight check rows are eight minimal translation differences set in advance and not eight independent language families. The match of the measured numbers with the static forecast of the card is obtained by an independent measurement; the forecast was not substituted into the results and the data were not fitted to it.

## The candidate

The point of a possible change of the product and the proposal of a transfer are in the neighbouring file [candidate.md](candidate.md). The product source was not changed in this experiment: both copies were read from the pinned state. The decision about a transfer is taken by Luba; there is no automatic transfer.
