# Work board for the external audit of 9 November 2026: checked anew on the current head

Author of the board: the parent architect (Claude Opus 5), 10 November 2026.
Source of the findings: the document sent by the owner
`XIIGEN_Audit_2026-11-09.md` (44 478 bytes, 197 lines, the fingerprint starts with
`0f8fc89165cc3b1c`). The document was prepared by another model and is
**evidential material**, not a work assignment: the task is given by the owner.

**Why this board.** The project rule requires: the findings of an independent audit do not
become finished work by themselves and are not closed by "accounting of the findings". They
must become rows of the product board, where each one names the area, the files
to read, the files to change, the checks, the expected behaviour, the source and the
acceptance condition. Counters of findings are coverage of evidence, not delivery.

## The first thing to know: the audit lags behind the code

| Slice named by the audit | What it is | Relation to the current head |
|---|---|---|
| `54f23d501b5` (9 November) | the main slice of the audit | ancestor of the head, **59 commits** after it |
| `35790cae1d3` (9 November) | "late arrival" for one attempt of an experiment | ancestor of the head, **57 commits** after it |
| `73d8284d277` (9 November) | the slice named in the summary sent | ancestor of the head, **43 commits** after it |

The divergence is named directly: **the summary sent names one slice, while the audit**
**document itself names another one in its table of sources.** I take the document itself
as the truth and check everything against the current head.

The consequence for the work: not a single finding must be taken on trust: some could have been
corrected by these 43–59 commits. Below, each row states **whether I checked**
**it myself today**.

## The board

### A01 ← F01. Exclusive ownership of the run directory

- **Area:** the evidence of an experiment must not be overwritten by a foreign test run.
- **What I checked myself today:** the project already has a common protection mechanism:
  `Tests/ExperimentFixes/ExperimentEvidenceSink.cs` (395 lines). It asks
  the repository whether files inside the assigned directory are tracked, and with
  tracked files it either redirects the writing into a fresh run directory or
  refuses with an exception. When the repository is unavailable, it considers a non-empty directory
  foreign. Therefore **the broad wording of the audit**
  **"the tests again write into the published attempt" is outdated on the current head**, and the summary sent
  admits this itself.
- **What remained a real hole, and this I also checked against the code:**
  1. when the repository RESPONDS and there are zero tracked files, a non-empty
     untracked directory is declared free (lines 255–266), that is,
     two runs can share one directory;
  2. the fresh run directory is built from a timestamp and created by an ordinary
     directory creation (lines 215–218, 289–299): this is not an exclusive
     allocation: nothing fails if the directory already exists;
  3. **the own results path of the test runner itself lies outside this**
     **mechanism entirely.** This is a finding not of the audit but of my shift: in the slice about equal
     votes of neighbours the first red run was overwritten by the green one, and the runner printed
     the overwrite warning verbatim.
- **Files to read:** `Tests/ExperimentFixes/ExperimentEvidenceSink.cs`; the tests
  that declare published attempt directories: `P4801…Tests.cs` (attempt 0003),
  `P4901…Tests.cs` (0003), `P5201…Tests.cs` (0002), `P5801…Tests.cs` (0002),
  `TranslationLateCorrectionAnnotationConsistencyTests.cs` (0001).
- **Files to change:** the common mechanism of directory allocation and its users; the results path
  of the runner is set by the command of the work order, not by code.
- **Checks:** two simultaneous writers to one directory must diverge, or
  the second must refuse BEFORE training; a repeat of a run must not overwrite the results
  file; a refusal of writing must not launch the training anew.
- **Expected behaviour:** one run, one exclusively allocated root.
- **Source:** audit + THIS SHIFT (two independent grounds).
- **Acceptance condition:** turning red on an attempt to write again, proven by
  a mutation, and a fresh results file in a unique directory.

### A02 ← F05. The computed finiteness flag must govern the verdict

- **Area:** the measurer must be able to reject a future unfit attempt.
- **What I checked myself today. The finding is CONFIRMED and alive:** in
  `Tests/ExperimentFixes/P4801WeightingCurriculumCeilingTests.cs` the flag
  `comparisonNumericallyValid` is indeed computed (lines 443–447) and
  serialized as a separate field (line 575), but next to it are written **as literals**
  `learning_validity = "VALID_FOR_NAMED_UNIT"` (563),
  `hypothesis_status = "NOT_SUPPORTED_IN_VALID_COMPARISON"` (564),
  `exit_code = 0` (578) and `problems = пусто` (579; "пусто" = empty). There is no link "flag → verdict":
  a future corrupted attempt will be written as valid with a zero code.
- **Files to change:** the same test file; the product code is not touched.
- **Checks:** corrupt with not-a-number, plus infinity and minus infinity
  in exactly one block of one arm while the second one is intact: all state fields
  must consistently say "the comparison is invalid, the hypothesis is open", and
  the outer run must end with a refusal. The positive control leaves
  both arms finite.
- **Source:** audit, confirmed by me against the code.
- **Acceptance condition:** the negative control turns red without training; no training
  at all is needed for this row.

### A03 ← F08. Two red tests in the saved regression

- **What I checked myself today. The finding is CONFIRMED verbatim:** in
  `artifacts/fbe/R34-FB/attempt-0001/` both results files lie.
  Before the change: total 544, executed 544, passed 542, failed 2.
  After: total 555, executed 555, passed 553, failed 2.
  **The names of both failures match before and after:**
  `TranslationDpoTrainEvaluateRunnerTests.Run_RepositoryOwnedModelCheckpointUnsafeParentsFailBeforeTraining(caseName: "corrupt")`
  and
  `TranslationDpoTrainerBridgeApiBoundaryTests.TrainWithStepMany_HasNoUndocumentedPublicDirectTrainerMutationOverload`.
  So this is "no new failures in this comparison", not a green result.
- **Link to the open question to the owner:** this is exactly the subject of the question about the declared
  baseline "zero failures". In the same directory there is also the file
  `green-after-fix.trx` and a note about pre-existing failures: that is, the carrier
  of the word "green" and the carrier of the two failures live side by side.
- **Checks:** establish the right contract of each of the two tests, separately
  certify the absence of writing after an early failure.
- **Source:** audit + THIS SHIFT (the question to the owner about the baseline).
- **Acceptance condition:** either both tests are mended, or a deferral named by the owner;
  renaming a red packet into a green one is forbidden.

### A04 ← F04. The returned loss and the gradient belong to different functions

- **What I checked myself today. The finding is CONFIRMED and alive:** in
  `35.ExperimentsV2/Core/ProbeNeuralNetwork.cs` line 104 returns
  `-log(max(p, 1e-7))`, a clipped loss, while lines 107–108 compute the
  gradient as `p − y` (`dLogits = probs; dLogits[nextToken] -= 1`), that is,
  the derivative of the UNclipped cross-entropy. In the saturated region
  the finite difference of the clipped loss equals zero, while `p − y` is close to minus
  one: these are different functions.
- **Files to change:** the same file; either reconcile the objective with the gradient, or explicitly
  name the clipped quantity a separate diagnostic.
- **Checks:** a saturated control that turns red when the objective and the gradient
  diverge; zeroing the right gradient for the sake of agreement with the clamp is forbidden.
- **Source:** audit, confirmed by me against the code.

### A05 ← F03. The origin of the rejected answer

- **What I checked myself today. The finding is CONFIRMED and alive, with a refinement:**
  in `27.TranslationDomain/TranslationCorrectionLearningAdapter.cs` there are TWO
  guard comparisons: the rejected against the verified right one (lines
  175–179) and the rejected against the untranslated source (lines 182–186).
  The audit aims at the second one, and its argument holds: a real fallback path can
  legitimately output exactly the untranslated source, and then a legitimate
  corrective lesson is blocked. A refinement that the audit does not have:
  the origin of the check is already mandatory (line 168), but it is free text,
  not a receipt for an answer that was actually output.
- **Checks:** the positive control is a confirmed correction of a real
  echo; the opposite one is the source substituted in place of another output answer.
  A simple removal of the guard without a check of the origin is not enough.
- **Source:** audit, confirmed by me against the code with a refinement.
- **The boundary that the audit named correctly:** the presence of a rejected side in
  the contract does not by itself prove preference training.

### A06 ← F02. The active revision of the target

- **Check status: NOT re-checked by me today.** The named files
  exist: `42.ProjectWikiDomain/PromptFlowGroundingModel.cs` (355 lines),
  `42.ProjectWikiDomain/OrchestrationKnnStore.cs` (84 lines). The logic itself of
  accumulating the features and choosing the pair was not read by me.
- **What the audit claims:** the historical target interferes with the accumulation, and with
  an identical query the choice of the pair is able to return the old body of the answer.
- **What is required before the work order:** read both logics and confirm or
  refute against the code. The audit itself says that it had no full
  run in C#.

### A07 ← F06. The cold score, the limit of a constant answer and the presentation are different quantities

- **Check status: NOT re-checked by me today.**
- **What the audit claims:** in one experiment the limit of a constant answer is written as
  zero, although the best constant answer gives two of four; in the other the limit equals
  one of eight, not zero of eight. It is corrected by a recount and an amendment,
  without repeated training.
- **What is required before the work order:** recount from the saved data.

### A08 ← F07. Self-recording of the result inside a test

- **Check status: NOT confirmed and NOT refuted.** My probe searched for
  the self-recording "two tests passed" by several text patterns and did not find a single
  match in the three named files. This may mean both that the
  wording is different and that the finding is outdated. I consider the probe insufficient and
  do not pass a verdict.
- **What is required before the work order:** find the exact place by the wording of the audit.

## The order in which this goes into work

The audit asks for A01, A02 and A08 first. I take this order with one amendment,
which I must name: A08 is not confirmed by me, therefore the first to go into the work order
is **A02**: it is confirmed by me line by line, limited to one test file,
does not touch the product code and does not require a single training. Second:
**A01**, it has two independent grounds and it decides whether a repeated check can be trusted
at all. Third: **A03**, because it is linked to the open question to the
owner about the baseline. Then A04 and A05 as addressed product edits.
A06, A07 and A08 do not go into the work order until I re-check them myself.

## What this board does not prove

Not a single training, not a single build, not a single test run. Five rows of
eight are re-checked by me by reading the code and the saved results files; three are not
re-checked and are directly marked. The numbers of the audit about the recount of experiments I did not
re-measure: they are not reproduced here as mine. I do not have the ready patches of the audit:
the owner attached only the document itself, while the archive with the patches and
eighteen changed documents was not sent, therefore nothing from it was
applied.

## Addition of the same day: row A06 is re-checked by me and CONFIRMED, and it turned out to be part of a cross-cutting pattern

### A06 (the finding about the active revision of the target): confirmed line by line

Earlier in this board A06 stood as "not re-checked by me". I re-checked it:
**the finding is correct**, and here is the exact place.

In `42.ProjectWikiDomain/OrchestrationKnnStore.cs` the search for the nearest pair
(lines 48–60) selects candidates by the route feature and by the kind of pair:

```
.Where(pair => (mode is null || pair.Mode == mode)
    && (flowRef is null || string.Equals(pair.FlowRef, flowRef, StringComparison.Ordinal)))
...
.OrderByDescending(item => item.Score)
.ThenBy(item => item.Pair.PairId, StringComparer.Ordinal)
.FirstOrDefault();
```

The current revision of the target is not in the selection at all. And with EQUAL proximity the order
is decided by **the spelling of the pair identifier**. So if a new pair corrects exactly
the same visible query as the old one, both have the same proximity, and the old one may
win, simply because its identifier comes earlier in the alphabet. This is exactly
what the audit says, and now it is checked, not taken on trust.

### The cross-cutting pattern that I must name separately

This is the **fourth** case of one and the same defect in this repository during one shift,
and three of the four were found independently of each other:

| Where | How an equal vote or an equal proximity is decided | State |
|---|---|---|
| `12.SemanticCompiler/Prediction/MethodKnn.cs` | first the number of votes, then the smallest distance, and only then the spelling of the label | **corrected and accepted by me today** |
| `12.SemanticCompiler/Prediction/StructuralKnn.cs` (lines 219–222) | by the spelling of the label, the distance does not take part | found by me, went to the owner as question eighteen |
| `12.SemanticCompiler/Prediction/FileActionKnn.cs` (lines 173–176) | the same | likewise |
| `42.ProjectWikiDomain/OrchestrationKnnStore.cs` (lines 57–58) | by the spelling of the pair identifier, the current revision of the target does not take part | found by the audit, confirmed by me now |

The conclusion by meaning: these are not four separate negligences, but **one design**
**pattern**: a tie is resolved by the spelling of a name, not by the similarity to the
query or by the freshness of the lesson. It must be mended in the same way in all four places, and
the slice accepted today gives a ready form of the mending: first a substantive
feature, then an explicit comparison rule without the influence of the environment culture.

The difference in origin matters: the two predictors of structure and of the action on a file
I found along the way, and extending the work queue to them is the owner's decision (question
eighteen). While the pair store came together with the audit that the owner sent
me, therefore it is inside the third point of the task and does not require a separate
decision.

### An observation beyond the finding of the audit, I record it as an observation

In the same file the similarity measure returns one when BOTH word sets are empty
(lines 71–72). That is, an empty query matches a pair with an empty query
perfectly. This is related to the row already recorded in the transfer registry saying that
an empty query must not receive the label of the first lesson. I did not measure this and
do not declare it a defect: I record it so that the observation is not lost.

### What is now with the status of the board

Re-checked by me personally: six findings of eight. Two remain: about the limits of a
constant answer (requires a recount from the saved data) and about the self-recording of the result
inside a test (my probe did not find the text pattern, and I do not pass a verdict).

## Second addition of the same day: row A08 is confirmed, and it and A02 are one root

### A08 (self-recording of the result inside a test): confirmed line by line

Earlier in this board A08 stood as "not confirmed and not refuted": my
first probe searched for the verbatim phrase about "two tests passed" and found nothing.
The probe was wrong: the matter is not in the count of tests. I found it by substance, in two files
that the ongoing mending does not touch:

| File | What is written as a literal inside the test itself |
|---|---|
| `Tests/ExperimentFixes/P5201RejectedAnnotationAddressArmsTests.cs` | `execution_status = "COMPLETED"` (line 528), `exit_code = 0` (538), `problems = пусто` (539; "пусто" = empty) |
| `Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs` | `execution_status = "COMPLETED"` (line 622), `exit_code = 0` (631), `problems = пусто` (632; "пусто" = empty) |

The sense is confirmed: the test declares its run completed with a zero code and without
problems **from inside itself**, that is, knowing neither whether the neighbouring test has finished,
nor whether the class passed. The wording of the audit about "two tests passed" was a
paraphrase, not a quote; the substance of the finding is correct.

### This is one root with A02, and this changes the order of work

A02 (the computed finiteness flag does not govern the verdict) and A08 are not two
different diseases but **one**: the acceptance document of an experiment is written as literals inside the
test instead of being derived from the validator and attached by the outer
runner. In one file this is visible from the validity flag standing
next to the literals, in the two others from the completion and the return code
being written in directly.

The consequence for the work order: the form of the mending that the executor is now doing on the first
file **is transferred to the other two as it is**: one validator decides, its
decision determines all state fields, while the completion and the return code
are attached by the outer runner, not by the test. This will be the next slice for
the audit: the same seam on two files.

### The state of the board after two additions

Re-checked by me personally: **seven findings of eight**. One remains: about the limits of a
constant answer; it requires a recount from the saved data, not a reading of code,
and will go into a work order separately.

There are already two corrected wordings of the audit: about the protection of published evidence (the broad
phrase is outdated, but the hole remained and it has three legs) and about the self-recording of the result (the matter is not in
the count of tests but in the literals of completion and of the return code).

---

## The last finding is re-checked: it is half wrong, and half confirmed more strongly than claimed

The seventh row of the board was the only unchecked one. I re-checked it myself, from the
saved data and by arithmetic. **The finding has two halves, and they have different**
**fates.**

### The first half, about the fifty-second experiment: WRONG

The audit claims that the readings of the fifty-second experiment write the limit of a
constant answer as zero, although two expected answers of four match and the best
constant answer gives two of four.

**The arithmetic of the audit is correct, but the fact is not.** The readings of this experiment already write
the limit as a separate field, and they write exactly **two**, and even name the answer itself:

```
"constant_answer_ceiling_exact": 2,
"constant_answer_ceiling_tense": 2,
"constant_answer_ceiling_answer": "He checked the file"
```

Next to it, as separate fields, stands the cold score. That is, the two quantities in this experiment
are already **separated**: exactly as the audit asks to correct it.

This is not a divergence of slices. I checked the very slice that the audit refers
to: the field stood there with the same value. It was added by a commit of 30 October,
**ten days before the audit**. So this is an error of reading, not an outdated
picture.

Check → result:
- the expected answers of the experiment (four exam rows) → two «He checked the file»,
  two «He checks the file», so the maximum over frequencies equals two;
- live readings → the limit is written as two, the answer is named;
- readings at the slice of the audit → the same, two;
- when the field appeared → 30 October, ten days before the audit.

### The second half, about the fifty-eighth experiment: CONFIRMED, and in the strongest form

Here the finding is correct, and the proof is stronger than that of the audit itself: **the readings**
**by their own explanatory text declare two different quantities to be one.** In the section of the
constant-answer control stands:

```
пояснение = 'холодная панель — предел ответа без всякого обучения'
верных = 0
```

This mixing is named directly in the evidence (the two lines read: explanation = 'cold panel: the limit of the answer without any training', correct = 0). The cold score is how many the untrained
model actually answered correctly (zero). The limit of a constant answer is
how many the best single constant answer would score, that is, the maximum over the
frequencies of the expected answers. These two numbers coincide only by chance.

I recounted the limit from the data itself. The profile of the experiment is English into Russian,
so the expected answers are Russian. Eight exam rows give eight **different**
expected answers («Анна открыла окно» (Anna opened the window), «Анна закрыла дверь» (Anna closed the door),
«Борис открыл дверь» (Boris opened the door), «Борис закрыл окно» (Boris closed the window) and four negative ones).
The maximum over frequencies equals one. So the real limit of a constant answer is **one of eight**, while
zero is written.

### What follows from this for the work, and this is the main thing

The defect is **not a general gap of the project, but a regression**. The right pattern in the project
already exists and works: the fifty-second experiment of 30 October keeps the two
quantities separate and names the best constant answer. The fifty-eighth experiment,
made later, did not inherit the pattern and merged the two quantities into one.

Therefore the work order for the mending is not "invent a separation of the quantities", but **to transfer the already**
**existing pattern** from the fifty-second experiment into the fifty-eighth, with the same
field names and the same comparison rule, and to name the independent denominator.
The historical readings are preserved in this, while the recount is drawn up separately,
as the audit also asks.

### The count of the board after this re-check

Re-checked by me personally: **eight findings of eight**. Confirmed fully:
six, confirmed by half: one (this one), refuted by half: one (this same one). Two wordings of the audit
I corrected by my re-checks: about the common
mechanism of protection of published evidence and about the limit of a constant answer in the
fifty-second experiment. Both corrected wordings I **do not delete** from the board: they
remain as the history of what was claimed.

---

## The first finding is CLOSED: my personal acceptance, with exact mutation sensitivity

Published by commit `5d0d89cb815`, twenty-seven evidence files plus the test
file, the head matched the remote one, the compatibility with the main branch is clean.

### What was broken, in human words

The acceptance document of the experiment on the weights and the limit of the training sequence wrote
its four fields **as literals inside the test itself**: the validity of the training,
the state of the hypothesis, a zero return code and an empty list of problems. Next to it
the flag of the numerical validity of the comparison was computed, and it **did not govern**
these fields. That is, the document that must catch an invalid comparison
declared the comparison valid unconditionally.

### What it became

A single validator appeared. It answers one question, whether the two arms can be compared
at all, and its answer determines all four fields at once. Not-a-number and
any infinity in any block of any arm, as well as a loss that stopped being
a number at any step, equally make the comparison invalid: then the hypothesis
stays open, the return code becomes non-zero, and the list of problems names the
arm, the block and the kind of corruption in human words.

**Infinity entered the predicate with this mending.** In the live code it was not there:
the helper counted infinities separately, while the predicate looked only at the sum of
not-a-numbers. This is exactly what the audit named, and it was confirmed.

### What proves the sensitivity, and this is the main thing

I recounted the mutation runs **myself**, in two independent ways, by the
individual outcomes and by the summary, and the ways agreed in all four runs:

| Run | Outcome | What it proves |
|---|---|---|
| After the mending | 7 of 7 green | the checks pass on the corrected code |
| Return of the four fields to literals | **exactly 4 red** | exactly the four negative controls turn red: not-a-number, plus infinity, minus infinity, a loss that stopped being a number. The positive control and the two former checks pass |
| Disabling the infinity branch | **exactly 2 red** | exactly the two infinity controls turn red, and not a single extra one |
| After the restoration | 7 of 7 green | the mutations are removed, the fingerprint of the file is restored |

This is **exact**, not approximate sensitivity: each mutation turns red
exactly those controls that must catch it, and not a single extra one. The green
check here does not redefine the invariant: it proves it, because the reverse
is proven too.

The published evidence of the experiment did not change a single time: the watcher of
inviolability worked the whole time of the work and gave zero violations.

### A decision made inside this acceptance

The saved patch with the diff blocked the publication of the whole set: the whitespace gate
printed three hundred seventy-four warnings about it. The cause was found from the command log
of the executor: capturing the output through a shell redirection on Windows introduced
carriage returns, which are not in the output of git. After normalizing to line feeds
thirteen warnings remained, and they are **genuine**: twelve context lines
for empty lines of the source consist of exactly one space (such is
the notation of the patch itself), and one line is the header of a hunk whose quote of the signature
of the function ends with a space.

I decided not to version the patch. An edit of these thirteen characters would kill
the verbatim fidelity of the copy. Extending the family of storage rules that already exists
for this evidence directory is the owner's decision about the storage policy, and I do not take it
myself. And the content of the patch is redundant: the same diff is reproduced from the publication commit
by git itself, immutably and bound to the fingerprint. The evidence records the
cause, the numbers of the removed file, a ready reproduction command and the honest
boundary: the match is guaranteed by the content of the change, not byte for byte.

### What this acceptance does NOT prove

Not a single training and not a single measurement of the model quality. The full test suite of the
project was not run: the seven checks of this file were executed. The validator pattern
is **not applied** to the two other files with a literal completion status: this is
separate work, and it follows from the same root.

### What this opens for the other findings

This mending sets a **pattern**, not a single correction. The eighth finding, about
the literal completion status in two other test files, has the same
root: the acceptance document of an experiment is derived as literals inside the test instead of
being derived by the validator. So the work order for it is to transfer this same pattern, and
not to invent a solution. The same with the seventh finding in its confirmed half:
the right pattern of separating the cold score and the limit of a constant answer has existed in the
project since 30 October, and the mending comes down to its transfer.

### The count of the board

Re-checked personally: eight of eight. **Mended and accepted: one.** In work:
zero for the audit (a repair under another slice is going on). Seven remain to be mended, of them
two by transfer of an already existing pattern.

---

## Strengthening of the verdict on the seventh finding: there are TWO right patterns in the project, not one

While working out where to transfer the pattern, I found a **third** place, which the audit did not
name, and it changes the strength of the conclusion.

| Experiment | How it computes the limit of a constant answer | Verdict |
|---|---|---|
| Fifty-second (30 October) | a separate calculation: the candidates are the different expected answers plus the empty one, each is counted by the same comparison rule by which the experiment judges correctness; it writes three separate fields and names the best answer itself | **right** |
| Seventy-first | computes **analytically, without calls of the model**, directly names the constant answer, writes the share of right answers of the constant answerer and even the rule of the conclusion: an arm with the same share is indistinguishable from the constant answerer | **right** |
| Fifty-eighth | writes into the limit field **the same number** as into the cold panel field, with the explanation «холодная панель — предел ответа без всякого обучения» (cold panel: the limit of the answer without any training) | **mixing** |

Analysis of the place of the mixing: in the test file of the fifty-eighth experiment one and the same
value of the observed cold score is substituted twice: once correctly, as the
score of the cold panel, and the second time incorrectly, under the name of the limit of a constant
answer. That is, this is not a missing calculation, but **a substitution of one quantity for another**
**in one line**.

The real limit is computed directly: the exam panel is eight rows, all eight
expected answers are different, so the maximum over frequencies equals one, that is, the
limit is **one of eight**. Zero is written.

**What this changes.** The conclusion "a regression, not a general gap" is strengthened: the right
pattern exists in the project not once, but twice, and in experiments on both
sides of the fifty-eighth in time. So the work order is a transfer, and it now has
**two** references instead of one, not an invention of a solution.

**And one more consequence, which narrows the work.** The acceptance document of the fifty-eighth
experiment is written inside the test file, and right there next to it stand the literal completion
status, the zero return code and the empty list of problems: that is, the eighth
finding lives in **the same file** as the confirmed half of the seventh. So
both are closed by **one** work order: one validator derives the status, the return code and
the list of problems, and next to it a separate calculation of the limit of a constant answer by
the pattern appears. This is exactly the same mending that I have just accepted for the first finding,
applied to another file.

---

## The finding about the clipped loss stopped being theoretical: the limit DID TRIGGER, and here is how many times

The audit named a mismatch: the returned loss is bounded from below, while the gradient
is computed as the difference of the probability and the target, that is, it belongs to another function. I
confirmed this against the code even earlier. Now I checked whether the limit triggers
in practice, and it does trigger.

### The arithmetic of the ceiling

The limit is set like this: the loss equals minus the logarithm of the **greatest** of the
probability of the right answer and one ten-millionth. So the loss physically
cannot exceed minus the logarithm of this fraction:

```
-ln(1e-7) = 16,118096
```

Above this number a record of the loss is impossible **by construction**. That is, this very
value in the readings is a fingerprint of the triggered limit, not a measurement.

### What was found in the saved readings

The exact value `16.118095398` stands in the readings of the forty-eighth experiment (second
attempt), in the arms file:

| Measurement | Value |
|---|---|
| recorded losses in the file | 107 |
| of them exactly at the ceiling | **9** |
| share of steps at the ceiling | **8.4 %** |
| longest continuous chain at the ceiling | **7 steps in a row** |
| smallest recorded loss | 0.001713 |
| largest recorded loss | exactly the ceiling |

For seven steps in a row the training went on with the record "loss 16.118" (that is, the curve
looked flat), while the gradient in these same steps was by absolute value **the largest**
**possible**: the difference of the probability and the target for the right answer is close to minus
one. A person reading such a curve concludes "the training is standing still", whereas
the weights moved most strongly of all.

### Why the mending is NOT to reconcile the gradient with the limited loss

This is the main thing in this entry, and without it the repair would make things worse.

The limited loss in this region has a gradient **equal to zero**: as soon as the
probability falls below the threshold, the function becomes constant. If the gradient is "reconciled"
with it, the training in the hardest region **will stop**. That is, the
gradient applied now is right and useful; it is exactly the **recorded**
quantity that is untrue.

At the same time the protection must not simply be removed either: when the probability becomes zero in
machine precision the logarithm gives infinity, and infinity in the readings is
exactly the corruption that the validator catches, which I accepted for the first finding
a few hours ago. The protection is not there in vain.

### The form of the mending that I assign

1. Record the **unclipped** loss when the probability is positive: it is exactly
   the function whose gradient is applied.
2. Keep the protection, but make it **explicit**: when the probability becomes zero in
   machine precision, record a separate trigger flag, and do not silently
   substitute the number.
3. Add to the acceptance document a **counter of triggerings** of the limit. Zero
   means that the recorded loss exactly equals the optimized one; any other
   number is a warning to the reader of the curve.
4. In the comments of the code say directly: the gradient as the difference of the probability and the target
   belongs to the unclipped function, and the two functions coincide exactly when the
   limit did not trigger.
5. **Do not rewrite** the historical readings of the forty-eighth experiment: instead
   mark that nine steps of one hundred seven are recorded at the ceiling and for them the loss curve
   is not a bona fide signal of the course of training. This is the same order
   as for the seventh finding: the history is preserved, the recount is drawn up separately.

### The area affected

The probe in which this calculation stands is used by **twenty-six** experiment files.
So the unreliability of the loss record concerns not one experiment, but the whole family of
experiments of the second series, and the counter of triggerings is needed by all of them, not only by
the forty-eighth.

### What this entry does NOT prove

That the conclusions of the forty-eighth experiment are wrong: the flat section of the curve does not mean that
the result of the experiment is mistaken; it means that in these nine steps the recorded number
was not a measurement. Not a single training was launched anew, not a single number was
recounted: this is reading of the saved readings and of the code.

---

## The finding about the choice among equals: it has two legs, and the second one is SHARPER than the audit named

The audit named: the choice of the active target is not taken into account, equal candidates are resolved
by order. I re-checked against the live code and found **a second leg, which the audit**
**does not have** and which is more dangerous than the first.

### The first leg: equals are resolved by the spelling of the identifier

In the nearest-pair store the choice is arranged like this: select by the mode and the reference to the
flow, compute the similarity, order by descending similarity, and with equality
**by the ordinal spelling of the pair identifier**, and take the first one.

That is, when two pairs are equally similar, the answer is decided by **what the pair is called**.
Neither freshness, nor the active revision of the target, nor any semantic feature is in
this choice. For a trainable unit this is a hidden deterministic authority over the
answer: exactly what the project rules forbid keeping as the final instance of
the choice.

### The second leg: the similarity of two empty sets equals ONE, and this is reachable

This I found myself, and this is worse.

The similarity is computed like this: if **both** word sets are empty, **1.0** is returned,
that is, a perfect match. If only one is empty, zero.

Next, two facts that make this reachable:

1. **Only a letter or a digit counts as a word.** Therefore an empty word set is given
   not only by an empty string. Checked by a launch on six samples:

   | text | words |
   |---|---|
   | `''` | 0 |
   | `'   '` | 0 |
   | `'???'` | 0 |
   | `'---'` | 0 |
   | `'!!! ...'` | 0 |
   | a tab with a line feed | 0 |

2. **Writing a pair does not check non-emptiness.** The intake of a pair rejects only a repeated
   identifier, and nothing else. There is no check for an empty or wordless text in
   the writing.

Putting it together: a pair with the text `???` **is saved**, then the query `---` gets a
similarity of **one** to it. This is a perfect match, and it **will beat any**
**real candidate** whose similarity is by construction less than one, unless
it matched verbatim.

That is, a wordless query gets a confident answer from a wordless lesson, and
gets it with the highest possible confidence. This is a silent path to a wrong
answer, not a deterioration of quality.

### The form of the mending that I assign

1. **A refusal at both ends, not an edit of the number.** A wordless text is neither a
   query nor a lesson. Writing a pair must reject a text without a single word with
   a named reason, and reading must refuse on a wordless query rather than
   return "the nearest". The mathematical definition of similarity does not need to be
   touched for this: the defect is not in the formula, but in it being applied where
   there is nothing to compare.
2. **Equals stop being resolved by spelling.** Either the choice receives a declared
   semantic feature (the active revision of the target, the freshness of the accepted lesson), or the
   store **refuses to decide** and reports the ambiguity. A refusal is more honest than
   a choice by alphabet.
3. **Negative controls are mandatory**, otherwise the mending is not proven: a pair with
   a wordless text is rejected at writing; a wordless query gets a
   refusal, not an answer with one; with two equally similar pairs the answer does not
   depend on renaming the identifier: this is checked by a permutation of the names.
   The third control is the real check of the first leg.

### What I do NOT claim, and this is important for the honesty of the count

Ordering by the spelling of an identifier occurs in the project **in 314 places**
outside build garbage and tests. **This is NOT the number of defects.** The overwhelming part of
such places simply gives a stable order of a list or an output: for example, the export
of pairs is ordered by identifier, and this is right: the export must be
reproducible.

The defect is only where such ordering **decides the returned answer**, rather than
sorting a list. Which of the 314 places belong to this class is a question of
line-by-line analysis, and it is the work of the executor, not my claim. Calling 314
the number of defects would be an overstatement of exactly the kind that this project
forbids.

### What this record does not prove

I ran neither builds nor tests: the reachability of an empty word set is
proven by a launch of the text parsing on six samples, and the absence of a check at
writing by reading the code of the pair intake. An observed case where a wordless
query really returned an answer with a similarity of one I do not have: the
reachability of the path is proven, not the fact of its passage.

---

## A correction of the markup and the final state of the board

### My markup error, and I correct it

I named the previous section "The finding about the choice among equals", as if it were a new
finding. **This is not a new finding, but a continuation of row A06**: the very one about the
active revision of the target, for which the board already has a confirmation section.

Two sections about one finding without an explicit link are a double live truth,
exactly what I forbid to others. Therefore: the section "The finding about the choice among equals"
is to be read as **an extension of row A06**. It adds to it the second leg (the similarity of
two empty sets equals one, and this is reachable) and the assigned form of the
mending. The former line-by-line confirmation section remains in force; there is no contradiction
between them.

And the second one, a small one: I checked the state of the rows by a search for the words «форма починки» (form of the mending)
and «наряд» (work order), and the search declared rows A03 and A05 undeveloped. This is wrong: both
have both checks and an acceptance condition, written in other words. This is the same
trap about which I have a rule recorded: **a search for a label is a trigger for**
**reading, not a verdict.**

### The final state of the board at the end of this stretch

| Row | About what | Re-checked by me | Form of the mending assigned | State |
|---|---|---|---|---|
| A01 ← F01 | exclusive ownership of the run directory | yes, and **three** legs of the hole were found | yes | open |
| A02 ← F05 | the computed finiteness flag must govern the verdict | yes | yes | **MENDED AND ACCEPTED**, the sensitivity is proven by mutations |
| A03 ← F08 | two red tests in the saved regression | yes, the names of the failures match before and after | checks and an acceptance condition exist | open; rests on the question to the owner about the baseline |
| A04 ← F04 | the returned loss and the gradient belong to different functions | yes, **and the limit did trigger**: 9 steps of 107, 7 in a row | yes, five points | open, the work order is ready |
| A05 ← F03 | the origin of the rejected answer | yes, with a refinement: the origin exists, but it is free text, not a receipt | checks and an acceptance condition exist | open |
| A06 ← F02 | the active revision of the target | yes, **and a second leg was found**: the similarity of two empty ones equals one | yes, three points | open, the work order is ready |
| A07 ← F06 | the cold score and the limit of a constant answer | yes, **a double verdict**: wrong about the fifty-second experiment, confirmed about the fifty-eighth | yes, transfer of the existing pattern | **in work** |
| A08 ← F07 | self-recording of the result inside a test | yes | yes, the same validator pattern | **in work**, in one work order with A07 |

Count: eight rows of eight are re-checked personally. One is mended and accepted. Two are in
work in one work order. Two with ready work orders wait for a free executor. Three
are open.

### What the shift added to these eight rows beyond the audit

1. The hole with the protection of evidence has **three legs**, not one: the broad wording of the audit is
   outdated on the current head, but the results path of the test runner lies outside the
   common mechanism entirely, and one more leg is a foreign overwrite of the readings.
2. The limit of the loss **did trigger in practice**, with numbers.
3. The finding about the active revision of the target has a **second leg**, reachable and
   more dangerous than the first.
4. About the fifty-second experiment the finding about the limit of a constant answer is **wrong**, and
   this is checked on the very slice that the audit refers to.
5. The right pattern of separating the cold score and the limit exists in the project
   **twice**, so the mending is a transfer, not an invention.
6. Two findings, the seventh and the eighth, live in **one file** and are closed by one
   work order.

---

## The seventh and eighth findings are CLOSED by my personal acceptance, and the main thing in them is not the code

Published by commit `afa7e18558e`, twenty-six evidence files plus the test
file, the head matched the remote one, the compatibility with the main branch is clean.

### A scientific amendment that is more important than the mending itself

The real limit of a constant answer equals **one correct of eight**, while
**zero** was written.

| Quantity | Was written | In reality |
|---|---|---|
| cold score (observation) | 0 of 8 | 0 of 8: correct |
| limit of a constant answer (calculation) | 0 of 8: **a foreign number** | **1 of 8** |
| score of the arms on the exam panel | 1 of 8 | 1 of 8 |

With the written limit of zero it came out that one is greater than zero, that is, the arms seemingly
**beat** the constant answer. With the real limit of one the arms give **exactly**
**as much** as the best single constant answer, which does not read the input
at all. So on the exam panel the arms are **indistinguishable** from the constant answer,
and the exam panel **is not** a proof of a training that took
place.

**The conclusion of the experiment does not collapse because of this, and this is checked.** The training is proven by another
control, independent of the panel, which was already in the experiment and did not change: on the
training rows themselves zero of eight before the training and eight of eight after. That is, the
mending does not change the conclusion, but **makes its boundary honest**. To keep silent about this would be
exactly the overstatement against which this whole audit was started.

### What proves the sensitivity

I recounted it myself from the results files, in two independent ways, and the ways
agreed in all five runs:

| Run | Outcome | What it proves |
|---|---|---|
| after the mending | 16 of 16 green | the checks pass on the corrected code |
| return of the cold score into the limit field | **exactly 4 red** | three controls of the limit and the control of the acceptance document turn red; not a single extra one |
| return of the three literals of the acceptance document | **exactly 1 red** | the one that calls the document assembly with an invalid receipt |
| after the restoration | 16 of 16 green | the fingerprint of the file matched byte for byte |

### What the executor did beyond the work order, and this is worth recording

He found **a hole in his own controls before the mutations, not after**: the literals could
be returned directly into the document without touching the validator, and on healthy data the literal
and the output of the validator coincide: that is, the mutation would have passed unnoticed. He separated
the document assembly and added a control that calls it with an invalid
receipt. The second mutation turned red **exactly by this** control.

And he added three checks for each mutation that the mutation really got into the
executed code: otherwise, with a failed build, the run would take the former library, everything
would stay green, and what would be measured is **in**sensitivity.

### The solution was transferred, not invented

The calculation of the limit is from the fifty-second experiment. The rule of the conclusion about indistinguishability is
verbatim from the seventy-first. The validator is from the forty-eighth, accepted by me
a few hours ago. The rule of the correctness of an answer is moved into one place, therefore
the limit, the panel and the training control are measured by **literally one** yardstick, not by two
similar ones. The executor deliberately did not copy the trimming of spaces from the reference:
the rule of this experiment does not trim spaces.

### Inviolability and the limits

Twenty-one fingerprints of historical readings of twenty-one matched, the reconciliation
was done three times, git confirms. The evidence sink redirected the writing, naming the
reason itself, and the ignoring of the target path was checked **by the text of the winning**
**rule**, not by the return code. The product was not touched by a single edit.

What the acceptance does not prove: the correctness of the conclusion of the experiment on the first axis (it was not
re-checked); the absence of other literals of the same root in other experiments
(one file was checked); the full test suite of the project was not run.

### The count of the board

Re-checked personally: eight of eight. **Mended and accepted: three**: the first,
the seventh and the eighth. Open: five, of them two with ready work orders and one rests
on the question to the owner about the baseline of the checks.

---

## The fifth finding: I assign the form of the mending, and it is NOT to remove the guard

This is the last row of the board that did not yet have a form of the mending. I re-checked it
against the current code.

### What stands in the code now

Three conditions in a row in the receiver of the corrective lesson
(`27.TranslationDomain/TranslationCorrectionLearningAdapter.cs`):

| Lines | Condition | Assessment |
|---|---|---|
| 168 | the origin of the check must be **non-empty** | weak: it is free text, and nothing more |
| 174–179 | the rejected side matched the verified right one → refusal | **correct**: there is nothing to correct, and it does not depend on the origin |
| 182–186 | the rejected side matched the untranslated source → refusal | **triggers falsely**, see below |

The origin field itself is declared as "the provenance of the verification in human words"
(lines 71–73) and further substituted into the label of the lesson (line 225). That
is, the only thing that separates a real corrective lesson from an invented one is
**a non-empty line of prose**.

### Why the second guard triggers falsely

A real fallback path of translation can **legitimately output the untranslated**
**source**: this is a known and frequent kind of model failure. And the lesson from such a case is
the most valuable: it is exactly what must be learned.

But the text of the rejected side in this case **literally equals** the source. The guard
looks only at the match of the text and refuses. That is, it blocks the most
valuable legitimate lesson exactly because it cannot tell
"the model really output the source" from "the source was substituted for a missing answer".

**And it will not be able to: the text in the two cases is the same.** The difference is not in the text, but in
the origin. So the guard is built on a feature that does not carry this difference,
and no edit of its condition will fix the matter.

### The form of the mending

1. **The origin becomes a receipt, not prose.** The rejected side
   must rest on a reference to **an actually output answer**: an identifier of a
   run or of a receipt, verifiable, not human words. The prose may
   remain next to it as an explanation, but the decision is not made by it.
2. **The second guard changes its feature, rather than disappearing.** Instead of
   "the rejected equals the source → refusal" it becomes
   "the rejected does not rest on a receipt for an output answer → refusal", **regardless** of whether it equals the source or not.
   Then: the source with a receipt is **admitted** and gives a valuable lesson; the source
   without a receipt is rejected with the same named code; and any other text without
   a receipt is also rejected, which the former guard did not catch at all.
   **A simple removal of the guard is inadmissible**: it would open the road to invented lessons.
3. **The first guard remains as it is.** A match of the rejected with the verified
   right one is "there is nothing to correct", and it does not depend on the origin.
4. **What to do with the lessons already accepted**: I decide it here, because without this the
   mending breaks the existing data. Lessons with a free text of the origin
   **are not deleted and not rewritten**: they get a mark of the origin
   class "free text, former order" and **are excluded from any**
   **claim that requires a receipt**. This is reversible and does not require a decision of the
   owner: not a single row is lost, while the strength of the claims about them is honestly
   lowered.
5. **Controls without which the mending is not proven:**
   - positive: a real echo failure (the model output the source) **with** a
     receipt is admitted and becomes a lesson;
   - negative: the source is substituted **without** a receipt: refusal with a named
     code;
   - negative: the rejected equals the verified right one: refusal, as
     before;
   - negative for a leak: non-empty prose alone **without** a receipt does not admit the
     lesson;
   - mutation: returning the condition to a match of the text must turn red on the
     positive control: otherwise the checks do not guard exactly this mending.

### What I do not claim

An observed case where a legitimate lesson was blocked by this guard I do not
have: the reachability of the path is proven by the code and by the known kind of model failure, not
the fact of its passage. How many already accepted lessons carry a free text of
the origin I did not count: this is the work of the executor, and the number will go into the evidence of the
mending.

---

## The third finding: it is CORRECT by its evidence, but OUTDATED: both tests were mended on the same day, and the question to the owner is withdrawn

This was the only row of the board that rested on a decision of the owner: whether to rewrite
the declared baseline "zero failures". **No decision is required: the question**
**is closed by a measurement.** Here is what I found while analysing it.

### What the finding itself says and in what it is correct

The audit is right by the evidence it refers to: in the saved regression of the transfer
of the ninth of November, before and after the change, two tests with the same names fail:
544 in total and 2 red at 07:09, then 555 in total and 2 red at 07:46. This is
"no new failures in this comparison", not a green result, and calling it
green would be a forgery.

### My first guess was wrong, and the check caught it

Having collected all saved results files where these two tests occur, I
saw that for the first test (it consists of three cases) the failing case
**seems to move**: in one file it is the third, in another the second, in the third the
first. I decided that the test was flickering.

**This was wrong.** I pulled out the name of the failing case verbatim, and in all
four morning runs **one and the same** case fails: `corrupt`.
Only the order of the records in the file moved, that is, the order of execution, not the
failing case. So the failure was **deterministic**, not flickering, and this is
important: a deterministic failure can be mended, a flickering one requires other work.

I record this directly, because this is exactly how the project rule works: a number from
an unverified measurer is a guess in the form of a number.

### What happened next, and this withdraws the question

| Time on the ninth of November | Total | Red | Case `corrupt` | Bridge test |
|---|---|---|---|---|
| 02:52 | 445 | 2 | **red** | **red** |
| 03:48 | 455 | 2 | **red** | **red** |
| 07:09 ← evidence of the audit | 544 | 2 | **red** | **red** |
| 07:46 ← evidence of the audit | 555 | 2 | **red** | **red** |
| 21:33 | 486 | **0** | green | green |
| 21:41 | 486 | **0** | green | green |
| 22:13 | 486 | **0** | green | green |
| 22:23 | 486 | **0** | green | green |
| 22:53 | 486 | **0** | green | green |

Between the morning and the evening runs lay the commit `babe5cba7db` at 15:46 of the same
day. It touched **exactly** two files: the product of the first test
(`27.TranslationDomain/TranslationDpoTrainEvaluateRunner.cs`, plus 14 lines) and
the file of the second test
(`Tests/TranslationDpoTrainerBridgeApiBoundaryTests.cs`, plus 84 lines). Its own title says:
"Two red baseline checks are mended on the right side". And in the body of the message
the author also recorded her own error of diagnosis: she twice
named as the cause the number of public overloads, whereas what failed was the count of **text occurrences**
of the internal seam, and there are exactly two overloads.

That is, **both tests were explicitly mended**, and the five subsequent runs
show this.

### The conclusion, and the honest limit of the conclusion

The finding of the audit is **correct by its evidence and outdated by the current state**. This is
the third case during the shift when the audit is accurate in fact and behind in state: its
own table of sources names slices that lag behind the head by 43, 57 and
59 commits.

**The question to the owner about rewriting the declared baseline is withdrawn:**
by a standing requirement of the project an item answered by proof is considered
closed, not waiting for the owner. The declared level "zero failures"
does not need to be rewritten: it is reachable, and was reached.

**The boundary that I name directly.** The evening green runs contain 486
cases against 544 and 555 in the morning, that is, this is **a narrower selection**. Both
tests of interest are in it and pass: this is proven by name. But
claiming "the whole suite of the project is green" from 486 cases **is not allowed**, and I do not
claim it. Only a full run on the current head closes this, and it is assigned as
the next work order.

---

## The first finding: the hole has NOT three legs but four, and I observed the fourth one live

Before this stretch I described the hole with the protection of evidence by three legs. The full run
of the test suite launched today showed a **fourth** one, and it is more dangerous than all the
previous ones, because it triggers from an ordinary run without any special commands.

### What was observed

While the full run was going on, in the working tree **four tracked files of published**
**evidence changed** under the extensions directory:

| File | Lines changed |
|---|---|
| `rollback-report.json` | 8 added / 8 removed |
| `parent-review-LEARN-07.json` | 7 / 7 |
| `rollback-report.md` | 1 / 1 |
| `execution-state-patches/learn-07-state-patch.json` | 1 / 1 |

The diff shows what exactly was rewritten:

```
-  "generatedAtUtc": "2026-11-03T06:22:22.8576503+00:00",
+  "generatedAtUtc": "2026-11-10T09:57:18.5396658+00:00",
```

That is, the published acceptance document of the third of November **is overwritten**
**by today's one**. The modification time of the file is ninety-six seconds before I
noticed it, that is, right during the run.

### Who does this and why the protection did not trigger

The culprit is found exactly: `Tests/Learn07RollbackRunnerTests.cs`.

- line 40: the path to the evidence directory is assembled **hard-coded**:
  `Path.Combine(repoRoot, "artifacts", "extension-runtime-token-quality-learnability")`;
- lines 168 and 169: the files `rollback-report.json` and `rollback-report.md` are written
  right there;
- references to the common evidence sink (`ExperimentEvidenceSink`), which exists
  exactly in order to redirect or reject such writes: in this file there are
  **zero** of them.

The protection mechanism is bypassed not by an error, but completely: the test does not use it.

### Why this is more dangerous than the three former legs

The three former legs triggered in special circumstances: a repeated run on top of
a finished attempt, the results path of the runner outside the mechanism, a foreign overwrite of
the readings. This one triggers from **an ordinary full run**, which the rules of the
project require to be done before acceptance.

And there is an interaction that must be named directly. A standing law of the owner orders
to do `git add --all` after each slice: «all means all, no exceptions».
Put together: an ordinary run silently rewrites the published evidence, and the next
`git add --all` silently commits it. **The result: the published proof**
**is replaced by a newly generated one, and the original disappears from the head.** Not a single gate
catches this: there is no whitespace problem, there are no secrets, the compatibility with the main branch is
clean.

I did not do this: having seen the changes, I did **not** add them to the index, and after
the run ends I will return the files to the published state, because the original
evidence is the proof, while the overwritten one is a by-product of the measurement.

### The form of the mending that I assign

1. **The path stops being hard-coded.** The test must write through the common evidence
   sink, which can redirect and refuse, and not assemble the path into the
   published directory by hand. This is exactly what the sink is made for, and it
   is already used by nineteen test files.
2. **Refusal instead of overwriting.** An attempt to write into a directory that the repository
   tracks must **refuse with a named reason**, not silently
   overwrite. The sink can already do this: in another run of this shift it
   redirected the writing, naming the reason itself:
   «хранилище отслеживает внутри каталога файлов: 8» (the repository tracks files inside the directory: 8).
3. **A negative control is mandatory**, otherwise the mending is not proven: an attempt to
   write into a tracked evidence directory turns red; a redirection into an
   untracked path passes; and a separate check that after a full run there are
   **zero** tracked changes in the evidence directories.
4. **Check the other tests by the same feature.** The culprit was found from one
   observation; how many more tests assemble the path into published directories by hand
   I did not count, and this is the work of the executor. The feature for the search: assembling the path from the
   repository root plus `artifacts` with zero references to the sink.

### What this observation does NOT prove

That the overwrite happened earlier and that something is already lost: I see only today's
overwrite, while the original bytes are intact in the head and recoverable. How many more tests
behave the same way is not measured. And this observation says nothing about the
correctness of the test itself: it may make a correct check, but it writes the result to the wrong
place.

---

## WITHDRAWAL OF MY CLAIM ON ITEM A03: 10.11.2026, by the result of the full run

**What I claimed earlier.** Analysing item A03 of the external review, I wrote to the
owner that the level declared in the project file, "not fewer than 1488 passed, 0 failures",
is reachable, and that the external review is wrong in calling it unachievable.
I promised in advance:
"if the full run shows red ones, the item will return to you already with numbers, not as a question".

**I withdraw the claim.** The run showed red ones. The numbers:

| Quantity | Value |
|---|---|
| Failure lines in the log (with data sets) | **501** |
| Different failed test methods | **167** |
| Different classes with failures | **37** |
| Skipped | 94 |
| Final line of the run | **absent: the run hung and gave no verdict** |

**The run did not just give failures: it did not finish.** The processor time
of the test host did not move during 22 seconds of observation (7 319.56 s twice), the log
stood still for 33 minutes, the results file was not created. Released forcibly, exit
code 1. The full evidence with the tables of checks: `artifacts/fbe/FULL-SUITE-20261110/attempt-0001/deadlock-and-failure-census.md`.

**Two hotspots give 91 failures of 167, more than half:** the teacher of publication of
preference lessons (55) and the guard of the census of test batches (36).

**What this does NOT prove, and I do not claim it:**
- it does not prove the final number of failures of the project: the run did not reach the end,
  therefore 167 is **a lower bound**;
- it does not prove causes: a census is a count, not an analysis;
- it does not cancel a single slice accepted by me in this shift: each was checked
  in an addressed way by its own filter, and I did not check them by a full run and did not claim that.

**What follows from this for item A03.** The external review was right in substance:
the declared level of the baseline check is **not met** on the current code, and
the line about it in the project file describes a state that does not exist. My former
conclusion was based on addressed runs and turned out to be broader than the evidence. This is the same class of
defect that I caught in myself three times during the shift: a claim stronger than the evidence.

**The decision about the evidence overwritten by the run.** The run rewrote 12
tracked evidence files of the former accepted slice (directory
`extension-runtime-token-quality-learnability`), 110 lines. I classified
each pair of lines before the restoration: 88 are hashes of temporary files, 12 are numbers and
time, 7 are timestamps, 3 are a random name of a temporary folder inside the text of an
error. Lines with a verdict among the changed ones: **zero**, not a single verdict
changed. Therefore I restored the published state of these files:
there is no substantive evidence in the overwrite, while their timestamps and hashes describe
**the former** run of 03.11 and must not be dated by today's hung one.
The evidence of today's run lives in `artifacts/fbe/FULL-SUITE-20261110/`.

**What this opens as work (I do not do it now, I put it in the queue):**

| Candidate | Why |
|---|---|
| Analyse the 55 failures of the teacher of publication of preference lessons | the largest hotspot; one area of code |
| Analyse the 36 failures of the guard of the census of test batches | the second hotspot; it looks like a divergence of the census from the actual composition of the checks, but **this is a guess, not a measurement** |
| Find the hanging check | its name cannot be named from the log: the launcher prints a test only after it finishes |
| Bring the baseline line in the project file into agreement with reality | now it describes a non-existent state |

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>

---

## CORRECTION OF THE SAME DAY: the results file was written, and it cancels my "lower bound"

A few minutes after the process was released the launch tool managed
to write the results file `full-suite.trx` (100 792 lines). It is complete, and it
refutes my own reservation.

**I wrote:** "the run did not reach the end, therefore 167 is a lower bound".
**This is wrong, I withdraw it.** The counters of the results file:

| Quantity | Value |
|---|---|
| Total checks | **14 346** |
| Executed | 14 252 |
| **Passed** | **13 751** |
| **Failed** | **501** (this is 167 different methods) |
| Not executed | 94 |
| Errors / timeouts / aborts / inconclusive | 0 / 0 / 0 / 0 |

The sum 13 751 + 501 + 94 = 14 346 = total. That is, **each check of the composition**
**is accounted for**: the run executed the whole set and hung already at the completion, when writing
the results and exiting, not in the middle. Therefore 501 and 167 are **the total**, not
a lower bound. Releasing the process did not lose data but let it out.

An independent coincidence of two measurers: the census by the console log gave exactly
the same 501 failure lines and exactly the same 167 different methods as the results
file counted by another parse. Two different sources, one number.

**What this refines in the declared level.** The line of the project file requires "not
fewer than 1488 passed, 0 failures". The first half is exceeded more than
nine times (13 751). The second is **not met** (501). So the line is outdated not in
the part of the number passed but in the part of zero failures.

**The hang remains a separate defect** and is not cancelled by this correction:
the launch tool did not exit on its own, held the process for 33 minutes with zero
movement of processor time and did not give out the result until it was
released. For future runs this means: waiting for an independent exit
must not be done, a limit by the absence of movement of evidence is needed.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>

---

## SECOND CORRECTION OF THE SAME DAY: the executor corrected my correction, and it is right

The executor returned a packet and refuted my own correction made half an hour
earlier. I record this in full, because the error was in my **reasoning**, and
not in the number.

**I wrote:** "the sum 13 751 + 501 + 94 = 14 346 = total, so each
check of the composition is accounted for, and 501 is the total, not a lower bound".

**This reasoning is circular, I withdraw it.** The field "total" in the results
file is the number of rows in this same file, not the real size of the
composition of checks. The sum of the three outcomes must coincide with the number of rows always, by
construction. It proves the internal coherence of the file and says nothing about
whether all checks managed to get into the queue.

**And the queue broke off.** The executor read in the results file a direct
indication of an abort of the run: the tester crashed. A check that did not manage to get
into the queue by the moment of the break would not have got into the results file at all: neither green
nor red nor skipped. Therefore **the completeness of coverage is not proven**, and 501
remains a lower bound. My first claim was right, the second was not, and
it is the first that turns out right.

Indirectly the closeness to completeness is still visible: the executor counted 14 300
check definitions in the sources against 14 346 rows of executions. But this is
an estimate, not a proof, and I will not claim completeness by it.

**What the executor measured, and I did not:**

| Finding | Value |
|---|---|
| Both tests named red by the external analysis are green, all their cases | 3 cases in the checkpoint check, 1 in the bridge check; in the list of 501 reds their names occur 0 times |
| The largest cluster gives 342 of 501, about 68 % | one class: the preference lesson publication teacher |
| All 36 refusals of the batch census guard carry one and the same exception | "the test project has no target platform", with a path into a foreign copy of the test project file in the service directory of work slicing |
| Two small sets of checks are fully green | 260 and 9 green, 0 red, exit code 0 |
| Two ways of counting diverged in one field | the summary says "not executed 0", the elements 94; the elements are right, this is visible from the arithmetic of the summary itself |

About the foreign test project file the executor writes directly that this is
an assumption about the hygiene of the directory, not a measured cause. I leave it
so.

**What the measurement does not prove (the executor's words, which I accept):** one
run does not separate a flaky check from a stably red one; the causes of the 501 failures
were not analysed; the working tree was measured, not a clean head; 94 skipped
check nothing; 251 build warnings were not analysed.

**An honest count of my errors in this one hour: three.** The claim about the achievability
of the declared level: withdrawn. The reservation about the lower bound: withdrawn mistakenly and
restored. The vicious circle in its refutation: withdrawn, and the executor found it,
not I. All three are corrected in the text, none is hidden.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
# The architect's personal acceptance: ACCEPT

Checked personally by the actual diff, read-only. The executor's packet is evidence, not a check.

## The boundary of the work order (checked first, as the skill requires)

| Check | Observation |
|---|---|
| Changed files | 1: Tests/TestSuiteBatchManifest.cs (68 insertions, 1 change) |
| The test file with expectations changed | NO (0): there is no fitting of the expected to a defect |
| The group ladder, the solution file, the owner's work slicing directory changed | NO (0 / 0 / 0) |
| Writing Git commands executed | NO; the head did not move, the index is empty |
| Publication directives in the packet | NO |

## Proof (recomputed by me from the result files)

| State | Total | Green | Red | Refusals about the target platform | Mentions of the slicing directory |
|---|---|---|---|---|---|
| After the repair | 60 | 45 | 15 | 0 | 0 |
| After the restoration | 60 | 45 | 15 | 0 | 0 |
| With the reverse mutation | 60 | 24 | **36** | 72 | 72 |

The mutation reproduced the original refusal exactly in size: 36. A test that does not turn red
on broken logic proves nothing: this one turns red, and exactly on the same names.
The restoration is byte for byte: the expected and the obtained hash matched, and the hash of the file on disk
at the time of acceptance equals them too.

## Check by the layers of the skill

- Layer 1, meaning: the names describe an action, there are no stubs: PASS.
- Layer 2, compliance with the rules: no new `throw`; no direct creations of readers,
  writers, stores; no external ML libraries: PASS. The comments
  are per block, as was the case in this file, not per line: a deviation from the letter
  of the rule coinciding with the local custom is recorded and does not block.
- Layer 3, silent refusal: there is both a match and a mismatch: PASS.
- Layer 4, generalizability: narrowing the area to the declared assembly generalizes and
  does not depend on a concrete path: PASS with two residual risks below.
- Layer 5 and sublayers: NOT APPLICABLE: the slice is not trainable, it does not touch learned state,
  rewards and checkpoints.

## Two residual risks (mine, the executor did not name them)

1. A real test project added to the repository but not written into the solution
   file will become invisible to the guard: the former full traversal would have found it.
   I consider the narrowing right (the composition of checks is determined by the build of the repository, and
   a project outside the solution will not be run by the group ladder anyway), but this is a narrowing
   of the protection, and it is recorded here rather than kept silent.
2. The fallback "no solution at the root → the former full traversal" is needed by synthetic roots
   of checks (25 checks are green exactly because of it). If the root of the repository
   ever loses the solution file, the guard will silently return to the fluid traversal.
   A path of quiet degradation, not a blocker.

## What the acceptance does NOT cover

The other 465 reds of the full run; a green full run (only the test project was built and
run, by a filter on one class); the checks of the desktop build and of the model
activation project.

## The remainder that became new work

15 reds of the same class fail for an independent reason: the group ladder lags behind
the live code, 119 check classes without an explicit family sign. This is an edit of
the carrier `tools/test-batches/batches.tsv` and a choice of human names of the families:
outside the scope of this work order. The list of classes: remaining-cause-unassigned-classes.txt.

Co-Authored-By: Claude Opus 5 <noreply@anthropic.com>
