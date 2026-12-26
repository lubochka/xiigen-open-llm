# The remainder of the first correction of the audit: three false admissions in the checker of the negative controls of experiment 104

## What I am doing

I am repairing the checker of the negative controls of experiment 104, the part of the experiment
that must distinguish an honest receipt of an observation from a corrupted one. The audit
of the owner of 2 November 2026 credited the part of the repair done earlier (the constructor
of the corruption is separated from the checker, the checker does not receive the name of the corruption) but found three
places where the checker still accepted what must not be accepted, plus two
separate defects: one fingerprint instead of two and an accidental training with
zero trainings assigned.

## Why

A checker that accepts corrupted data proves nothing: it
is silent where it must speak. While it is weak, any number "all conditions passed"
means nothing. This work closes exactly those three holes that the audit called
reachable counterexamples on the real saved data of the first attempt.

## Done 4 of 4

### The first. Five copies of the first row instead of five different rows

**What it was.** There are five rows in the panel of the exam. If they are replaced by five copies of the first
row, the number of rows stays five, the length of the list of steps stays the former one, and every
copy is legitimate by itself. The former checker compared only the number of rows declared in the
expectation, therefore it admitted such a receipt. The identities of the other
four rows were lost without a trace in the process.

**What it became.** The number of distinct rows and the number of distinct lessons is counted from
the MEASURED mapping "row → lesson" directly from the shown receipt and not from the
declared number. In addition every row must be shown exactly one
time, otherwise a duplicate of one row masks the loss of another.

**The pair "honest and corrupted".** The honest receipt is accepted: rows shown 5,
distinct rows 5, distinct lessons 2. The corrupted one is rejected with a human-readable
reason: `показано строк 5, различных строк 1, требуется 5; различных уроков 1, требуется 2`
(rows shown 5, distinct rows 1, required 5; distinct lessons 1, required 2).

**The former one admitted, the new one rejects.** On one and the same corrupted data
the former rule, kept in the code word for word only for this comparison, gave
"admitted", the new one "rejected". Both verdicts are recorded in machine-readable form.

### The second. Its own row, another row's identity and another row's answer

**What it was.** The third row of the exam keeps its own identifier, but
the identity of the lesson of the first place, the schema and the steps are taken from the first row. All internal
comparisons of the receipt agree with themselves: the identity is in the corpus, the schema and the steps are
right for this identity. The former checker took the expected identity of the lesson
FROM THE RECEIPT BEING CHECKED, therefore it did not see a consistent substitution. The native answer
of the third row (`validate` and `save`) was substituted by the answer of the first one
(`review` and `implement`).

**What it became.** A binding pinned in advance is introduced in the order of the contract:
the identifier of the row, then the identifier of the expected lesson, then the schema, then
the ordered steps. The bindings are taken once from the honest data and from the corpus
of the lessons, not from the answer being checked. The checker compares the receipt with this binding and
does not trust the receipt.

**The pair "honest and corrupted".** The honest receipt is accepted. The corrupted one is rejected
with the reason: `строка E3: личность урока первого места «L1-review-v1» вместо закреплённой «L3-validate-v1»`
(row E3: the identity of the lesson of the first place "L1-review-v1" instead of the pinned "L3-validate-v1").

**The former one admitted, the new one rejects.** Confirmed by the same method: the former
rule gave "admitted" on these data.

### The third. A winner outside the shown set of candidates

**What it was.** The condition of the completeness of the eligible subset checked the size of the
subset, a nonempty name of the winner and the match of the declared schema of the winner with
the schema of the request. The link of the name of the winner with the set of candidates was not checked at all.
Therefore a name that is not in the set at all passed with a right schema.

**What it became.** The winner must be one of the shown candidates; it must
belong to the eligible subset by the schema, and the schema is taken from THE SET ITSELF
and not from the claim about the winner; and it must stand in the lowest-numbered position among the
eligible ones: this is its established order. One identity of a lesson cannot
take two places of the set: then "its place" is not defined.

**The pair "honest and corrupted".** The honest receipt is accepted for the four known
rows. The corrupted one is rejected with the reason: `строка E1: победитель «NOT-IN-POOL» отсутствует среди показанных кандидатов`
(row E1: the winner "NOT-IN-POOL" is absent among the shown candidates) `[L1-review-v1, L2-review-v2,
L3-validate-v1, L4-validate-v2]`.

**The former one admitted, the new one rejects.** Confirmed by the same method.

### The fourth, separately. An unknown key no longer reaches the training

**What it was.** The only special command of the host of the experiment was the exact `--replay`.
Any other first argument became the directory of the results and went into the full
run with training. This is exactly how, with zero trainings assigned, the key `--nologo`,
which the calling command does not have, got into the training path, and the experiment trained.

**What it became.** Any first argument that begins with a hyphen and is not equal to the exact
`--replay` is rejected with code 2 BEFORE the creation of the directory, before the first access to the
trainable memory and before the first training. An incomplete `--replay` was rejected before too.

**How this was observed.** The launch script of the repair itself runs three refusals:
`--nologo`, the unrecognized key `--replayy a b`, the incomplete `--replay`. All three gave code 2,
and none of them created a directory with the name of the key. The observation is recorded in machine-readable form.

**A correction to the total expense.** It is recorded as a separate machine-readable receipt. The plan of this
correction is zero trainings. The facts of the accidental run, according to the former executor's
own report: one training of the memory, 10 native accesses to the memory, 5
cold observations, 12 calls of nodes. The source of the numbers is named directly, they
were not recomputed independently.

**The limitation that remains, in plain text.** The full raw expense of that accidental
launch cannot be recomputed independently: the directory of the accidental run is physically
deleted, only its acceptance receipt, the expectation written down before the run and the
state are kept. The full time, the processor time and the volume of allocated memory of that
run are left as EMPTY values and not zeros, because they were not measured and
cannot be restored from the saved bytes. There is no invented number in their place.

### In addition. Two fingerprints instead of one

**What it was.** The field was called the fingerprint of the unchangeable checker but was computed from
the text of the description of the contract. An edit of the body of a method did not change it, that is, it could not
guard against a substitution of the implementation.

**What it became.** Two different values are separated:

| What it is | Value |
| --- | --- |
| The fingerprint of the text of the contract of the checker | `47d08f8f14df57d256d92d54ab1333eea1a2e28bac6316a623cbcc394c52eef3` |
| The fingerprint of the implementation of the checker | `3c86e5805967816b7019734ba43e9d8cc2fa9caa19a2823fabe93a954feef6bf` |

The fingerprint of the implementation is computed from the bytes of the bodies of the methods of the checker and their exact
names, therefore it changes together with the body of a method. All five bodies are measured, their
fingerprints are recorded line by line with the exact names of the methods. The name of the contract is raised to the
second version number, because the contract has really changed.

## The red checks

A negative control makes sense only if it is able NOT to fire. All seven
passed:

| Check | What it proves | Passed |
| --- | --- | --- |
| An empty corruption for retention | the control does not distinguish when the data did not change | yes |
| The former weak rule of retention | it is the new rule that catches the substitution of all answers with two wrong steps | yes |
| An empty corruption for the control of copies of one row | the control is able to stay silent | yes |
| An empty corruption for the control of the substitution of the identity of a row | the control is able to stay silent | yes |
| An empty corruption for the control of a winner outside the set | the control is able to stay silent | yes |
| The two fingerprints differ | the text of the contract and the implementation are different values | yes |
| The fingerprint of the implementation is sensitive to the body of a method | two different bodies with the same call form have different fingerprints, while the fingerprint of the text of the contract is one | yes |

The limit of the last check: it shows the sensitivity of the fingerprint to the body of
a method inside one build. A comparison of two different builds was not performed here.

## The reference was not recomputed from corrupted data

The expectation is taken once from the honest data and from the corpus of the lessons. The harness
computes the fingerprint of the reference before the honest check and after the corrupted one and requires them to
match, otherwise the control does not count as distinguishing. For all five kinds of the reference
the fingerprints before and after matched.

## Problems

There are no problems that prevent closing these four items. The limitations are named above and in
the machine receipts.

## What is NOT checked

* **The sixteen former acceptance conditions.** There are 21 conditions in total, 5 were moved to a real
  corruption of the data. So 16 with the old signature remain and not 17, as was
  recorded before; the number is corrected. These 16 conditions are NOT checked by this run,
  they are not certified by a subtraction from the total, and they are not declared fake by the mere presence of
  a corruption parameter. Nothing is claimed here about their distinguishing
  power.
* **A full run of the experiment after the edit.** It requires training, and training is forbidden by this
  work order. Therefore the built-in path of the main run was not
  executed here: the edit of its calls is checked only by a build.
* **The full raw expense of the accidental launch.** It cannot be recomputed independently, see
  above.
* **The ordinary product path of passing the chosen answer to the consumer.** It is separate
  work and is not done here.

## The files

Changed:

* the checker of the negative controls and the harness of the pair "honest and corrupted"
  (`experiments-v2/RP01-MICRO/P10401/NegativeControls.cs`);
* the repeated analysis from the saved materials
  (`experiments-v2/RP01-MICRO/P10401/NegativeControlReplay.cs`);
* the host of the experiment, the parsing of the arguments before the training
  (`experiments-v2/RP01-MICRO/P10401/Program.cs`).

Created:

* the launch script of this repair
  (`experiments-v2/RP01-MICRO/P10401/Run-S02-Repair.ps1`);
* the directory of the evidence of this repair
  (`experiments-v2/RP01-MICRO/P10401/results/s02-repair-0001/`): the receipt
  of the repeated analysis, the correction to the total expense, the observation of the refusal for an unknown
  key, the logs of the build and of the run, the receipt of the attempt, this report.

The accepted bytes of the first attempt
(`experiments-v2/RP01-MICRO/P10401/results/attempt-0001/`) are not changed. The cards
of the experiments and the repair plan of the owner were not changed. The training was not launched, experiment
104 was not repeated.

## Where this is recorded

* The repair task: the audit of the owner of 2 November 2026, the sections about the loss of
  a retention row, about the winner outside the set, about the fingerprint of the contract and about the accidental
  launch (`experiments-v2/_audits/2026-11-02-postmerge-audit/concurrent-s01-review.md`).
* The admission of the former executor about the accidental run: its own report,
  the section "An incident that must be told directly"
  (`experiments-v2/_audits/2026-11-02-post107-audit/s01-negative-controls/otchet-s01-po-russki.md`).
* The saved remains of the accidental run
  (`experiments-v2/_audits/2026-11-02-post107-audit/s01-negative-controls/inline-path-accidental-run/`).
* The example of the design that was read before the edit: the mandatory controls and the pure
  decision function of experiment 107
  (`experiments-v2/RP01-MICRO/P10701/MandatoryControls.cs`,
  `experiments-v2/RP01-MICRO/P10701/OutcomeContract.cs`).
