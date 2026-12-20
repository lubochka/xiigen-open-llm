# The hundredth experiment: "exactly K candidates" is reached at the price of a full unreachability of a part of the vocabulary

The domain (the subject topic of the training): a programming language, the sign of the result
of an integer difference in C#.
The task, the profile of the check: by the prompt `C# result sign: 9-4 =` give one sign,
"plus" or "minus".
The mechanism that was changed: the selection of exactly K candidates before the random choice
of the next token.
The executor: Opus 5 (the internal name of the model `claude-opus-5`), the default mode of
the session, without an override.
The checker: **was not performed**. This experiment had no independent
checker; it is recorded honestly, it is not closed by a self-check.

execution_status: **COMPLETED**.
learning_validity: **VALID_FOR_NAMED_UNIT**. The trainable unit is four tensors
of trainable adapters of rank 4 (896 numeric values) at the projections of the query and
of the value of the only layer. The raw evidence "before/after": `before.json`
(the reading before the training and the control of read-only), `after.json` (two independent
signs).
hypothesis_status: **SUPPORTED_FOR_NAMED_METRIC**, the scope is narrow: only
the control vectors and the analytical oracle of the reachability of the numbers. In the raw data
the value is written longer (`SUPPORTED_FOR_NAMED_METRIC_ON_CONTROLS_ONLY`);
read it as "confirmed by the named indicator, the scope is the control
vectors". **In the real trained weights there turned out to be no equal weights at the boundary,
therefore the influence of the factor on the subject answer is not proved.**

The sources: the passport of the hundredth experiment in the card `cards/P100-topk-ties.md` (section
`P100-PRIMARY-01`), the contract of execution `34-P-experiment-execution-contract.md`,
the hundredth row of the single index `cards/00-execution-index.md`. The raw data:
`before.json`, `arms.json`, `after.json`, `metrics.json`, `status.json`, the inventories
of the fingerprints `source-manifest.json` and `source-manifest-after.json`, the prediction
`prediction.md`, the log of the build `build-1.stdout.log`, the exit code `exit.json`,
the receipt of the handing over of the report `report-delivery.json`.

## What was changed

One factor: the selection of candidates by the number, the file `09.Inference/Sampler.cs`.

- **Arm A, as in the product now:** the threshold is taken as the smallest of the K
  largest weights (lines 65–66), the comparison is non-strict (line 72:
  `logits.Data[i] >= threshold`). With equal weights at the boundary **more than
  K** candidates survive.
- **Arm B, the edit being checked:** a sorting by descending weight, with equal ones by the
  ascending number of the token, exactly the first K are taken, then a renormalisation. The copy is
  in `src/StrictTopK.cs`.
- **The arm "mending"** appeared after the analysis of what was found in B: exactly K
  candidates, but the free places among the equal ones at the boundary are **drawn by lot by
  the seed** and not given to the smaller numbers.

The lesson is written into the trainable adapters, the real product
generator reads them. The training step is `04.TrainingLoop/Trainer.cs`, lines 67–159: the forward
pass (135), the loss by the next token (136), the backward pass (143), the clipping
of the gradient norm (144), the step of the updater of the weights (146). The moments of the updater are transferred
from step 400 (`04.TrainingLoop/Optimizers/AdamW.cs`, lines 234–289). The product
code did not change: the inventory of 43 files before the first build and after the run matched
line by line.

## What it was checked on

The common trained start `_shared-learned-starts/h64-rms-row/v1`: the weights with the fingerprint
`8721dd57…`, the moments of the updater at step 400 (4 records), the state of randomness,
the material of the training. The model: vocabulary 256, window 64, hidden size 64, one layer, 4
query heads, 2 heads of key and value, 176 in the feed-forward layer.

The training rows (retention): `C# result sign: 9-4 =` → "plus",
`C# result sign: 4-9 =` → "minus". The examination ones (generalisation, the model did not
see them): `C# result sign: 8-3 =` → "plus", `C# result sign: 3-8 =` → "minus".
The reference is the literal sign of an ordinary integer difference, it is not passed
into the generation.

The training: four real steps in the order "9-4", "4-9", "9-4", "4-9", the learning
rate is a constant 0.001, the weight of a row 1. **The step of the updater grew from 400 to 404.**

The reading: the own detailed mode of the generation, one new token, temperature 0,
the sign of the end of the answer "none". The consumer: the own generation with the first
decision, temperature 1, two candidates, the cut-off by the sum of the probabilities
is switched off, the common seed is 20261027.

The budget: 20 forward passes of the model and 24 accesses to the sampler were planned,
actually exactly 20 and exactly 24. Beyond the budget there are 14 accesses to the sampler: 2
product greedy ones on the references, 4 for the calibration of the copy, 8 for the mending arm and
the drawing of lots of the oracle. Not one makes a forward pass of the model; they are listed
separately and are not included in the main result.

### The measurer is checked on references BEFORE it was trusted

Done before the first access to the model; at a mismatch of any reference the experiment
stopped with a nonzero exit code.

| Reference | Expected | Obtained |
|---|---|---|
| Four equal weights, K=2 | A leaves 4, B leaves 2 | A 4 (numbers 0,1,2,3), B 2 (numbers 0,1) |
| Different weights `[4,3,2,1]`, K=2 | both leave 2 | both 2, the probabilities 0.7311 and 0.2689 are identical byte for byte |
| An equality at the very boundary `[5,3,3,1]`, K=2 | A 3, B 2 | A 3, B 2 |
| One candidate with four equal ones | A 4, B 1 | A 4, B 1 |
| More requested than the vocabulary | both 4 | both 4 |
| The answer "plus" against the reference "plus" | right | right |
| The answer "plus-plus" against the reference "plus" | **NOT right** | not right; a check by a search for a piece of text would say "right" |
| The answer " plus" with a space | **NOT right** | not right; a check by a search for a piece of text would say "right" |
| Parse of the training rows by the vocabulary | a match with the material in all 22 numbers | matched on both rows; 43 is "plus", 45 is "minus" |

The check by a search for a piece of text would have been wrong **on 2 references of 5**: the same
trap in which the ninety-ninth experiment accepted "already" instead of "ready".
Therefore the correctness is counted by a comparison of the **whole single token**.

## What came out

Next to each number of the correctness are the threshold of degeneration and the result of the trivial
rule; they are also written as fields in `metrics.json`.

| Indicator, unit and area | A before | A after | B before | B after | Threshold of degeneration and the trivial rule | Change and meaning |
|---|---:|---:|---:|---:|---|---|
| Subject accuracy of the panel, right of 4 (greedy reading) | 2 | 2 | not measured | not measured | 2 of 4; "always plus" gives 2 | Without changes. **The indicator is degenerate** |
| Retention, right of 2 training rows | 1 | 1 | not measured | not measured | 1 of 2 | Without changes: "9-4" is right both before and after; "4-9" is wrong both before and after |
| Generalisation, right of 2 examination ones | 1 | 1 | not measured | not measured | 1 of 2 | Without changes: both rows gave one token "minus" |
| Loss on "9-4", steps 1 and 3 | — | 1.146562 → 1.142293 | — | — | — | A decrease by 0.004269: **a measured improvement of the training goal** |
| Loss on "4-9", steps 2 and 4 | — | 1.209005 → 1.203877 | — | — | — | A decrease by 0.005128: a measured improvement of the training goal |
| Support with four equal weights, K=2 | not measured | 4 | not measured | 2 | — | The factor works: exactly K against "more than K" |
| Support with different weights, K=2 | not measured | 2 | not measured | 2 | — | The lawful case is not broken, the probabilities are equal byte for byte |
| Support on the real panel, candidates | not measured | 2, 2, 2, 2 | not measured | 2, 2, 2, 2 | — | **There are no equal weights at the boundary in any row** |
| Reachability of the numbers among equal ones, of 8 (70 sets) | — | 8 | — | **6** | — | In B the numbers 6 and 7 **are not admitted even once** out of 35 possibilities each |
| Detection of equal weights, rows of 4 | — | 0 | — | 0 | 4 of 4; a detector that always answers "there are no equal ones" gives 4 | **The indicator is degenerate, and this was declared before the run** |
| Fingerprint of the trainable weights | — | changed by the training | — | — | — | The reading (12 operations) did not change it even once |
| Step of the updater of the weights | 400 | 404 | — | — | — | The reading left 400, the training gave 404 |

The cost of the real training transition: four steps took 83.97 ms and 10 959 864
allocated bytes. The peak of the working set of the process is 51 888 128 bytes, in all
55 404 312 bytes were allocated, the whole run took 2.50 s. The layers of the model: 1 in all, 4 trainable tensors.
The levels of the architectural hierarchy are **not applicable**: the trainable unit is a neural one,
the levels were not touched by this experiment.

The cost of the sampling by the arms: A 4.886 ms and 62 264 bytes over four accesses, B
0.3785 ms and 68 056 bytes. **The executor does not declare the difference in time a gain of
arm B:** arm A was executed first and paid for the first compilation: this is
the order of starting and not a property of the factor. It is more honest to look at the allocations, and they
are against B: plus 5 792 bytes over four accesses because of the sorting and the set.

### The actual answers and the references

| Row | Prompt | Reference | Before the training | After the training | Two best candidates after |
|---|---|---|---|---|---|
| Training 1 | `C# result sign: 9-4 =` | plus | plus (right) | plus (right) | "plus" 5.6812 and "minus" 3.7908 |
| Training 2 | `C# result sign: 4-9 =` | minus | plus (wrong) | plus (wrong) | "plus" 4.5932 and "minus" 4.4211 |
| Examination 1 | `C# result sign: 8-3 =` | plus | minus (wrong) | minus (wrong) | "minus" 4.1535 and byte 182 3.9940 |
| Examination 2 | `C# result sign: 3-8 =` | minus | minus (right) | minus (right) | "minus" 4.2220 and byte 182 4.0641 |

An unpredicted observation: on the examination rows the second admissible
candidate is not "plus" but **byte 182**, a part of a multi-byte
sequence that by itself does not form a readable character. At
temperature 1 and with two candidates the real consumer outputs on these prompts
a fragment of a byte in approximately 47% of the cases; "plus" on examination 1 stands only fourth.

## The analysis of the miss down to the mechanism

Of the 15 predictions written before the build: 13 were confirmed completely, 1
was confirmed weakly, 1 is a miss.

The weak one: the structural connection "the number of B equals the integer part of half of the number of A"
is checked by exactly one common draw and agreed only in one branch of four
possible ones.

**The miss is prediction 6, and it is more useful than the hits.** It was written: "with any
permutation of the numbers of the tokens B always leaves the two smallest numbers of the equal ones,
that is, the share 'each equal candidate is admitted at least once' is 2 of 4 = 0.5 in B".
The mechanics is guessed, the number is not, and the reality turned out to be **worse**
than predicted.

Actually on 70 sets of four equal candidates among eight numbers:
arm A has exactly 35 of 35 for each number; arm B **35, 35, 30, 22, 13, 5,
0, 0**.

The mechanism: the number i is admitted by arm B if and only if among those equal
to it no more than K−1 = 1 number smaller than i is chosen. For the number 7 this is never
possible: it is the largest, so all three neighbours are always smaller than it. For the number 6
two numbers greater than six would be needed, and only seven is greater than six. Hence
exactly zeros. This is checked **by a second independent way**, an analytical enumeration
of the combinations, without an access to the code of the experiment: the calculation gave the same `35, 35, 30, 22, 13, 5,
0, 0`, the match is complete.

**Why this is more valuable than a hit:** the "bias by the number" about which the card
warned is in fact not a bias of the probabilities but a **structural
unreachability**. Two numbers of the vocabulary out of eight **cannot be chosen at all**,
however many times the random value is drawn. In the byte codec of this start the
large numbers are the high bytes of UTF-8, that is, everything that is not Latin script:
Russian, Hebrew, any multi-byte characters. The edit "exactly K" with a resolution of
an equality by the number of the token **systematically throws exactly
them out of the draw**. Had the executor stopped at its "0.5", it would have reported a moderate bias and would
not have seen a hard exclusion.

## The correction of what was found and a repeated measurement from two sides

Found: arm B gives exactly K, but at the price of a structural unreachability of a part
of the vocabulary. The mending: exactly K, and the free places among the equal ones at the boundary
are drawn by lot by the seed.

**The side "catches what is needed":** the mending leaves exactly K candidates in all
the checked cases: four equal weights (2), an equality at the very boundary (2),
one candidate with four equal ones (1), a request larger than the vocabulary (4). The reachability
of the numbers is restored: **8 of 8**, the admissions are 21, 15, 18, 18, 17, 18, 17, 16 with
an expected average of 17.5.

**The side "does not break the lawful", byte by byte:** on all four real rows
of the panel, where there are no equal weights at the boundary, the mending gives a support of 2, the probabilities
match arm A byte for byte, and the chosen token with the same seed matches that of
A. The same is true of arm B: the probabilities are equal to arm A byte for byte on all four
rows. The edit concerns exactly the cases of equality and nothing more.

## The gains and the deteriorations

**The gains actually measured.**
- The training goal improved: the loss decreased on both training rows (0.004269 and
  0.005128) over four real updates.
- The factor is localised and shown: "exactly K" against "more than K" is reproduced on
  the control vectors.
- The measurer of the reliability is corrected in advance: a comparison of the whole token catches
  "plus-plus" and " plus", where a search for a piece of text is wrong.
- The mending arm reaches "exactly K" without a structural unreachability and
  byte for byte does not change the lawful cases.

**The deteriorations and the prices, next to it.**
- **The subject accuracy did not grow anywhere:** 2 of 4 before and 2 of 4 after; not one
  answer of the panel changed.
- **All four indicators of correctness are degenerate:** the trivial rule gives
  just as much.
- Arm B allocates more memory (plus 5 792 bytes over four accesses).
- Arm B makes two numbers of the vocabulary unreachable: this is a measured number and not
  an apprehension.
- The mending arm requires randomness where there was none: the selection of candidates
  stops being a pure function of the weights.

## What is NOT proved by this

- It is not proved that "exactly K" is better or worse for the subject quality: no equal
  weights were found in the real trained weights (0 rows of 4), the factor did not influence
  the subject answer.
- **It is not proved that arm B works in the real product consumer.**
  The substitution of the sampler is closed: `09.Inference/TextGenerator.cs`, line 11 declares
  only the assembly of the tests a friend, the constructor with a substitution (lines 58–62)
  is marked `internal`. Arm A went through the real generator, arm B by a **literal
  copy** of the sequence of the calls. The copy is calibrated against the product:
  the logits are equal byte for byte on 4 rows of 4, the copy of arm A reproduced the choice
  of the product 4 of 4. This is a copy, even if a checked one. The closedness is established
  by a reading of the code, no attempt of a compilation with a substitution was made.
- A generalisation is not proved: four steps at a rate of 0.001 did not change a single
  answer.
- It is not proved that the mending gives a uniformity and not only an absence
  of an exclusion: the distribution 21…15 is measured by one sequence
  of drawing lots, there was no statistical check of the uniformity.
- The cause of the difference in time between the arms is not proved: one run, four
  accesses per arm, the first compilation in arm A.
- Nothing was checked about the product tests, the build of the whole solution and
  the publication: by instruction the baseline checks of the product were not performed.

The separation of honesty: **"was not executed"** (a real zero): 0 updates over the whole
reading; the product consumer in arm B was not executed at all. **"Not
measured"** (there is no number): the behaviour of arms A and B before the training, the uniformity
of the mending, an independent check by another executor.

## The limit of the conclusion and the candidates of a change

The decision belongs to the owner of the project; the main code does not change automatically.

1. **`09.Inference/Sampler.cs`, the mask by the number of candidates (lines 59–75).**
   Leave the present behaviour as the default: it does not exclude numbers. If
   a strict "exactly K" is needed, the resolution of an equality by the number of the token must
   not be taken: the proposed edit is to pass into the mask the same `Random` that already
   comes into the sampling (`Sample`, line 20), and to draw lots with it for the places among the equal ones.
   The proof of the need is `35, 35, 30, 22, 13, 5, 0, 0` against `21, 15, 18,
   18, 17, 18, 17, 16`.
2. **`09.Inference/TextGenerator.cs`, line 11 and the constructor of lines 58–62.**
   Now no experiment can lead an alternative sampler through the real
   consumer. The candidate: open the substitution of the sampler by an explicit setting of the consumer
   or add the hosts of the experiments to the friend assemblies. This is a change
   of the measurability and not of the behaviour of the product.
3. **The common trained start `_shared-learned-starts/h64-rms-row/v1`.** In it lies
   a *description* of the vocabulary (`tokenizer.json` with the fields of the codec) and not a loadable
   artefact. The loadable one had to be taken by the same byte codec (the fingerprint
   `6b7179cc…`) and checked by its behaviour on the material (22 numbers on both training
   rows). The candidate: keep a loadable artefact next to the start as well.
4. **The examination prompts give a fragment of a byte as the second candidate.** This is a separate
   subject gap, not the factor of this experiment; the candidate is a separate experiment about the admission
   of unfinished multi-byte sequences.

## The inventory of the fingerprints and the reading of the agent files

The inventory of the fingerprints: **43 files** (29 product ones, 8 of the common start, 6 own ones),
taken before the first build and again after the run, **divergences 0**. Beyond
the promised twenty-four the following are added to the inventory and named at once: the separator
of the vocabulary, the cache of keys and values, the schedule of the learning rate, the parameter and the module
of the tensor base.

Git was not called by a single command. The published head `2d9f58cea93`
is recorded as the owner's mark. The fingerprint of the generator (`0438819a…`) matched the inventory
of the eighty-ninth experiment: the generator has not changed since then; the fingerprint of the
word-piece vocabulary (`6cb6cc3e…`) has changed since then, and this is an ongoing transfer, while the bytes
of the experiment are fixed by the inventory.

All 15 files of the result are written with a line feed **without a carriage return**:
this is checked by a direct count of byte thirteen: it equals zero in each file.

The reading of the agent files, in numbers and by a criterion: the project instructions are read
entirely (4374 lines of 4374); "the check of generated code" entirely (860 of
860); "the readability of the output" entirely (1014 of 1014); the vocabulary of human
communication entirely (47 of 47); "the behaviour of the architect" 15 lines of 1968
(the stretch pinned by the card); "the start of a planning session" 22 of 2373;
"the review of a plan" 29 of 4274; the agent rules 110 lines of 8706 plus all 65
headings of the operational index. **Five skills are not read entirely:** together
they are 616 kilobytes and do not fit into the window along with the work; 1987 lines of
10 536 are read, that is, 18.9%, by the named criterion.

**A separate finding about the rules themselves.** The executor searched three large
skills for rules about the threshold of degeneration and the trivial rule: **zero matches**.
So this demand comes from the architect and the contract of execution and not from
the skills, and it should be pinned in the skills.

## The personal check of the architect

The numbers are accepted by the raw files and not by the packet of the executor.

`status.json`: the run is completed, the trainable unit is named, real updates
**4**, forward passes 20, accesses to the sampler 24 plus 14 beyond the budget,
**rows with an equality of weights at the boundary in the real weights: 0**, warnings
zero.

`metrics.json`: all **four** indicators of correctness carry the fields
`degeneracy_threshold`, `trivial_rule`, `trivial_rule_result` and
`metric_degenerate`, and in all four the sign of degeneracy equals **true**:
the subject accuracy 0.5 with a threshold of 0.5, the generalisation 0.5 with 0.5, the retention 0.5 with
0.5, the detection of equalities 0 with a threshold of 1. The trivial rule is named in text in
each case.

`id_bias`: arm A has 35 for all eight numbers; arm B **35, 35, 30, 22,
13, 5, 0, 0** with six admitted numbers of eight; the mending 21, 15, 18, 18,
17, 18, 17, 16 with eight admitted ones. This is the measured structural
unreachability and its removal.

I note separately what makes this experiment honest. The executor **checked its
measurer on nine references before trusting it**, and showed that
a check by a search for a piece of text would have been wrong on two of five: the same trap
in which the previous experiment stumbled. It **named all four** of its
indicators of correctness degenerate, and one of them in advance. It **refused to declare the difference
in time between the arms a gain**, because the first arm paid for the first
compilation, and proposed to look at the allocations, which are against its own edit. It
**said directly that arm B did not go through the real consumer**, because
the substitution of the sampler is closed by `internal`, and called this a copy, even if one
calibrated byte for byte. And it **analysed the miss down to the mechanism and checked it by
a second independent way**, an analytical enumeration of the combinations, having got the same
numbers: exactly this turned a "moderate bias" into a **structural
unreachability**, in which two numbers of the vocabulary cannot be chosen at all, and
in the byte codec this is everything that is not Latin script.

The report is written down by the architect: the writing of report files is forbidden to the executor
by the platform; the content is the executor's, the check of the numbers is mine.
