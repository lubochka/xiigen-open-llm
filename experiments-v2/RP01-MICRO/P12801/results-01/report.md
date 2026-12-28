# The experiment of queue row 128: the limit of the completeness of the enumeration on a trained phrase memory

The requirement: "the limit of phrase coverage on a common, really learned set"
(PHRASE-COVERAGE-CAP-01). The node of the experiment: `experiments-v2/RP01-MICRO/P12801`.
Date of execution: 3 November 2026. Branch: `codex/dpo-implementation`.

## Four answers

**What I am doing.** I am checking whether the translation composer loses the possibility of covering
the first word of a row when the enumeration of the variants of a split is limited to 256
finished splits, and whether the limit 2048 returns the full coverage.

**What the point is.** The translator composes an answer from learned phrases. To decide
by which pieces to cover a row, it goes over the non-intersecting sets of segments.
The enumeration goes in depth and tries FIRST the branch "leave this word uncovered".
Therefore for a row of eight words the whole subtree where the
first word is not covered is traversed first, and only then the phrase that starts with the
first word is tried. If the limit of the enumeration is exhausted inside the first subtree, the phrase
with the first word is NEVER reached, regardless of the fact that it is learned and
lies in the memory.

**Done 10 of 10 steps.** The agent files and the skills are read; the snapshot of the
card is pinned; the tip of the branch is built; the node of the experiment is created; one real
product training on 29 lessons is performed; the arm before the mending is measured; the mending
assigned by the card is applied and the arm after it is measured; all the assigned
controls are performed; the evidence is written; this report is written.

**How much remains.** For the experiment itself nothing: both arms are measured, all the
assigned controls are passed, both processes returned a zero code. What remains is the
publication: the commit, the push and the reading back of the remote tip, the move of
queue row 128 into a recorded result and the row of the candidate in
`required-changes.md`.

## The launch environment: an important warning was confirmed

The experiment is launched through `pwsh` of version 7.6.7. This is checked by a direct query:
`pwsh` answers `7.6.7`, while `powershell` answers `5.1.26100.9711`. The fifth version of
Windows PowerShell cannot read a UTF-8 file that has no byte order mark and contains Russian
comments and fails at the parsing, therefore the whole launch goes only through
`pwsh`. The data, the factor, the panel, the budget and the reference do not depend on the choice of the shell and
did not change.

Forbidden means were not used: a direct run of a source by the build tool
was not called (the build and the launch of the built library are separate), the forbidden
loop of running the Tatoeba set was not called, a shell launch of a separate
process was not used. Two processes were launched by an ordinary sequential call
of the build tool with the path to the built library.

## The identity of the build

The TIP of the branch was built and not the former pinned assembly.

| Quantity | Value |
|---|---|
| Working directory | `C:/Projects/llm_mvp_core` |
| Branch | `codex/dpo-implementation` |
| The tip at the start and at the end of the work | `c9ad1583b6a8ce881d67f8a59a7a553d2e15723d` |
| Configuration | `Release`, named directly by a key and not left silently at the default |
| Build tool | 10.0.302 |
| Runtime environment of the processes | .NET 9.0.18 |
| Shell | `pwsh` 7.6.7 |
| The built library of the experiment | `experiments-v2/RP01-MICRO/P12801/bin/Release/net9.0/P12801Experiment.dll` |
| The fingerprint of the library of the experiment | `bfb5a2e32d53d9c0b7f089b34e518169d4648b5f9644653d4580ff2a30b85d0c` |
| Build errors | 0 (warnings 51; two of mine are corrected, the rest are from other people's projects of the tree) |

**The tip did not move during the work.** At the start and at the end of the work the tip
is one and the same. It was checked directly: not one product file that I read is
touched by other people's commits: the fingerprint of the file in the working tree matches the
fingerprint of the same file at the tip:

| Product file | Fingerprint in the working tree | Fingerprint at the tip | Matched |
|---|---|---|---|
| `27.TranslationDomain/TranslationTrainedUnits.cs` | `715dc0d5e34a4df6f88ea137e8de8128a0ce0069` | `715dc0d5e34a4df6f88ea137e8de8128a0ce0069` | yes |
| `27.TranslationDomain/TranslationSemanticTokenizer.cs` | `ee6d81c7933fa33a9c57a2111990019ec55e5dab` | `ee6d81c7933fa33a9c57a2111990019ec55e5dab` | yes |
| `27.TranslationDomain/TranslationPhraseCompositionPlanner.cs` | `44398e8a4d56cae8bfc3d14fe4d4308be63e9ae5` | `44398e8a4d56cae8bfc3d14fe4d4308be63e9ae5` | yes |
| `27.TranslationDomain/TranslationMachine.cs` | `b65c822af1ff16715c7777679950573387512818` | `b65c822af1ff16715c7777679950573387512818` | yes |
| `experiments-v2/RP01-MICRO/P5401/Program.cs` | `85e34e99f3e2a3840c34ddd7ffb92ee5fd353ae1` | `85e34e99f3e2a3840c34ddd7ffb92ee5fd353ae1` | yes |

Not one product file was changed by me: the state of the repository for the folders
`27.TranslationDomain/` and `experiments-v2/RP01-MICRO/P5401/` is empty.

## The snapshot of the card: before the work and after

The card did not change by a single byte. The six quantities matched completely.

| Quantity | Before the work | After the work | Matched |
|---|---|---|---|
| Fingerprint of the contents | `9277c26b5193e223dd99dacf12f991346f5fe3527abdf220520ed0d93b925e9f` | the same | yes |
| Bytes | 46441 | 46441 | yes |
| Lines | 258 | 258 | yes |
| Fingerprint of the repository object | `04f671f0b3e9955e36f3aa0f3da693fdfa8d57f9` | the same | yes |
| Number of commits that changed the card | 11 | 11 | yes |
| Entry in the single index of experiments | 1 occurrence | 1 occurrence | yes |

The right check of invariability is **the absence of the card in the diff of my
commit**; the result of this check is given below in the section on the publication.
Another architect did not strengthen the card during my work: both snapshots
are identical, therefore it is not required to name two different snapshots and to list what was
strengthened. The assigned comparison, the arms, the set, the reference, the budget and the thresholds did not
change.

## The assigned comparison

**The comparison.** One and the same learned state is read by ONE
parameterized copy of the composer with two values of the only argument.

**The arms.** Arm A is the limit of the enumeration of 256 finished splits. Arm B is
the limit 2048. Everything else in the arms matches verbatim: the parsing of the row,
the normalization of the addresses, the order of branching in depth, the rule of choosing the best
split, the admission thresholds, the check of the composition of the target and the learned memory itself. There are no two
diverging implementations of the composer; there is one function `Compose` with the argument
`cap`.

**The training set.** Twenty-nine lessons of the direction English → Russian,
the topic "general". The common long source row: `Brave red birds build warm
nests beside rivers`. The lessons are all 28 continuous segments of the suffix of positions
1..7 plus the only prefix `Brave red`. Not one row of the exam occurs in the lessons
entirely. The identifier of the source `phrase-cap-fixture-v1`,
the identifier of the batch `PC01-main-v1`, the numbers of the lessons `PC01-S01`…`PC01-S29`.

**The reference and its fingerprint.**

| Row | Input | Reference |
|---|---|---|
| H-short | `Brave red birds` | `Смелые красные птицы` ("Brave red birds") |
| H-long | `Brave red birds build warm nests beside rivers` | `Смелые красные птицы строят тёплые гнёзда возле рек` ("Brave red birds build warm nests beside rivers") |

The fingerprint of the reference (two rows joined by a vertical bar, UTF-8):
`2c62dc41cc60fe44bdefd40db6812038ae7fbd83014cb71aa136b9d36d0c7f08`.
The fingerprint of the actually learned set of phrases:
`b9d43838f5e2f5c4aa990a99ecfd95b5f5fde0149e60366c2dc7c6bd201a1b08`.

The reference is read ONLY after the actual text is received: the comparison with the
reference stands as the last line in the composer, already after the text is composed and
has passed the admission checks. Neither the parsing, nor the choice of the split, nor the thresholds
see the reference.

**The budget.** Assigned by the card and actually executed: one training batch,
29 lessons, 64 calls of the ordinary product consumer, 17 calls of the
copied composer.

**The threshold of degeneration.** The best constant answer covers 1 row of 2.
It is computed without a single call to the model: the candidates are taken ONLY from the reference
answers of the panel plus an empty string, and the absence of calls is proven by the difference
of the counters: the counter of calls of the composer and the counter of calls of the consumer before and
after the calculation are equal. This is recorded in the evidence by the field
`посчитан_без_обращений_к_модели = true` ("computed without calls to the model").


## The prediction before the run and its comparison

The prediction was made BEFORE the launch, from the live code that was read: from the line
`Walk(i + 1)` in the traversal (the branch "skip the word" goes first), from the line
`if (results.Count >= cap) { hit = true; return; }` (the limit is checked before
the adding, therefore the number is not exceeded) and from the line
`OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)` in the export of the state
(the phrases are stored in the ALPHABETICAL order of the address, and this order sets the order of
branching).

| What is predicted | Prediction | Observation | Matched |
|---|---|---|---|
| Number of finished splits of arm B on the long row | 843 (this is F(7)+F(6) = 610+233) | 843 | yes |
| The limit is reached in arm B | no | no | yes |
| Number of splits of arm A on the long row | exactly 256 | 256 | yes |
| The limit is reached in arm A | yes | yes | yes |
| Coverage of arm A | 6 words of 8 | 6 of 8 | yes |
| Number of segments of arm A | 1 | 1 | yes |
| The chosen segment of arm A | `birds build warm nests beside rivers` | the same one | yes |
| The outcome of arm A | the refusal «покрытие исходных слов ниже порога» ("the coverage of the source words is below the threshold") | exactly this refusal | yes |
| Coverage of arm B | 8 of 8, two segments | 8 of 8, 2 | yes |
| The chosen addresses of arm B | `brave red` plus `birds build warm nests beside rivers` | the same ones | yes |
| The text of arm B | will match the reference | matched | yes |
| The short row, both arms | 7 splits, the limit is not reached, 3 of 3, right | exactly so | yes |
| The score of the arms | A = 1 of 2, B = 2 of 2 | so | yes |
| The order of storing the phrases | alphabetical, `brave red` the ninth | alphabetical, `brave red` the ninth | yes |
| The learned state | 29 phrases, 87 neighbour records, empty word dictionaries | exactly so | yes |

All fifteen points matched, including two numbers that the card directly
called not measured yet: **843 and 7**. Now they are measured.

## What is measured: before the mending and after

The mending assigned by the card is exactly the raising of the limit of the enumeration from 256 to
2048 in the same copy of the composer. Below "before" is arm A, "after" is arm B.

| Row | Arm | Limit | Splits | Limit reached | Words covered | Segments | Right | Actual text or refusal |
|---|---|---|---|---|---|---|---|---|
| H-short | A (before) | 256 | 7 | no | 3 of 3 | 2 | yes | `Смелые красные птицы` ("Brave red birds") |
| H-short | B (after) | 2048 | 7 | no | 3 of 3 | 2 | yes | `Смелые красные птицы` ("Brave red birds") |
| H-long | A (before) | 256 | 256 | **yes** | 6 of 8 | 1 | no | refusal: «покрытие исходных слов ниже порога» ("the coverage of the source words is below the threshold"), the text is empty |
| H-long | B (after) | 2048 | 843 | no | 8 of 8 | 2 | yes | `Смелые красные птицы строят тёплые гнёзда возле рек` ("Brave red birds build warm nests beside rivers") |

**The score: arm A 1 of 2, arm B 2 of 2.** The threshold of degeneration is 1 of 2, so
arm A is not distinguishable from a constant answer, while arm B exceeds it. The growth of
the quality from 1 of 2 to 2 of 2 is plus 50 percentage points and plus 100 percent
relative to arm A.

**How exactly the first word is lost: the mechanism, read from the code and
confirmed by numbers.** The depth traversal tries FIRST the branch "leave the word
uncovered". In the long row the subtree where the first word is not covered
contains 610 finished splits, which is more than 256. The limit is exhausted
inside it, the traversal stops, and not one of the 256 saved splits
contains the phrase `brave red`. The learned phrase lies in the memory (it is the ninth in
the stored order) and remains unreached. Arm B with the limit 2048 passes
all 843 splits, reaches the branch with `brave red` and covers all eight words
by two segments.

**An unexpected detail that is worth naming directly.** Arm A does not give out
a wrong answer: it REFUSES. The cause is subtle: among the 256 available splits
the largest coverage is 6 words, and the rule of choice at an equal coverage
prefers FEWER segments, therefore the variant with one
segment is chosen. The admission threshold is arranged so that the relaxation "repeated coverage
by phrases" requires no fewer than two segments. The variant with one segment does not get
this relaxation, its coverage 0.75 is below the threshold 0.85, and the branch honestly
refuses. If the rule of choice preferred more segments, a
variant with two segments and the same six words would be found, it would pass the relaxation and
would give out an ACCEPTED wrong answer. That is, the rule "fewer segments" here
accidentally turns a wrong answer into an honest refusal. This is an observation from the code and
not a merit of the factor.

## The controls

**The cold point (before the training).** All four calls of the composer are the refusal
«память оборотов или строка пусты» ("the phrase memory or the row is empty"). The memory is empty, not one arm can
answer. This is the lower point and not a proof of trainability.

**The switched-off factor.** The code of arm B with the limit of arm A must match arm
A. It matched completely on both rows: the same text, the same refusal, the same
coverage, the same number of segments, the same number of splits, the same flag
of reaching the limit, the same chosen segments. The comparison is performed by a program and not
by eye, and it is recorded in the evidence. An honest assessment of the strength of this control:
there is one implementation and it is parameterized, therefore the control proves that
the only difference of the arms is the value of the limit, and that no hidden dependence
on the order or on the state appears between the calls. It does NOT prove
the fidelity of the copy to the product code: that is a separate statement, and below it is
separately limited.

**Three checks of the sensitivity to the learned target.** Each works on an
independent copy of the exported state, without training; the live accepted memory
was not changed.

| Change of the copy | Phrases in the copy | Actual answer of arm B on H-long | What it proves |
|---|---|---|---|
| The phrase `brave red` is deleted | 28 | `красные птицы строят тёплые гнёзда возле рек` ("red birds build warm nests beside rivers"), covered 7 of 8, one segment, accepted, the reference is not reached | the answer really depends on the presence of this phrase: the word «Смелые» ("Brave") disappeared |
| The target of the phrase `birds build warm nests beside rivers` is replaced by `ПОДМЕНА` | 29 | `Смелые красные ПОДМЕНА` (the new target is the word "SUBSTITUTE", the answer is "Brave red SUBSTITUTE"), covered 8 of 8, two segments | the answer really reads the learned TARGET and does not reproduce it from the table of the card |
| The phrase memory is cleared | 0 | the refusal «память оборотов или строка пусты» ("the phrase memory or the row is empty") | without the memory there is no right answer |

Not one check remained "the original memory is in place, but `false` was returned on the strength of the
name of the mutation": in each of them exactly that changed which had to change.

A separate finding from the first check: when the needed phrase is absent, the reader
still ACCEPTS a partial answer, silently losing a word: the coverage 7 of 8
equals 0.875, which is above the threshold 0.85. This is a false acceptance, and it belongs to
the admission threshold and not to the factor of the experiment.

**A fresh load in ANOTHER process.** The restoration is proven by a separate
process of the operating system and not by a repeated reading of the same object.

| Quantity | Main process | Child process |
|---|---|---|
| Process number | 11060 | 19176 |
| Process start | 2026-11-03 07:57:16 UTC | 2026-11-03T07:57:18.0354572Z |
| Training batches | 1 | **0** |
| Fingerprint of the learned state | `3347399707582fe1…` | `3347399707582fe1…`, matched |
| Phrases | 29 | 29 |
| Records of the neighbour memory | 87 | 87 |
| Addresses of the exact memory | 29 | 29 |

The child compares not "the presence of a target in the JSON" but exactly the SETS: the set
of the phrase addresses, their number, the number of neighbour records, the topic of the address of the exact memory and
the target of each of the 29 phrases, and it takes the targets from the loaded state and not from
the training table. Both arms are reproduced by the child exactly: 7 splits on
the short row in both arms, 256 with the limit reached in arm A and 843 without
the limit in arm B on the long one. This is applicable because the unit being checked
has a public way to save and to load the state: the public members
`TranslationMachine.SaveCheckpointAsync` and
`TranslationMachine.LoadCheckpointAsync`.

**The checkpoint is saved AFTER the actual update.** The fingerprints
of the state before the training `e5ee9d8963957e65…` and after the training
`3347399707582fe1…` are different, and this is checked by a guard inside the program:
a match of the fingerprints before and after would be recorded as a problem. The saving is
called after the training, and the state loaded by the child matched the state
after the training and not the state before it. There is no copying of the original weights under
the guise of the "after".

## The proof of a real training

The training went by the product path and not by a copy of it.

| What was observed | Value |
|---|---|
| The training method that was called | `TranslationMachine.TrainStructuredBatchAsync`, inside it the product `ExecutorUnit.TrainOnExample` |
| Training batches | 1 |
| Rows trained | 29 of 29 |
| The record of the training history | `PC01-main-v1: строк 29, точность 0.0000 -> 0.0000` (the words mean "rows" and "accuracy") |
| The flag of a structured training | was `False`, became `True` |
| Phrases in the memory | was 0, became 29 |
| Addresses of the exact memory | was 0, became 29 |
| Records of the neighbour memory | was 0, became 87, exactly three records per lesson |
| The word dictionary and the surface dictionary | 0 and 0, they stayed empty, as the factor requires |

The accuracy in the training history is equal to zero before and after: this is NOT a sign of an absence
of training. There are no held-out rows in the batch (the held-out flag is switched off in all
29), and the product measurement of the accuracy is computed only from the held-out rows and
returns zero when they are absent. The actual change of the state is proven
by the fingerprint, the number of phrases, the number of addresses of the exact memory and the number of neighbour
records.

All the guards of the card are passed: the list of problems of both processes is empty (the files
`problems-producer.json` and `problems-child.json` contain an empty list), and both
processes returned code 0:

- exactly 29 unique normalized phrase addresses, one target per address,
  the addresses and the targets are equal to the actually accepted training data;
- the long row has exactly 8 words, the short one exactly 3;
- the dictionaries of separate words are empty, therefore the fallback path by words does not add
  coverage and does not distort the factor;
- not one row of the exam got into the exact memory, and none has a ready phrase
  as a whole; there is no separate phrase `brave` without `red`;
- all 29 training sources are present in the exact memory;
- the number of neighbour records does not exceed the upper estimate "three per lesson".

## A hit in the memory against generalization

Three numbers, as the lesson of the past runs requires.

| Number | Value | Meaning |
|---|---|---|
| Rows with an exact lesson that are answered right | **29 of 29** | the retention of what is learned: the ordinary product consumer answers right on all 29 training rows |
| Rows without an exact lesson that are acquired by the training | **2 of 2** | both rows of the exam are absent from the lessons as a whole and are answered right by the ordinary consumer after the training |
| Rows right in ALL the arms including the untrained one | **0** | |

The third number is zero **by construction**, and I say this directly: the untrained
(cold) arm has an empty phrase memory and refuses on any row,
therefore not one row can be right in all the arms including the cold one.
The meaningful strict variant that I give instead of the degenerate zero:
**rows right both in the original arm A and in the mended arm B: 1** (this is
H-short). This row is not ascribed to the factor: it was solved by both arms
equally, because its full enumeration is only 7 splits and does not reach
the limit. Exactly one row belongs to the factor: H-long.

## The confidence

The confidence is not a threshold of trust, and in this run I touch it only
for an honest report.

| Group | Range of the confidence |
|---|---|
| Right answers of the ordinary consumer (31 observations) | 0.9900 … 0.9900 |
| Wrong answers of the ordinary consumer | there are no observations |

**Does the confidence separate right and wrong answers: there is nothing to separate, one of the
groups is empty.** The ordinary consumer answered right on all 31 rows (29 training and
2 exam ones), therefore the group of wrong answers is empty, and a separation must not be
asserted either one way or the other. The copied composer
does not return a confidence at all, therefore there are no ranges of confidence for arms
A and B.

## The actual budget

| Stage | Lessons | Calls of the ordinary consumer | Calls of the composer |
|---|---|---|---|
| The cold point | 0 | 2 | 4 |
| One training, 29 rows | 29 | 0 | 0 |
| After the training: 29 retentions plus 2 exams | 0 | 31 | 0 |
| The main comparison of the arms | 0 | 0 | 4 |
| The switched-off factor | 0 | 0 | 2 |
| Three sensitivity checks | 0 | 0 | 3 |
| A separate process: 29 retentions plus 2 exams, both arms on two rows | 0 | 31 | 4 |
| **Total** | **29** | **64** | **17** |

The actual numbers matched those assigned by the card: 29 lessons, one batch, 64
calls of the ordinary consumer, 17 calls of the composer. The guard of the budget
inside the program compares these numbers and would record a divergence as a problem;
the list of problems is empty.

**The controls of the implementation are counted SEPARATELY from the scientific budget.** Calls of
the live product planner: 2. This is not an arm of the experiment and not a call to
the model: the planner is a pure function of its arguments. Therefore it is
counted by a separate counter and is not part of the 17 calls of the composer. The guards,
counts, fingerprints and comparisons are not new readings of the model.


## The main finding: the product moved away from the enumeration, and the limit no longer applies to it

This is the most important thing that the experiment gave, and it is a direct deviation from the premise of the card.

The card speaks about "a copy of the composer" with a limit of the enumeration and allows that the
ordinary product flow "may already answer right by its greedy path". According to the
live code of the tip of the branch neither of the two describes the product any more:

- The product composer `ExecutorUnit.TryComposeFromPhraseMappings` is no longer
  either greedy or enumerating. Inside the admitted scope it calls
  **the real product class `TranslationPhraseCompositionPlanner`**
  (the file `27.TranslationDomain/TranslationPhraseCompositionPlanner.cs`,
  the designation of the rule of choice `phrase-coverage-canonical-v1`).
- This planner is **dynamic programming**: it builds the best path
  from the end to the beginning and keeps exactly ONE best path for every point between
  the words. It has **no limit of the enumeration at all**, and it always reaches
  the optimum. Its own comment says directly that a direct enumeration of all
  combinations would hold all the ready variants in memory at once and that an early
  prototype of this mending paid for it with about three quarters more
  allocated memory.
- The scope of the planner (`IsPhraseCoveragePlannerScope`) requires the direction
  English to Russian, a length of no more than 8 words and the absence of learned translations
  of separate words. All three conditions hold on my panel, which is checked and
  recorded by the field `PlannerScopeAdmitted = true`.

The informational panel of the live planner on the same learned state:

| Row | Words covered | Segments | Chosen addresses | Right |
|---|---|---|---|---|
| H-short | 3 of 3 | 2 | `brave red`, `birds` | yes |
| H-long | 8 of 8 | 2 | `brave red`, `birds build warm nests beside rivers` | yes |

And the ordinary product consumer, through the full chain from
`GetOrchestratorAsync` to `RunAsync`, answers right on BOTH rows of the exam:
`Смелые красные птицы` and `Смелые красные птицы строят тёплые гнёзда возле рек`
(the short and the long reference), the verdict `TRANSLATED`, the confidence 0.99, the adapter `executor-en_ru-phrase-map`.

I do not hide this diagnostic fact, as the card directly requires: **the
described defect is not in the product**, because the product no longer goes over
the splits. The limit 256 against 2048 is a property of the ENUMERATING prototype and not of the
current product.

## An honest limit

**What the measurement proves.**

1. The literal hypothesis of the card on the enumerating composer **was confirmed**:
   the limit 256 really loses the possibility of covering the first word, and the limit
   2048 really returns the full coverage. The score of the arms is 1 of 2 against 2 of
   2 with the threshold of degeneration 1 of 2.
2. The analytical 843 and 7, which the card directly called not measured yet,
   **are now measured** and are equal to the predicted ones.
3. The training is real and is the product one: one batch, 29 lessons, the state
   changed, the retention is 29 of 29, the restoration is proven by a fresh load in
   a separate process with a match of the fingerprint.
4. The answer really depends on the learned memory and the learned target: this is
   proven by three sensitivity checks, each of which changed the answer
   in the expected way.

**What the measurement does NOT prove.**

1. **It does not prove a product improvement and does not justify a transfer.**
   The product already answers right on both rows by a cheaper algorithm without
   any limit. Raising the limit from 256 to 2048 is useful only inside
   the enumerating prototype, which is no longer in the product path. The status
   of the transfer is **conditional and in fact unneeded**: there is nothing to transfer.
2. It does not prove the fidelity of the copy of the composer to the current product code. The copy
   reproduces the admission rules, the normalization and the fallback path by words, but
   the product choice of the split is now made by the planner through dynamic
   programming, and by the copy through enumeration. The control "the switched-off factor"
   proves only the equality of the arms at an equal limit and not the equality of the copy
   to the product.
3. It does not prove a semantic analysis. To cover more words is not the same
   as to understand which word plays which role. Two splits with an equal coverage
   are equally good for the rule of choice, and the tie is resolved by the recorded
   order of the addresses.
4. It says nothing about a stable speed: one pair of short observations
   by a process is not a measurement of performance. Arm B goes over 843 leaves instead of
   256 and expectedly allocates more memory; I name this as a possible price and not
   as a proven absence of deteriorations.
5. Two observations of the panel are not a stable indicator of the quality of translation and not
   an assessment of the command of English or Russian. The corpus checks the composition
   of known fragments.
6. The confidence in this run separates nothing, because no wrong answers of the
   ordinary consumer were observed.

**The overall verdict on the four separate quantities of the card:**

| Quantity | Value |
|---|---|
| Technical completion | full: both processes returned code 0, the list of problems is empty |
| Validity of the training | confirmed: a real product training, 29 of 29 retained, the state changed, the restoration is proven |
| Status of the hypothesis | **confirmed** on the named enumerating reader: 1 of 2 to 2 of 2 with the threshold of degeneration 1 of 2 |
| Status of the transfer | **conditional and unneeded**: the product already reaches 2 of 2 without a limit, there is nothing to transfer |

## Deviations from the card, which I name directly

1. **The name of the node.** The card in the section on the future files assigns the host
   `experiments-v2/RP01-MICRO/PC01/`. The live instruction of the owner assigned
   `experiments-v2/RP01-MICRO/P12801`. Executed according to the live instruction: the node
   is created as `P12801`. The path `PC01` stayed free and is not taken.
2. **The name of the class of the product route.** The card describes the product
   consumer as the chain `TranslationMachine`, `TranslationRoutingFlow`,
   `TrainedTranslationAdapter`, `ExecutorUnit` and assumes a greedy choice
   of the split. The actual live route of the choice of the split is
   **`TranslationPhraseCompositionPlanner.Plan`** (dynamic
   programming, without a limit), called from
   `ExecutorUnit.TryComposeFromPhraseMappings` inside the scope
   `IsPhraseCoveragePlannerScope`. I added it as a separate informational panel and
   counted it by a separate counter of the implementation controls.
3. **The output folder.** The card assigns `C:/x/pcc/a001`. The result is written
   inside the node: `experiments-v2/RP01-MICRO/P12801/results-01`. The cause is
   the accepted practice of the neighbouring nodes of this same line (for example
   `experiments-v2/RP01-MICRO/CDG54/results-01/report.md`, which the single
   index refers to) and the requirement of the owner to publish the result in
   the canonical repository. Outside the repository the result would not be canonical.
4. **The guard of the exact memory.** The card in the section on the guards requires checking
   that both inputs of the exam are absent from the old memory addressed by the source alone. In the live
   code `ExecutorUnit.ExportCheckpoint` writes this list **deliberately empty**
   (version 2 writes it empty, the authoritative set is the memory keyed by the pair "topic and
   source"). Therefore the guard is executed against the actually authoritative memory, and the
   emptiness of the old list is recorded as a separate observation. A check against a list known
   to be empty would be a self-confirmation and would check nothing.
5. **The greedy arm is not implemented.** The assigned comparison is only the limit 256
   against 2048 in the enumerating composer, therefore the greedy path of the copy is not needed and not
   written. The flag of a return to the greedy behaviour at a length of more than 8 words is
   kept and was observed equal to "no" on both rows (the long row has exactly
   8 words, the limit of the length is 8, the condition "more than 8" is not met).

## Separately: findings about the product

I did not edit the product. These are observations for the architect and not changes.

1. **The admission threshold accepts an answer with a silently lost word.** When the needed
   phrase is absent, the coverage of 7 words of 8 equals 0.875, which is above the threshold 0.85, and the answer
   is ACCEPTED with the verdict «сборка состоялась» ("the composition took place"), although the first word is lost.
   It was observed in the first sensitivity check:
   `красные птицы строят тёплые гнёзда возле рек` ("red birds build ...") instead of
   `Смелые красные птицы строят тёплые гнёзда возле рек` ("Brave red birds build ..."). This is a false acceptance at
   the level of the threshold and not at the level of the choice of the split, and it exists in the product
   regardless of the limit of the enumeration.
2. **The relaxation "repeated coverage by phrases" depends on the number of segments, while the
   rule of choice minimizes the number of segments.** These two rules work against each
   other: the choice prefers one long segment, while the relaxation of the threshold
   requires no fewer than two. On the long row with the limit 256 this gave an honest
   refusal, but in the general case the pair of rules can both save from a wrong answer
   and refuse where a two-segment variant would be accepted. It is worth
   a separate decision of the architect.
3. **The order of storing the phrases is alphabetical and influences enumerating readers.**
   The export of the state sorts the phrase memory by the address. For the product
   planner this does not matter: it orders the phrases itself and always
   reaches the optimum. But for any reader that goes over the splits with
   a limit, the stored order determines which splits get into the limit.
   This is worth knowing for anyone who will make an enumerating reader.
4. **The accuracy in the training history is equal to zero for a batch without held-out rows.**
   The record "accuracy 0.0000 to 0.0000" with 29 trained rows reads as
   "the training gave no effect", although it means "there were no held-out rows, there was
   nothing to measure". The record of the history does not distinguish "zero measured" from "nothing
   to measure". It is worth a separate decision of the architect.

## Separately: findings about security

There are no findings about security.

The pass for secrets, tokens, passwords and keys was performed and is shown in the section on
the publication; it is never suspended. The experiment does not access the network, does not
read credentials, writes nothing outside its node and the results folder, and
does not call external AI. The saved evidence contains only the training
rows of the card, the learned translations, the fingerprints of the state, the process numbers and
the counters.

## The block of evidence

The list is checked against the REAL list of files of the folder and not written out from memory:
there are exactly 26 files in `results-01`. The records are given as named fields.

| File name | Bytes | What it proves |
|---|---|---|
| `build-identity.json` | 651 | the identity of the build: the branch, the tip, the configuration, the build tool, the shell, the fingerprint of the library |
| `identity-producer.json` | 680 | the identity of the main process: number 11060, the start, the configuration `Release`, the environment 9.0.18, the fingerprints of both assemblies |
| `identity-child.json` | 677 | the identity of the separate child process: number 19176, its own start |
| `state-before.json` | 371 | the state BEFORE the training: the fingerprint `e5ee9d89…`, everything is empty |
| `state-after.json` | 12995 | the state AFTER the training: the fingerprint `33473997…`, 29 phrases, 87 neighbour records, 29 addresses of the exact memory, the stored order of the phrases |
| `train-result.json` | 238 | one batch, 29 trained rows, the record of the history, the training time |
| `cold-compose.json` | 2163 | the cold point: four refusals of the composer with an empty memory |
| `cold-consumer.json` | 876 | the cold point of the ordinary consumer |
| `retention.json` | 10395 | the retention of 29 of 29 training rows by the ordinary consumer |
| `exam-consumer.json` | 870 | both rows of the exam through the ordinary product consumer: right, the verdict `TRANSLATED`, the confidence 0.99 |
| `main-compose.json` | 3023 | the main comparison of the arms in the assigned order of the panel: 256 and 843, the coverage, the segments, the refusals, the texts |
| `factor-off.json` | 1457 | the switched-off factor: the code of arm B with the limit 256 matched arm A |
| `sensitivity.json` | 1810 | three sensitivity checks on independent copies of the state |
| `planner-reference.json` | 868 | the informational panel of the live product planner, the admission scope, the designation of the rule of choice |
| `metrics.json` | 2104 | the score of the arms, the threshold of degeneration with the proof of the absence of calls to the model, three numbers of memory against generalization, the confidence, the budget, the separate count of the controls |
| `checkpoint.json` | 28167 | the checkpoint saved after the actual update |
| `phrase-order.json` | 3469 | the order of reading the phrases WITHOUT the targets: the restoration does not receive right answers from this file |
| `bundle.json` | 1668 | the expectations for an independent reading: the set of addresses, the numbers, the topic, the direction, the fingerprints and sizes of the saved files |
| `child-state.json` | 12995 | the state after the fresh load: the fingerprint matched the state after the training |
| `child-retention.json` | 10395 | 29 retentions in the separate process |
| `child-exam-consumer.json` | 870 | two rows of the exam in the separate process |
| `child-compose.json` | 3047 | both arms are reproduced by the separate process: 256 with the limit reached and 843 without |
| `child-budget.json` | 247 | the child has zero training batches, 31 calls of the consumer, 4 of the composer, the process number |
| `problems-producer.json` | 3 | the list of problems of the main process is empty |
| `problems-child.json` | 3 | the list of problems of the child is empty |
| `exit-codes.json` | 105 | the code of the main process 0, the code of the child 0 |

The files of the node itself: `P12801.csproj` (2916 bytes) is the description of the build,
`Program.cs` (80469 bytes) is the program, `Run-Experiment.ps1` (7028 bytes) is
the launch script, plus the logs `build.log`, `cycle.log`, `run-producer.log`,
`run-child.log`. The folders `bin/` and `obj/` are excluded from the repository by the ignore
rules (lines 5 and 6) and do not get into the publication.

## No check requires its own result at its input

I check this directly, because one of the past runs was closed by a refusal
because of exactly this.

- The reference is read AFTER the actual text is received: the comparison stands
  as the last line of the composer, after the composition and after all the admission checks.
- The threshold of degeneration is computed only from the references of the panel and does not call
  the model; the absence of calls is proven by the difference of the counters.
- The child compares the loaded state with the expectations from `bundle.json`, which
  are written by the main process BEFORE the launch of the child, and takes the targets from the loaded
  state and not from the training table and not from the references.
- The guard of the exact memory checks the authoritative memory keyed by the pair "topic and source"
  and not the old list, which is empty by construction: a check against a list known to be empty
  would be a self-confirmation.
- The switched-off factor is compared with the already recorded arm A and not with itself.
- The file `phrase-order.json` deliberately does not contain the targets, therefore an independent
  reading cannot receive right answers from it.

## The packet

```text
claim_scope: on a memory of 29 phrases learned by one real product training
  the enumerating composer with the limit of 256 finished splits
  refuses to answer on the eight-word row (6 of 8 covered, one segment,
  the limit is reached), while the same composer with the limit 2048 passes all 843
  splits and gives the exact reference answer (8 of 8 covered, two segments);
  the score of the arms is 1 of 2 against 2 of 2 with the threshold of degeneration 1 of 2. SEPARATELY: the live
  product planner with dynamic programming without a limit answers
  right on both rows, therefore this defect is not in the product and there is nothing to transfer.
evidence_scope: one run at the tip c9ad1583b6 in the configuration Release;
  two processes of the operating system (11060 and 19176), both with code 0 and an empty
  list of problems; 26 evidence files in
  experiments-v2/RP01-MICRO/P12801/results-01; the actual budget is 1 batch,
  29 lessons, 64 calls of the ordinary consumer, 17 calls of the composer,
  2 calls of the live planner on a separate counter.
count_claimed: 1 executed experiment (queue row 128); 2 measured arms;
  4 kinds of controls (the cold point, the switched-off factor, three sensitivity
  checks, the fresh load in another process); 1 informational panel.
independent_evidence_count: 26 evidence files checked against the real
  list of files of the folder; 2 independent processes; 15 of 15 matched points
  of the prediction made before the run.
subagent_id_or_NONE: UNKNOWN_IN_SUBAGENT (I am a spawned executor; the number
  assigned by the environment is not visible to me; I did not launch nested sub-agents).
downgrade_needed: no for the hypothesis on the named enumerating reader: it is
  confirmed by a measurement. YES for any product statement: the status
  of the transfer is conditional and in fact unneeded, because the product reaches the same
  result without a limit; the fidelity of the copy to the product code is not proven;
  the stability of the speed and the absence of deteriorations in memory are not proven.
defect_address: experiments-v2/RP01-MICRO/P12801/Program.cs, the function
  EnumerateSegmentations: the line "Walk(i + 1);" (the branch "skip the word" goes
  first) together with the line "if (results.Count >= cap) { hit = true; return; }".
  This pair of lines is the mechanism of losing the first word at a small limit.
  The source of the copy: experiments-v2/RP01-MICRO/P5401/Program.cs lines 1048-1083.
  The product address where this defect is ALREADY ABSENT:
  27.TranslationDomain/TranslationPhraseCompositionPlanner.cs lines 79-144
  (the choice of the best path by dynamic programming, there is no limit of the enumeration) and
  27.TranslationDomain/TranslationTrainedUnits.cs lines 909-930 (the call of
  the planner inside the admitted scope).
```

## Where this is recorded

The card of the experiment: "the limit of phrase coverage on a common, really learned set"
(the requirement `PHRASE-COVERAGE-CAP-01`, the file
`docs/plans/replanning-possible-diffs/experimets/cards/PHRASE-COVERAGE-CAP-01.md`).
The row of the queue is number 128 in the single index of experiments (the file
`docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md`,
the row of the table `Q128`). The main native contract on the build, the run and the
escalation: "a scientific claim and an executed acceptance" (the document of 3 November,
the file
`docs/plans/replanning-possible-diffs/experimets/45-learning-claim-and-native-acceptance-contract-2026-11-03.md`).
