# Questions to the owner — one list, 10 November 2026

Before composing it I ran a closing sweep: each item is reconciled with the standing
requirements and with my authority. What the architect could decide is decided and
moved to the section "decided myself, I do not ask". Left for the owner is only what
cannot be closed by architecture, a safe default, a reversible route or
a mitigation.

All numbers are checked by commands in this shift, and not taken from memory. Where I
corrected my own number along the way, this is marked directly.

---

## A. Decisions of the product and the policy — you are needed

### 1. The experiment cards and the substitution of binary files on 2 November — the widest item

The commit `187b54b8844` of 2 November 2026 with the message «local bin files» replaced
**6240 binary files**, of them **6024 under the catalogue of experiments**. Consequence:
**any experiment card that pinned a checksum of the weights before 2 November 2026
is now outdated against the tree.**

An example established by the discovery: the donor of the training check of restoration
is declared in the card as 47 899 519 bytes, the path holds 47 899 153 — a difference of
366 bytes and another checksum. The declared bytes are intact in the local
storage of large files.

What needs to be decided: (a) return the declared bytes to the paths from the cards;
(b) re-pin the cards to the present bytes — then the numbers of the panels and the preference
differences in them stop referring to these files; (c) mark the affected
cards as historical. This blocks any transfer whose card pins a
checksum of the weights.

**The mechanism is established and measured, and it is worse than what is written in your work row.**
The corruption is the removed carriage-return bytes `0x0D` before `0x0A` inside binary
files. Work row 124, "a late mass commit corrupted the published
binary evidence of the experiments with line breaks", says "reduced **3771**
binary pointers". A measurement by the size field in each pointer, executed
by two independent runs of the executor and separately rechecked by me:
**6201 of 6201 shrank**, zero grew, zero kept their size, in total
**622 840 bytes** were removed.

That is, the register's 3771 is **an undercount by 2430**, and the undercount sits entirely in one
tree: for the bucket `experiments-v2/RP01-MICRO` the register gives 1039, the measurement 3469.
The cause is named: the count relied on the summary `git diff --numstat`, and it puts
a dash instead of numbers for files to which Git attributed the binary sign, and there are
2438 such pointers in the commit. Among the undercounted are weight checkpoints of
47 899 519 bytes each, that is, exactly the class of files to which the cards
of the experiments refer.

The class of the difference is checked byte by byte on 48 paths, one from each of 34 buckets
plus 14 text ones: **48 of 48 are only a removed `0x0D` before `0x0A`**, of another class
zero; from 2 to 368 bytes per file were removed. The meter is checked on a reference, including
a check that it keeps a single `0x0D` without `0x0A`. For the other 6153 paths
the class is not proven, and the instruction of row 124 to prove the class for each file
before the restoration remains unfulfilled.

The pre-change bytes are intact: all 6201 pre-change fingerprints are extracted (unique
2027), and **all 6201 are found in the local storage of large objects**,
zero are missing. The restoration is possible today, without a call to the remote.
The canonical weights are not affected: under `training-artifacts/` there are six paths and all six
are additions.

**A decision that was not in this list before:** the number in work row 124
is wrong. Only the owner can fix it — I do not edit the register and the cards by
your ban. Variants: (a) fix the number to 6201 and the breakdown for the bucket
`experiments-v2/RP01-MICRO` to 3469; (b) leave it as is and record the correction
as a separate note; (c) rewrite the row entirely under the established mechanism.
Until the fix any work order on this row will rely on an understated area.

**Separately about my error in these numbers.** I first claimed that of 6201
only 3771 shrank, and 2438 "kept their size at another fingerprint". That was
wrong: I derived "the size did not change" from the absence of size rows in the summary, that
is, I took the silence of the tool for a measurement. The executor refuted me
with numbers, I rechecked its argument with my own run and withdrew my correction
completely.

### 2. The training check of restoring a damaged state (row 44) — four inputs

The discovery is closed, the facts exist. I do not assign the transfer, because
four inputs hinder it, and each requires your word:

1. **The common frozen set is absent in the repository and in the history.** A search
   of additions over all branches gave an empty output. The exact 1135 bytes lie outside
   the repository, and the path to them is written as a constant in the source of the probe
   (`experiments-v2/RP01-MICRO/CDG18/host/CollisionPostBatchRecoveryProbe.cs`,
   lines 70-71). Bring one file into the repository or explicitly allow reading
   the external path? The card requires in the same catalogue also a passport file,
   which is also absent.
2. **The assigned donor is substituted** — see item 1 above.
3. **There is no support project and no common launching scenario** — the ready commands
   of the card have nothing to be launched with.
4. **An exact selection of checks is unreachable**: of 11 contract selection cases four
   belong to a missing class of another's work, six to a missing
   class of this one. The promised "13 cases per stage" will not be found today by any
   discovery.

### 3. The lesson «please» → «пожалуйста» for the translation panel (row 64)

The row requires first to prove the preservation of the mandatory word. The word is in none
of the four learned answers of the panel, therefore the strict reference of the fifth row is
unreachable at any arrangement of addresses — this is a property of the data, and not a result of a
run. Is a separate experiment needed, with a training and an exam part, which
adds this lesson? Without it the gate is impassable in principle, and I did not
assign the transfer.

### 4. The unavailable repository set of training pairs: refuse or go to the fallback path?

Now the product refuses closed, and now the mechanism is named exactly — the former
explanation in the code was wrong and was fixed in this shift:

- the executor of the thin client really creates the reconciler of the improvement
  cycle without its own artifact base
  (`44.DesignConversionDomain/DesignConversionThinClientJobRuntime.cs:693-699`);
- but the wrapper of the authoring strategy of the teacher is attached **one level higher** by the
  public submission entry itself when an artifact base is present
  (`25.ModelServer/DesignConversion/DesignConversionModelServerApi.cs:366-371`),
  and the reconciler keeps it as is
  (`…ImprovementLoopCoordinator.cs:430-435`);
- therefore the refusal happens at the **first** call of the set resolution, and not at the
  second, and the exemption for a clean miss is dead not because the branch is unreachable, but
  because the reconciler itself has an empty artifact base.

The check guards this observation, but the correctness of the behaviour is your choice.

### 5. Line endings and spaces in the evidence — the storage policy

Two collisions with the gate, analysed today down to the bytes:

- the journal of the independent check of the first attempt is written with Windows
  carriage returns: 399 lines, 399 returns. The trailing-space gate marks **each**
  line of such a file;
- the product diff file contains two **single spaces** in lines 33 and 38 —
  this is how the unified diff format records an empty context line.
  Removing the space means spoiling the diff.

There is zero real space garbage in the submission. I did not suspend the gate and did not
edit the bytes of the evidence: I ran the gate with an exact setting which
does not count a carriage return as an error, and checked the setting on a known
positive and negative example.

What needs to be decided, because `.gitattributes` is yours: (a) add a rule
of normalizing line endings for `artifacts/fbe/**`; (b) disable the check
of spaces for `*.diff`, where the space is required by the format; (c) change nothing and
keep running the gate with the exact setting. My proposal is (b) plus (c):
the normalization (a) will change the stored bytes of the evidence, and
executor records refer to them.

### 6. Ignore rules against your law of evidence

Your law: all evidence is submitted to the repository. I checked the breakdown by the
winning rule for each path — **I correct my former number**:

- total ignored paths in the work catalogue: **335**;
- of them **234** concern your law: 209 by the rule
  `/artifacts/test-results/` and 25 by the rule `/artifacts/evidence/`;
- the other **99** are ordinary build output by the rules `**/obj/` and `**/bin/`,
  and nobody wants to submit it;
- plus 2 explicitly named files of the source journal.

My evidence catalogues are not affected — they have zero ignored paths,
checked both by an enumeration of the tree and by an analysis of the winning rule. Keep these
rules?

### 7. The accumulation of the result catalogues of quality checks

There are **80** result catalogues in total. Before this shift 60 were tracked, now
all 80 are tracked — twenty were submitted by this shift. Each next publication
will bring new ones. Continue accumulating, start ignoring, or keep
a separate policy?

### 8. The requested model is unavailable

In each work order I request astra 6 UltraCode, and the environment of all executors
reports Opus 5 (exact identifier `claude-opus-5`). In this shift this was the answer
of **all executors without exception**; each packet names the discrepancy,
nobody made an arbitrary substitution. Continue requesting astra 6, or
record the actual one in the work orders?

### 9. An inaccessible catalogue inside the run results — your hand is needed

The temporary catalogue of the executor
`TestResults\executor-pre-fix-temp-4d184b44393c4402b224f753e8787fc7` could not
be deleted. The exact operation and the exact error: `Remove-Item -LiteralPath <path>
-Recurse -Force` → `Access to the path
'…\1b1d16f3613f4498adc6c7dcceee9e01\a4-1-preflight-default-step\candidate-payload-custody'
is denied`.

What is established only by reading: this catalogue exists; **reading its access
rights is also refused** (`icacls` reports «Access is denied», processed 0,
failures 1), while its parent has ordinary and inherited rights. The name of the catalogue is
"passing authority for the cargo", and it looks like the check deliberately closed it
to model a loss of access, and did not return the rights. There are no live builds and runs:
not one build process, test host or run in the system.

Why I did not continue: the exact rights entry cannot be proven — it cannot be read —
and taking ownership of the catalogue is a change of the security settings, which is outside
my authority. I also did not delete the subtree partially: that would leave
half of the sandbox and remove the possibility to investigate later.

Your action is needed: delete this catalogue from a shell with administrator rights,
or explicitly allow me to take ownership and return the rights. There are zero tracked files
inside, the run results catalogue is ignored by the rule of line 24, so
this does not influence the content of the repository.

---

## B. Historical notes in your files — your decision

### 10. The card of row 32

It still prescribes the opposite of the accepted behaviour without a historical
note.

### 11. The transfer card "index of identity pairs" (number 52)

It is outdated against the live code: it prescribes an object field next to a class field and
a cleanup at the restoration, and in the live code there is no such field at all — the journal
is a property of an immutable version record. The line numbers of the card and of the register
are also outdated. Important: the action column of the register itself prescribes **exactly what
was done** — a local set next to the working list. That is, the card is outdated,
and not the register.

### 12. A discrepancy of the order in the journal for row 16

And the message of the commit `0ca0f87474f`, which claims a transfer that is not in its
files. I do not rewrite the history; whether a note is needed in the planning files is yours.

---

## C. What I propose but do not start without your word

### 13. The rule of checking a meter on references

I propose to make it a standing requirement: **no number gets into
evidence until the meter is checked on a known positive and
a known negative example, and this check is recorded next to the number.**

Why I ask exactly you: I cannot change the agent rules by your own ban, and
this rule closes the most expensive class of errors of this shift. During the shift I caught
six of my own instrument misses, and one of them — a broken
carriage-return meter — almost cancelled a right finding of an independent
check. Checked facts about this shell: `grep -c $'\r'` gives a non-zero
number even for a file without returns; `grep -caP '\r'` gives zero even for a file with
returns; `cat -A` eats a carriage return, because it reads in text
mode. `tr -cd '\r' | wc -c` and an analysis through `od` work.

### 14. A false product label

The stop reason is called "the candidate strategy failed", although on this
route the candidate strategy is not queried at all — the list of calls to it is empty.
The label is misleading. This is a defect I can assign as a separate
product slice, but it is outside the transfer queue, and the executor places are
limited to two. Assign it?

### 15. Store a pair once with a multiplicity

The gain in space and the damage to the answer in row 64 are inseparable only because
removing a duplicate changes the composition of the nearest neighbours. If a pair is stored once, and
the former effective weight is fed into the ranking, space is saved without a change of the
answers. But this changes the input of the ranking, and the card forbids changing the ranking
— so this is not a transfer, but a new experiment. Assign the experiment?

---

## D. Decided myself, I do not ask — for your information

- **The transfer route of row 42:** a local set, without an object field. The field
  would remain changed at an unpublished batch and would break the indivisibility of the
  publication. It coincided with the action column of the register verbatim. **The slice is accepted**
  after three independent rounds and my personal check by the diff, and published.
- **I do not assign rows 34 and 35 for a transfer:** the measurement on the time axis turned out
  overestimated and one-directional, that is, your threshold "a significant improvement without
  a significant worsening" is inapplicable on these data. This is a refusal by your own
  criterion, and not a separate decision.
- **The placement of the fixture descriptor of row 44:** in the existing project of checks,
  and not as a new assembly — the register row allows "only the assigned coverage",
  a new project exceeds it.
- **A dead pair of assertions in the fifth check of the transfer** (lines 338-339):
  found by the executor, confirmed by me and by an independent check — three readers
  independently. I do not return it into the accepted slice: reopening the accepted for the sake of
  a non-blocking cleanup is more expensive than assigning a separate row. I will assign it after
  the publication of the bridge slice.
- **The wrong breakdown "9 in the root / 19 inside"** in the evidence of the transfer
  (right is 10 and 18): it was I who required filling an empty record and accepted it without
  checking the number. The fix goes **by a subsequent commit**, I do not rewrite
  the history. The slice is accepted in substance — its sensitivity is proven by
  mutations.
- **I made the trailing-space gate exact, and did not suspend it.** I analysed it down to the
  bytes, checked the setting on references, kept the bytes of the evidence.
- **Carriage returns in run journals** I do not consider a defect: they are created by
  `dotnet` itself on Windows, and rewriting the output of a tool means spoiling the
  evidence. I name the boundary explicitly.
- **The catalogue of the former bridge attempt I submit as is**, I do not rename it and do not
  delete it: this is evidence, and the architect does not edit another's result.
- **The cleanup debt — I withdraw my former wording, it was wrong.**
  I recorded `.codex-test-temp` as a cleanup debt. I checked: there are 84 files in it,
  and all 84 are tracked by Git — both in the index and in the published head.
  They were added by exactly one commit `9d1a94ec80e` of 9 November with the message "The catalogue
  of trials is restored by a real run and added to the repository". That is, this is
  **deliberately published evidence, and not garbage**, and your law of evidence
  forbids deleting it. The ignore rule (line 22
  `.gitignore`) does not act on already tracked files — this is worth knowing,
  because at a deletion and repeated addition the catalogue will not come back.
- **My process defect, named without discounts:** I indexed files while
  an independent check was reading the index, and one of its observations because of this
  stopped being reproducible. The content of what was checked is not affected. A rule
  for myself: while a check that reads the index is running, do not touch the index.

---

## Added on 10 November, after the fifth round of the bridge check

### 16. Two unmarked carriers of an outdated number in others' verdicts — mark them or leave them

**What happened.** The executor of the bridge rework admitted that the editing tool
overwrote the hygiene journal of the seventh step and reduced the line endings: there were 8 pairs
of return-feed, there became 0. It marked the outdated number in all three places
which it owns itself, and there is nothing to restore the distribution of the pairs with — the file is not
tracked, there is no pre-change object in the storage, I checked this.

**What remained.** The same outdated number "8 pairs" stands in two more places, and these are
others' verdicts, which the executor is forbidden to edit by a rule:

- the verdict of the third round of the independent check, line 288 — "there are 8 pairs in it";
- the measurement journal of the fourth round, line 160 — "8 pairs, single 0".

I checked both verbatim. The executor acted correctly by not touching them.

**What this same pair gives in favour of honesty.** The measurement journal of the fourth round
was recorded at 03:19:42, and the corruption happened at 03:50:34 — that is, the size of the loss
is confirmed by an independent measurement made half an hour before the corruption, and not by the word
of the one who spoiled it. I also checked this by the edit time of the files.

**What I expect from you.** One of two: either mark both carriers with an inset "the number
is historical, the current truth is zero pairs, the cause and the date" without changing the number
itself; or leave them as is, considering the verdict of a round inviolable. The rule about
keeping outdated numbers with the current verdict next to them speaks in favour of the first,
and the rule about the inviolability of another's verdict in favour of the second. It is not me who can
resolve this contradiction.

### 17. The declared baseline of checks "0 failures" in this family is in question

**What I found.** Analysing the bridge slice, I looked whether the removed test failed on the
published code. I found in the repository a run journal where it fails verbatim:

```
SubmitAndEvaluateAsync_PublicRepositoryOwnedDpoContextReachesSubmitPathCandidateUpdate [FAIL]
Error Message: Assert.Single() Failure: The collection was empty
```

And this is not a single failure. I recounted myself: in the same journal **15
different tests** fail in four classes — eight in the class of the checks of the model server
of design conversion (including the removed one), three in the class of the composition of the server
of continuous learning, three in the class of storing training pairs and one in the class
of the execution of tasks of the thin client. The names of all fifteen stand in the journal with
the failure mark, and the journal at the same time is called "green run number four".

A correction to my own first count: at first I wrote "at least two more
tests". This was true as a lower bound and untrue in meaning — the number
understated the picture sevenfold. I correct it before the publication, and not after.

**Why this matters wider than one slice.** The main rule file of the project declares
the baseline "no less than 1488 passed, 0 failed" dated 28 May 2026. One of
the eleven skills which I just read for the first time says verbatim:
zero failures means zero failures over the whole suite, and the label "it was before us" has no
weight; such a failure is either fixed or postponed with your named
permission.

**What I did not prove.** On which exact state of the source that journal was taken I
did not establish: it belongs to another slice. Therefore to claim "there are failures at
the current head" I have no right. I assigned the executor to establish this by
a run on the published code, and its numbers will be the first real
observation.

**What I expect from you when the numbers come.** If the failures are confirmed: fix them
as a separate work row, or declare a postponement named by you. And separately —
whether to rewrite the declared baseline in the rule file, because this
file is edited only by the owner.

---

## Added to the section "decided myself" — for information

### A violation of your rule about skills: found by me and closed in the same stretch

You repeated the rule: if there are more skills that were not opened, this is a
violation of the first rule. I checked not the skill catalogue of the project, but the whole
repository by the Git index and found eleven skill files which I had not
read: nine in the catalogue `.skills` at the root of the project (3393 lines), two in
`.kiro/skills` (57 lines) and two descriptions of the boundary of the product skill library
(37 lines). Three files in `22.AgentAlgorithms/Skills` are the source code of the product, and
not agent skills.

All eleven are read entirely, 3450 of 3450 lines. This was a real
violation: the rule says "all", and I checked one catalogue. There is no question to you
here — I write for information, because the rule is yours and the violation is mine.

Of what was read, important for the project: `.skills/DNA-DOTNET-TRANSLATION.md` is
the only one of the eleven written directly for .NET. It sets the gate of build and
run at the beginning and at the end of each phase and the rules of honesty of the checks: assertions
of a tensor shape and of a range of values are meaningful, and a single check "the result is not
empty" is a stub. The other eight files `.skills` are a legacy of your project in
TypeScript, and two of them declare themselves outdated wrappers, referring to
the acting files in `docs/skills`.

---

## Added on 10 November, after the independent check of the slice about equal votes of neighbours

### 18. The same defect is found in two more predictors of the product — whether to open work on them

The independent check of the transfer slice about equal votes of neighbours by methods
voiced a guess that the neighbouring predictors carry the same defect, and itself
marked it as unchecked. I checked it by the live code — the guess is right.

What exactly. In the fixed method predictor an equal vote is resolved by
closeness: first the number of votes, then the smallest distance in the group, and only
then the spelling of the label, with a culture-independent comparison
(`12.SemanticCompiler/Prediction/MethodKnn.cs`, lines 356–359). In the two
neighbouring predictors this step is absent altogether:

| File | Lines | How an equal vote is resolved |
|---|---|---|
| `12.SemanticCompiler/Prediction/StructuralKnn.cs` | 219–222 | by the spelling of the label, the distance does not participate |
| `12.SemanticCompiler/Prediction/FileActionKnn.cs` | 173–176 | the same |

Evidence: `grep -n 'OrderByDescending\|ThenBy\|GroupBy\|First()'` over both
files showed the chain "group by the label → descending by the number of votes →
by the label → take the first". There is no step with the distance in either. Besides, in both
the comparison of the label goes without an indicated comparison rule, that is, it depends on the
culture of the environment, while in the fixed method predictor this is indicated explicitly.

The consequence in meaning: when the votes are equal, these two predictors choose the answer
by the spelling of the name of the label, and not by the similarity to the query. This is the same logical
error of giving out the right answer which you allowed to fix with the first
priority.

Why this is a question to you, and not my decision. Your first item is limited to transfers
from the folder of fixes by experiments, and behind this gap there is no experiment there: it was found
in passing by a check. Adding work to your queue is your decision, not mine, and I
do not touch these files without your word.

What I propose, if you agree: two separate work rows, one per
predictor, with the same discipline as in the accepted slice — its own panel
of equal votes, a proof of reddening by a mutation, a positive and a
control case through the ordinary path. They should not be merged into one row:
each predictor has its own data and its own panel, and a common panel would hide
which of the two is really checked.

Separately the same check named a boundary which I confirmed and which is important
for all three predictors: on a panel where the group of equal votes has exactly one
neighbour, the smallest distance equals the average, therefore a replacement of the folding method
is not distinguished by such a panel. Any future panel of equal votes must
contain a group with two neighbours at different distances, otherwise the proof of
sensitivity will turn out narrower than it looks.

---

## Added on 10 November, after rereading the rules: two items I take off you

Having reread the stack of rules anew (this is a requirement of the owner before each task), I
ran the sweep of standing requirements over the already composed list once more and found
**two items which the owner does not need to decide: a standing requirement of the project
already answers them.** The rule says directly: an item answered by a standing
requirement counts as closed, and not as waiting for the owner, and the verdict must
quote the answering requirement.

**This is my own miss.** The header of this list claims that the sweep was
run before the composition. It was run, but these two items passed through it.
I found them not by a new observation, but by rereading the rules — exactly for this
the rereading is needed.

The original wordings of items 8 and 9 above **I do not delete and do not edit**: they remain
as a history of what I asked. Below is the current verdict.

### Item 8 "The requested model is unavailable" — CLOSED by a standing requirement, not your question

The answering requirement is the gate of the configuration of the model and of the reasoning effort in the main
rule file of the project. It says verbatim: the common identification text
of the system or the developer is not by itself a proof of a downgrade; if
there are no exact run metadata, and the work order explicitly requires the needed model and effort,
the work continues with the record "mode confirmed by the work order", and a stop only on
the basis of the common identification text is a false downgrade stop and
a loophole of a premature stop.

Application to my item: in the work order I request the model you named, the environment
answers with its common identifier, nobody made an arbitrary substitution, and each
packet names the discrepancy. By the standing requirement this is exactly the case which
is resolved without you: I continue requesting the model you named and record in the
packet "mode confirmed by the work order". The requirement does not tell to stop the work or to rewrite the work orders
under the actual identifier, but directly forbids it.

What this does NOT close: if a concrete
contradicting value appears in the run metadata — not a common identifier, but exactly another value of the reasoning
effort or another model — the requirement tells to warn and to stop, and
then this comes to you again.

### Item 9 "An inaccessible catalogue inside the run results" — I take it off you: the rule forbids making this your task

The answering requirement is the first-screen cleanup rule in the main rules file
of the project. Its exact construction: if bounded read-only checks have proven
neither a process identity nor an access-control entry, one must report the exact blocker,
continue all other safe cleanup targets, and **not** leave the garbage
silently, **not** ask the owner to remove it and **not** fall back to a copy or
quarantine.

That is, the rule lists a request to the owner as a FORBIDDEN outcome, on a par with
silently keeping the garbage. My item 9 asked for exactly this, and in this it was
wrong.

The second restriction, independent of the project: taking ownership of the directory is
a change of security settings, and that is outside my authority under the rules of the environment,
not under your prohibition. Therefore I can neither ask you nor do it myself.

The current honest outcome: **the exact blocker is recorded** (operation `Remove-Item` with the exact
path, the answer «доступ к пути запрещён» (access to the path is denied), reading the access rights was refused too,
zero processed, one failed; the parent directory has ordinary and
inherited rights; there are no live builds or runs in the system). All other safe
cleanup targets were continued. There are zero tracked files inside, the directory of run
results is ignored by a rule, and this does not affect the content of the repository.

If you YOURSELF want to remove this directory, it is yours and you have the right, but I do not
ask you for it and no longer keep this item in the queue of your decisions.

### What remained in the owner's queue after this sweep

There were eighteen items, now there are **sixteen**. I checked the rest again
and confirm that they require precisely your word: an edit of your registry and
card files, a choice of product behaviour, the ignore and retention policy,
historical marks in other people's verdicts, an extension of the work queue to two neighbouring
predictors and a rewrite of the declared baseline level of the checks. None of
these decisions is closed by a standing requirement.

---

## Added on 10 November, evening: I take one more item off you; it was closed by a measurement, not by a decision

I take the item about the **declared baseline level of the checks** ("zero failures") off
your queue. Not because I decided against asking after all, but because I found the answer in
the saved evidence, and a standing requirement of the project orders such an item to be counted
as closed, not as waiting for the owner.

**What I asked.** An external audit found that in the saved regression of the ninth
of November the same two tests fail before and after the change. I wrote down the question:
repair them, rewrite the declared level "zero failures", or keep them as
known failures.

**What was found.** I collected **all** saved result files where these two
tests occur and lined them up by time. On the morning of the ninth of November they are red in
four runs in a row. At 15:46 the same day a commit landed that touched exactly the product
of the first test and the file of the second, with the title «Две красные базовые проверки починены» (two red baseline checks repaired).
And in five evening runs, from 21:33 to 22:53, **both tests are green**, and
there are zero red ones in them.

Along the way I checked a guess that turned out to be wrong: at first it seemed to me that
the failing case of the first test moves, that is, the test is flaky. Having extracted the name
of the case verbatim, I saw that it is always the same case `corrupt` that fails, and
only the order of the records in the file moved. So the failure was deterministic, and
it could be repaired, which is what was done.

**Conclusion: the declared level "zero failures" does not need to be rewritten.** It is reachable and
was reached. There is nothing to repair either: it is already repaired.

**A limit that I name directly, so as not to pass off more than is proven.** The evening
green runs contain 486 cases against 544 and 555 in the morning, that is, it is a
narrower selection. Both tests of interest are in it and pass; this is proven
by name. But "the whole set of the project is green" must not be claimed on 486 cases, and I
do not claim it. Only a full run on the current head closes this, and it is
assigned as the next work order. If the full run shows red ones, the item will return to
you already with numbers, not as a question.

**There were sixteen items, now there are fifteen.**
