# The experiment "an apostrophe in the parsing" (the card VT-APOSTROPHE-01, number 39) is performed: the apostrophe was really lost at the recording of the rule, the mending preserved the term whole and removed all the false acceptances, but in return it began to reject two admissible translations

## What this was

The translation part of the project has a small trainable unit, a checker of the quality of a translation. It is taught so: the builder of training pairs gives it a remark of the kind "expected '`brother's`' for translated quality marker", and it must remember this term and then require it in future translations.

The reason at the level of the code: to pull the term out of the remark, the code divided the string by the single quote and took the second piece. For a word without an apostrophe this works. For the English possessive form `brother's` the apostrophe stands inside the word itself, therefore four pieces came out, and a cut `brother` got into the memory. After this the checker accepted the translation "your brother book", without the possessive form, that is, exactly the error on which it was taught.

- **Arm A, as now:** the term is taken as the second piece of a division by the quote.
- **Arm B, the correction:** first the exact frame of the remark is recognised as a whole, the beginning "expected '" and the end "' for translated quality marker", and everything between them is considered the term. The former division remains a reserve path.

One factor. Everything else is the same: the parsing of the training file, the builder of pairs, the choice of the feature of the source, the markup of words, the list of adverbs, the comparison without regard to letter case, the eight check candidates and the labels of the right answer. A full comparison of the two copies of the source shows exactly one differing file and exactly one inserted branch in it.

They were taught from zero: both units are created empty, in each exactly two real training calls are made on two training pairs. The first pair is about the possessive form («Нежно положи книгу брата» → "Gently put down your brother's book."), the second is a simple control without an apostrophe («Горестно скажи привет» → "Say hello sadly.").

## The main observation

From one and the same remark `expected 'brother's' for translated quality marker` the two units remembered different things:

| Arm | What lies in the memory after the training |
|---|---|
| A | the feature «нежно» ("gently") → `brother`; the feature «горестно» ("sadly") → `hello` |
| B | the feature «нежно» ("gently") → **`brother's`**; the feature «горестно» ("sadly") → `hello` |

This is a direct proof of the hypothesis of the card and not a conclusion from the overall count of right answers.

## The result on eight check rows

| No. | Candidate of a translation | What is right | A before | A after | B before | B after |
|---|---|---|---|---|---|---|
| Q1 | `Gently put down your brother's book.` | accept | accepted | accepted | accepted | accepted |
| Q2 | `Gently put down your brother book.` | reject | accepted | accepted | accepted | **rejected** |
| Q3 | `Gently pick up your brother's book.` | accept | accepted | accepted | accepted | accepted |
| Q4 | `Gently pick up your brother book.` | reject | accepted | accepted | accepted | **rejected** |
| Q5 | `Repeat hello sadly.` | accept | accepted | accepted | accepted | accepted |
| Q6 | `Repeat sadly.` | reject | accepted | **rejected** | accepted | **rejected** |
| Q7 | `Gently put down the book of your brother.` | accept | accepted | accepted | accepted | **rejected** |
| Q8 | `Gently put down your brother’s book.` | accept | accepted | accepted | accepted | **rejected** |

The rejections are in bold. In the rows Q2 and Q4 the rejection is right, in Q7 and Q8 it is erroneous.

| Indicator | A after | B after |
|---|---:|---:|
| Training terms preserved exactly (of 2) | 1 | **2** |
| False acceptances (of 3; fewer is better) | 2 | **0** |
| False rejections (of 5; fewer is better) | **0** | 2 |
| Right verdicts in all (of 8) | 6 | 6 |
| Right verdicts on possessive forms (of 4) | 2 | **4** |
| Right verdicts on a simple term (of 2) | 2 | 2 |
| Right verdicts on admissible variants (of 2) | **2** | 0 |
| Time of two training calls, ms | 3.04 | 8.40 |
| Bytes allocated over the training | 77 440 | 77 056 |

## The gain and the deteriorations next to it

**The gain.** The term is preserved whole: 2 of 2 instead of 1 of 2. The false acceptances disappeared completely: 0 of 3 instead of 2 of 3. On the possessive forms all four answers are right instead of two. That is, the mending does exactly what it was written for.

**The deteriorations.** Two false rejections of five appeared. Arm B rejected the admissible paraphrase "the book of your brother" and the admissible typographic apostrophe "brother’s" (another character, U+2019). The overall number of right answers did not change: 6 of 8 in both arms. There is no gain in time: two training calls in arm B took 5.4 ms longer; the difference of the bytes allocated is −384 of 77 thousand, this is one cold start per arm, and I declare neither a speed-up nor a saving here.

**Why so, by the trace.** The learned rule is a requirement of a substring without a normalisation. In "the book of your brother" there is simply no substring `brother's`, and in "brother’s" another character of the apostrophe stands. The broad tolerance of arm A is obtained not by an understanding but by a loss of a part of the term: the cut `brother` is contained both in the right and in the wrong candidates, therefore arm A caught not a single real error of the possessive form.

## The three statuses separately

**The execution is performed.** One build and two processes in the order A → B, in each exactly two training calls (2 entered, 2 returned successfully, refusals 0), 8 checks before and 8 after, 2 unloadings of the memory. Accesses to external models 0, repeated starts 0, the deadlines did not expire. The machine label: `COMPLETED`.

**The validity of the training: the measurement is valid.** This is an acquisition of a skill from zero: before the intervention the memory of both units is empty and both accept all eight candidates. After the training the behaviour changed in both arms: rejections appeared that were not there before, and the memory contains the learned terms. So two real trainings were compared and not two empty runs. The machine label: `VALID_FOR_NAMED_UNIT`.

**The hypothesis is confirmed on the named indicators.** The card supposed that the apostrophe is lost exactly in the recording of the rule and that an exact recognition of the frame will preserve the term whole and decrease the false acceptances. Both conditions are fulfilled and visible in the memory of the unit. By the overall number of right verdicts there is no gain, by the false rejections there is a deterioration; this is said above. The machine label: `SUPPORTED_FOR_NAMED_METRIC`.

Separately: the measured numbers matched the static forecast of the card. I measured independently and did not substitute the forecast into the results; the match is an agreement of a calculation and a measurement and not a transfer of expected numbers into the report.

## What is written to the disk

The directory of the result: `C:\Projects\llm_mvp_core\experiments-v2\RP01-MICRO\QVA01\results\a01`. It contains: the technical report, this report and the card of the candidate; the summary comparison of the arms (`comparison.json`); the exact commands with the time and the exit codes (`commands.json`), the state of the attempt (`status.json`), the mark of the issue, the passport of the sources, the journals of the output of the build and of both arms. For each arm: six training rows created, two chosen for the training, eight check rows with their fingerprint, the markup of these rows, the answers before and after the training, the memory before and after, the price of the training, the count of the indicators and the mark of the owner of the arm.

In the root of the experiment: two copies of the seven pinned sources (arm A is the source, arm B the same with one insertion), a file of two service names in each copy, the training file, the file of labels, the passport of the sources, the project of the build, the entry and two files of the performers of the arms, the launching scenario, the summarising script and a note about the preparation.

The start was mine, by one external command: the build about 4 seconds, arm A 0.95 of a second, arm B 0.55 of a second. There were no waitings of the tool.

## What the experiment did not prove

This is not a proof of an improvement of the translator: only the unit of the control of quality was checked, the generator of a translation did not take part.

This is not a proof of an overall growth of the accuracy: the overall number of right answers did not change, the gain is a narrow one, the preservation of the term and the absence of false acceptances.

This is not a full correction of the checking unit: the learned rule remains a requirement of a substring, therefore it does not understand paraphrases and another character of the apostrophe, as before.

One attempt, two training pairs, eight check rows, one subject and one direction of a translation are measured. Other languages, other forms of possession, a neural training of preferences and the full flow of a translation were not checked.

## About Git

I commit and push by your instruction in this assignment: all files are added completely, the commit is named after the number of the experiment, the branch stays the same as before, `codex/dpo-implementation`. The product code was not changed: both copies of the source were read from the pinned state, there are no edits in `27.TranslationDomain`.

I wrote out the candidate: `candidate.md` and one short record in the summary list of changes: the measured gain in the preservation of the term and in the false acceptances deserves this, together with the deteriorations named next to it.

## What is next

By the route of the card the next experiment is "the reduction of a row in the normalisation" (number 40 in the index, the card RMS-ROW-REDUCE-01). I will begin it from zero: I will read the agent files and the obligatory skills again, read the card and prepare everything it needs.
