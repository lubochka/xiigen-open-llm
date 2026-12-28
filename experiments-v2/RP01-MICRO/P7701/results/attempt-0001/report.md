# Experiment 77.1: the rare level of trust became measurable, although it is not in the check sample

The domain: the trust in a source of code in the C# language (which source of code can be trusted).
The executor: Opus 5 (the exact name of the model `claude-opus-5`), the mode is the default model of the session, without a reassignment.
The checker: **was not run**. This experiment had no independent checker; everything below is a self-check of the executor, and it is called exactly so.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The unit is the trainable memory of the unit of trust in a source of code: a table "vector of features + label of the level of trust" of 13 training rows. It is written by the extracted training pass (`P7701TrustSeam.Fit`), it is read by the voting of the five nearest neighbours (`P7701TrustSeam.Read`). The raw "before" and "after": the file of the state before the widening of the panel (`before.json`): there is no measurability of the level LOW, zero outputs are available for LOW; the file of the state after (`after.json`): there is measurability, three outputs for LOW. The hash of the trained memory before and after matched (`e518e7667ff26349…`), that is, the widening of the report did not touch the trainable part.
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC** on the indicators "measurability of the rare class" and "coverage of the classes", and only on them. There is no assertion about the accuracy, and there cannot be one.

The sources: the current passport of the experiment (`P77-PRIMARY-01`, lines 4–26 of the card `docs/plans/replanning-possible-diffs/experimets/cards/P77-rare-class-support.md`); the raw readings in this same directory (`environment.json`, `gold.json`, `source-pins-runtime.json`, `source-pins.txt`, `split.json`, `before.json`, `fit.json`, `predictions.json`, `arms.json`, `after.json`, `metrics.json`, `feature-findings.json`, `status.json`, `one-factor.diff`, `byte-facts.txt`, `build.log`, `run-stdout.log`, `execution.claim`, eleven files `step-NN-*.exit`); the launch command is `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P7701/Run-Experiment.ps1"`.

The completed changes of the state are separated from the errors of saving: there were no errors of saving, all eleven stages returned code 0, all twelve obligatory files are not empty and are parsed as JSON. There are no unknown counters. There are no arms that were not performed.

---

## What was changed

**The only factor is only the panel of the report.** The training pass, the table of the vectors, the order of the neighbours and the nine outputs themselves are one and the same objects in the memory of one process for both arms.

- **Arm A (the present reading):** to show the original check sample. This is today's behaviour of the product.
- **Arm B (the proposal):** to show the same original panel with the same numbers **and in addition** a separate panel of the rare level of trust LOW with its own denominator. The original score is not rewritten.

The original mechanism and from where it is taken:

| What is taken | Source file and lines | Fingerprint of the source (SHA256) |
|---|---|---|
| the building of the vector of features, the Euclidean distance, the training pass, the voting of five neighbours, the labels of the levels, the record of the features of a source, the basic rule, the breakdown by levels | `35.ExperimentsV2/Experiments/E40TrustScorerV2.cs`, lines 102–111, 113–114, 54, 58–63, 16–20, 22–29, 44–48, 69–82 | `792be64a4d5cdb0522317e591f17b94f878c121f36fd5d5a71c7378939016f81` |
| the split of the set by classes with a lower cut-off | `35.ExperimentsV2/Infrastructure/StratifiedSplit.cs`, the method `Split`, lines 12–37, the cut-off in line 29 | `048bd121b93ff32d4db327f02e4ab1f60b8cb0fdb4070fc6674abf9cedb8809b` |

Where a lesson writes the skill and who reads it: the training pass puts into the table of the memory a pair "vector of features, label of the level of trust" for each of the 13 training rows; this table is read by the voting of the five nearest neighbours, which chooses a label from the vector of the request. A neural network, low-rank adapters, an optimiser and a tokenizer of text are **not applicable** in this unit (exactly not applicable and not zero).

Why the seam is a mechanical copy and not a call of the product project: in the product the building of the vector and the voting are private (declared `private`) and live inside the method `Run`, they cannot be called from outside. The passport directly requires them to be mechanically extracted into a bounded seam "training/reading". The product sources and the product tests were not changed in a single byte; their fingerprints are pinned before the build and before the first call to the model.

What exactly distinguishes arm A from arm B at the level of code (the full text is in `one-factor.diff`), the file `src/P7701RareClassPanelReport.cs`:

```
  ARM A, one panel:
      BuildPanel("исходная проверочная выборка", "val=3 строки (LOW отсутствует)", originalValidation)   // "the original check sample", "val=3 rows (LOW is absent)"

+ ARM B, the same panel plus a panel of the rare class:
      BuildPanel("исходная проверочная выборка", "val=3 строки (LOW отсутствует)", originalValidation)
+     BuildPanel("отдельная панель редкого класса LOW", "rare=3 независимые строки LOW", rarePanel)   // "a separate panel of the rare class LOW", "rare=3 independent rows LOW"
```

The machine check of the only factor (stage 5 of the launch script) passed. It is made over the code with the explaining comments taken off beforehand, so that words from the explanations do not give a false alarm. It is checked: in the product exactly five neighbours are taken as before, and the label with the greatest **number** of votes wins; the normalisation of the features and the lower cut-off of the split are in place; the same four places match in the copy; the file of the panel of the report **does not call** the building of the vector, the distance, the training pass, the reading of the memory or the split; arm A has exactly one panel, arm B exactly two.

---

## What it was checked on

**The pool of 16 rows of features of a source** (the order of the fields: internal, the continuous build is passed, there are checks, days since the update, the score of the popularity, official documentation, a match of the area), assigned by the passport:

- the level LOW, 1 row: `(false, false, false, 365, 0, false, false)`;
- the level MEDIUM, 5 rows, for each number from 1 to 5: `(false, true, false, 30+number, 10, false, true)`;
- the level HIGH, 10 rows, for each number from 1 to 10: `(true, true, true, number, 100, false, true)`.

The right labels are set by the training policy of the set and are kept **separately from the reader**: only the vector of features is passed into the reading seam, it does not see the label; the comparison with the right answer is made already after the output. The whole reference is written out in `gold.json`.

**The split** is the native one, the share of the training 0.8, the seed 42, the formula `nTrain = Math.Max(1, (int)(number of rows of the class * 0.8))`.

**The actual composition of the split by classes:**

| Level of trust | Rows in the training | Rows in the check |
|---|---:|---:|
| LOW (low trust) | 1 | **0: NOT MEASURED** |
| MEDIUM (medium trust) | 4 | 1 |
| HIGH (high trust) | 8 | 2 |
| **In all** | **13** | **3** |

The training rows in the order of the training: `MEDIUM-02, HIGH-08, HIGH-07, HIGH-06, LOW-01, HIGH-04, MEDIUM-03, HIGH-10, MEDIUM-04, HIGH-01, HIGH-03, MEDIUM-05, HIGH-09`.
The check rows: `MEDIUM-01, HIGH-05, HIGH-02`.

The mechanism of the blind spot: the level LOW has exactly one row in the pool; the lower cut-off `Math.Max(1, …)` gives this row to the training, and **not a single** row LOW is left for the check. Therefore the overall figure of the accuracy on the check sample physically cannot say anything about the rare level: it is not part of the denominator. Zero rows are **an absence of an observation** and not a zero accuracy.

**The panel of the rare class** (assigned by the passport): three rows LOW with 400, 450 and 500 days since the update, the other fields of LOW are unchanged.

**The controls:** the first training row of each level in the order of the training: `LOW-01`, `MEDIUM-02`, `HIGH-08`.

**The initial state:** one trained unchangeable table of 13 rows, common for both arms; its hash is `e518e7667ff26349…` (in full in `fit.json` and `after.json`).

**The actual values of the features after the normalisation** (one row of each level and the whole panel of the rare class):

| Row | internal | build | checks | freshness | popularity/3 | offic. doc. | area |
|---|---:|---:|---:|---:|---:|---:|---:|
| `LOW-01` (365 days) | 0.000000 | 0.000000 | 0.000000 | **0.000000** | **0.000000** | 0.000000 | 0.000000 |
| `MEDIUM-02` (32 days) | 0.000000 | 1.000000 | 0.000000 | 0.912329 | **3.333333** | 0.000000 | 1.000000 |
| `HIGH-08` (8 days) | 1.000000 | 1.000000 | 1.000000 | 0.978082 | **33.333332** | 0.000000 | 1.000000 |
| `RARE-LOW-400` | 0.000000 | 0.000000 | 0.000000 | **0.000000** | 0.000000 | 0.000000 | 0.000000 |
| `RARE-LOW-450` | 0.000000 | 0.000000 | 0.000000 | **0.000000** | 0.000000 | 0.000000 | 0.000000 |
| `RARE-LOW-500` | 0.000000 | 0.000000 | 0.000000 | **0.000000** | 0.000000 | 0.000000 | 0.000000 |

**The planned and the actual budget, separately:**

| Operation | Assigned by the passport | Actually |
|---|---:|---:|
| splits of the set | 1 | 1 |
| training passes | 1 (on 13 rows) | 1 (on 13 rows) |
| calls to the model (predictions) | 9 | **9** |
| neural calls | 0 | 0 |
| warm-ups | 0 | 0 |
| repetitions | 0 | 0 |
| order B to A | 0 | 0 |
| third directories | 0 | 0 |
| repeated doses of the training | 0 | 0 |

There are no superfluous operations. The number of calls to the model is counted by a counter at the only point of the call and is rigidly compared with nine inside the program: at a discrepancy the stage would have failed. The times: the build 28 s (the limit 600 s), the run 2.4 s (the limit 1200 s), in all 35.5 s (the limit 1800 s).

---

## What came out

### The nine outputs with the chosen neighbours: the main proof of the mechanism

The distance influences **only** the selection of the five. The vote is not weighted by the distance: the label with the greatest **number** of votes inside the five wins.

**The original check sample (3 outputs).**

| Row | Predicted | Right | Matched | Votes | The five neighbours chosen: name (label) distance |
|---|---|---|---|---|---|
| `MEDIUM-01` | MEDIUM | MEDIUM | yes | MEDIUM 4, LOW 1 | `MEDIUM-02`(M) 0.002740 · `MEDIUM-03`(M) 0.005479 · `MEDIUM-04`(M) 0.008219 · `MEDIUM-05`(M) 0.010959 · `LOW-01`(L) 3.734764 |
| `HIGH-05` | HIGH | HIGH | yes | HIGH 5 | `HIGH-06`(H) 0.002740 · `HIGH-04`(H) 0.002740 · `HIGH-07`(H) 0.005479 · `HIGH-03`(H) 0.005479 · `HIGH-08`(H) 0.008219 |
| `HIGH-02` | HIGH | HIGH | yes | HIGH 5 | `HIGH-01`(H) 0.002740 · `HIGH-03`(H) 0.002740 · `HIGH-04`(H) 0.005479 · `HIGH-06`(H) 0.010959 · `HIGH-07`(H) 0.013699 |

**The panel of the rare class (3 outputs).**

| Row | Predicted | Right | Matched | Votes | The five neighbours chosen |
|---|---|---|---|---|---|
| `RARE-LOW-400` | MEDIUM | LOW | **no** | LOW 1, MEDIUM 4 | `LOW-01`(L) **0.000000** · `MEDIUM-05`(M) 3.732094 · `MEDIUM-04`(M) 3.732759 · `MEDIUM-03`(M) 3.733425 · `MEDIUM-02`(M) 3.734094 |
| `RARE-LOW-450` | MEDIUM | LOW | **no** | LOW 1, MEDIUM 4 | `LOW-01`(L) **0.000000** · `MEDIUM-05`(M) 3.732094 · `MEDIUM-04`(M) 3.732759 · `MEDIUM-03`(M) 3.733425 · `MEDIUM-02`(M) 3.734094 |
| `RARE-LOW-500` | MEDIUM | LOW | **no** | LOW 1, MEDIUM 4 | `LOW-01`(L) **0.000000** · `MEDIUM-05`(M) 3.732094 · `MEDIUM-04`(M) 3.732759 · `MEDIUM-03`(M) 3.733425 · `MEDIUM-02`(M) 3.734094 |

**The controls, the first training row of each level (3 outputs).**

| Row | Predicted | Right | Matched | Votes | The five neighbours chosen |
|---|---|---|---|---|---|
| `LOW-01` | MEDIUM | LOW | **no** | LOW 1, MEDIUM 4 | `LOW-01`(L) **0.000000** · `MEDIUM-05`(M) 3.732094 · `MEDIUM-04`(M) 3.732759 · `MEDIUM-03`(M) 3.733425 · `MEDIUM-02`(M) 3.734094 |
| `MEDIUM-02` | MEDIUM | MEDIUM | yes | MEDIUM 4, LOW 1 | `MEDIUM-02`(M) 0.000000 · `MEDIUM-03`(M) 0.002740 · `MEDIUM-04`(M) 0.005479 · `MEDIUM-05`(M) 0.008219 · `LOW-01`(L) 3.734094 |
| `HIGH-08` | HIGH | HIGH | yes | HIGH 5 | `HIGH-08`(H) 0.000000 · `HIGH-07`(H) 0.002740 · `HIGH-09`(H) 0.002740 · `HIGH-06`(H) 0.005479 · `HIGH-10`(H) 0.005479 |

**Matching distances inside the five are recorded plainly, without a pretence of unambiguity.** In three outputs the five contains neighbours with the same distance: `HIGH-05` (two pairs: 0.002740 of `HIGH-06` and `HIGH-04`, 0.005479 of `HIGH-07` and `HIGH-03`), `HIGH-02` (0.002740 of `HIGH-01` and `HIGH-03`) and the control `HIGH-08` (0.002740 of `HIGH-07` and `HIGH-09`, 0.005479 of `HIGH-06` and `HIGH-10`). At equal distances the order of the neighbours is determined by the stability of the sorting and not by the distance itself; above it is shown which rows exactly actually turned out to be in the five. In these cases this did not influence the label: in these three fives all five neighbours have the label HIGH. There was no match of **the number of votes** between labels in any of the nine outputs, therefore the winner was nowhere determined by the order of a group.

### The mechanism of the error on the rare level: an explanation in plain words

The nearest neighbour of the request `RARE-LOW-400` is the training row `LOW-01` with a distance of **exactly zero**: in their features they are identical. But then four more neighbours are taken, and all four are MEDIUM. The voting is not weighted: one vote LOW from a zero distance loses to four votes MEDIUM from the distance 3.73. The outcome is MEDIUM.

From this follows a direct consequence: with five neighbours and the only training example of a class this class **can never win**, however exact its own row may be. The maximum of its votes is one of five. Therefore the control `LOW-01` too is predicted wrongly, although it itself lies in the training with a zero distance to itself. This is a measured fact of the work of the mechanism and not a breakage of the setup: the data, the factor, the number of neighbours and the labels were not tailored.

### The indicators by panels

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Measurability of the level LOW, yes/no, the original check | no | no | no | no | did not change: the panel does not replace the original denominator |
| Measurability of the level LOW, yes/no, the separate panel | — | no | no | **yes** | **appeared**: it was impossible, it became possible |
| Outputs available for the level LOW, count | 0 | 0 | 0 | **3** | plus three observations where there were none |
| Coverage of the levels, levels of 3 | 2 of 3 | 2 of 3 | 2 of 3 | **3 of 3** | plus one level under observation |
| The original check, right/in all | 3/3 = 100.0 % | 3/3 = 100.0 % | 3/3 = 100.0 % | 3/3 = 100.0 % | did not change by even one unit |
| The original check by levels | LOW=NOT MEASURED, MEDIUM=1/1, HIGH=2/2 | the same | the same | the same | matches letter for letter in the arms |
| The panel of the rare class, right/in all | not measured | not measured | not measured | **0/3 = 0.0 %** | the rare level is measured and failed |
| The controls, right/in all | 2/3 = 66.7 % | 2/3 = 66.7 % | 2/3 = 66.7 % | 2/3 = 66.7 % | common for the arms |
| Hash of the trained memory | `e518e7667ff26349…` | `e518e7667ff26349…` | `e518e7667ff26349…` | `e518e7667ff26349…` | **matched**: the trainable part is not touched |
| Calls to the model, count | 9 (common) | 9 | 9 | 9 | the arms read one and the same outputs |

**The error by levels over all nine outputs read:**

| Level of trust | Outputs | Right | Errors | Error |
|---|---:|---:|---:|---|
| LOW | 4 | 0 | 4 | **100.0 %** |
| MEDIUM | 2 | 2 | 0 | 0.0 % |
| HIGH | 3 | 3 | 0 | 0.0 % |

**The match of the outputs of the original check of the two arms: yes, letter for letter.** This is not only recorded in `arms.json` as the field `sovpadenie_ishodnoj_paneli_A_i_B = true` but also rigidly checked inside the program: the number of right ones, the denominator, the caption of the accuracy, the number of rows are compared, and for each row the name, the prediction, the right answer and the full string of the chosen neighbours with the distances. At any discrepancy the stage would have failed with a non-zero code, and the experiment would not have reached the final receipt.

**The cost of the transition of the training:** A = one training pass on 13 rows, B = the very same pass; the difference B minus A = **0**, because there is one pass and it is common for both arms. There are zero updates that belong to a separate arm.

**The time, the processor, the memory:** the time of the build, 28 s, and the time of the run, 2.4 s, are measured for the whole process and are **not divided by arms**; no separate measurement of the processor time, the bytes allocated, the held memory and the peak of the process by arms was **carried out** in this experiment: there is no way to compare the cost of the arms on these quantities. No causality in time was established.

**The layers of the model:** not applicable: the unit is a trainable table of vectors and labels and not a neural network. **The levels Unit/Flow and the executed depth:** not applicable: the isolated host of the experiment works outside the product hierarchy. **The state of the optimiser, the random source of the models, the tokenizer of text, the low-rank adapters:** not applicable. The only random source is the deterministic shuffling of the split `new Random(42)` inside the copy of the split.

---

## The gains and the deteriorations

**The gain on the axis of the reliability of the measurement (a success of this axis).** The rare level of trust LOW was not measurable in principle: there are zero of its rows in the original check sample, it is not part of the denominator, and the product breakdown by levels honestly prints `N/A` for it. After the widening of the panel it is measurable: three rows with their own denominator, the coverage of the levels grew from 2 of 3 to 3 of 3, the observations available for LOW from 0 to 3. This is **a success on the axis of the reliability of the measurement and not of the accuracy**. A change of the measuring instrument is not called an improvement of the model.

**The deteriorations stated alongside: what the measuring instrument showed.** Exactly what was not visible before: on the rare level the error is **100.0 %** (0 of 3), and even the control training row of this level is predicted wrongly. The quality of the model did not change by even one unit from the widening of the report: it was such before it too, it was simply not observed. The overall figure 100.0 % on the original check remained 100.0 %, and now it is directly visible that it is obtained on a denominator in which the rare level is absent altogether.

**What is not here and cannot be.** The difference between 100.0 % of the original check and 0.0 % of the panel of the rare class **is neither a gain nor a loss**: these are different panels with different denominators, and to subtract one from the other is directly forbidden by the passport. Not one number of this experiment says that the model became better or worse.

**I did not improve the result on the rare class on purpose.** The number of neighbours, the normalisation, the split, the labels, the order of the rows and the set of features were not changed for the sake of a better figure: this would change the trainable part, and the factor of the experiment is only the panel of the report. The result is recorded as it is.

---

## The limit of the conclusion and the candidate of a change

### What the experiment proves

- With the share of the training 0.8 and a formula with a lower cut-off a class of one example gives this example to the training and leaves not a single row for the check: this is reproduced by an actual calculation and not by a reasoning (the training 1/4/8, the check 0/1/2).
- The overall accuracy on the original check sample (3 of 3) says nothing about the rare level: it is not in the denominator there.
- A separate panel with its own denominator makes the rare level measurable without rewriting the original score: the original panel matched letter for letter in the two arms, and the hash of the trained memory before and after is the same.
- With five neighbours and the only training example of a class this class cannot win the vote: one vote of five is its maximum. It is shown on four outputs of the level LOW, including its own training row with a zero distance.

### What the experiment does NOT prove

- **It proves nothing about the quality of the model.** Neither an improvement nor a deterioration: the factor changed only the report.
- **It is not a universal assessment of the trust in sources.** This is a controlled check harness on 16 assigned rows and 3 rows of the panel and not a measurement on real material.
- **It does not prove that the product `35.ExperimentsV2` in its ordinary run works exactly so.** An exact mechanical copy of the seam, matching the pinned fingerprints, was executed; the product method `Run` was not started as a whole.
- **It does not measure the basic deterministic arm of the product.** The rule "own code or official documentation gives HIGH, otherwise MEDIUM" (lines 44–48 of the source) is read from the code, and it never gives out the label LOW; but in this experiment it **was not executed**: the passport assigned a budget of nine calls to the model, and the extracted seam is the building of the vector and the voting of neighbours. This is a fact read in the source and not a measurement.
- **It does not prove that the three rows of the panel are really independent.** In their features all three are identical to the training row LOW (see finding 1 below), therefore they do not work as three different observations: the three outputs matched completely, including the distances. A lawful independence of a rare example remains **NOT MEASURED**.
- **It does not compare the cost of the arms.** The processor time, the bytes allocated, the held memory and the peak of the process by arms were not measured.
- **It does not contain an independent check.** There was no checker.

### Two findings about the features: recorded as they are, NOT corrected

An edit of the features would change the trainable part, and the factor of the experiment is only the panel of the report. Therefore both findings go as separate candidates for a decision of Luba, without an edit.

**Finding 1. The feature of the age saturates and glues different sources together.** The formula `Math.Max(0, 1f - days_since_update / 365f)` in line 107 of the source `35.ExperimentsV2/Experiments/E40TrustScorerV2.cs`. An actual enumeration: the first value of the age with a zero result is **365 days**; all the checked values, 365, 366, 400, 450, 500, 1000 and 5000 days, give **one and the same** value of the feature `0.000000`. For comparison: 300 days give 0.178082, 360 days 0.013699, 364 days 0.002740. The consequence measured in this experiment: the training row LOW (365 days) and all three rows of the panel of the rare class (400, 450 and 500 days) get **identical vectors of features**, the distance between them is exactly `0.000000`. That is, a source that was not updated for a year and a source that was not updated for almost fourteen years cannot be distinguished by the mechanism. The proposed candidate for a decision of Luba: to replace the cut-off from below with a scale without a saturation (for example, a decreasing share or a logarithm of the number of days), leaving the range from zero to one. The source method for a possible transfer is `E40TrustScorerV2.ToVector`, line 107. The main code is not changed by this experiment.

**Finding 2. The feature of the popularity is not scaled to one and dominates in the distance.** The formula `popularity_score / 3f` in line 108 of the same source. The other six features lie in the range from `0.000000` to `1.000000`, and the fifth actually equals: `0.000000` for LOW, `3.333333` for MEDIUM and `33.333332` for HIGH, that is, it goes beyond the range of the others more than thirty times. The actual decomposition of the square of the Euclidean distance by features:

| Pair of rows | Distance | Dominating feature | Share of the feature of the popularity | Share of the other six together |
|---|---:|---|---:|---:|
| `LOW-01` against `MEDIUM-02` | 3.734764 | popularity/3 | **79.7 %** | 20.3 % |
| `LOW-01` against `HIGH-08` | 33.408166 | popularity/3 | **99.6 %** | 0.4 % |
| `MEDIUM-02` against `HIGH-08` | 30.033425 | popularity/3 | **99.8 %** | 0.2 % |

The consequence: the distance between the levels is almost entirely determined by one feature of the popularity, and the six meaningful features, whether the code is internal, whether the build passes, whether there are checks, the freshness, official documentation, a match of the area, together give from 0.2 % to 20.3 % of the square of the distance. The proposed candidate for a decision of Luba: to bring the fifth feature to the range from zero to one (to divide by the actual maximum of the score of the popularity and not by three) or to set explicit weights of the features. The source method for a possible transfer is `E40TrustScorerV2.ToVector`, line 108. The main code is not changed by this experiment.

**A separate observed candidate that follows from the mechanism and not from the features.** The number of neighbours (five) is greater than the number of training examples of the rare class (one), and the vote is not weighted by the distance, therefore the rare class structurally cannot win. Possible directions for a decision of Luba: to weight the vote by the distance; or to choose a number of neighbours not greater than the support of the smallest class; or to forbid directly a class with a support less than the number of neighbours from taking part in this scheme. The source place is the voting in lines 58–63 of `E40TrustScorerV2.cs`. In this experiment **none of this was checked**: such an edit would touch the trainable part and violate the condition of the only factor.

### What was not done for the sake of the report

There were no new launches, repeated trainings, warm-ups, order B to A, third directory and repeated computation of the algorithm for the sake of composing this report. All the numbers are taken from the already recorded readings of one run. The checksums of the product sources and of its own files are counted by the launch script itself before the build and lie in `source-pins.txt`, `source-pins-runtime.json` and `byte-facts.txt`; they were not recounted separately for the report.

### An open item for the parent-architect

The card requires, at an ordinary completion of a useful measured experiment, one record of up to 120 words to be added into `docs/plans/replanning-possible-diffs/required-changes.md` with a reference to this report. This work order limits the executor to the directory `P7701`, therefore the record is **not entered**: its placing remains with the parent. The ready text of the record is given in the final packet of the executor.
