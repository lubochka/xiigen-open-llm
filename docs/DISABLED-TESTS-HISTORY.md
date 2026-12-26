# The history of switched-off checks

## Why this file exists and why these checks sleep

We are building a **nondeterministic learning mechanism**. The output of such a mechanism changes from
training: the loss value, the accuracy, the text of an answer, the order of units, the fingerprint of the state, the choice of a
unit: all of this lawfully becomes different after the next training. A check that
pinned such an output as an expected value reddens in time not because the product
broke but because the mechanism learned.

Hence the live instruction of Luba of 13 November 2026, verbatim (translated from Russian):

> "since we are building a nondeterministic mechanism, the priority: failing tests, especially if
> they are based on the output of a learning nondeterministic mechanism, switch them off and put them into
> the history for future checks: how relevant they will still be after training. This we will
> decide later".

**The rule as a whole, so that whoever reads this in a month understands what is happening.**

Red checks are divided into two kinds, and they are treated differently.

**The first kind: the check rests on the output of a learning mechanism.** An expected number, the text
of an answer, an order, a fingerprint, a loss, an accuracy, the choice of a unit, that is, what changes from training.
Such a check is **not repaired, and the product is not adjusted to it**. It is switched off by a skip mark with a
human reason right in the mark (in Russian), and a record is made in this file. The expectation must not be adjusted
to the new output: this would turn the check into an agreement of the code with itself.

**The second kind: the check caught a real defect in the deterministic part.** The honest
path of admission, of issuing a capability, of the register of owners, of the scope, of saving or loading is broken.
Such a check is **repaired at its cause and not by changing the expectation**, and it must not be switched off: it works exactly
as intended.

**If the kind cannot be honestly determined**, the check is not touched but is put before Luba for a decision with a description of
what exactly it states and what the doubt is.

**The fate of the sleeping checks is decided later.** This file does not close the question but keeps it. For
every record a question for the future is named: will this expectation still make sense AFTER training,
and what has to be measured to decide it. The decision is made by Luba and not by the executor or the reviewer.
Until her decision the record stays open, and a sleeping check counts neither as passed nor as
cancelled.

**How to read a record.** Every record names the full name of the check and the file; what the check
states in plain words; why it is switched off and on which exact output of the learning
mechanism it rests; what was observed, the expected and the obtained; the date and whose instruction it is; the question
for the future.

## Records

On 13 November 2026, before this round of work, there were no switched-off checks in the project: the history is started
from zero. The records below are added by the names of the checks and not by their number.

<!-- Records are added below, one per switched-off check. -->

## Open foreign redness put before Luba for a decision — a record of 13 November 2026

**These are NOT silenced checks.** None of the six checks below is switched off, and they must not be
switched off: Luba's rule orders silencing the redness that rests on the output of a learning
nondeterministic mechanism, while these six are about the structure of the code and about reading environment
variables, that is, about the deterministic part that has nothing to do with training. Therefore the section of the
silenced ones above stays with zero records, and these six are recorded separately as **found
open redness of foreign origin**. The decision on it is made by Luba.

All six live in one class of checks, `Tests/ContinuousLearningModelServerCompositionTests.cs`
(the composition of the continuous learning model server).

### What each of the six states

| Name of the check | What it states in plain words |
|---|---|
| `RetainedDpoPolicyComposition_IsInternalAndProgramActivationUsesOnlyTheHostedGateway` | The composition of the retained preference training policy is internal, and it is switched on from the program only through the hosted gateway and through nothing else |
| `RetainedDpoPolicyActivation_ValidReturnsExactContinuationGatewayWithoutModelExecution` | A correct switch-on of the retained policy returns exactly the continuation gateway and at the same time does not launch the model |
| `RetainedDpoPolicyActivation_DisabledIsSuccessfulWithoutLease` | With the setting switched off, the switch-on ends successfully and without a lease of the right to change the domain |
| `DisabledConfiguration_DoesNotReadLegalEvidenceVariables` | With the setting switched off, the product does not read the environment variables that concern the proofs of the teacher's lawfulness |
| `ProductionTeacherClientAndModelServerOptions_HaveNoPublicCallerSurface` | The public surface of the model server does not expose the teacher client, the interface of its inference and the setting of preference training |
| `LegalTeacherAdmissionCapability_IsOpaqueAndUnavailableStartupFailsClosed` | The capability of admitting a lawful teacher is opaque, and an unavailable launch fails closed after reading only its own single switch |

### Three families of reasons

**The first family: the signature of a method diverged, seven arguments against eight.** It concerns the first
two checks of the table. The check looks by reflection for the method of creating an inactive supplier with an
EXACT signature of seven arguments: access to the files of incremental training, the setting of the model,
the model identifier, the revision, an optional root seed, the fingerprint of the training setting, the
cancellation token. In the published code this method has **eight** arguments: after the cancellation token
one more was added, an optional description of the full overlay of the checkpoint. Seven is not equal to eight,
therefore reflection does not find the method and the check reddens. The place: the file of the composition of the retained policy of
preference training in the model server,
`25.ModelServer/DesignConversion/DesignConversionRetainedDpoPolicyBaseComposition.cs`, line
1487; the last commit that edited it is the bridge and the comparison set from the injected supplier (hash
`f54ff8b231b`) of 9 November 2026.

**The second family: with the setting switched off the product reads extra environment variables.**
It concerns the third, the fourth and the sixth checks of the table. The check replaces the reading of the environment by
its own stub, which throws a refusal for ANY name except the switches that belong to the
checked piece: thereby it states that a switched-off product reads nothing more.
The observed reason is exactly this refusal: for two checks with a human text about reading outside
their switches, for the sixth a refusal without a text, because its stub throws
an empty refusal. The reading happens in the catalogue of the outputs of one lesson called from the launch of the model
server.

**The third family: a forbidden setting sticks out of the public surface.** It concerns the fifth
check of the table. The public route methods of the model server accept in their arguments the setting
of preference training, which the check keeps in the list of what is forbidden to be shown publicly, together
with the teacher client and the interface of its inference.

### A proof of independence from the edit of the owner check, with an honest boundary

It is proven **by reading and not by a run**, and I say this directly.

What exactly was read: the file of the composition of the retained policy in the model server did **not
change at all** in our slice: it is not among the changed files, and its last edit belongs to a
foreign commit of 9 November 2026 (hash `f54ff8b231b`); an edit of the owner check physically cannot
change the signature of a method in an unchanged file. The number of arguments does not match: seven are expected,
eight are published. The catalogue of the outputs of one lesson was edited by a foreign commit of 11 October 2026, and the
file of the checks itself on 4 September 2026. And the main thing: the results file of the run of this class has **zero
mentions** of any of the places changed by us: neither of the register of owners, nor of the capability of changing
weights, nor of the table of identifiers of live parameters, nor of the fingerprint of the changed weights, nor of either way of issuing
the trainer's capability.

**What this proof does not give:** it is not confirmed by a run on the code without our edit.
Such a run would require mutating commands of the version control system, which are forbidden to the executor of this
work order. Therefore the statement "these six were red before the edit too" stays proven by
reading and not proven by a run.

### The numbers of the run and why the redness lay unnoticed

The run of the class of the composition of the model server on 13 November 2026 gave **177 records by the names of checks: 171
passed, 6 reddened**. The numbers were counted by the actual lines of results and not by the field "total":
it counts only what was selected by the filter and does not prove full coverage.

Why this was not noticed earlier: among all 159 former result files of runs lying in the tree of
checks, **not one contains this class at all**. The class had not been run for a long time, therefore a foreign
change of a method signature and a foreign extra reading of an environment variable quietly lay red.

### What is required from Luba

To decide for each of the three families one of two: either to repair the cause under a separate card (return the
signature of the method to the expected one or update the expectation to eight arguments; remove the extra reading of
environment variables with the setting switched off; remove the forbidden setting from the public
surface of the routes), or to recognize the checks themselves as outdated after foreign edits and assign
them a new fate. Until Luba's decision this record stays **open**: the six checks are not silenced,
not repaired and not declared unimportant.

## An independent confirmation of the six red ones by a run of neighbours — a record of 13 November 2026

**This is a record of evidence and not a switch-off of checks.** Not a single check is silenced or
changed by this record. The record was made because otherwise the numbers below will disappear together with the session: the results file
of the run lay in the draft folder of the session and was not carried into the repository, therefore they can be checked
only by this record. Whether the results file itself has to be archived is decided by Luba.

**What was run and what was obtained.** On 13 November 2026 thirty-six neighbouring classes of
checks were run. **2965 records by the names of checks were obtained: 2496 passed, 451 failed, 18 not executed**,
that is, **469 did not pass**.

**Why the verdict is read by names and not by the summary.** The summary field of the environment in the same results file
contradicts itself: it shows zero not executed with eighteen records of exactly this
outcome. So the summary cannot be trusted, and the count goes by the lines with the names of the checks.

**Why the run was interrupted, I name the reason directly.** The run was stopped by the architect: the architect ended the
host process of the checks (process identifier 21168), because the run was proving anew code that was
already published and held locks on the assembly of the checks, hindering the current work. This is neither a failure of the environment nor
a refusal of the product, and it must not be passed off as them.

**An independent confirmation of the six red ones.** In this wide run:

| Class of checks | Records by name | Red |
|---|---:|---:|
| Logical units of the recipe | 95 | 0 |
| The composition of the continuous learning model server | 177 | 6 |

The six red ones are **the same six names** as are listed in the table of the section above. So these six
are not an artifact of a narrow run: they are reproduced in an independent wide run.

**The honest boundary of this confirmation.** The run went on the code **WITH** the owner edit. Therefore the
statement "these six were red BEFORE the edit too" is still proven only by reading
unchanged files and not by a run. The confirmation above strengthens the proof but does not remove this
boundary.

**Separately and honestly about an unchecked number.** The executor of the previous work order reported 29 records and zero red ones for the class
of the bridge of the translation trainer. The architect's search did **not find** this class in the results
file, therefore the number is recorded as **reported and not confirmed**.

**The link between the failures and the owner edit: there is none.** Of the 469 checks that did not pass **zero** mention
any changed place: neither the register of owners, nor the capability of changing weights, nor the table of
identifiers of live parameters, nor the fingerprint of the changed weights, nor the live identity of parameters, nor the
server admission of a lawful teacher, nor any of the named refusal codes. This was checked by the names
of the checks, the names of the classes and the texts of the refusals.

### Foreign redness of 469 checks: the kind is not determined, it is for the owner's decision

These 469 checks that did not pass are **not classified by kind and not silenced**. The reason is named
directly: an expectation that rests on the output of a learning mechanism can be told from an ordinary
structural error only by an analysis of every family in substance, and such a work order was not
issued. Silencing blindly is not allowed: Luba's rule orders silencing only the redness that rests on
the output of a learning nondeterministic mechanism.

The largest families by the first ninety characters of the refusal text:

| Records | How the refusal explains itself |
|---:|---|
| 165 | a divergence of strings from position forty |
| 116 | a code of training the documentation that belongs to the repository was expected, another one came |
| 48 | a mismatch of the profile of continuing training, where the raw state of the continuation requires an exact profile (three groups in total) |
| 27 | the preparation failed earlier than the expected decision about quality |
| 13 | the exact training material exceeded the capacity of the model window |
| 13 | the value one was expected, zero was received |

None of these families concerns the owner edit. A decision on them is a separate card, and
only the owner can open it. Until her decision this record stays **open**: 469 checks
are not silenced, not repaired and not declared unimportant.

## The redness of training the documentation is not from the owner edit — a record of 13 November 2026 (the second of the day)

**How to read the record.** Nothing is switched off or silenced. This is an observation confirmed by
measurement: the numbers are named, the checked involvement is named, the boundary of knowledge is named.

**What was observed.** A run of the family of the prepared continuation together with the product classes
of training the documentation, without an output filter: 661 checks, 454 green, 207 red, 45 minutes.
A separate run of the remaining classes of training the documentation: 138 checks, 133 green, 5 red.
The breakdown of the redness by class: the prepared baseline of training the documentation has 81 red
with 353 green; the coordinator of publishing the training of the documentation has 125 red with 29 green;
the entry point of training the documentation has 1 red; the executor of server training of the documentation has 5
red with 11 green.

**Which reason is named by the product boundary itself.** `DPO_CONTINUATION_PROFILE_MISMATCH` prevails
("the proof of the continuation does not match the execution"): about 146 of the 207 red ones name
exactly it, directly or as observed instead of the expected code of the documentation level. Next to it stand
`DPO_EXACT_MATERIAL_CAPACITY_EXCEEDED` (21) and the refusals of publishing the training derived from them.
None of the 212 red lines names the codes of the owner check
(`DPO_TRAINER_DECLARED_OWNER_OVER_FOREIGN_WEIGHTS`, `DPO_TRAINER_WEIGHTS_CLAIMED_BY_ANOTHER_OWNER`,
`DPO_TRAINER_EMPTY_WEIGHTS_IDENTITY`, `DPO_TRAINER_DECLARED_OWNER_WITHOUT_PROJECT_RECIPIENT`).

**The involvement of the owner edit was checked by measurement and not by reasoning.** Both product
edits of the transfer were temporarily neutralized right in the source: the check of the owner was returned to the
verbatim former condition "performed only with a named project recipient", and the capture of the
recipient on the ordinary branch of the trainer factory was bypassed. On the neutralized code the same checks were
run anew, and the sets of results matched BY NAME AND BY OUTCOME: 52 lines against 52 for the
representatives of the two reddest classes and 16 lines against 16 for the class of the training executor;
there are zero divergences in both directions. The message and the place of the refusal matched verbatim. Both probes were removed, no traces
were left in the edit.

**What follows from this and what does NOT follow.** It follows that this redness existed before the transfer
"a lesson reaches exactly the project that ordered it" and was not caused by it. It does NOT follow that it is
unimportant or that training the documentation works: it is red on these paths, and I say this directly
and do not hide it behind a green target class.

**The kind of the redness is not determined, the decision is the owner's.** The files of these checks lie outside the list
of files permitted to this transfer, therefore I am not entitled either to switch them off with a human reason or to repair them
at their cause. The record stays **open**: 212 red checks are not silenced, not
repaired and not declared unimportant.

## 13 November 2026 — foreign redness of neighbouring sets during the transfer "lawful explicit joint ownership of an overlay"

The record was added by the architect at the acceptance of the work item "Lawful explicit joint ownership of
an overlay" (number 120 in the single registry of transfers), the code commit is `e21e46c8e4c`. Nothing above was
overwritten.

**What was run.** A neighbouring set by the real radius of the edit: incremental training, the admission
of a lawful teacher, the training of capabilities and those sets of preference training that go through
the trainer and the admission. One and the same filter was run **twice**: before the third round of the repair and after
it, on different states of the source. The first run: 1526 green, 39 skipped, 16 red.
The second: 1528 green, 39 skipped, 15 red.

**The main observation: the sets of red ones matched verbatim except one line.** Fifteen names
matched completely between the two runs. The only divergence is
`RepositoryOwnedDpoDatasetManifestTests.Resolver_ActivePartialSealWaitIsBoundedAndExistingOnlyNeverCreates(sync: False, existingOnly: False, cancel: True)`:
red in the first run (`Assert.False`, `False` was expected, `True` was observed), **green in the
second** on the same data set. This removes the former uncertainty about this line: it is
**timing-unstable** (a race between a bounded wait and a cancellation) and was not broken by the edit. Before,
by its message, this was only a supposition; now it is an observation of two runs.

**Six of the fifteen are already recorded above**: the very red ones of the class of the composition of the model server of three
families of reasons that wait for the owner's decision: the opacity of the capability of admitting a lawful
teacher, three checks of the retained preference training policy, the reading of environment variables with
the setting switched off and the public surface of the teacher client. They match name for name.

**The other nine were analysed by name from the observed message and not by similarity.** Five checks of the
root training seed: their file of checks and their product code have **zero** mentions of any
of the types touched by this edit, so the edit cannot reach them. The check of the internal
surface of file access fails on an assertion that forbids public types with the word `Handle`
in the name, and such a class (`CodeDocumentationStudentHandle`) lies in an untouched file of the student
generation. The guard of the divergence of training fails with a refusal of access to the folder
`TestResults\executor-pre-fix-temp-...`, which was inaccessible before this work began. Two
checks of the live local set fail on the state of the setting "invalid" instead of
"enabled": this is the environment and not the code.

**A mechanism that was worth fearing was checked separately.** The edit adds a property to a **record**
(`record`), and for records the equality, the hash and the text representation include all properties. A search over the
product showed that a fingerprint is not taken from this record in this way anywhere, and the default of the
new field is an empty array shared by the whole process, therefore for records with the default the comparison and the hash did not
change.

**The kind of the redness of these nine is not determined, the decision is the owner's.** Their files lie outside the list
of files permitted to this transfer. The record stays **open**: none of the nine is silenced,
repaired or declared unimportant. The sixteenth line (the resolver) is reclassified as
timing-unstable and is not silenced either.
