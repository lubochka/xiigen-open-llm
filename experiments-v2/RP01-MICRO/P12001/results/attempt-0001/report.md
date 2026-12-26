# Experiment 120: the negation in the name of a method stopped disappearing before the training, and the memory of transitions learned it

Domain (the subject topic of the training): a programming language, which word comes next in the name of a C# method.
Executor: the default model of the current session, the default mode, without an override.
Checker: an independent check by another model was not performed.

execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the trainable unit is the product counting memory of transitions (the class `BigramModelV2`, the file `12.SemanticCompiler/Prediction/NgramPredictor.cs`, the training is line 103, the ordinary answerer is line 125). The raw before/after: `before.json`, `arms.json`, `after.json`, the state is `state/arm-A.counts.json` and `state/arm-B.counts.json`.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC, by the indicator "how many tasks received an answer derived from an observed transition" and by the indicator "preservation of the negations".

Sources: the passport "the current experiment 120, the primary one" and the subcase "the negation in an identifier is not removed by the stop words" (the first of three subcases of the card); the execution contract of the experiments of the series (number 34 in the catalogue of experiments); the raw data of this attempt. The binding to the snapshot of the card is `card-snapshot-identity.json`.

## What was changed

One factor. Before the training the product first-level compression of meaning throws out the stop words, and in their list two negations, "not" and "no", stand together with "a", "the", "is", "has" (the file `35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs`, the list is lines 118–125, the check is line 127, the first level itself is lines 32–37). Because of this the name of the method `IsNotEmpty` turns after the compression into one word `empty`, that is, it becomes indistinguishable from the name `IsEmpty`: the negation disappears even before the training begins.

- Arm A is today's product behaviour without changes: the product method of the first level itself is called.
- Arm B has exactly one difference: the two words "not" and "no" stop counting as stop words. The splitting of names into words, the cutting off of endings, the threshold of the length of a word and the list of the stop words itself stay those of the product and are called through a reference to the project.

The edit lives only in the experimental copy: the file `src/NegationKeepingLevel1Copy.cs` repeats the sequence of the four calls of the product method and frees only these two words from the list of the stop words. The copy is needed because the list of the stop words cannot be read from outside, and the product method of the first level does not accept a parameter "which words to keep". The product code and the product tests were not changed.

**The reconciliation of the copy with the product: the divergence is zero words.** The stream of words of arm A assembled by the copy matched the stream of the product method itself word for word over all four files (`before.json`, the section "copy_fidelity", the number of divergences 0). If the copy diverged, the experiment would prove nothing about the product.

## What it was checked on

The training set assigned by the passport is four independent fragments of C#:

| File | Source | Words before the compression | Arm A after the compression | Arm B after the compression |
|---|---|---|---|---|
| the first | `class A{void IsNotEmpty(){}}` | a · is · not · empty | empty | not · empty |
| the second | `class B{void HasNoItems(){}}` | b · has · no · items | items | no · items |
| the third | `class C{void SaveFile(){}}` | c · save · file | save · file | save · file |
| the fourth | `class D{void LoadFile(){}}` | d · load · file | load · file | load · file |

The training goes over the words inside a file. There must be no transitions across the boundary of a file: they are not in the code. A separate service boundary word is put between the files, the product training counts the transitions itself, and not one pair "the last word of a file → the first word of the next file" arises.

**A divergence from the product measuring instrument, named by a number.** The product experiment "the semantic tokenizer" glues all files into one text (`35.ExperimentsV2/Experiments/E15SemanticTokenizer.cs`, line 27). On this same set the gluing gives 6 words and 5 neighbouring pairs, and training by files gives 2 lawful pairs in arm A. The difference is **3 transitions across the boundary of a file that are not in the code**. This is the numeric divergence of the copy from the product measuring instrument in the way the pairs are collected.

**The second divergence: the product measuring instrument refused to count this set at all.** A direct call of the product measuring instrument on the same four files returned a refusal, verbatim: `Too few Level1 tokens: 6. Need >= 10.` The threshold "not fewer than ten words" stands in lines 35–37 of the same file. Arm B gives 8 words, which is also fewer than ten. That is, on the set assigned by the passport the product measuring instrument does not work, and the measurement had to be made by the product evaluator of the memory of transitions (`Evaluate`, line 167) on each arm's own sequence. This is an observation about the product and not a bypass of a rule.

## An unfit element of the set: named before the training, the reference was not edited

The passport requires: before the training compare the literal references of the tasks with the independent rule of cutting off endings from the source code, and on a mismatch declare the element of the set unfit and not adjust the reference after the results.

| Task | Literal reference of the card | What the product rule really gives | Verdict |
|---|---|---|---|
| after "not" | empty | empty | fit |
| after "no" | **item** | **items** | **UNFIT** |
| after "save" | file | file | fit |
| after "load" | file | file | fit |

The exact cause of the unfitness: the product cutting off of endings (`Stem`, lines 131–140) works with the list of endings `isation, ization, nesses, ments, tions, ings, ness, ment, tion, ing, ful, ous, ive, ed, er, ly`. The plural ending "s" is not in the list, and the additional condition "the word is longer than the ending by more than three letters" does not hold for a five-letter word anyway. Therefore the name `HasNoItems` gives the word `items` and not `item`. The reference "item" does not occur in the streams of words in either arm.

The reference is not corrected, the card is not changed by a single byte. The unfitness is recorded in `before.json` (the section "gold_independent_stem_check", the verdict `INVALID_FIXTURE`) and counted as a separate quantity `invalid_fixture_rows: 1`.

## What came out

The numbers are shown twice: over the whole panel of four tasks and over a panel of three tasks without the unfit element, so that its weight is visible.

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Answers derived from an observed transition, of 4 tasks | 0 | 2 | 0 | 4 | 0→2 and 0→4: the training took place in both arms, in B twice as much |
| Right answers by the literal reference, of 4 tasks | 0 | 2 | 0 | 3 | B is higher by 1 task; the fourth is not credited because of the unfit reference and not because of the answer |
| Right answers by the literal reference, of 3 fit tasks | 0 | 2 | 0 | 3 | 2 of 3 against 3 of 3 |
| Explicit refusals because of an unknown word, of 4 tasks | 4 (the memory is not trained) | 2 | 4 (the memory is not trained) | 0 | two tasks are unavailable to A in principle: the words "not" and "no" are not in its vocabulary |
| Preservation of the word "not", observed occurrences 1 | not measured | 0 of 1 | not measured | 1 of 1 | 0% → 100% |
| Preservation of the word "no", observed occurrences 1 | not measured | 0 of 1 | not measured | 1 of 1 | 0% → 100% |
| Lawful transitions inside the files | 0 | 2 | 0 | 4 | the price and the benefit at the same time: there are more transitions |
| Size of the vocabulary of the arm, words (including the boundary word) | 0 | 6 | 0 | 8 | a growth by 2 words: these are exactly the two kept negations |
| Perplexity of the product evaluator on its own sequence | not measured (the memory is not trained) | 3.8459 | not measured (the memory is not trained) | 4.7792 | **a deterioration by 0.9333, that is, by 24.3%**: the compression became weaker |

The actual answers of the ordinary consumer after the training, one by one:

| Arm | Prompt | Answer of the model | Word of the stream | Literal reference | Result |
|---|---|---|---|---|---|
| A | not | none | none | empty | REFUSAL: the word is not in the vocabulary of this arm |
| A | no | none | none | item | REFUSAL: the word is not in the vocabulary of this arm |
| A | save | file | file | file | right |
| A | load | file | file | file | right |
| B | not | empty | empty | empty | right |
| B | no | items | items | item | the answer matched the stream, the reference is unfit |
| B | save | file | file | file | right |
| B | load | file | file | file | right |

The cost of the real training transition: 6,852,728 bytes allocated over the whole run, 7,576,200 bytes retained in memory, the peak of the working set of the process 44,871,680 bytes, the time of the run 1.3096 seconds, the time of the build 54.9857 seconds. These are the numbers of the whole process, they are not split between the arms, and the cause of the difference in time was not established. The layers of the model are not applicable: the trainable part is not a neural network but a table of counts. The levels of units and flows of the architecture are not touched by this experiment.

## The training: the budget in numbers and the reconciliation with the assigned one

| What is counted | Assigned by the passport | Actual | Matched |
|---|---:|---:|---|
| Trainings of the table of counts, in total | 2 | 2 | yes |
| Files in one training | 4 | 4 | yes |
| Limit of lawful pairs per arm | 128 | 2 in A, 4 in B | yes, with a large margin |
| Accesses to the ordinary answerer, in total | not more than 20 | 18 | yes |
| Presentations of files per arm | 4 | 4 | yes |
| Updates of the table of counts, arm A | not set | 8 | of them 2 lawful transitions and 6 service ones with the boundary word |
| Updates of the table of counts, arm B | not set | 10 | of them 4 lawful transitions and 6 service ones with the boundary word |
| Forward passes of a neural network | not applicable | 0 | the trainable part is a counting memory, it has no forward passes |
| Backward passes of a neural network | not applicable | 0 | the same |

The training is real, and this is checked from two sides. Before the training the cold instance refused on all tasks, verbatim «память переходов не обучена» ("the memory of transitions is not trained"), 6 accesses in total: 2 in arm A and 4 in arm B. After the training, the same tasks given to the same ordinary answerer produced answers derived from observed transitions. It was checked separately that the student acquired its own transitions: all 2 transitions of arm A and all 4 transitions of arm B are reproduced rightly (6 accesses). This is not "zero to zero": the positive control "after save comes file" and "after load comes file" is acquired in both arms from zero.

**A default substitution does not count as an answer.** On a prompt without a single observed transition the product answerer returns a word with a zero counter: this is a substitution and not an answer. Therefore an answer is credited only when a transition was really observed for the prompt; otherwise an explicit refusal is written. The words "not" and "no" are not in the vocabulary of arm A at all, therefore there is a refusal because of an unknown word there and not a wrong answer.

## The threshold of degeneration is named directly

A constant answerer is one that always answers with one and the same word and learned nothing. On this panel the most profitable constant answer is "file": it takes **2 tasks of 4, that is, 50%**. On a panel of three fit tasks it takes **2 of 3, that is, 66.7%**.

Hence a direct consequence, and I name it myself: **the result of arm A matches the threshold of degeneration exactly**, 2 of 4 on the full panel and 2 of 3 on the fit panel. This means that today's product behaviour showed nothing beyond a constant answerer on this panel, and this is not called an improvement. Arm B exceeds the threshold: 3 of 4 by the literal reference, 3 of 3 by the fit tasks and 4 of 4 by the word of the stream.

## The controls of the origin of the transitions

The blind checker receives only the streams of words and the declared transitions: neither the name of the arm, nor the name of the corruption, nor the expected outcome is in its input record.

| Control | The record is honest | The checker accepted | What it saw |
|---|---|---|---|
| the honest record of the transitions | yes | yes | every declared transition is derived from the streams of words, not one observed transition is missed |
| the negation is thrown out, the total number of transitions is kept by a substitution of another pair | no | **no** | "not→empty": declared 0, recomputed 1, with an equal total number 4 and 4 |
| the key and the counter are unchanged, the answer word is substituted | no | **no** | "no→file": declared 1, recomputed 0 |

All three controls behaved as they must. A match of the total number of transitions is not enough for the checker: exactly this was required by the card.

## The gains and the deteriorations

The measured gains:

- the preservation of the negations grew from 0 of 2 observed occurrences to 2 of 2, from 0% to 100%;
- the number of tasks to which the ordinary answerer gave an answer from an observed transition grew from 2 to 4 of 4, the ratio 2.0;
- right answers by the literal reference became 3 of 4 instead of 2 of 4; by the fit tasks 3 of 3 instead of 2 of 3;
- both tasks that were unavailable to arm A in principle became available: refusals because of an unknown word became 0 instead of 2.

The deteriorations, side by side and without averaging:

- the perplexity of the product evaluator grew from 3.8459 to 4.7792, worse by 0.9333, that is, by 24.3%. The compression is weaker because the negations are kept: the vocabulary grew from 6 to 8 words (of them one is the boundary word, that is, there are 5 real words against 7), the number of transitions grew from 2 to 4;
- the cost of the representation grew: more words and more keys in the table of counts with the same corpus;
- one of the four tasks of the panel stayed not credited by the literal reference because of the unfit element of the set. This is a defect of the set, not a deterioration of the model.

The weight of the unfit element, directly: it does not change the direction of the conclusion, only its size. The gap between the arms by the literal reference is 1 task on the full panel (75% against 50%, a difference of 25 percentage points) and 1 task on the fit panel (100% against 66.7%, a difference of 33.3 percentage points); by the word of the stream it is 2 tasks (100% against 50%, a difference of 50 percentage points).

## The limit of the conclusion and the candidate of a change

What this measurement proves: on the four assigned fragments of C# two negations kept in the first-level compression reach the counting memory of transitions and its ordinary answer, and the price paid for this is a growth of the vocabulary and a deterioration of the perplexity by 24.3%.

What this measurement did not prove and what must not be claimed:

- a kept stop word and a right transition are different indicators, and they were counted separately;
- the perplexity of the compression and the preservation of the meaning are different things; an improvement of one is directly accompanied here by a deterioration of the other;
- the loss of the operator "!" is not repaired by this experiment: the first level of compression works with the words of identifiers and does not extract the operator at all;
- an understanding of the body of a C# program, general polarity, Russian morphology and Unicode are not part of this setup;
- the panel is small, four tasks; the ratio 2.0 is computed on two and four answers, and it does not carry over to a large corpus;
- an independent check by another model was not performed; this is said honestly, and it does not require keeping the writing-up open.

The exact source method and the proposed edit, for the decision of Luba; the main code is not changed automatically:

1. `35.ExperimentsV2/Infrastructure/SemanticTokenizerPipeline.cs`, line 124: the words `not` and `no` stand in the list of the stop words. It is proposed to take them out of the list or, which is safer for the compression, to accept a list of exceptions as a parameter of the first level, so that the caller itself decides whether it needs the polarity.
2. `35.ExperimentsV2/Experiments/E15SemanticTokenizer.cs`, line 27: gluing all files into one text creates transitions across the boundary of a file that are not in the code, on this set exactly 3. It is proposed to train by files and to sum the counters.
3. `35.ExperimentsV2/Experiments/E15SemanticTokenizer.cs`, lines 35–37: the threshold "not fewer than ten words after the compression" makes the product measuring instrument unusable on small assigned sets; it refused verbatim: `Too few Level1 tokens: 6. Need >= 10.` It is proposed to return this as a separate named state "the set is too small" and not as a general refusal, so that small experiments can honestly distinguish "too little data" from "an error".
4. A defect of the set in the card itself: the literal reference "after no comes item" is not reached by the product rule of cutting off endings, the result is `items`. Correcting the reference or the set is the work of the author of the card, not of the executor.

No new launches were made for the sake of writing this report. The raw evidence: `before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, `exit.json`, `card-snapshot-identity.json`, the receipts `claim.receipt.json`, `build-preflight.receipt.json`, `run.receipt.json`, `outcome.receipt.json`, the logs `build-preflight.stdout.log`, `run.stdout.log`, the state of the student `state/arm-A.counts.json` and `state/arm-B.counts.json`.
