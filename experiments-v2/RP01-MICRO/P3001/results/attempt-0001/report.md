# The trained mixture coefficient did not change a single answer: 4 of 4 in both arms, and exact arithmetic proved that on this panel it could not have changed an answer

Domain (the subject topic of the training): orchestration, the choice of the next action in a sequence of work with C# code. A check profile is not assigned by the passport; the topic is taken from the section of the card "The mechanism and the common control" and is refined by the set CODE-SEQUENCE (SEQ-CODE, the section "Real transitions with the boundaries of files and projects" in the file of sets).
Executor: Claude Opus 5 (`claude-opus-5`), the default session model, without switching.
Checker: the check was not performed. A separate independent checker was not assigned; a self-check is not an independent check.
execution_status: **COMPLETED**. Both arms went through the assigned chain to the end, exit code 0, refused rows of the panel 0, repeats of the run 0, the readings in the budget are exactly 26 of 26.
learning_validity: **VALID_FOR_NAMED_UNIT**, but with a division into two training parts, and this division is essential.
- Part 1 is **the common fit of the corpus** (the lexical index of episodes): before the fit there is no trained state at all (0 episodes, 0 words in the index), on eight cold readings not one candidate is returned (`NO_CANDIDATES`, right ones 0 of 8); after the fit there are 6 episodes, 12 words, the exam 4 of 4 and the control on the training rows 12 of 12. The behaviour is acquired, this is not 0 → 0.
- Part 2 is **the tuning of the mixture coefficient**, that is, exactly the part for the sake of which this experiment is assigned. The state really changed (0.5 → 0.1) and the ordinary consumer reads exactly it, but **there is no acquired change of the answer on a single row**.
The raw data before and after: [cold state](before.json), [the fit of the corpus and the tuning of the coefficient](arms.json), [the learned state of the index](states/corpus-fit.json), [the panels after the training](after.json).
hypothesis_status: **NOT_SUPPORTED_IN_VALID_COMPARISON**. The hypothesis "a trained mixture coefficient is better than the constant 0.5" was not confirmed on this panel: 4 of 4 against 4 of 4, 0 rows acquired, 0 rows lost. At the same time, the comparison is valid: both arms worked on one corpus, one set of features computed in advance and one panel, only the coefficient differed.
Sources: the passport is the block "The current experiment P30-PRIMARY-01" at the start of the card "A trained mixture coefficient instead of a fixed one" (`docs/plans/replanning-possible-diffs/experimets/cards/P30-learned-fusion-alpha.md`), the subcase P30.1; the execution contract (`.../34-P-experiment-execution-contract.md`); the set CODE-SEQUENCE (`.../35-P-fixture-packs.md`); the launch and waiting tools (`.../31-tool-discovery-and-wait.md`); the command is `pwsh -NoProfile -File .../P3001/Run-Experiment.ps1`. Nearby: [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [fingerprints of the files of the experiment](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the reference lines of the source code](product-source-pins.json), [time](timing.json), [the run log](run.log), [the build log](build.log). The fingerprint of the repository at the moment of the run is `7d0817d469`.

## The hypothesis

The mechanism adds up the score of a candidate from two components: a lexical one (the match of the words of the request and of the text of the episode, the BM25 measure) and a semantic one (the match of the labels of action families, the Jaccard measure over the product reduction of words `FamilyCollapser.CollapsedTags`). The mixture coefficient decides whose share is larger: `оценка = коэффициент × словесная + (1 − коэффициент) × смысловая` (score = coefficient × lexical + (1 − coefficient) × semantic).

One statement was checked: **a coefficient tuned on the tuning requests gives a better answer than the hard-coded middle value 0.5.**

## What was changed

The only factor is **where the mixture coefficient is taken from**. The corpus, the set of features, the panel, the measure, the order of the episodes and the way of reading the answer are literally the same in both arms.

| Arm | Coefficient before | Coefficient after | Training of the coefficient |
|---|---:|---:|---|
| A, the control one, deliberately frozen | 0.5 | 0.5 | not performed |
| B, the trainable one | 0.5 | **0.1** | tuning on two tuning requests, 18 readings |

The initial value 0.5 of arm B is not my decision: it is the initial value of the transferred tuning code itself (line 121 of the original, `double bestAlpha = 0.5;`). That is, **before the training arm B literally matches arm A**, and this gives a clean "before/after" for the second training part.

## What in this experiment is of the product and what is copied

| Link | Where it lives | How it takes part |
|---|---|---|
| Normalization of words | `12.SemanticCompiler/Compression/SemanticNormalizer.cs` | **executed from the product directly**, there is no copy |
| Reduction of words to action families | `12.SemanticCompiler/Compression/FamilyCollapser.cs` on top of `SemanticTokenizerPipeline.cs` | **executed from the product directly**, there is no copy |
| Lexical search over the episodes | `35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs` | copied line by line into `src/Bm25EpisodeMatcherCopy.cs` |
| Mixing and tuning of the coefficient | `35.ExperimentsV2/Experiments/E34HybridMatcher.cs`, the private methods `FusedRank` (lines 80–113), `TuneAlpha` (lines 115–134), `JaccardSim` (lines 136–142) | copied line by line into `src/HybridFusionCopy.cs` |

The copies were needed for two reasons, and both are named honestly. The first: the factor being compared lies **inside private methods**, the mechanism has no public way to set the mixture coefficient from outside. The second: the passport requires **one common set of features computed in advance** for both arms, and the original recomputes the features at every call.

The copy has exactly three differences, and not one touches the computation: the namespace of the experiment, the suffix `Copy` in the class name and the full name of the product normalization instead of an assembly-level alias. The cut of `FusedRank` into "the preparation of the features" and "the mixing" is made exactly at the line where the preparation ends; the cut is lawful because not one line of the preparation reads the coefficient. **This is not left to reasoning:** in the run both forms, the cut one and the line-by-line one, were executed on all four exam rows with both coefficients and matched **bit for bit 8 of 8** ([after.json](after.json), the section `equivalence_factored_vs_verbatim`).

The comparison with the design snapshot named by the passport (`6e58d068db`): all **5 of 5** files used matched it byte for byte, divergences 0 ([comparison](source-snapshot-compare.json)).

## What it was checked on

Twelve neighbouring transitions from the four training files of the set became episodes "the project and the current predicate → which predicate goes next". The local codec of the set: 0 is a null check (`nullcheck`), 1 is a return (`return`), 2 is a read (`load`), 3 is a write (`save`), 4 is a call (`call`), 5 is a wait (`await`).

| File | Project | Sequence | Transitions |
|---|---|---|---|
| f1 | A | 0,1,0,1 | 0→1, 1→0, 0→1 |
| f2 | A | 2,3,2,3 | 2→3, 3→2, 2→3 |
| f3 | B | 0,3,0,3 | 0→3, 3→0, 0→3 |
| f4 | B | 4,5,4,5 | 4→5, 5→4, 4→5 |

The text of an episode is three words: the project, the designation of the file, the current predicate. The designations of the files are made of letters (`alpha`, `bravo`, `charlie`, `delta`), because the product normalization cuts the text at everything that is not a letter, and the digits of `f1` would simply have disappeared (line 16 of the normalization file).

- **Tuning requests (2 rows), only they take part in the tuning of the coefficient:** `projecta echo nullcheck` → a return is expected; `projecta foxtrot load` → a write is expected. The designations of the files `echo` and `foxtrot` did not occur in the training.
- **The exam (4 rows), it does not take part in the tuning:** `projecta golf nullcheck` → return; `projecta hotel load` → write; `projectb india nullcheck` → write; `projectb juliet call` → wait. These are exactly the four reference requests of the set with the files `t1…t4`, which were not in the training.
- **The control on the training rows (12 rows):** the same twelve texts as in the corpus, letter by letter.
- **The refusal probe (1 row):** `projectc kilo unknownpredicate`: neither the project, nor the file, nor the predicate was in the training.

The ceiling of a constant answer: on the exam one and the same answer gives not more than **2 of 4** (the references are return, write, write, wait); on the training rows not more than **4 of 12**.

### The budget

| Kind of reading | Assigned by the passport | Actually |
|---|---:|---:|
| Fit of the corpus on 12 transitions | 1 | 1 |
| Tuning readings (9 values × 2 requests) | 18 | 18 |
| Exam readings (4 rows × 2 arms) | 8 | 8 |
| **In all within the budget** | **26** | **26** |

**Above the named number four groups of readings and one group of pure arithmetic were performed; all are listed separately** ([metrics.json](metrics.json), the field `over_budget_operations`). Not one of them changes the data, the factor or the number of trainings.

| What is above the budget | How many | Why this is mandatory |
|---|---:|---|
| Cold readings before the fit of the corpus (4 rows × 2 coefficients) | 8 | Without them an acquired skill cannot be distinguished from the outcome 0 → 0 |
| Control on the training rows (12 rows × 2 arms) | 24 | The set names the panel "4 exam requests + 12 controls on the training rows", the passport requires the right controls on the training rows to be recorded separately |
| Refusal probe (1 row × 2 arms) | 2 | The passport requires refusals to be recorded separately |
| Comparison of the cut form of the computation with the line-by-line one (4 rows × 2 arms) | 8 | The passport requires one common set of features computed in advance; the equality of such a form to the original one is proven by a measurement and not by a reasoning |
| **Readings above the budget in all** | **42** | |
| Computations of the mixing **without an access to the corpus** (three controls of independence × 9 coefficients) | 27 | The passport requires it to be shown by a number that with equal components the result does not depend on the coefficient; this is arithmetic on features already read |
## What was really trained

This learner has no neural layers and no optimizer, there are 0 neural updates, and this is not "there was no training" but a different kind of trainable unit.

**Part 1 is the lexical index of episodes.** The fit on 12 transitions created 6 episodes and 12 words; the learned quantities are the frequency of every word over the episodes, the length of the text of every episode and the mean length. This is what is really learned ([states/corpus-fit.json](states/corpus-fit.json)):

```
episode text lengths:    nullcheck 6   return 6   load 3   save 12   call 3   await 6
mean episode length:     6
words in the index:      12
```

**Part 2 is the mixture coefficient.** Nine values of the series were checked on two tuning requests. The values actually visited are recorded with full precision:

```
value:      0.1  0.2  0.30000000000000004  0.4  0.5  0.6  0.7  0.7999999999999999  0.8999999999999999
hits:        2    2    2                    2    2    2    2    2                   2
```

The reference is never put into the answer: the answer always comes from the mixing of two computed components, and the reference takes part only in counting the answers already received.

## What came out

### 1. The summary table

| Indicator, unit and scope | A before | A after | B before | B after | Change and meaning |
|---|---:|---:|---:|---:|---|
| Episodes in the learned index | 0 | 6 | 0 | 6 | the common fit of the corpus took place |
| Mixture coefficient | 0.5 | 0.5 | 0.5 | **0.1** | the state of arm B changed |
| Right on the exam, of 4 | 0 | **4** | 0 | **4** | **there is no difference between the arms: 0** |
| Distinct answers on the exam (the ceiling of a constant answer is 2 of 4) | — | 3 | — | 3 | the ceiling is exceeded by 2 in both arms |
| Right on the training rows, of 12 | 0 | 12 | 0 | 12 | an exact return of what is learned, see below |
| Distinct answers on the training rows (the ceiling is 4 of 12) | — | 6 | — | 6 | the ceiling is exceeded by 8 in both arms |
| Ties for the first place on the panels | — | 0 | — | 0 | the order in which the lessons are recorded did not decide the outcome |
| Rows acquired by arm B over arm A | — | — | — | **0** | |
| Rows lost by arm B against arm A | — | — | — | **0** | |
| Right refusals of 1 probe | — | **0** | — | **0** | the mechanism never refuses |

The columns "A before" and "B before" are one and the same cold state before the fit of the corpus: not one candidate is returned with either coefficient, 0 right of 8 readings.

### 2. Why the arms matched: this is not a coincidence but a proven property of the panel

The most important result of the experiment. On every exam row the reference episode wins **by both components at once**, and with a margin ([after.json](after.json), the section `alpha_sensitivity_closed_form`):

| Row of the exam | Reference | Lexical of the reference | Best lexical of a rival | Semantic of the reference | Best semantic of a rival |
|---|---|---:|---:|---:|---:|
| `projecta golf nullcheck` | return | 1.000 | 0.757 (write) | 0.500 | 0.200 |
| `projecta hotel load` | write | 1.000 | 0.295 (return) | 0.500 | 0.200 |
| `projectb india nullcheck` | write | 1.000 | 0.925 (return) | 0.500 | 0.200 |
| `projectb juliet call` | wait | 1.000 | 0.201 (call) | 0.500 | 0.200 |

When one candidate is better by both components, it stays first at **any** mixing: the score is linear in the coefficient, and a point where the winner changes simply does not exist. This is computed exactly and not by enumeration: for every pair "the reference against a rival" the equation of equal scores is solved, and **not one root inside the segment from 0 to 1 was found on any of the 4 rows**.

Hence a direct and unpleasant conclusion: **the assigned panel is not able to distinguish the arms in principle.** The result "4 of 4 against 4 of 4" does not mean that a trained coefficient is useless in general; it means that on this set the two components agree about the winner, and there is nothing to choose between them.

### 3. The coefficient 0.1 was chosen not by the data but by the tie rule

All nine values of the series gave **exactly 2 hits of 2 each** on the tuning requests. The comparison in the transferred code is strict (`if (hits > bestHits)`, line 131), therefore at a full equality the first value of the series stays, 0.1. The full series of nine values with the same tie rule would give the same 0.1 ([arms.json](arms.json), the field `full_grid_best_alpha_with_same_tie_rule`).

That is, the number 0.1, which the mechanism gives out as "the tuned coefficient", carries **no information about the data** in this run. The caller cannot tell such a case from a real tuning: only the number goes out.

### 4. The controls of independence from the coefficient: a requirement of the passport, fulfilled by a number

The passport requires it to be shown that with equal components the result does not depend on the coefficient. This is checked on real numbers: the real vector of the lexical component of the request `projecta golf nullcheck` was taken and put into **both** components, then the computation was run over all nine values of the series.

| Control | The largest deviation of the score over nine coefficients | Distinct arrangements | Conclusion |
|---|---:|---:|---|
| The components are equal | **1.11 × 10⁻¹⁶** | 1 | the score does not depend on the coefficient: the deviation is the last digit of a floating-point number and not a meaningful difference |
| The semantic component is set to zero | 0.800 | 1 | the scores are scaled by the coefficient, but **the order does not change**, the answer is the same |
| The lexical component is set to zero | 0.400 | 1 | the same thing from the other side |

The difference between the first row and the two others is meaningful: with equal components **the number itself** does not change, and with a zero component the number changes but **the order** does not. In neither case does the answer depend on the coefficient.

### 5. Refusal: the mechanism cannot say "I do not know"

The request `projectc kilo unknownpredicate` has not a single common word and not a single common label with the corpus. Measured, both arms, 2 probes of 2:

```
candidates returned:   3
first place:           return (RETURN)
score of first place:  0 (exactly zero)
all scores:            zero
refusal flag:          absent
```

This is a real observed construction of the code. The lexical search returned an empty list, the maximum was replaced by 1 (line 89 of the original), and the semantic component was filled with zeros anyway for **all six** episodes (line 101). As a result the sorting received six zeros, and the first place went to the episode "return" simply because it was the first to appear in the training list: the descending sorting is stable (line 110). The caller receives a confident-looking answer without a single sign that there is no answer.

### 6. The control on the training rows is an exact return and not a generalization

12 of 12 in both arms. An honest analysis: the texts of the control rows match the texts of the corpus **letter by letter**, therefore the Jaccard measure on its own row equals 1.0, and the lexical score is maximal too. This is a return of what is learned, and it is not a generalization. Its value is in something else: it proves that the fit of the corpus really wrote the state and that the choice of the coefficient did not spoil it.

### 7. Expenses

| Quantity | Arm A | Arm B | Difference B − A |
|---|---:|---:|---:|
| Common fit of the corpus, ms | 8.0485 (common) | 8.0485 (common) | 0 |
| Common fit of the corpus, bytes | 17 656 (common) | 17 656 (common) | 0 |
| Tuning of the coefficient, ms | not performed | 5.4994 | **+5.4994** |
| Tuning of the coefficient, bytes | not performed | 14 104 | **+14 104** |
| Exam panel, ms | 5.0755 | 0.1009 | the first in order is 50 times more expensive |
| Exam panel, bytes | 12 232 | 12 168 | −64 (−0.5 %) |
| Panel of the training rows, ms | 0.1477 | 0.1142 | −0.0335 |
| Panel of the training rows, bytes | 36 136 | 35 888 | −248 (−0.7 %) |

**The cost of the real training transition: A = only the common fit of the corpus (8.0485 ms, 17 656 bytes); B = the same fit plus the tuning of the coefficient (+5.4994 ms, +14 104 bytes); B − A = +5.4994 ms and +14 104 bytes with a zero change of the answer.** This is the only clean difference of expenses in the experiment, and it is not in favour of arm B.

The order is always A, then B; the first arm in order carries the one-time preparation of the runtime, therefore the difference in time of the exam panels (50 times) is **not declared to be caused by the factor**. The difference in allocated bytes is small and is also not cleaned of the first call.

The processor time of the whole process is 796.875 ms, the accumulated peak of the working set 43 466 752 bytes. The build 47.4913414 s, the run 2.2120431 s, 49.7033845 s in all with the limits 600 / 900 / 1800 s. The build: 0 errors, 10 warnings; all 10 come from the product project 12 (`RS1034`, "prefer IsKind") and existed before this experiment; there are no warnings in the host of the experiment.

The shape of the model: there are no neural layers, this is not applicable; what is trained is a lexical index and one number. The levels of the architecture: **not one** level of a trainable unit, a flow, an orchestrator or a learning machine is involved: the mechanism under study lives in the project of experiments 35 outside this hierarchy.

### 8. The actual values of the series of coefficients: an observation without declaring a defect

The series is built by accumulating the step 0.1 in a floating-point number (line 123 of the original), therefore the actual values are `0.30000000000000004`, `0.7999999999999999`, `0.8999999999999999` instead of 0.3, 0.8 and 0.9. The deviation does not exceed 1.1 × 10⁻¹⁶ and does not influence the arrangement of this panel at all.

It is important to say exactly: **all nine values of the series were visited, there are no gaps**, and this is not a defect here. The last value got into the series because the accumulation took it 1.1 × 10⁻¹⁶ **below** the bound 0.9, and not because the condition of the loop guarantees this. This is a fragile property, but a true one in the given run, and I call it an observation and not a found breakage.
## The gains and the deteriorations

The useful measured improvements:

1. **An acquired behaviour from the common fit of the corpus: 0 right of 8 cold readings against 4 of 4 on the exam and 12 of 12 on the training rows.** Before the fit the mechanism does not return a single candidate.
2. **The ceiling of a constant answer is exceeded in both arms:** on the exam 4 of 4 with a ceiling of 2 and three distinct answers; on the training rows 12 of 12 with a ceiling of 4 and six distinct answers.
3. **The independence from the coefficient with equal components is proven by a number:** a deviation of 1.11 × 10⁻¹⁶ over nine values, one and the same arrangement. This is a direct requirement of the passport, and it is closed by a measurement.
4. **The independence of the arrangement when either of the two components is zero is proven by a number.**
5. **The equality of the cut form of the computation to the original one is proven: 8 of 8 bit for bit.** The requirement "one common set of features computed in advance" is fulfilled without a change of the meaning of the mechanism.
6. **There is not a single tie for the first place on either panel**: not one answer was decided by the order in which the lessons are recorded (unlike the refusal probe, where it is exactly this order that decided).

The deteriorations and unpleasant facts next to it:

1. **There is no gain from the trained coefficient: 4 of 4 against 4 of 4, 0 rows acquired, 0 rows lost.** The hypothesis was not confirmed on this panel.
2. **The training of the coefficient cost +5.4994 ms and +14 104 bytes for a zero change of the answer.** On the axis of expenses this is a pure deterioration.
3. **The panel is not able to distinguish the arms in principle**, and this is proven by exact arithmetic and not by an observation: 4 rows of 4 without a point where the winner changes on the whole segment from 0 to 1. The experiment measured not "the trained coefficient is useless" but "on this set it cannot be checked".
4. **The chosen value 0.1 carries no information about the data:** all nine values of the series gave the same 2 hits of 2, and the number was decided by the tie rule.
5. **The mechanism never once refused to answer:** 2 probes of 2 returned 3 candidates each with a score of exactly 0 and a confident-looking first place.
6. **12 of 12 on the training rows is an exact return of what is learned, not a generalization.** The texts match the corpus letter by letter.
7. **The narrow limit of the panel (the main limitation of the setup):** the tuning and exam rows repeat the structural keys of the training ones, only the designations of the files change. This is **a calibration on new designations of files and not a proof of a transfer to new patterns of sequences.** I do not soften this wording: there is not a single really new pair "project + current predicate" in the exam.
8. **The difference in time of the exam panels (50 times) says nothing about the factor**: it is the one-time preparation of the runtime in the first arm in order.

## The limit of the conclusion and the candidate of a change

**What the measurement proves.** On the assigned set of twelve transitions the common fit of the corpus moves the mechanism from the state "there are no candidates at all" (0 episodes, 0 right of 8 cold readings) into a state where the exam is taken 4 of 4 with the ceiling of a constant answer 2 and the training rows are returned 12 of 12 with a ceiling of 4. At the same time, the trained mixture coefficient did **not change a single answer**, and this is not an accident of the panel but its proven property: on all four exam rows the reference wins by both components at once, a point where the winner changes does not exist inside the segment from 0 to 1. The controls of independence from the coefficient required by the passport are closed by a number. The cut form of the computation is provably equal to the original one, all 5 files used matched the design snapshot.

**What the measurement does not prove and did not measure.** It does not prove that a trained mixture coefficient is useless: the assigned panel cannot distinguish it, and this is a limitation of the setup and not a result about the mechanism. It says nothing about a transfer to new patterns of sequences: only the designations of the files were new in the tuning and exam rows. Not measured were: the behaviour with a number of episodes other than six; the dependence on the order of supplying the files beyond the recorded tie in the refusal probe; the behaviour of the lexical part on natural language, because the vocabulary of the experiment is artificial and every word occurs exactly in its own role; confidence limits: a panel of 4 exam rows is too small for them.

**A separate honest limit regarding the product.** This experiment did **not find** an error in the working computation: both formulas compute what is written, and both arms answer right. Three checkable properties of the present code are found and the price of a future error is measured. The main code is not changed automatically; these are candidates for the decision of Luba.

1. **The tuning of the coefficient cannot say "there were not enough tuning data".** `35.ExperimentsV2/Experiments/E34HybridMatcher.cs`, the method `TuneAlpha`, lines 121–133. The initial count of hits equals 0 (line 122), and the comparison is strict (line 131). Two consequences. The first: as soon as any value of the series gives at least one hit, the initial 0.5 becomes unreachable, that is, the documented default value is returned **only** when no value got a single hit. The second: at a full equality of all the values the first one, 0.1, goes out, and the caller cannot tell it from a real tuning. The measured price: in this run all nine values gave 2 of 2 each, and the issued coefficient 0.1 does not contain a bit of information about the data. The candidate: to return together with the coefficient the number of hits, the size of the tie and the flag "the series is not distinguishable", or at a full equality to leave 0.5 explicitly and not accidentally.

2. **The mechanism never refuses to answer.** The same file, the method `FusedRank`, lines 88–112. At a request without a single common word the lexical search returns an empty list, the maximum is replaced by 1 (line 89), and the loop of the semantic component creates a key for every episode anyway (line 101). The sorting receives six zeros and gives out the first one in the order of recording (line 110). The measured price: 2 probes of 2 in both arms returned 3 candidates, the first place "return", a score of exactly 0, there is no refusal flag. The candidate: to return an empty list or an explicit refusal flag when all the scores equal zero.

3. **An episode with a larger number of training rows is systematically penalized for its length.** `35.ExperimentsV2/Infrastructure/BM25EpisodeMatcher.cs`, lines 26 and 33: the lengths of all the training rows of an episode are added up into one document length, and the BM25 measure penalizes long documents. In this experiment the episode "write" has four training rows and length 12 with a mean of 6, and "read" and "call" have 3 each. The measured price: on the request `projecta golf nullcheck` the episode "write" receives a normalized lexical score of 0.757 against 1.0 for "return" **with the same frequency of both words of the request, equal to 2**; the difference is created only by the length. Here this did not spoil the answer, but the shift is directed against the most frequent episodes, that is, against the most important ones. The candidate: to normalize the length of an episode by the number of its training rows, or to keep the rows as separate documents and take the maximum, as the semantic component already does.

The raw data: [fingerprints of the files of the experiment](source-hashes.json), [the comparison with the design snapshot](source-snapshot-compare.json), [the reference lines of the source code](product-source-pins.json), [cold state](before.json), [the fit of the corpus and the tuning of the coefficient](arms.json), [the learned state of the index](states/corpus-fit.json), [the panels after the training](after.json), [the comparison of the arms](comparison.json), [counters and expenses](metrics.json), [limits of the conclusion](interpretation.json), [final status](status.json), [the build log](build.log), [the run log](run.log), [the console transcript](console-transcript.log), [time](timing.json).

## The binding of the launch and waiting tool

The launch tool was chosen before the command was issued, according to the schema of the available tools of the current environment: a synchronous launch of the PowerShell shell (PowerShell 7.6.7) with a documented limit of 600 000 ms for one call. This limit is sufficient with a margin: the assigned limits of the experiment are 600 s for the build and 900 s for the run, actually 47.5 s and 2.2 s. The command was issued once, there are no repeats; the exit code was read from the same call (`0`). The claim for exclusive execution was created before the first fit of the corpus and before the first reading (`execution.claim`) and was kept.

## Note of 8 November 2026: two lines at the start of this report are cancelled by corrections

Not a single word above is rewritten: the text of the report stays as it was. This note is added to the end so that the reader sees both the former wording and the current one.

**What happened.** The conclusion about the mixing share in this report was recorded next to the observations and not derived from them: the report recognized the comparison as valid and only rejected the hypothesis. But whether the assigned panel was able to distinguish mixing shares at all, the run did not check by a number. A separate evaluator, which reads only the already saved observations and learns nothing, checked this and established: it is not able.

**Where the corrections are recorded.**

- The correction of version v1 is the file [verdict-from-observations-correction-v1.json](verdict-from-observations-correction-v1.json) in this same results folder. It corrected the reading of the verdict from the observations.
- The correction of version v2 is the file [verdict-from-observations-correction-v2.json](verdict-from-observations-correction-v2.json) next to it. It mended the evaluator of the verdict itself (`../../verdict/AlphaPanelEvaluator.cs`), added three controls named by the card of the experiment and measured the verdict anew on the same three saved files of observations.

**Which two lines at the start of the report are cancelled.**

| Line at the start of the report | Former value (historical, it stays in the text above) | What is in force now |
|---|---|---|
| validity of the learning comparison (`learning_validity`) | `VALID_FOR_NAMED_UNIT` without reservations, with the direct phrase "At the same time, the comparison is valid" | the validity applies ONLY to the acquisition of the corpus skill by the named unit; it does not apply to the comparison of mixing shares at all, because the panel is not able to carry out this comparison |
| state of the hypothesis (`hypothesis_status`) | `NOT_SUPPORTED_IN_VALID_COMPARISON` | `OPEN`: the hypothesis is open: it has not been rejected, because there was no valid comparison |

**What is in force now, in three sentences.** The panel of four exam rows is not able to distinguish the mixing share: on every row the winner at share 0 and at share 1 is one and the same with strictly positive advantages, and the mixture is linear in the share, therefore a point where the winner changes does not exist anywhere on the segment of shares. The hypothesis "a trained mixing share is better than a constant one" is therefore open and not rejected: it must not be rejected on a panel that cannot check it. The corpus training is acquired for the named unit, and this is the only acquisition in the experiment: 0 right answers of 8 before the fit of the corpus against 8 of 8 after it; this finding does not replace the comparison of mixing shares and cannot replace it.

**One more clarification from the correction of version v1.** The file of the limits of the conclusion [interpretation.json](interpretation.json) is not a source of the verdict. The verdict is derived only from three files: [before.json](before.json), [after.json](after.json) and [states/corpus-fit.json](states/corpus-fit.json).

**What the corrections did not do.** Not one fit of the corpus, not one new reading, not one repeated run of the experiment. The evaluator only read the already saved observations, and the fingerprints of the three named files matched the ones recorded in the correction of version v1, three of three. The answers of the arms, the lessons, the state of the corpus, the expenses and the former receipts are not touched. The re-measurement by the mended evaluator gave the same verdict as before the mending: the panel is not able to distinguish the mixing share, the hypothesis is open.