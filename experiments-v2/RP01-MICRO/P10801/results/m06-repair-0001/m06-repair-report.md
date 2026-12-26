# The repair of the measuring instrument of experiment 108: five defects are closed, the scientific numbers are not touched

**What this work is.** It is NOT a new experiment and NOT a repetition of experiment 108. It is a repair
of the measuring instrument itself and of its acceptance: the owner's audit of 02.11.2026 found five places
where the measuring instrument could declare itself valid without being valid. The work was based on the already
saved receipts of the experiment: there is no training here, there are no accesses to the trained model,
there are no new requests to it.

**The main result in one phrase.** Before, a failure of a mandatory control changed
neither the acceptance nor the exit code: the program ended "successfully" with
an invalid measurement. Now any mandatory control that is not passed, absent,
duplicated, erroneous or NOT OBSERVED makes
the measurement invalid and gives its own exit code.

**The published numbers of the experiment stayed the same:** training control checks 8 of 8,
delivery of the identifiers into the features: arm A 4 of 12, arm B 12 of 12, the accuracy
of the exam 12 of 12 in both arms. A repair of the measuring instrument does not retroactively rewrite the scientific
result.

---

## As a separate line: would the result have changed on the saved data? Yes, the technical one

**The main conclusion of the repair, in plain text, three statements:**

1. **On the same saved bytes the former technical result IS NOT REPRODUCED.**
   The former rule of completion gave "completed, exit code 0, the hypothesis is
   supported". The new rule on the very same bytes gives "the measurement is
   invalid, exit code 7, a scientific result is not claimed".
2. **Experiment 108 DOES NOT RECEIVE a technical acceptance.** The acceptance as a whole is
   `NOT_ACCEPTED`. Two of the three mandatory controls assigned by the card have the
   state "not observed" on the saved receipts, and the assigned expense is
   exceeded; neither the one nor the other gives a technical admission.
3. **The scientific numbers stay OBSERVATIONS.** Training control checks 8 of 8,
   delivery of the identifiers arm A 4 of 12 against arm B 12 of 12, the accuracy of the exam
   12 of 12 in both arms: these are still reproducible observations. They are not
   cancelled and not rewritten; they are simply no longer accompanied by the statement
   that the measuring instrument was recognized as valid.

A repair of the measuring instrument does not retroactively change a single observed number. It
changes only what it is permitted to assert about them.

Below are the same three statements in the form of a comparison of the fields:

| What | The former rule | The new rule |
|---|---|---|
| Completion of the process | COMPLETED | COMPLETED (did not change) |
| Validity of the measurement | "the calibration, the control by a corruption and the proof of the product path are passed" | INVALID_MEASUREMENT |
| Preservation of the trained memory | VALID_FOR_NAMED_UNIT | VALID_FOR_NAMED_UNIT (did not change) |
| Assigned expense | a text with an explained cause of the excess | EXCEEDED |
| Scientific result | SUPPORTED_FOR_NAMED_METRIC | NOT_MEASURED |
| Acceptance as a whole | was not computed | NOT_ACCEPTED |
| Exit code | 0 | 7 |

**Why so.** Two of the three mandatory controls assigned by the card receive on
the saved receipts the state "not observed": the receipts do not have the
fields that these controls must read. The unknown is not read as
"good", therefore the measuring instrument is not declared valid on the old bytes.

**What this does NOT mean.** It is not a refutation of the experiment and not a finding of an error in its
numbers. The observations 4 of 12 against 12 of 12 are reproduced and stay in force;
the independent check of the owner confirmed them. Only the honesty of the
technical acceptance changed: before, it said "the measuring instrument is confirmed" without having
grounds for this in two of the three assigned checks.

---

## Defect 1. The checks assigned by the card stayed only in the card

**What it was.** Card P108 in line 24 assigned four checks:
the completeness of the transfer of the identifiers (`P108-CARRIER-TRACE-COMPLETE`), the correspondence of
an identifier to its content (`P108-ID-CONTENT`), a named refusal on unfit
inputs (`P108-NULL-REFUSAL`) and a separate metacheck of the final status
(`P108-FINALIZER`). In the execution there was neither a registry of the mandatory results nor
some of the assigned negative cases.

**What it became.** The mandatory set is pinned IN THE CONTRACT of the decision and does not depend on
which results arrived: the check follows the list "what must be there" and not
the list "what was sent". Therefore an absent result is now visible as
absent. The metacheck does not belong to the set it checks: this is a separate
requirement of the card, and it is checked separately: a deliberately
failing `P108-FINALIZER` was added into the map, and the exit code stayed zero, that is, it does not
influence the acceptance.

**What it is confirmed by.** Five pairs "honest / corrupted" on material from the saved
receipts; in every pair the honest input is accepted, the corrupted one is rejected with a named
human-readable reason. Neither the name of the corruption nor the expected
outcome was passed to the checker: there are no such fields in its input types.

| Mandatory control | Assigned corruption | Honest input | Corrupted input |
|---|---|---|---|
| Completeness of the transfer of the identifiers | one row of the assigned trace is removed | accepted | rejected: «в следе недостаёт назначенных наблюдений» ("the trace lacks assigned observations") |
| Completeness of the transfer of the identifiers | one row of the trace is duplicated | accepted | rejected: «в следе продублированы назначенные наблюдения» ("assigned observations are duplicated in the trace") |
| Correspondence of an identifier to the content | one accepted identifier is replaced by another with the same number of elements | accepted | rejected based on the VALUES: the extra and the missing value are named |
| Correspondence of an identifier to the content | one accepted identifier is deleted while the declared number stays the same | accepted | rejected: the declared number did not match the actual composition |
| Named refusal | the named refusal is substituted by a general exception | accepted | rejected: «код отказа не называет непригодность входа» ("the refusal code does not name the unfitness of the input") |

**The red checks.** On an empty corruption (the material did not change) each of the three
controls left the verdict of the honest material. So the control is also able NOT
to fire, that is, it does not reject everything: "the control does not distinguish" is 3 of 3.

**A refusal based on the values and not on a checksum.** The expected accepted set
is recomputed by an independent implementation of the rule of the product
(trim spaces → discard empty ones → bring to upper case → remove repetitions),
compared with the product source `21.AgentInfrastructure/Logical/KnnLogicalUnit.cs:491-498`.
Therefore a lawful permutation of the input identifiers is NOT a refusal, while a substitution
of a value is. The number of accepted identifiers ("2 read"), the type of the carrier
and the fingerprint of the vector do not replace this comparison: the card requires this explicitly.

---

## Defect 2. The negative control did not block a successful result

**What it was.** The hypothesis depended only on the difference of the delivery
(`armBDelivered > armADelivered`), the field `measurement_status` read three controls
of five, the field "the answer depends on the order of the identifiers" was not read at all, and the exit
code on this stretch was an unconditional zero. With "the corruption was not caught" the program
still gave COMPLETED, VALID_FOR_NAMED_UNIT, SUPPORTED_FOR_NAMED_METRIC and
code 0; with "the answer depends on the order" there remained even a positive
`measurement_status`.

**What it became.** ONE pure decision function decides the result
(`OutcomeContract.cs`, `OutcomeAssembly.Decide`). It is called both by the live run and by the
acceptance over the saved receipts, so the check on the saved data
checks the very rule by which the live run exits and not a copy of it.
Five results are named separately: the completion of the process, the validity of
the measurement, the preservation of the memory, the assigned expense, the scientific result. A failure
of any mandatory control or of any named gate of the measuring instrument turns
the measurement into an invalid one and gives code 7; an unaccepted expense gives code 8.

**The proof that the former rule admitted a corruption and the new one rejects it.** One
and the same corrupted receipts were run through both rules:

| Corrupted receipt | Former rule | New rule |
|---|---|---|
| a corruption of real data is not caught | code 0, SUPPORTED_FOR_NAMED_METRIC | code 7, INVALID_MEASUREMENT, NOT_MEASURED |
| the answer depends on the order of the identifiers | code 0, SUPPORTED_FOR_NAMED_METRIC | code 7, INVALID_MEASUREMENT, NOT_MEASURED |
| the transfer of the identifiers is incomplete: one row of the trace is missing | code 0, SUPPORTED_FOR_NAMED_METRIC | code 7, INVALID_MEASUREMENT, NOT_MEASURED |
| an identifier does not correspond to the content | code 0, SUPPORTED_FOR_NAMED_METRIC | code 7, INVALID_MEASUREMENT, NOT_MEASURED |
| the named refusal is substituted by a general exception | code 0, SUPPORTED_FOR_NAMED_METRIC | code 7, INVALID_MEASUREMENT, NOT_MEASURED |

**The metacheck of the final status: 12 cases of 12 matched the expectation.**
An absent, duplicated, rejected, erroneous, not observed and
home-made "outside the contract" mandatory result each gives code 7.
A gate that was not measured (the value is unknown and not false) gives code 7 too. A full
honest map with an expense that fits gives code 0. An exceeded expense and a launch thrown out
of the sum give code 8.

**The scientific numbers are kept in this case.** With an invalid measurement the raw
differences stay in the readings but do not become a conclusion; and the other way round,
a technical refusal of the measuring instrument is NOT rewritten into "no effect was observed".

---

## Defect 3. The total expense is now counted over two physical launches

**What it was.** In one logical folder `attempt-0001` TWO physical
launches are saved. The former readings added up only the current process, while the interrupted
launch was mentioned in text: its expense was not part of the sum.

**What it became.** The common ledger reads both saved exit receipts and
sums them. Any axis that was not observed makes the sum unknown: the unknown is not
replaced by zero.

| Axis | Interrupted launch | Completed launch | Sum |
|---|---:|---:|---:|
| Exit code | 3 | 0 | — |
| Trainings | 1 | 1 | **2** |
| Presentations of lessons (derived from the dose) | 8 | 8 | **16** |
| Cold observations "there is no trained unit" | 4 | 4 | **8** |
| Training control checks | 8 | 8 | 16 |
| Observations of arm A | 12 | 12 | 24 |
| Observations of arm B | 0 | 12 | 12 |
| Accesses with unfit inputs | 0 | 4 | 4 |
| **All counted observations** | **24** | **40** | **64** |
| Calls of the product execution (measured) | 20 | 22 | **42** |
| Searches reached (instrument counter) | none | none | **none** |
| Searches reached (an estimate from the source) | 20 | 21 | **41** |
| Searches of the seam | 12 | 24 | 36 |

Assigned by the card: 8 lessons and 38 observations. In fact: 16 presentations
of lessons and 64 observations. The result of the expense is **EXCEEDED**. One logical folder of
the attempt and a named cause of the repetition do not bring the physical work to zero.

**Forty final observations are not forty calls of the execution and not forty
searches.** The final 40 = 4 cold + 8 training control checks + 12 of arm A +
12 of arm B + 4 accesses with unfit inputs, and the 4 cold ones are the
observations "there is no trained unit yet", without an answer of the model.

**The positive and the negative control of the ledger.** The positive one: the sum over
both receipts gives EXCEEDED. The negative one: a copy from whose sum the interrupted launch
found in the materials is thrown out is **rejected** by the ledger with
the state UNKNOWN_NOT_ZERO and the named cause «в материалах найдены физические запуски, не вошедшие в сумму»
("physical launches not included in the sum were found in the materials"). That is, it is now impossible to throw out the interrupted launch and
show a smaller figure.

---

## Defect 4. A call of the execution is no longer called a reached search

**What it was.** The counter increased right after every return of the product
`ExecuteAsync` and was called "searches inside the product ExecuteAsync".

**Why this is wrong.** The product first normalizes the identifiers
(`KnnLogicalUnit.cs:491-498`) and only then accesses the neighbour index.
On an array with an empty element `predicate.Trim()` fails BEFORE the search, and the general
exception is returned with the code `KNN_LOGICAL_UNIT_INFERENCE_FAILED`. Such a call
did not reach the search.

**What it became.** The axis is renamed to "calls of the product ExecuteAsync" and marked
as MEASURED. Two separate fields stand next to it:
"searches reached, instrument counter" = **null**, because the count at the
place of the call of the search lives inside the product, and this measurement slice does not change
the product code; and "searches reached, an estimate derived from the source" = 21 in
the completed launch, 20 in the interrupted one, 41 over both with 42 calls of the execution.
The estimate is labelled as an estimate and is not passed off as a reading of a counter.

**The historical numbers are not rewritten.** 22 and 42 stay as recorded calls
of the execution; 21, 20 and 41 are published as an estimate derived from the source.
A field that was not measured is written as `null` and NOT as `0`.

---

## Defect 5. The time limit is enforced by the launcher, and the protection of the state looks at the content

### Part A. An enforced time limit, a held claim, a terminal outcome

**What it was.** The launcher called the build and the run in a blocking way and computed the time limit
AFTER their completion: the fields "time limit" and "fitted into the time limit" were a record of an observation and
not a restriction. There was no interruption by the time limit at all, there was no common time limit for the whole
attempt, the claim was closed BEFORE the launch and was appended on a repeated entry
(so it was not an exclusive lock), and the presence of an exit receipt with any
code gave a repeated entry a silent zero.

**What it became.** Every stage has its own time limit, the whole attempt has a common monotonic one;
the waiting is limited by the SMALLER of them. On exceeding it the partial outcome is saved
BEFORE the process tree is stopped. The claim is opened without the right of shared access and
is held until the terminal record. A repeated entry distinguishes a successful former
outcome, an unsuccessful terminal one and an UNKNOWN outcome; the presence of an exit receipt by
itself certifies nothing.

**What it is confirmed by: five cases on a fake child, 5 of 5.**

| Case | Expected | Observed |
|---|---|---|
| A normal exit within the time limit | COMPLETED_SUCCESS | COMPLETED_SUCCESS |
| The time limit of a STAGE is exceeded | TIMEOUT_STAGE | TIMEOUT_STAGE: the budget 2 s, interrupted at 2.02 s, the tree is stopped, the partial outcome is written before the stop |
| The COMMON time limit of the attempt is exceeded | TIMEOUT_TOTAL | TIMEOUT_TOTAL: the budget 1.01 s (the remainder of the common time limit), interrupted at 1.06 s, limited by "the common time limit of the attempt" |
| A grandchild outlives the parent | the tree is stopped, no live processes remain | TIMEOUT_STAGE; the grandchild with the identifier 17580 is no longer alive after the tree is stopped |
| A competing entry while the claim is held | the second opening is rejected | rejected, the type of the error is IOException |

**The limit of this check.** The ability to stop a fake child does NOT
prove native training and says nothing about the quality of the trained memory.
It proves exactly one thing: the time limit is enforced by the launcher and not described after
the event. No historical excess of the time limits is asserted for the experiment: according to the saved
receipts the build took 9.509591 s, the completed outer run 1.0272154 s,
the interrupted one 1.1906949 s, all within the assigned 600 and 900 s.

### Part B. The protection of the unchangeability of the state based on the full content

**What it was.** The protection compared only the fingerprint of the word-piece vocabulary and the NUMBERS
of the records of the index and of the map. The content of the vectors, of the neighbour graph and of the map of answers
was not hashed after the arms, therefore the line of the report about the unchangeability of "the weights and
the signature" was wider than the measured check.

**What it became.** A snapshot of the state is taken by the product's own writers before and after
the arms, and the FULL content of all three owners of the state is compared: of the neighbour
index (the vectors and the graph), of the word-piece vocabulary and of the map of the records with their inputs,
routes, order of the steps and predicate identifiers. The former check based on the numbers
of the records is kept next to it as a separate field, but the acceptance is determined by the new one.

**What it is confirmed by.** On a copy of the saved snapshot `state/S0.index.json` one
value of a vector was changed from `0.2581989` to `0.2581980`; the numbers of the records and
the fingerprint of the vocabulary stay the same in this case. The former protection said "the state did not
change", that is, **it let the substitution through**. The new protection **rejected** it because of
the mismatch of the fingerprint of the full content. The files on disk were not changed during this check;
no actual mutation of the trained memory was found in experiment 108:
what is named is the limit of the former protection.

---

## What this work does NOT prove (the honest limits)

1. **There was no live full run of experiment 108.** There is no training, there are no native requests
   to the trained memory, there are no new observations. The acceptance was based on the saved
   receipts, as prescribed: the execution of the assigned checks does not permit
   repeating a completed experiment.
2. **Two mandatory controls on the old receipts have the state
   "not observed", and this is not repaired retroactively.** The saved
   observations do not have (a) the input identifiers of the two assigned unfit inputs and
   (b) the VALUES of the accepted identifiers themselves anywhere, only their number. Completing
   these values from the reference is forbidden, therefore the honest outcome is "not observed".
   The live measuring instrument now writes both fields (`принятые_опознания`, accepted identifiers, in every
   observation and `переданные_опознания`, passed identifiers, for the unfit inputs), and on material
   of such a form the controls give "accepted"; but this is checked on calibration
   material and NOT by a live run. The output of a live run stays unchecked
   until the next permitted launch of the experiment.
3. **The calibration material is not an observation.** In it the missing fields are filled
   by an independent fixture, and it is marked so in the receipt. It proves that the
   controls are able to reject the assigned corruptions and are able to stay silent, but it is not
   a proof that these values were observed.
4. **The estimate of the number of searches reached is derived from the source** and not taken
   by a counter. For a real instrument count the search must be counted at the place
   of its call inside the product; this slice did not change the product code.
5. **The full `dotnet test` was not performed, by decision**; it is not assigned by this
   work. The build and both runs went through the experiment's own entry point.
6. **The accepted bytes of the experiment are not overwritten.** Everything new lies in a separate folder
   `results/m06-repair-0001`; the directory `results/attempt-0001` is not changed.

---

## Where what lies

| File | What is in it |
|---|---|
| `OutcomeContract.cs` | the only pure decision function about the result: five results separately, the pinned mandatory set, the exit codes 7 and 8 |
| `MandatoryControls.cs` | three blind evaluators of the assigned controls, an independent fixture of the set "U-OR", the constructors of the assigned corruptions, the bench of the pairs and the red checks |
| `SavedOnlyVerification.cs` | the entry point of the acceptance based on the saved receipts: the pairs, the red checks, the ledger of two launches, the protection of the state, the metacheck, the former rule against the new one |
| `Program.cs` | writes the accepted values of the identifiers and the input identifiers of the unfit inputs, counts the calls of the execution separately from the searches, compares the full content of the state, takes the result and the exit code from the decision function |
| `Run-Experiment.ps1` | the enforced time limits of a stage and of the whole attempt, the held claim, the terminal receipt, the distinction of the former outcomes, the modes of the acceptance and of the check of the launcher |
| `results/m06-repair-0001/m06-measurer-repair-receipt.json` | the machine receipt of the repair with the fingerprints of all sources |
| `results/m06-repair-0001/launcher-selftest.json` | five cases of the check of the launcher by a fake child |
| `results/m06-repair-0001/launcher-selftest-child.ps1` | the fake child itself: it is only able to exit, to sleep and to spawn a grandchild |
| `results/attempt-0001/raw/mandatory-controls.json` | will be written by a live run: the mandatory results linked to the source (the file appears at the next permitted launch) |

**Ground of the work:** the owner's audit `experiments-v2/_audits/2026-11-02-postmerge-audit/p108-review.md`
(sections 3, 4, 5, 6 and the section about two physical launches); the addressed item of the plan
of the repair is section 8.2 of the file
`docs/plans/replanning-possible-diffs/fixes-based-on-experiments/codex-127-postmerge-addressed-repair-plan-2026-11-02.md`;
the assignment of the checks is line 24 of the card
`docs/plans/replanning-possible-diffs/experimets/cards/P108-metadata-carrier.md`.
The card was not changed by this work.
