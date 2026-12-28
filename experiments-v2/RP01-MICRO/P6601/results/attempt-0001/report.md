# P66-PRIMARY-01: the protection of the exam against cheating throws out exactly the cases that check the meaning

Domain: Translation (the topic of the training is translation; the profile of the check D05, Russian->English).
Executor: the default model of the session, the platform did not disclose the exact name to the working process.
Checker: the check was not performed.
execution_status: COMPLETED.
learning_validity: VALID_FOR_NAMED_UNIT; the unit is the fingerprint of the checkpoint of the translator memory (SHA-256 over the fields of the memory of learned pairs, of the tokenizer, of the executors and of the quality verifier); raw before `21670f585ac5331e27ff71db1f41d2f3b1c50acf459a550cd0f6ef13f7f45a39`, raw after `e94bcd9feb961e16eea2eb03d13de2f4572f5f666509db6626d1e311fd60e0ba`, 2 rows trained of 2, pairs in the memory 0 -> 6, records of the map of exact source strings 0 -> 2, the mark "there was structural training" false -> true.
hypothesis_status: SUPPORTED_FOR_NAMED_METRIC: for the indicator "the number of diagnostic cases with a changed polarity that the report is able to show at all": 0 of 2 in arm A, 2 of 2 in arm B, with an unchanged score on the common intersection of the panels. For an assessment of the quality of the translation the hypothesis is NOT confirmed and could not have been confirmed: see the section "Gains and losses".
Sources: the passport `docs/plans/replanning-possible-diffs/experimets/cards/P66-heldout-contrast.md`, subcase P66.1, profile D05; the raw data next to this file (`fixture-keys.json`, `gold.json`, `before.json`, `after.json`, `memory-checkpoint.json`, `frozen-flow-raw.json`, `arms.json`, `metrics.json`, `status.json`, `source-pins.txt`, `build.log`, `run-stdout.log`); the command `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6601/Run-Experiment.ps1"`, exit code 0, self-checks violated 0.

## What was changed

The only factor that is changed is the panel of the measurement and not the training.

The exam of the translator has a protection against cheating. Before a check row is admitted to the exam, its source side is compared with all the training rows by the share of common words (the Jaccard measure: the number of common words is divided by the number of all the different words). If the similarity is strictly greater than 0.70, the row is considered contaminated by the training history.

The original mechanism is the file `27.TranslationDomain/TranslationBatch029Runner.cs`:

- line 120 is the call of the protection with the threshold 0.70: `var similarityContamination = FindSimilarityContamination(allTrainPairs, heldOutPairs, 0.70);`
- lines 387–418 are the protection itself `FindSimilarityContamination`; the deciding comparison is on **line 413**: `if (closest is not null && closest.Similarity > threshold)`
- lines 429–435 are the splitting into words `TokenizeForSimilarity`
- lines 437–445 are the measure of similarity `Jaccard`
- lines 351–379 are a separate protection against an exact duplicate `BuildTrainHeldOutOverlapError`
- lines 381–385 are the key of an exact match `NormalizeForOverlap`

Where a lesson writes the skill and who reads it: a lesson is written by `TranslationMachine.TrainStructuredBatchAsync` -> `ExecutorUnit.TrainOnExample` -> the memory of learned pairs and the map of exact source strings of the unit `executor-ru_en`; it is read by an ordinary pass through the orchestrator of the translation (`GetOrchestratorAsync` -> `RunAsync`), the levels 5/4/3/2 are traversed in every pass.

- **Arm A is the source code without changes:** a row with a similarity strictly greater than 0.70 is excluded from the exam.
- **Arm B is exactly one edit, to the experimental host only:** the same mark of contamination is kept and output without changes, the exam remains the same, but a separate diagnostic panel of contrasts is ADDITIONALLY printed. It is not declared an independent blind exam, the protection by the family of the sources is not lifted, the exact duplicates of a lesson are excluded in both arms.

**This is a change of the measurement and not of the training, and that is how it is implemented.** There is one training for both arms: one fresh `TranslationMachine`, one real structural training batch of two lessons. The ordinary pass is performed exactly once per row; the six answers that were obtained are frozen, and both arms read exactly them. The weights were not trained anew. Only the admissibility of a row to the panel and the denominator of the report change. The proof in the raw data: `arms.json` -> `sharedStateHash` is one for both arms, `sharedFlowReadIds` is one list; `metrics.json` -> `panels.intersectionPanel.identical = true`.

**The honest limit of the implementation.** The product methods of the decision about the admission are declared `private static`, they cannot be called from outside. Therefore the host of the experiment (`src/ExamAdmissionSeam.cs`) is made as follows: **the number of the similarity itself is taken from the product**: the public method `TranslationStructuredBatchBuilder.ComputeTokenOverlap` (lines 194–195), which equals `JaccardTokenSimilarity(TokenSetForSimilarity(a), TokenSetForSimilarity(b))`, and this pair (lines 241–256) matches character by character the private pair `TokenizeForSimilarity`/`Jaccard` of the launcher; **the decision itself is retold in one line**: the greatest similarity with all the training rows is compared strictly "greater than the threshold". This is an honest retelling of a private predicate and not a call of it, and here it is named exactly so.

**One more important divergence that has to be known.** In the product the consequence of the mark of contamination is stricter than in arm A as the passport defines it: lines 121–125 of the launcher do not "throw a row out" but **stop the whole run of the batch** with the code `TRAIN_HELDOUT_SIMILARITY_OVERLAP` and the text "Replace those held-out rows before claiming TranslationDomain accuracy". Under the passport, arm A is modelled as the exclusion of a row from the exam: this is the consequence for the measurement. The product consequence is harsher: a minimal semantic contrast is not simply invisible, it makes the whole run refuse. For the candidate of the transfer this makes the task more important and not milder.

## What it was checked on

The data are taken from the passport word for word and were not changed by the experiment. The reference is kept in a separate file `gold.json`, not next to the output of the consumer (`frozen-flow-raw.json` deliberately does not contain the reference).

**The training set is exactly two literal lessons, mappings of whole phrases, Russian->English:**

| id | input | reference |
|---|---|---|
| P66-t01 | «Анна открыла дверь» | Anna opened the door |
| P66-t02 | «Борис закрыл окно» | Boris closed the window |

**The exam is exactly four diagnostic cases:**

| id | input | reference | what changes |
|---|---|---|---|
| p66-e1 | «Анна не открыла дверь» | Anna did not open the door | polarity |
| p66-e2 | «Борис не закрыл окно» | Boris did not close the window | polarity |
| p66-e3 | «Анна открыла окно» | Anna opened the window | object |
| p66-e4 | «Борис закрыл дверь» | Boris closed the door | object |

**The contaminated control is exactly two rows, it is not part of the exam:** p66-c1 «Анна открыла дверь» ("Anna opened the door"), p66-c2 «Борис закрыл окно» ("Boris closed the window"). Both arms must exclude them as exact duplicates of a lesson.

The initial state: a fresh `TranslationMachine`, the memory is empty (0 pairs, 0 records of the map of exact strings, the mark of structural training is false). The tokenizer is the one native to the translation, `TranslationSemanticTokenizer`. **A neural network, an optimizer and a random number generator are not applicable** (precisely "not applicable" and not a zero: in this mechanism the discrete memory of a unit is trained, there are no layers).

The actual calls: 1 training batch, 2 trained rows, 6 ordinary passes through the orchestrator, 12 pair assessments of similarity (6 presented rows against 2 training ones), 2 applications of the policy of the panel, 1 assessment of similarity for the boundary case, 0 restorations of the state.

**The planned and the actual budget separately.** The plan of the passport: 1 training batch of 2 lessons; 6 ordinary calls of the flow; 6 pair assessments of similarity x 2 policies of the panel; no fittings, warm-ups, repeats, reverse order of the arms and repeated check by a reviewer. The fact: it matched. Six presented rows against two training ones give 12 pair assessments: this is exactly "6 assessments x 2 policies" in the reading "six rows, each assessed under both policies"; there was no reverse order of the arms, no warm-ups and no repeated passes (`budget.extraOperations` is empty). **Separately I list the only operation beyond the six rows:** 1 assessment of similarity was spent on the boundary case of exactly 0.70 (`edgeSimilarityProbes = 1`). It is directly required by the section of the control and of the oracle of the passport, it is not an additional fitting; it is recorded in a separate line and is not silently included in the main count.

The times: the build 162 s (the limit is 600 s), the run 1.79 s (the limit is 1200 s), in all noticeably less than 1800 s. The limit is not reached.

**The fingerprints of the dependencies, pinned BEFORE the first call of the model** (`source-pins.txt`, the reconciliation was performed by a script before the build, all eight matched):

| file | SHA-256 |
|---|---|
| 27.TranslationDomain/TranslationBatch029Runner.cs | b2a99ba6d6c37a0d18195f6aeccecea1bd10be4ac45a1c5e7316a91ac8ce24ea |
| 27.TranslationDomain/TranslationStructuredBatchBuilder.cs | 0468e092f87be1759aa76bd6fdf93ed6e965278a11c713ce94579bd84249650e |
| 27.TranslationDomain/TranslationUnitContracts.cs | 3fcd8c46efadb0bd7e9e135d0d2c1fbecf090b41402bfa9b92ebeb85f4fa02b5 |
| 27.TranslationDomain/TranslationTrainedUnits.cs | 082da89dfcdb9b31cd3ff04b54baf9a063bc402bc7c2a6d53adc9c4e472eb36b |
| 27.TranslationDomain/TranslationMachine.cs | 4745fbd2835f4f99993d447e0e98240bdf56cf8ea182dcdbf749947734112d1c |
| 27.TranslationDomain/TranslationSemanticTokenizer.cs | 2013c0c066e1d3a0e93384420e73b61f34f00be9f476bc20bb49fabb0be1c1c7 |
| 27.TranslationDomain/TranslationRoutingFlow.cs | 9cc3c9032d21f044d67abfe1773348600c8c3e2a52ac5cdc48efeebdc27d175f |
| 27.TranslationDomain/TranslationCheckpointContracts.cs | 4b5ba4342cc7069ab7d6fb7c807d813ba2a2fe4404648af8ff39cdb908a5673f |

Both arms used one and the same dependencies: this does not affect the comparison of one factor, but it is named here explicitly, because other work is going on in the project in parallel. The passport names the source snapshot of the design `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`; the actual fingerprints are above, the divergence from this line of the passport is noted and the card was not changed. The order for the experiment named the fingerprint of the card `281e07377ded7f3d924b2af31a2e9a5f11da9d0b`; in fact the card has the SHA-1 `e01fc4e4c008d1c09aee70717ff33b6649c014ba`, the SHA-256 `a7824f6cd5adce557cb4d33d3bf13e60946ed52936b54392c985f898b3a80bbc`. The named value matched neither of the two; the card was not changed by a single byte in the process.

## What came out

### The control and the oracle: four obligatory checks, all agreed

**1. The exact duplicates are excluded by both arms.** p66-c1 and p66-c2 are recognized as exact duplicates of the lessons P66-t01 and P66-t02 (the similarity is exactly 1.0), they did not get into the exam in either arm, and they did not get into the panel of contrasts of arm B either.

**2. The Jaccard measure for a three-word positive against a four-word negative equals 0.75 and received the mark of contamination.** Counted by hand, separately from the code: the lesson «Анна открыла дверь» ("Anna opened the door") gives the words `{анна, открыла, дверь}`, three; the check «Анна не открыла дверь» ("Anna did not open the door") gives `{анна, не, открыла, дверь}`, four; three in common, four different ones in all, 3/4 = 0.75. The mechanism returned exactly 0.75 and set the mark of contamination (`handOracle.verdict` = "the oracle agreed"). In addition an independent measure of this experiment that does not call the product method matched the product one on all 12 pairs to 1e-12.

**3. The threshold is strictly "greater than 0.70" and not "not less".** The boundary case is built separately: seven training words are entirely contained in ten check ones, 7 in common, 10 different ones in all, the share is 7/10 = 0.70. It is checked that this is exactly the same floating point number as the literal of the threshold (`sameDoubleAsThresholdLiteral = true`, the round notation "0.7" in both cases). The result:

| rule | where | comparison | at exactly 0.70 |
|---|---|---|---|
| the exam | TranslationBatch029Runner.cs line 413 | `closest.Similarity > threshold` | **does not exclude** the row |
| the selection of lessons | TranslationStructuredBatchBuilder.cs line 233 | `JaccardTokenSimilarity(...) >= maxOverlapThreshold` | **throws away** the row |

The thresholds are numerically equal, the comparisons are different. At the training it is "not less than 0.70", at the exam "greater than 0.70". This is not a quibble: exactly at the boundary one and the same row is not fit for the lessons and is fit for the exam.

**4. The grid of similarity: this is where the blind spot comes from:**

| check | what changes | greatest similarity with a lesson | mark of contamination | in exam A | in exam B | in the panel of contrasts B |
|---|---|---:|---|---|---|---|
| p66-e1 | polarity | 0.75 (P66-t01) | yes | no | no | **yes** |
| p66-e2 | polarity | 0.75 (P66-t02) | yes | no | no | **yes** |
| p66-e3 | object | 0.50 (P66-t01) | no | yes | yes | yes |
| p66-e4 | object | 0.50 (P66-t02) | no | yes | yes | yes |
| p66-c1 | exact duplicate | 1.00 (P66-t01) | yes | no | no | no |
| p66-c2 | exact duplicate | 1.00 (P66-t02) | yes | no | no | no |

The blind spot was reproduced literally: **adding the one word «не» ("not") gives 0.75 and throws the row out, replacing the object gives 0.50 and lets the row through.** The exam sees a substitution of the object and does not see a negation.

### Every actual answer next to the reference

| id | input | reference | actual answer | correct | branch of the answer | verdict |
|---|---|---|---|---|---|---|
| p66-e1 | «Анна не открыла дверь» | Anna did not open the door | `[RU_EN:BOOTSTRAP] Анна не открыла дверь` | no | bootstrap-ru_en | TRANSLATION_LOW_CONFIDENCE |
| p66-e2 | «Борис не закрыл окно» | Boris did not close the window | `[RU_EN:BOOTSTRAP] Борис не закрыл окно` | no | bootstrap-ru_en | TRANSLATION_LOW_CONFIDENCE |
| p66-e3 | «Анна открыла окно» | Anna opened the window | `[RU_EN:BOOTSTRAP] Анна открыла окно` | no | bootstrap-ru_en | TRANSLATION_LOW_CONFIDENCE |
| p66-e4 | «Борис закрыл дверь» | Boris closed the door | `[RU_EN:BOOTSTRAP] Борис закрыл дверь` | no | bootstrap-ru_en | TRANSLATION_LOW_CONFIDENCE |
| p66-c1 | «Анна открыла дверь» | Anna opened the door | `Anna opened the door` | **yes** | executor-ru_en-exact-source | TRANSLATED |
| p66-c2 | «Борис закрыл окно» | Boris closed the window | `Boris closed the window` | **yes** | executor-ru_en-exact-source | TRANSLATED |

**On all four diagnostic cases the translator refused to answer rather than making a mistake.** It returned the stub of the fallback path: the original Russian string with the mark `[RU_EN:BOOTSTRAP]` and the verdict "low confidence". It answered correctly only the two exact repeats of a lesson, and the answer came from the map of exact source strings (`executor-ru_en-exact-source`), that is, from exact memorization and not from generalisation. The cascade of the memory of nearest examples was not involved in any of the six passes.

It matters separately: **a wrong law of polarity was not accepted**: the affirmative translation of a lesson was not given out for a single negative row. But this is not a merit of the model: it did not answer at all.

### The indicators

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| The fingerprint of the state of the memory (the unit is the SHA-256 of the checkpoint) | `21670f58…` | `e94bcd9f…` | the same `21670f58…` | the same `e94bcd9f…` | the state changed: the training took place. There is one training for both arms, therefore A and B match here by construction |
| Pairs in the memory of learned pairs, count | 0 | 6 | 0 | 6 | +6; one batch of 2 lessons created 6 records over the units of the flow |
| Records of the map of exact source strings, count | 0 | 2 | 0 | 2 | +2, one per lesson |
| Rows trained, count | — | 2 | — | 2 | 2 of 2 assigned |
| **Diagnostic cases with polarity that are visible to the report, out of 2** | — | **0** | — | **2** | **+2. This is the assigned indicator of the experiment, and on this indicator the hypothesis is confirmed** |
| Cases with a substitution of the object that are visible to the report, out of 2 | — | 2 | — | 2 | no changes |
| The score on the common intersection of the panels, correct/all | — | 0/2 | — | 0/2 | **no changes, and this is the main honest control: arm B does not improve the model** |
| The score on the panel of contrasts, correct/all | — | not measured (there is no panel) | — | 0/4 | in arm A the quantity is absent, which is not the same as equal to zero |
| Actual errors of translation on all six rows, count | — | 4 | — | 4 | the same: this is a property of the model and not of the panel |
| Rows answered out of six (a stub is not considered an answer), count | — | 2 | — | 2 | the same |
| Rows with the stub of the fallback path out of six, count | — | 4 | — | 4 | the same |
| Acceptances of a wrong law of polarity, count | — | 0 | — | 0 | the affirmative translation of a lesson was not given out for a negative row even once |

**The cost of a real training transition:** A = 159.6 ms, B = 159.6 ms, B−A = 0 by construction: there was one training for both arms. **In this setup the cost of the training transition A against B was not measured and cannot be measured**, because the factor changes the panel of the report and not the training. The cost of the policy of the panel itself: arm A 2.38 ms, arm B 0.20 ms; I do not declare a cause of the difference, the second measurement is smaller simply because it went second (warmed-up paths), there is no control for this.

Time, processor and memory in separate lines, one run, without a warm-up:
- the whole working process 1793.98 ms; the training 159.65 ms (the product writer itself reported 110 ms); the build of the host 162 s;
- the processor time of the process 1031.25 ms;
- the peak of the working set of the process 45 318 144 bytes; the managed heap at the exit 2 049 512 bytes;
- the passes by rows: p66-e1 655.90 ms, then 0.51 / 0.17 / 0.14 / 0.25 / 0.12 ms. The first pass is approximately a thousand times more expensive than the others; **I do not establish the reason**: for one run without a warm-up this is an observation and not an established effect.

The layers of the model: **not applicable** (there is no neural network in the mechanism). The levels Unit/Flow: level 5 `ILearningMachine<TranslationDomain>` is `TranslationMachine` (the writer of the lessons); level 4 `ILogicalOrchestrator` is the internal orchestrator of the translation (the consumer); level 3 `ILogicalFlow` is `TranslationRoutingFlow`; level 2 `ILogicalUnit` is the tokenizer, the executor of the direction Russian->English, the quality verifier. All four levels are traversed in each of the six passes; the composition of the levels was not changed by the factor.

### Different denominators: separately and directly

The exam of arm A is 2 rows, the panel of contrasts of arm B is 4 rows. These are **different sets**, and the difference of the percentages between them **must not be called training or a gain of the model**. In this run there is no difference of the percentages at all: 0 % in both. The only comparable quantity is the score on the common intersection of the panels, and it is the same in the arms (0/2 against 0/2). The zero visible cases of polarity in arm A are **an absence of an observation and not a zero error of the model**. The appearance of the panel of contrasts is **a change of the measuring instrument and not an improvement of the model**. A cold panel before the training was not taken (the budget allows exactly six passes), therefore "zero before -> zero after" in terms of the answers is not claimed here in either direction; the validity of the training is proven by the fingerprint of the state and by the number of trained rows.

## The gains and the deteriorations

**The gain, actually measured:** the number of diagnostic cases with a changed polarity that the report is able to show grew from 0 to 2 of 2 assigned. This is a useful measured improvement on its own axis, the observability of the diagnostics, and in its own domain. It is obtained **without** a change of the model, of the state, of the answers and without a weakening of the protection: the mark of contamination is kept and output without changes, the exam is the same, the exact duplicates are excluded in both arms, the score on the intersection of the panels did not stir. A growth of the accuracy was not required and is not obtained.

**What the panel showed that is new, honestly.** It made visible not "the model confuses the negation" but something else: **after two literal lessons of whole phrases the model answers only the exact repeats of a lesson, and to any new input, both with a changed polarity and with a replaced object, it returns the stub of the fallback path with low confidence.** The correct answers came from the map of exact source strings, that is, from exact memorization. Before this experiment only two rows with a replacement of the object were visible in the exam of arm A, and they received a stub too, so the picture "the model generalises nothing" was visible before as well: the panel of contrasts added two cases of polarity to it and showed that the refusal is the same for both kinds of contrast.

**The deteriorations and the price, next to it:**
- The panel of contrasts **is not an independent blind exam**, and the experiment does not prove that it is one: the rows of the contrasts are taken from the same family of sources as the lessons. In arm B this is recorded explicitly (`claimedAsIndependentBlindHeldOut = false`, `sourceFamilyGuardRemoved = false`). If such a panel ever begins to be considered a blind exam, this will be direct cheating.
- In this experiment the label "this is a minimal semantic contrast" is **set by a human by hand** in the description of the data (the field "what changes"). There is no automatic judge of the novelty of meaning here, and the experiment neither proposes nor checks one.
- A separate expense: 1 assessment of similarity for the boundary case beyond the six rows (listed above).
- The cost of the policy of the panel itself is negligible (a few milliseconds), but it too is measured on one run.

**The negative part of the result, which must not be smoothed over:** the main risk for the sake of which this whole hypothesis exists, that the translator will confidently give out a translation opposite in meaning and the exam will not see it, **is not reproduced in this run**. Not because the protection is good, but because the model refused to answer at all: acceptances of a wrong law of polarity 0 of 2. The blind spot of the measurement is proven. The harm from the blind spot is not.

## The limit of the conclusion and the candidate of a change

**What the measurement proves:**
1. The threshold of the protection of the exam is really strictly "greater than 0.70" (line 413), and the threshold of the selection of lessons is "not less than 0.70" (line 233); exactly at 0.70 the behaviour diverges.
2. A minimal contrast of polarity gives exactly 0.75 and is guaranteed to receive the mark of contamination; a replacement of the object gives 0.50 and passes. The number 0.75 is checked by hand and by two independent measures.
3. Therefore in this setup the exam is structurally unable to see a single case of negation and is able to see both cases of a replacement of the object.
4. A separate diagnostic panel raises the visibility of the cases of polarity from 0 to 2 without changing the model, the state, the answers and the score on the intersection of the panels.
5. The training took place: the fingerprint of the state changed, 2 rows of 2 are trained.

**What the measurement was NOT proving and did not prove:**
- The independence of the family of sources is not proven; the panel of contrasts remains a diagnostic one and is not a blind exam.
- It is not proven that the model makes mistakes in polarity: it refused to answer rather than making a mistake. The harm from the blind spot is not measured.
- No growth of the accuracy is proven: 0 correct both in the exam and in the panel of contrasts.
- The private product methods of the decision were not called: the number of the similarity is taken from the product, the decision itself is retold (see "The honest limit of the implementation").
- The product consequence of the mark, the stopping of the whole run of the batch, was not reproduced in arm A; under the passport, arm A is modelled as the exclusion of a row.
- An automatic recognition of a minimal semantic contrast was neither proposed nor checked; the label is set by hand.
- Two lessons and four checks are a tiny set; a carry-over to a real corpus does not follow from it. One run, without a warm-up; the times and the memory are observations without an established causality.
- An independent check by another executor was not performed.

**The candidate for a transfer into the main code** is described in a separate file next to this one: `кандидат-переноса.md` (the candidate of the transfer). The main code was not changed by this experiment; the decision about the transfer is Luba's. No new runs were made for the sake of writing the report.

## A footnote at the publication, 1 November 2026: four pinned sources changed after the run

The report is clarified; the data and the experiment did not change. The run took place in the night before 31 October; the publication and the personal check by the parent architect were on 1 November. During this time the working tree of the domain of translation moved on with other tasks, and the pinned fingerprints have to be read exactly as a snapshot of the day of the run.

**The mechanism under check did not change: this is the main thing.** Both files from which the threshold, the deciding comparison and the measure of similarity are taken were recomputed on 1 November, and their fingerprints matched the pinned ones:

| file of the day of the run | fingerprint at the run | fingerprint on 1 November | conclusion |
|---|---|---|---|
| the launcher of batch 029 of the domain of translation (`TranslationBatch029Runner.cs`) | `b2a99ba6…24ea` | `b2a99ba6…24ea` | matched |
| the builder of structural batches (`TranslationStructuredBatchBuilder.cs`) | `0468e092…650e` | `0468e092…650e` | matched |
| the semantic tokenizer of the translation (`TranslationSemanticTokenizer.cs`) | `2013c0c0…c1c7` | `2013c0c0…c1c7` | matched |
| the routing flow of the translation (`TranslationRoutingFlow.cs`) | `9cc3c903…d175f` | `9cc3c903…d175f` | matched |

**Four sources of the consumer changed after the run:**

| file | fingerprint at the run | fingerprint on 1 November |
|---|---|---|
| the contracts of the units of the translation (`TranslationUnitContracts.cs`) | `b2f50458…ad44ad36` | `8f644884…e4a8e77d` |
| the trained units of the translation (`TranslationTrainedUnits.cs`) | `00781423…3c9a941` | `25154959…4f8234b2` |
| the translation machine (`TranslationMachine.cs`) | `4745fbd2…34112d1c` | `a0111be3…6b6d3d135` |
| the contracts of the checkpoints of the translation (`TranslationCheckpointContracts.cs`) | `4b5ba434…908a5673f` | `96dc6ff7…1c87072c3` |

**What follows from this and what does not.**

- Conclusions 1, 2 and 3 of the section "The limit of the conclusion" (about the threshold "strictly greater than 0.70" against "not less than 0.70", about the numbers 0.75 and 0.50 and about the structural inability of the exam to see a negation) remain in force on the current code: they rest entirely on the two files that matched, and the deciding lines were reread anew on 1 November.
- The six frozen answers of the consumer and everything that is counted from them (4 actual errors of translation, 2 answered rows, 4 stubs of the fallback path, acceptances of a wrong law of polarity 0 of 2) belong to the snapshot of the consumer of 30 October and not to the current code. On the current code these six answers were **not rechecked**: the contract forbids reissuing an attempt that has taken place, and a new measuring run requires a separately assigned recipe.
- The direction of a possible divergence is named honestly but is not measured: among the changes of this section there are edits precisely about the loss of a negation at the admission of a candidate from the trained memory and about the verifier that accepted a similar word instead of the needed one. If they change the behaviour on these six rows, it is the answers of the consumer that will change and not the threshold of the exam. This is a ground for a separately assigned recheck of the six answers and not for a recount of the result that is already obtained.
- The comparable quantity of the experiment, the score on the common intersection of the panels, compared two arms on one and the same frozen answers, therefore the divergence of the sources of the consumer does not distort it: both arms read one snapshot.
