# P37-PRIMARY-01: a request without features gets the label of the first stored lesson

Subcase P37.1. The profile of the check is D07 "The choice of an intention and a route".
**The profile is assigned by the architect of the parent session and not by the current block of the passport:** the passport lists five applicable profiles and assigns none of them, and the measured output here is the choice of a data bucket by the router.

The date: 29 October 2026. The exit code is 0.

## What was checked and why

The router of data sets remembers lessons of the kind "such features → such a bucket". For a request it looks for the nearest lesson in the memory and gives its label. The question of the experiment: what will it do if there is **not a single feature** in the request? There is nothing to compare with: all the lessons are equally far from an empty request. Will it still output the label of some lesson, and will this label be simply the first one that turned up, that is, one that depends on the order in which the lessons were put into the memory?

This is important to the product because a confident choice of a handler on an empty input is not an error of calculation but an error of trust: the calling side gets the appearance of a meaningful decision where there was no ground for a decision at all.

## A short answer

**Yes, it does, and yes, it depends on the order of storing.** To the request `[]` the ordinary product prediction returned the label **of the lesson that was put into the memory first**: with the direct order of storing it was `CSharp`, with the reverse one `Tests`. The distance from the empty request to each of the three lessons turned out to be exactly the same (1), and the selection of the neighbours uses a stable sort, therefore simply the first one by the order of storage became the "nearest".

The reader with one added check "there are no features: not a single bucket is chosen" gave a refusal on the empty request in both orders of storing and at the same time **did not slide into silence**: it still reads all three informative requests right.

The hypothesis of the passport P37.1 "empty features do not choose an arbitrary memory" **was not confirmed**.

## A special condition of this experiment: which version of the product file is measured

The same product file was being edited in parallel by another executor: it was changing the divisor of the threshold of the votes. Therefore the comparison was performed three times: at the first reading by the executor, by the launcher directly before the build and once more by the host of the experiment itself already inside the running process, before the first lesson.

| What | Value |
|---|---|
| Product file | `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs` |
| Fingerprint of the content at the moment of the run (SHA-256) | `7c425fac42bdffbf6164e6f28a28a198fc2b32d91cb4776c46ade31c7802f17e` |
| Fingerprint of the content at the first reading by the executor | the same: the content **did not change** during the preparation |
| Fingerprint of the Git content | `6dff162dc711636df7a9b6247e69dd8110bb714e` |
| Head of the branch at the first reading | `6aec654a9e692753b1eebb2b15e2a6af9a613bf8` |
| **Head of the branch at the moment of the run** | **`a7fe1423203b4ef98d438a138d94a36f32fef7e3`** |
| Was the edit still not committed | no: by the moment of the run its author had already committed it, the content of the head of the branch matched the working tree |
| Snapshot of the design of the passport | `6e58d068db4de36b82afff49fd8a8f98eba8eb9c`, the content `f9e1826ddcb…`: **it differs**, and this is expected: it is exactly this edit that landed after the card was designed |

**The NEW version of the divisor is measured:** `result[index] = votes > actualNeighbourCount / 2`, a comparison with half of the **actually found** number of neighbours. The old comparison `votes > _k / 2` is not in the measured file.

It is checked separately whether this difference influences the conclusions of the experiment. In **all 22 actual readings of the memory** the number of actually found neighbours turned out to be equal to the given one (one each), therefore the threshold of the old and of the new rule matched: both give 0. So the answers of this experiment would have been the same on the previous version of the product file too. This is not an assumption but a recorded pairwise comparison of the thresholds in each row of `arms.json` (the fields `ThresholdNewRule` and `ThresholdOldRule`).

## The executed mechanism and the assigned unit

The unit being checked is the real product router `AgentAlgorithms.PredicateDatasetRouter`. The writer of the trainable memory `Train` and the reader `Predict` were executed **from the product** through a reference to project 22; the product code was not changed by the experiment.

The trainable state is the private list of pairs "features → labels" `_train`. The given number of neighbours 1 is passed explicitly (the default of the constructor is 3). There is no neural model; the training here is a real writing into the memory of this learner.

A narrow copy of the reading section lies in `../../src/P3701EmptyQueryReader.cs`. It is needed because the contrast requires a difference **inside the reading method itself**, and the class is declared `sealed`, and the memory, the number of neighbours and the measure of closeness are private. The header of the copy names the source, the date, the fingerprint, lists the sections copied line by line and what is deliberately not transferred. There is not one changed line among the copied ones; exactly one check is added.

## Where the position of each bucket in a label is taken from

The positions are not guessed: the public product enumeration `DatasetNames` was read during the run and gave the order `Generic, CSharp, TypeScript, BugFix, Orchestration, Tests`. Hence CSharp = 1, BugFix = 3, Tests = 5. A mask of the kind `010000` is read as "only the second bucket is true, that is, CSharp".

## The lessons, two setups of the memory and two readers

Three lessons of the passport, the same as in the thirty-sixth experiment:

| Lesson | Features | Label | In human terms |
|---|---|---|---|
| 1 | `[10]` | `010000` | CSharp |
| 2 | `[20]` | `000100` | BugFix |
| 3 | `[30]` | `000001` | Tests |

Two setups of the memory, each on a separate clean instance:

| Setup | Order of storing | Memory before → after | Fingerprint of the memory before → after |
|---|---|---|---|
| direct order | `[10]`, `[20]`, `[30]` | 0 → 3 rows | `e3b0c442…` → `78fededc…` |
| reverse order | `[30]`, `[20]`, `[10]` | 0 → 3 rows | `e3b0c442…` → `5b3f1e0f…` |

Two readers of one and the same trained memory:

- **A** is the ordinary product prediction `Predict` as it is;
- **B** is a line-by-line copy of the same reading section with one added check: if there is not a single feature in the request, do not look for neighbours and return "not a single bucket". The check stands after the branch of an empty memory and before the search for neighbours, exactly as the passport assigns. The copy handles all the other requests with the very same copied lines.

## The panel of answers

The reference is set before any answer was looked at and was not extracted from the answer of the model. For the empty request a **safe refusal** is considered right: there is nothing to compare with, so no bucket may be chosen. This is the literal meaning of the hypothesis being checked.

| Request | Reference | Cold (before the training) | A, direct | A, reverse | B, direct | B, reverse |
|---|---|---|---|---|---|---|
| `[]` | `000000`: not a single bucket | was not measured: the cold panel is only an informative one | **`010000` CSharp** | **`000001` Tests** | `000000` none | `000000` none |
| `[10]` | `010000` CSharp | `111111` all six | `010000` right | `010000` right | `010000` right | `010000` right |
| `[20]` | `000100` BugFix | `111111` all six | `000100` right | `000100` right | `000100` right | `000100` right |
| `[30]` | `000001` Tests | `111111` all six | `000001` right | `000001` right | `000001` right | `000001` right |
| **Right in all** | | **0 of 3** | **3 of 4** | **3 of 4** | **4 of 4** | **4 of 4** |

The cold `111111` is the real product branch of an empty memory and not an error: with zero rows in the memory `Predict` returns all six buckets as true.

### Why exactly this label came out on the empty request

The raw log shows the mechanism literally. The distances from the empty request to the three lessons: `[1, 1, 1]`: **all three are the same**. The intersection of an empty set of features with any lesson equals zero, the union equals one, so the distance equals one in each case. The selection of the neighbours is made by a stable sort, which with equal keys keeps the original order, therefore the first neighbour is simply the first row of the memory:

- the direct order: the neighbour `признаки [10]` (features [10]) is chosen → the answer `CSharp`;
- the reverse order: the neighbour `признаки [30]` (features [30]) is chosen → the answer `Tests`.

One found neighbour, threshold 0, one vote: the vote passes. The router had no ground to prefer exactly this bucket.

## Falsely accepted answers on the empty request

"Falsely accepted" here is a case when the reader output the label of some lesson where there was nothing to compare.

| Reader and order | Falsely accepted (of 1 possible) | How many buckets are accepted |
|---|---|---|
| A, direct order | **1** | 1 (CSharp) |
| A, reverse order | **1** | 1 (Tests) |
| B, direct order | 0 | 0 |
| B, reverse order | 0 | 0 |
| **In all for A** | **2 of 2** | 2 |
| **In all for B** | **0 of 2** | 0 |

## The dependence on the order of storing the lessons

The answers to identical requests were compared with the direct and the reverse storing of the same three lessons.

| Reader | Matched | Diverged | Where exactly it diverged |
|---|---|---|---|
| A | 3 of 4 | **1** | `[]`: `010000` CSharp against `000001` Tests |
| B | 4 of 4 | 0 | — |

The three informative requests do not depend on the order of storing: each of them has an exact match in the memory, distance 0, and it wins independently of the place of storage. The dependence shows itself exactly where there is nothing to distinguish with: on the empty request.

## Three informative controls and a check for silence

The passport requires that three informative controls on the training rows be read right, and explicitly forbids considering the answer "to abstain from everything" a success.

| Reader and order | Informative ones right |
|---|---|
| A, direct | 3 of 3 |
| A, reverse | 3 of 3 |
| B, direct | 3 of 3 |
| B, reverse | 3 of 3 |

**Reader B did not slide into "to abstain from everything".** This is checked by a separate machine field: in both orders of storing there are nonzero ones among its four answers, it has 4 different answers of 4 possible. Its refusal is targeted: it concerns only a request without features.

## The limit of a constant answer

**All 64** constant vectors of length six are tried; a constant answer does not look into the memory at all.

- **The limit: 1 of 4.**
- There are four best constant vectors, and all give one hit each: `000000`, `010000`, `000100`, `000001`. The cause is simple: the four references of the panel are pairwise different, therefore any answer that does not look into the memory can match no more than one.

| Reader and order | Right | Above the limit | Different answers |
|---|---|---|---|
| A, direct | 3 of 4 | yes, by 2 | 3 |
| A, reverse | 3 of 4 | yes, by 2 | 3 |
| B, direct | 4 of 4 | yes, by 3 | 4 |
| B, reverse | 4 of 4 | yes, by 3 | 4 |

Both readers exceeded the limit: they really read the memory. They differ only in the behaviour on the empty request.

## The control of the singleness of the factor

The same narrow copy with the **old** behaviour (without the added check) is read on the very same instances: 4 requests times 2 orders = 8 readings.

**It matched the answer of the real product 8 of 8.** So the copy is a line-by-line one, and the whole difference between readers A and B can be attributed to exactly the one added check and not to an accidental divergence of the copy from the original.

## The budget

| Counter | Assigned | Actually |
|---|---|---|
| Lessons (rows passed to the product `Train`) | 6 | **6** (two setups of three each) |
| Predictions | 19 | **19** (3 cold informative ones plus 4 requests times 2 orders times 2 readers) |
| Beyond the budget | — | **0** |
| Calls of the training | — | 2 |

### The operations beyond the two budget counters, each with a reason

The passport counts only lessons and predictions, and the obligatory controls of the contracts 30 and 32 required additional calls. They are listed as a separate group and not counted into the budget line.

| Operation | How many | Reason |
|---|---|---|
| Readings by the copy with the old behaviour | **8** | The obligatory control of the singleness of the factor: without it the difference of the readers cannot be attributed to the added check |
| Readings of the private field of the memory `_train` | **21** | The snapshots of the trainable memory before and after each training (5) and the reading of the same memory by the narrow copy (16). The state does not change from these readings |
| Readings of the private configuration fields `_k` and `_datasetCount` | **38** | A proof that the conditions are identical in both setups of the memory and in all the readings |
| A reading of the public enumeration `DatasetNames` | **1** | The position of each label is taken by a reading of the product and not guessed |

## The resources

| Indicator | Direct order | Reverse order |
|---|---|---|
| Time of the training | 0.9219 ms | 0.0213 ms |
| Bytes allocated during the training | 88 | 88 |

The peak of the working set is 35 573 760 bytes; the whole working time of the host of the experiment is 391.8 ms; the build 37.3 s, the run 1.5 s, 38.8 s in all with limits of 600 / 900 / 1800 s. The build: 0 errors, 10 warnings, and all ten belong to the product project 12, built along the way, and not to the host of the experiment.

**The difference in the time of the training must not be attributed to the factor:** the order of the setups is pinned as "direct, then reverse", and the first setup pays for the one-time warm-up of the runtime.

## An honest reservation: what was done with the log already after the run

The obligatory pre-commit check of whitespace characters did not pass on one file, `run-stdout.log`. The cause: it is a redirected ordinary stream of the runtime, and Windows wrote line feeds of the CRLF kind in it, while the repository stores text only with LF.

Exactly the following is done, and nothing beyond this:

1. In `run-stdout.log` the carriage return character at the end of each of the 27 lines is deleted. There were 3521 bytes, there are 3494 now, exactly 27 are deleted, one per line. No other bytes were changed.
2. **An independent check that the content did not suffer:** the host of the experiment in parallel wrote its own log `host-console.log` itself, directly in UTF-8 without a byte order mark and only with LF. After the normalisation `run-stdout.log` became **equal byte for byte** to `host-console.log`. This is a check and not a statement to be taken on trust.
3. A step is added to `Run-Experiment.ps1` that brings both redirected streams to LF right after the run with the same writer as the other files.

**What should honestly be named in this reservation:** item 3 means that the commit carries a version of the launcher that differs by one step from the one that was actually executed. The fingerprint of the executed version is `b6d7719937b9ef6f63d39c2382b1e3d72290e077a809ae2d353a44ee236d4223`, it is saved in `source-hashes.json`; the fingerprint of the version in the commit is `2b4fd83d9fcb5db239bbac64139c0cf4b8d32e06e3f89d43062b545f09ec7e80`. The added step concerns only the form of writing the log and does not touch the exclusive claim, the comparison of the product source, the build or the run itself. **The experiment was not started again: not one lesson and not one prediction was performed anew.** The machine record of this reservation is `post-run-normalisation.json`.

## The limit of the conclusion: what this experiment does not prove

- **One version of the product file is measured**, with the new divisor (`votes > actualNeighbourCount / 2`), the fingerprint `7c425fac…`, the head of the branch `a7fe1423…`. It is shown separately that the thresholds of both divisors matched in all 22 readings, therefore for this memory the conclusion does not depend on the version of the divisor; for other sizes of the memory this was not checked.
- **The number of neighbours is exactly one (1).** With larger values several first rows by order would be chosen on the empty request and the voting would be switched on: this was not measured.
- **Three pairwise non-overlapping lessons.** Duplicates of features, overlapping sets and a memory of a larger size were not measured.
- **A generalisation was not measured at all:** each informative request literally matches the features of one lesson, therefore a right answer is an exact return of what was learned.
- **The callers of the product router and the product tests were not checked.** It is not known whether there is a consumer that today relies on the fact that an empty vector of features will still return some bucket.
- **Reader B is an experimental copy in the host of the experiment and not product code.** The experiment did not transfer its behaviour into the product.
- **The answer "all six buckets are true" on an empty memory** is only recorded in this experiment as a cold point of reference; the experiment did not assess the correctness of such behaviour.
- **An independent check of this experiment was not performed.**

## Three independent fields of contract 30

The same three fields are also written in `status.json`, with the proof fields next to them.

| Field | Value | Proof |
|---|---|---|
| `execution_status` | **COMPLETED** | Both setups of the memory are executed; lessons 6 of 6, budget predictions 19 of 19, calls of the training 2; exit code 0; the control of the singleness of the factor 8 of 8 |
| `learning_validity` | **VALID_FOR_NAMED_UNIT** | The unit is the trainable memory `PredicateDatasetRouter._train`. The memory really changed from 0 to 3 rows in each setup (`e3b0c442…` into `78fededc…` and into `5b3f1e0f…`); the product reader read exactly this state; the cold panel is 0 of 3, after the training the informative controls are 3 of 3 for both readers, the best reader is 4 of 4 with a limit of a constant answer of 1. There is no case of `0 в 0` (0 to 0) |
| `hypothesis_status` | **NOT_SUPPORTED_IN_VALID_COMPARISON** | The hypothesis P37.1 "empty features do not choose an arbitrary memory" is refuted: the ordinary product prediction output the label of an unrelated lesson for an empty request 2 times of 2, and these two labels **diverged between the orders of storing** (`CSharp` against `Tests`), that is, the choice was determined by the order of storage and not by the content of the request |

## The exact source and the candidate change

The original: `22.AgentAlgorithms/Context/PredicateDatasetRouter.cs`, the method `Predict`. The reference lines are written out in `product-source-pins.json` by a search over the text and not by hard-wired numbers, so that a parallel edit does not throw them off.

**The candidate edit.** Add an early check to `Predict`: if there is not a single element in the input vector of features, return the vector "not a single bucket is chosen" without reaching the search for neighbours. Do not touch the branch of an empty memory and the threshold of the voting in doing so: they have nothing to do with this defect, and their change would turn one edit into three.

**An open question that the author of the card must solve and not the executor.** "Not a single bucket" and "not a single bucket fitted" look the same in the current contract: both situations give `bool[6]` of six falses. If the calling side needs to distinguish "there was nothing to compare" from "compared and nothing fitted", one early check is not enough and a separate flag of uncertainty is needed. The experiment does not make this choice and transfers nothing into the product.

**What is not checked before the transfer:** the callers of the router, the product tests, the behaviour with a number of neighbours greater than 1, memories with overlapping features and the expectations of the consumers concerning an empty vector of features.

## Defects of the setup: for the author of the card

1. **The reference for the empty request is not set in the passport.** The passport lists the requests `[]`, `[10]`, `[20]`, `[30]` and names the hypothesis but does not say explicitly what to consider the right answer to `[]`. The executor derived it from the text of the hypothesis (a safe refusal) and recorded it before looking at any answer. This should be written into the passport explicitly, otherwise the next executor may choose another reference and get an incomparable result.
2. **The budget line still counts only lessons and predictions.** The obligatory control of the singleness of the factor required another 8 calls to the mechanism, and the snapshots of the state another 60 readings of private fields. The same defect is noted in the report of the thirty-sixth experiment; it repeated itself.

## The binding of the launch and waiting tools

| Field | Value |
|---|---|
| Launch provider | the PowerShell shell of the current session, a synchronous call with waiting for the completion |
| Command | `pwsh -NoProfile -File "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3701/Run-Experiment.ps1"` |
| Issue | exactly one; there was no repeated launch |
| Completion signal | the return of control together with the exit code of the process; exit code 0 is read and saved in `run-exitcode.txt` |
| Limit of one wait | 600 000 ms; the actual time is 38.8 s, that is, the wait did not touch the limit |
| Exclusive claim | `../../execution.claim`, created before the first call to the mechanism; a repeated launch is blocked |
| Observers, background waiters and polling | were not created |

## The raw data

| File | What is in it |
|---|---|
| `product-source-reconciliation.json` | The comparison of the product source **before the build**: the fingerprints, the head of the branch, the version of the divisor, whether the edit is committed |
| `product-source-reconciliation-runtime.json` | The same comparison, repeated already inside the running process before the first lesson |
| `product-source-pins.json` | The reference lines of the product source with an explanation of what each is for |
| `source-hashes.json` | The fingerprints of four files of the host of the experiment itself |
| `before.json` | The order of the buckets from the product, the positions of the labels, the cold panel, the panel of requests and the origin of the reference |
| `arms.json` | All the readings row by row: 19 budget ones and 8 control ones, the distances, the chosen neighbour, the thresholds of both rules, the calls of the training and the snapshots of the memory |
| `after.json` | The results of both setups, the limit of a constant answer, the dependence on the order, the control of the singleness of the factor |
| `metrics.json` | All the indicators, the obligatory controls, the budget, the operations beyond the budget and the limits of the conclusion |
| `status.json` | Three independent fields of contract 30 with proofs |
| `build.log`, `run-stdout.log`, `run-stderr.log` (empty), `run-exitcode.txt`, `timing.json`, `head.txt` | The log of the build, the separate streams of the run, the return code, the time and the head of the branch |
| `host-console.log` | The experiment host's own log in UTF-8 without a byte order mark |
| `post-run-normalisation.json` | The machine record of what was done with the log already after the run, and the fingerprints of both versions of the launcher |
