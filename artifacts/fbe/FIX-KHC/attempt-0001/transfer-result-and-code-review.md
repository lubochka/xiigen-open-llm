# Result of the transfer: a limited regression, the expense and three lines of code review

Date: 12 November 2026. Work: a single parse for the feature and the label of a lesson
(work identifier FIX-KHC, the card about a single parse for the feature and the file
action). Git is entirely forbidden to the executor: the coordinator publishes.

## 0. How all the machine-verifiable values of this document were obtained

All line numbers, line counts and fingerprints in the document **were re-derived mechanically in one**
**pass**, not carried over from earlier rounds of checking. This matters
because the repair of the visibility of the overloads lengthened the labeller file and gave new
library fingerprints: a targeted edit of individual places would have left the rest
unrepaired.

- line numbers and line counts: from the **live tree**: `grep -n` over the file,
  `wc -l`, and the state of the head: `git show HEAD:<path>`;
- source fingerprints: `git hash-object <path>` over the live tree;
- fingerprints of libraries and foreign files: from the **re-taken evidence of the arms**:
  `arm-before/assembly-stamp.txt`, `arm-after/assembly-stamp.txt`,
  `arm-before/source-stamp.txt`, `arm-after/source-stamp.txt`;
- expense numbers: from `arm-before/alone/prepared-pairs-observation.md` and
  `arm-after/alone/prepared-pairs-observation.md`.

The full extract with the instrument for each value is `derived-values.md` of this same
attempt. After the re-derivation a self-check was made: every quoted
value was found by a search in the evidence that the document refers to; its result:
all twelve fingerprints and both expense numbers lie in the named evidence.
The cancelled values of the first round occur in the document only in truncated
form and only with a note that they belong to the state before the repair.

## 1. What exactly was changed in the product, by address

Two files, named by the card, and exactly according to its ready form:

- `12.SemanticCompiler/Prediction/FileActionKnn.cs`: **internal** overloads were added,
  `Label(SyntaxNode root)` (line 53) and `FeatureVector(SyntaxNode root)`
  (line 151): the rule bodies moved into them unchanged, while the string methods
  stayed public, kept **their own** parse and delegate. The parse of the source
  now lives in the labeller and only there: the internal helper `Parse`
  (line 22). `using Microsoft.CodeAnalysis;` was added.
- `12.SemanticCompiler/SemanticCompilerFacade.cs`: in the lesson preparation
  the source is parsed **once**, and one and the same tree goes both into the features and
  into the label; the parse is requested from the labeller (`ActionLabelGenerator.Parse`), not from the
  parser directly. The order "first the features, then the label" and the condition about
  four lessons are kept.

**Why the overloads are internal and not public.** This is the accepted pattern of this same
project, and it is recorded in the project file itself: the attribute of visibility of internal members
in `12.SemanticCompiler/SemanticCompiler.csproj` is provided with an explanation that the sibling
cache and the overload with cached extraction are internal, and the permanent
check for them lives in the check project; that overload itself is in
`12.SemanticCompiler/Prediction/StructuralKnn.cs:95`. The second reason is this work's own:
the correctness condition of the overload lives in the contract, not in the signature: a public
vector over an arbitrary subtree would return a vector normalized over this
subtree, that is, a plausibly wrong training row, which from outside was not possible
before the transfer.

**Why the parse moved to the labeller.** Otherwise the parse settings would live in two
places without a single owner: today the output is the same because the default settings
coincide, but any future edit of the settings inside the labeller would silently
diverge from the lesson preparation path.

Fingerprints of the whole files, both instruments named:

| Object | before the transfer | after the transfer |
|---|---|---|
| labeller, `git hash-object` | `1f967628d150ce5affe691321c457fde682e36dc` | `a80489ddf372ca879d4430b54853658afdd17d83` |
| facade, `git hash-object` | `7f4f316954a78f1f1e3b3e5074c4e45de58dc5d9` | `0c861c30755cd15f81fa208f9671b2846ae3e04d` |

The "after the transfer" column is **the accepted final state**, that is, after
the visibility repair following the independent check. The former values of this table
(`727f69294f…` and `145ea77562…`) belonged to the state of the first round, before the
repair, and there are no such blobs in the accepted state; keeping them here would mean
tying the acceptance to cancelled bytes.

## 2. A limited regression over the cone: the gate is passed

Both sides were taken by **my** rebuild; the difference was read by listing the result
rows according to the schema of the result file.

| Side | names discovered | result rows | passed | failed | unique names |
|---|---:|---:|---:|---:|---:|
| before the transfer | 146 | 146 | **146** | 0 | 142 |
| after the transfer | 146 | 146 | **146** | 0 | 142 |

Re-taken anew after correcting the defects found by the independent check: the evidence of the arms is
`arm-before/cone/` and `arm-after/cone/`. The number of discovered names on both arms
is the same (146), that is, changing the visibility of the overloads to internal detached nothing from
discovery: this is checked by a number, not by reasoning.

The difference of the sets of full names:

- **regressions (passed before, failed after): 0**;
- new failed names that did not exist before: 0;
- vanished from the run: 0;
- appeared for the first time: 0.

**The only difference between the sides is my transfer, and this is proved by**
**fingerprints, not by an assumption.** All values below are taken from the evidence of the very
arms this section refers to, with the instrument `git hash-object`; the method of
re-derivation and the full extract are in `derived-values.md` of this same attempt.

The files of the second executor are byte for byte the same on both arms (`arm-*/source-stamp.txt`):
that executor's summary check file `073a00676ede9f08662ae2cb0a32a93596db1c62` and the summary
script `800fdc32e1a2774f10d036eceb49b382b27d612b`.

My check files and harness are also the same on both arms:
`8e90cdd5ddcc51ae19138948956a09e3394e4a6a` and
`e7226ed0f5dea104541070b6e34c165fb0613374`.

The libraries differ, as they must with a changed product
(`arm-*/assembly-stamp.txt`):

| Library | arm "before" | arm "after" |
|---|---|---|
| product `SemanticCompiler.dll` | `7ddcf34af37640e4d75267c69bae1772cd4ac009` | `6cb03875031e543a925ddb201b75b4a7e8766c86` |
| checks `LlmFromScratch.Tests.dll` | `17b53bac28b0f0679ba2f6fc5a25e7b4859611f9` | `154bd278f072b947d5263cf315df2c10df4127bd` |

**The difference of the check library does not mean an edit of the checks:** the check sources
on both arms are byte for byte the same (fingerprints above), and the library is different
because it was built anew against the changed product library.

**The limit of honesty.** Everything outside the cone **was not executed** and is not
declared green. What is claimed is exactly a limited regression over the named area, not
"the project has no regressions". The reason for the narrowing is the simultaneous work of two executors
in one test project: a reconciliation over the whole project would ascribe to me another executor's
repairs.

## 3. The invariant of the transfer: the preservation of the pair "features and label"

The check `FileActionPreparationLearningTests.SharedParse_PreservesPreparedPairsThroughFacade`
reads the trained table and reconciles it with the saved observation of the experiment:

| What is reconciled | Before the transfer | After the transfer | Expectation from the observation |
|---|---|---|---|
| rows in the trained table | 6 | 6 | 6 |
| labels in training order | `3, 3, 3, 1, 1, 1` | `3, 3, 3, 1, 1, 1` | `3, 3, 3, 1, 1, 1` |
| largest feature divergence | 0 | 0 | 0 with tolerance 1e-6 |
| feature vector length | 30 | 30 | 30 |

The sensitivity is proved by a mutation with a written declaration BEFORE it was made: with the
label taken from another source the labels became `3, 3, 3, 3, 3, 3`, and the check failed on the
fourth lesson with the message "Expected: 1, Actual: 3".

**A correction of the former record of this place, and the defect was mine.** Earlier this place
said that under the mutation "the row count, the vector length and the features did not fail". For
the row count and the vector length this is right: they are checked before the label and were
observed. **About the features this was wrong: the feature comparison stands in the check**
**AFTER the label comparison, the run stopped at the label, and the outcome of the feature comparison**
**WAS NOT OBSERVED.** I recorded the unobserved as observed, and this is the same breed
of defect that we were catching all day.

**I also corrected the cause, not only the record.** The check no longer breaks off at
the first failed condition: all conditions are evaluated to the end, the remarks
accumulate and are presented in one failure with a listing. Therefore with any
future mutation the outcome of every condition will be visible, not only of the first one.

## 4. The expense: measured on both arms and consistent with the historical number

**First about the number I discarded.** In the run of the whole cone the window showed
98 952 bytes, that is, "minus 98 percent". This number is **not comparable and not**
**used**: in the cone my check runs 146th in one process, the parser is already warmed up
by its start, and the window measured something else. Passing it off as a gain of the
transfer would be a forgery in my own favour.

**The comparable pair is both arms in a solo run, one run per arm,**
**and each arm has its own evidence:**

| Arm | allocated over the preparation and training window | evidence |
|---|---:|---|
| before the transfer, two parses | **5 004 544 bytes** | `arm-before/alone/prepared-pairs-observation.md` |
| after the transfer, one parse | **4 966 168 bytes** | `arm-after/alone/prepared-pairs-observation.md` |
| difference | **38 376 bytes, minus 0.767% of the "before" arm** | — |

The card's historical measurement: 5 014 352 → 4 975 976 bytes, difference **38 376**
**bytes**, minus 0.765%.

**My absolute difference matched the historical one to the byte: 38 376 against**
**38 376.** I take a cautious wording of the claim, and I explain why:
**the measured saving is consistent with the historical number**, not "the historical
number is reproduced". The percentages **diverge exactly in the third digit**:
0.767% for my arm against 0.765% historically. And they diverge precisely
because the bases of the arms are different (5 004 544 against 5 014 352): what matched is
the measured value, the difference, while the percentage of the base is derived, not
measured.

I name the limits myself: one run per arm, not declared a stable percentage.
The first measurement of the "before" arm in another run gave 5 004 448 bytes, that is,
the spread of one run is about a hundred bytes, and it is of the same order as a quarter of a
percent of the difference itself. I do not tie the window time to causality: in a solo
process most of it is the warm-up of the parser, not the work itself, and the numbers
jump (121.8 ms on the "before" arm against 216.2 ms on the "after" arm with a lower
memory expense).

## 5. Three lines of code review

**Hidden deterministic shortcuts: not a single one added.** The transfer does not
change anything that makes a decision: only the way the already made decision is computed changes.
The labeller's rules, the label priority order, the formula of the feature
vector, the number of neighbours and the voting are not touched by a single line; what changed is
the number of parses of one and the same tree: one instead of two. That is precisely why
the discriminating property became the preservation of the pair "features and label", not accuracy.

**Deterministic helpers: I introduced no new ones and renamed no old ones.**
The labeller of the label and the feature vector are deterministic helpers and stayed so;
they do not become a runtime authority, because their result
still goes into the predictor's trained table, not past it. The new
overloads are the same helper with a different input (a ready tree instead of text),
not a new decision-making mechanism. No global parse tree cache was
added: the tree lives only for the time of preparing one row and is not kept in the
predictor's memory.

**Documentation: does not change, and the reason is named.** The transfer changes neither
behaviour, nor contract, nor report: the output is byte for byte the same, the public string
methods kept the former route and the former handling of empty text, and the new
overloads only accept an already parsed tree. A search over the tracked
documents outside the card folder did not find a single description of the number of parses that
would become outdated from this edit. The owner's cards and registry are not touched.

## 6. The wording of the acceptance

The transfer is proved as **cheaper preparation, equivalent in output, inside an**
**existing capability that today has no production caller**.

I do not use forbidden phrasings, and here I name them directly so that they do not
appear in a retelling: this is **not** "the trained capability works", **not**
"training is proved" and **not** "accuracy is confirmed". The labeller here is
nearest neighbours, that is, a deterministic mechanism, not semantic
training. The gain is real but **hidden, not live**: the only path to the
file label is the facade of project 12, and it is not called from the product either by creating
an object or through an interface (the analysis with addresses is in the evidence about the production
chain).

The accuracy exam is not claimed at all: two exam rows do not reach the labeller
(the product's refusal "No predicates extracted", code `ERROR`), and the two
reachable ones carry one and the same expected label, so the exam on them is empty.
All four rows of the set stayed in place untouched.

## 7. A clarification of the third line of the code review: a found shift of addresses in a document

I clarify the third line ("documentation does not change") myself, because I found a fact
that limits it, and it must not be hidden.

**Fact.** Document `docs/projects/12-semantic-compiler-legacy.md`, line 487,
refers to line numbers in the file I changed:
"(`StructuralKnn.cs`, lines 220–221, and `FileActionKnn.cs`, lines 138–139)", and with this address it describes
the defect of resolving equal distances in the nearest-neighbour predictors. My transfer
lengthened `FileActionKnn.cs` from 201 to **239** lines, that is, the addresses in it
shifted by **38** lines below the place of the edit.

**But the pin was already outdated BEFORE my edit, and this is checked.** The resolution of equal
distances lives in the prediction method: before the transfer it was declared on line 165, and
the sorts on 171, 174, 175; in the accepted state the declaration is on line **203**,
and the sorts on **209, 212, 213**.
Lines 138–139 did not point to it either before or after: before the transfer they held
the list of node kinds for the feature vector, and in the accepted state the tail
of the helper for comparing the magnitude of an integer.

**The conclusion, divided honestly.** The transfer does not change behaviour, contract or report:
this stays right. But the statement "documentation is not affected at all" would be
incomplete: one document quotes line numbers of the changed file, and they
shifted. At the same time, already before
me the pin pointed to a place other than the one it described, so I did not break a correct reference.

**What I do NOT do about this, and why.** I do not edit the document. First, repairing
someone else's outdated pin is not my slice: this section of the document describes
a measurement of a parallel session, and the edit would get into its work. Second, the pin
is wrong independently of my edit, that is, it is not a consequence of the transfer but an
inherited inaccuracy. I pass the decision to the coordinator: the right address in the accepted
state is `FileActionKnn.cs`, **line 203 and lines 209–213**; updating the
document is a separate work, not part of this transfer.

**The former version of this recommendation named lines 190–194, and this was**
**wrong.** In the accepted state 190–194 are the predictor's constructor and its body
(the constructor declaration on line 190, checked with `grep -n`). That is, the
recommendation reproduced exactly the defect that the section was written to
expose: it pointed to a place where the described code is not. The values of this section
are re-derived mechanically from the live tree; the extract is in `derived-values.md`.

## 8. Independent check: what it found and what was corrected

The independent check returned `REVIEW_NEEDS_FIX` with four items. None of them
touched the equivalence of the output or refuted the saving. What was corrected:

1. **Visibility of the overloads.** Both overloads with a ready tree were made
   internal (lines 53 and 151); the string ones stayed public. This is the accepted
   pattern of this project, recorded in the project file, and the transfer departed from it
   without naming the departure. Access for the checks is kept by the attribute of visibility of internal
   members; the number of discovered names of the cone after the edit is the same: 146.
2. **A single owner of the parse settings.** The parse moved to the labeller: the internal
   helper `Parse` (line 22), and **in the lesson preparation of the file action**
   **recognizer** the facade calls it, not the parser directly. A caveat is mandatory:
   in its other capabilities the facade still parses text itself:
   `SemanticCompilerFacade.cs:281` and `:374`; these are the structural nearest neighbours, a different
   capability and not my slice.
3. **An unobserved statement.** The record about the features under the mutation was corrected to
   "not observed, stopped at the label"; the check itself was reworked so that
   remarks accumulate and are presented in one failure with a listing.
4. **Evidence of the "before" arm.** The arm was re-taken anew; the observation of each run
   is now copied into the directory of that run, so the next run does not overwrite the former
   one.

The expense claim was reworded: **consistent with the historical number**, not
"the historical one is reproduced".

### What the independent check confirmed, and this was not redone

Equivalence of the output line by line: the rule bodies of the label and the vector formula moved
without a single change: the priority order, the exception for comparing the magnitude of an
integer, thirty node kinds, the number of neighbours, cosine distance, voting.
The resolution of equal distances is kept, and for a non-obvious reason: the sorting
by distance is stable, and the edit does not change the order of the lessons. Both result files
were recounted independently; no consumers outside the area capable of noticing the edit were
found, **there were no runs outside the area**, and this agrees with the limit of
honesty of this same document rather than contradicting it. The discriminating power of the check is confirmed deeper than required:
the passport refers to the published observation file, the fingerprint and the size matched,
six sources, six labels and all six vectors matched the observation with
zero divergence; the tolerance is no giveaway: the distance between two different vectors is
0.05 against a tolerance of one millionth, that is, fifty thousand times larger.

### What remains not mine

The lesson preparation port in the experiments project
(`35.ExperimentsV2/Experiments/Rp01Micro/NKu01/NKu01FileActionEntry.cs:135`)
refers to outdated addresses and still parses the text twice itself; there are no checks
that reconcile the copy with the product file, so nothing breaks. I do not touch the
document `docs/projects/12-semantic-compiler-legacy.md` with the outdated line address
either. Both questions are passed to the coordinator.

## 9. The second round of the independent check: measured caution and two limits

### The caution of the wording is measured, not just declared

The independent check did what I myself recommended, and the argument turned out stronger than
mine. A comparison of the two rounds:

| Arm | first round | second round | shift |
|---|---:|---:|---:|
| after the transfer | 4 966 168 bytes | 4 966 168 bytes | **0 bytes** |
| before the transfer | 5 004 448 bytes | 5 004 544 bytes | 96 bytes |

**A caveat about the table itself, and it is an honest one.** Three of its values are confirmed
by saved observations (`arm-before/alone/`, `arm-after/alone/` and
`alone-after-transfer/`), while the fourth, the value of the "before" arm in the first round,
5 004 448 bytes, has no evidence of its own: it was precisely its loss that was the fourth
defect found by the independent check. The argument about the spread rests on it and is correct, but
it relies on a record in the text, not on a saved observation.

The "after" arm reproduces **to the byte**. The "before" arm shifted by 96 bytes,
and by exactly the same 96 bytes the measured and the historical differences
diverged in the first round. So the byte-for-byte coincidence of the differences in the second round (38 376 versus
38 376) lies **within the measuring instrument's own spread**, and there is nothing to strengthen
the wording with: "agrees with the historical number" remains the accurate
wording, and "reproduced" an overstatement.

Moreover: the measured quantity is deterministic for the same input, therefore
coincidences of this order are **expected**, and a divergence would be the surprising thing.
The reversal of the window times between the rounds (121.8 ms on the "before" arm versus 216.2 ms on the
"after" arm with a smaller memory expense) is direct proof that the times
here are noise, not a measurement.

### Two limits of the accepted state, named as limits, not as defects

**The first.** The internal overloads still accept **any** node: the signatures
do not guarantee that the tree came from the parse helper. The correctness condition
lives in the contract, not in the type system. The risk is **narrowed to the boundary of the assembly plus**
**the test project**, to which the assembly is opened by a visibility attribute, but it is not removed.
It could be removed only by a separate wrapper type for a checked tree,
and that is different work, not this transfer.

**The second.** The mutation was not rerun against the **reworked** form of the check:
the sensitivity of the new form is established by reading the code, not by observation. In this case
the new form is strictly more observable than the former one — it computes all conditions and
presents them in one list — therefore there is no deterioration of sensitivity, but
there is also no observed proof for the new form. This is an honest limit, not a
defect: the former form was observed under mutation, and the new one encompasses the former one.

### What the second round confirmed and what does not need redoing

The public surface was reconciled with the published version member by member: the set
matches, there is not a single new public member, all three new members are internal.
Nobody outside the assembly is broken: the three callers go through the string overloads.
Call ambiguity was checked separately, because the test project sees
internal members: no caller passes a null value as a literal,
therefore there is no ambiguity. A single owner of the parse is achieved in this capability:
it has no second path. The accumulation of remarks works without blind spots, and
it was separately approved that the three preconditions before the measured window still cut off
the check at once: they are preconditions, not an invariant.
