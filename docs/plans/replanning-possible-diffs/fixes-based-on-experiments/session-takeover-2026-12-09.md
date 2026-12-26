# Handover of the shift, 9 December 2026: the next cards in order and how to work with them

This file is written for the next session, which will continue the transfers from this folder. It answers
four questions: where the work lies, what is already accepted, which cards come next **in order**, and with which
round of work they are closed, so as not to repeat errors that have already been paid for.

Internal identifiers stand here only in parentheses after the human name or in the identifier column
of the table. There are deliberately no bare numbers in the text: a reader who opens the folder for the first time
must understand the meaning without a dictionary.

## 1. Where the work lies

The only working root is `C:\Projects\llm_mvp_core`, the only working branch is
`codex/dpo-implementation`. Other copies of the project on the disk are not a working surface and
are not counted as proof of what was done. The documents of the system design live in a separate
planning repository: `C:\Users\usr01\Documents\xiigen`, branch `llm_plan3`, folder
`llm mvp\design to code session\currentSystemDesign`.

The source of assignments is the execution-order table in the file «what to do next»
(`01-registry.md`, anchor `executor-next` and the table below it). The table has 124 rows, each work item
occurs once, and **the order of the rows is the order of execution**. As of 9 December 2026, 65 rows are closed in
their scope and 59 are not closed. Until 9 December the header file of the folder (`README.md`) pointed to
two remainders that are in fact closed or impossible to do; it now carries a dated correction.

**A trap in the location of the cards, found while assembling this file.** The cards do not lie in one folder.
Next to this folder there are two folders with typos in their names, and real working cards live in them:
`fixes-based-on-experimentsperiments` (four cards from the list below) and `experimets/cards` (two).
Worse still, **the card numbers in different folders coincide**: the card about short lessons of supervised
training is 55 in the twin folder, while the card about the immutable matrix of the linear layer is 55 in
this folder; the same with number 41, which occurs both there and here. Therefore a card must not be found by
its number: open it only by the full path of the link. In the list below all paths are checked: all 50 links
of this file resolve to existing files.

## 2. What was accepted in this shift

Three slices, all published and checked personally on the disk, not by the words of the executor's packet.

1. **My own wrong setting of a remainder is cancelled.** I wrote into the card of domain ranking of
   nearest neighbours (card 74) the remainder «refuse a stale candidate if the live registration is no longer the same».
   The executor carried this over literally, measured it and refused: such a check turns four
   already accepted checks red, whose names state the product rule directly: the losing concurrent
   call **must** be published after the winner, and two publications of one owner each pin
   their own set. The executor's refusal was right, the error was mine.
2. **A late publication takes the version number from the live registration.** The real defect was not that
   the late one is published, but that it was published under a number computed in advance: both
   confirmations of one owner were based on the same live version, therefore they carried one future value,
   and the second publication registered the same version row a second time — the winner's memory was silently
   shadowed by a duplicate number.
3. **A refusal to pin the lesson set cancels the already made version registration.** The publication
   of a correction consists of two external actions, and before, on a refusal of the second, the first stayed done:
   the product stayed in the state «version published, but another set remained current». The
   cancellation mechanism already existed in the registry and was already tracked by the training layer — this was a transfer, not an invention.

Remainders of card 74 after this shift: a failed cancellation (named explicitly in the code itself), general
atomicity of files and registries, a process interruption, a number of unreleased rows of pending sets
that nothing limits. **It is not a task** to reconcile the live registration with the one being corrected in the wording
«refuse a stale candidate»: that was cancelled on 9 December.

### The debt of red checks that the next session will see at once

> **CLOSED on 9 December: there are no more red checks in the set of three classes — 20 cases out of 20, 19 names out of 19.**
> The whole debt of this section is analysed: four red coordinator checks (three by bringing outdated expectations up to date,
> one by restoring a substitute that had come unbound), four more in the wiring of preference training (a second such
> substitute) and two for the executable node (both are instrument defects: a reflection search by one
> name with two overloads, and an outdated settings harness). Not a single product defect turned up among
> them; the product code was edited only in the text of one explanation of a contract. The text of the section
> below is kept as the history of its slice. **There was no full run of all checks of the project in the process:**
> the named classes were measured, and this is an honest limit, not a claim about the health of the whole set.

> **Clarified on 9 December by measurement, not by guess.** The former numbers of this section (three red) were
> obtained with a filter that did NOT run six coordinator checks. Comparing the SETS OF NAMES of two
> runs showed: the filters were different, there was no incomplete build. The honest count in the set of three classes
> at the head of 9 December: **20 names, 6 red** — two for the executable host and four for the coordinator.
> The four for the coordinator are not broken today: the former filter simply never ran them. The former
> third red one (the order of steps at the network entry point) has been mended by this shift.
>
> **The architect's decision on all four red coordinator checks, 9 December: the EXPECTATIONS are outdated, the product**
> **is right.** Two hold the same outdated claim about the early order of the reservation. Two require an unsuccessful
> result and read the refusal code from the wrapper, whereas the coordinator gives a refusal of the execution stage as a
> successful result and puts the failure flag and the code INSIDE the receipt. Proof that the contract is
> deliberate and complete: the entry point parses it — the public success flag is derived from the outcome of the
> receipt (`CodeDocumentationSupervisedContinuationEndpoint.cs:111`), and so is the status code of the response
> (`:318`). So the host does not get «all is well» on a failed training, and the receipt keeps
> the number of performed updates, which the wrapper would lose. Bringing the expectations up to date is assigned to a slice
> where changing the product code is forbidden and where **all essential claims about the product itself — the model**
> **did not change byte for byte, there was no attachment, there was exactly one update, the weights file exists, and the manifest**
> **does not — must be preserved completely**. If after the replacement of the failure reading an essential
> claim falls, this is a real product defect, and it goes back to the architect rather than being edited on the spot.
>
> **Two red host checks were diagnosed by reading and were not edited.** The check of ownership of the exact root
> of the local evaluator has an outdated harness of its own: it does not set the values that became mandatory for
> identifying the repository model and the compatibility of the runtime, therefore the parsing of the settings fails closed
> on purpose, and «false» does not distinguish «evaluator switched off» from «setting invalid». The check of
> carrying through the provider of the preference-policy base has an instrument defect: a method search through reflection
> by one name with two public overloads throws an ambiguous-match exception, whereas
> the contract itself is fulfilled by both overloads. The mending is to complete the harness and to look up the overload by an
> exact list of types; the architect decides on each.

In the affected set of model-server checks on 9 December there are **three red checks, and none of them was**
**created by the work of this shift** — this is proven by the baseline run file taken before the edit: it has the same three
names. For one of them the architect's decision has already been made and assigned to a separate slice: the check of the path
through an opaque choice holds an order of steps where the transaction reservation comes right after the permission is granted, while
the live coordinator reserves the child place only after a verified non-empty plan. **The code is right, not**
**the expectation:** the code's own comment says that a new child place may be reserved
only by a verified non-empty executable plan; above there is an early return that, with a fully
deferred batch, does not open the transaction at all, and this is exactly the contract of the card of short
lessons accepted on 7 December 2026: «a fully deferred batch does not create a reservation». Therefore the expectation is brought to the actual
order, and this is bringing it into line with an **already approved** contract, not fitting it to a defect.

**Clarified on 9 December:** the four red coordinator checks are closed (three by bringing expectations up to date, one by restoring a substitute that had come unbound), and in passing four more red checks in the wiring of preference training are closed — a second such substitute had come unbound there. In the set of three classes 20 names remain with 2 failed. The two remaining red checks are diagnosed and assigned to a slice: ownership of the exact root of the local evaluator until the
application stops, and passing only the explicitly passed provider of the preference-policy base, where the search
through reflection gives an ambiguous overload — the second has a sign of a defect of the check's instrument, not
of the product, but this is not yet established. **Fitting their expectations to the code is forbidden**: the decision on each
is taken by the architect after a diagnosis on the live code.

## 3. What must not be done, and this has already been checked

- **Paid and external models and services: no**, without the owner's direct permission in the current message.
  A separate case: delivering the decision of the final pair with ordinary collectors is **impossible** on
  the data saved in the repository: the named source of the decision requires a frozen paid
  reference record, there are no such records for the translation domain in the repository at all, and the domain labels diverge.
  Obtaining a record means calling a paid model, therefore by default «no», and no question to the owner
  arises from this.
- **A new judge, evaluator, model or fake matcher: no.** Deriving a preference verdict
  from the chosen-side field, from the acceptance of a license, from the provenance or from the author's self-assessment
  is explicitly forbidden.
- **Fitting the expectations of checks to the behaviour of the code: no.** The code is mended, not the expectation. A green
  check does not redefine a broken product rule.
- **A comment that promises something other than what the code does: no.** This folder has already twice punished such
  a comment. If an edit makes a neighbouring comment wrong, it is rewritten in the same piece.
- **Re-proving experiments is not needed.** What is transferred is what is already proven; bit-by-bit comparisons, large
  sets and scientific campaigns are not required in these work orders. Training sets are literally minimal.

## 4. The round of work for one card

This round was accepted and checked on three slices of this shift.

1. **Read the card and the live code**, follow the named chain link by link and establish which
   link is the first missing one. The proof is a file, a method name, line numbers read **in the body**,
   not by the name. Paper signs — the words «not implemented» in a table cell, someone else's dated
   note, the name of a test file — are not proof.
2. **Make exactly one link** with a minimal change of the existing logic. First look in the product for
   a ready mechanism and transfer it.
3. **One new check**, appended at the end of a suitable existing test class, going through
   the ordinary product caller.
4. **Sensitivity by an in-bounds deliberate corruption**: change one value or remove one call inside
   your own edit (not a crash and not an exception), do a forced rebuild, run and
   show that exactly the new check turns red. Then restore the source bit for bit, again force a
   rebuild and run.
5. **Preservation**: a baseline and a final run over the affected classes; the final equals the baseline plus one
   new check, failed and skipped zero.
6. **Publication at once**, with a reconciliation against the server, and records in the same round: the card, the file
   «what to do next», the project documentation in the code and the documents of the system design.

## 5. Instruments that lie in this project

- **The whitespace gate** miscounts the Windows line break: the right instrument is `git -c core.whitespace=cr-at-eol diff --check`.
- **Pushing** in a chain with a pipe gives a false failure: run `git push` as a separate command.
- **The numbers of a run** are counted by **distinct names** of checks, not by the «total» field in the file
  of results: repeats double the rows.
- **A bit-for-bit restore** that keeps the modification time is not recompiled by the builder: after a restore
  a rebuild with incremental builds disabled is mandatory.
- **Pointers in documents lag behind the code**: choose work by the live code, not by the state
  column. In this shift two pointers pointed to something already closed.
- **The fingerprint of the source** before publication must be reconciled with the one on which the run was green: exactly
  the checked source is published.
- **Adding an optional parameter to a contract method silently unbinds implementations** with the former
  signature: the substitute stops overriding the method, and the default body of the contract works instead of it.
  From outside this looks like an incomprehensible foreign refusal code, not like a build error. It is recognised
  like this: if a check fails on an unexpected refusal code, compare the NUMBER OF PARAMETERS of the substitute and of the
  contract before changing the expectation. Found on 9 December 2026 on the executor of the training series
  (`ISupervisedTrainingStepExecutor`): a substitute with five parameters against a contract with six.
- **Compare red checks by SETS OF NAMES, not by their number.** Two runs of one set may
  differ by the filter, not by the build: on 9 December the difference «3 red versus 7» was explained by the fact that one
  filter did not run six coordinator checks, and the other did not run three checks of the manifest of neighbouring paths.
  There was no incomplete build, although that was the first assumption.

## 6. The next cards in order

The order is as in the execution-order table. «Allowed» means that the transfer is explicitly allowed by the protocol
of 15 November 2026 and confirmed by the owner on 22 November 2026: it need not be approved again. «Partly accepted»
means that part is already closed and redoing it is forbidden. «Queue of training checks» means separate
training checks, not a product repair. «Assigned to the architect» means that the architect takes the decision
and it does not go to the owner.

> **Note of 9 December 2026 (second executor, markup only).** The «State» cells below
> are kept verbatim: everything that stood in them before remains a true description of its day and is read
> as history. To some of the rows a dated addition was appended after the sign «·». The addition means exactly
> one thing: according to the reconciliation of 9 December 2026, in the state bucket «The common mode is held» no open rows
> remain — twenty-one rows were checked by name by reading the method bodies, and three have a remainder, but
> it is a limit required by the card itself, not unfinished work of the executor. The ground for the addition is
> the dated note about the full closure of this bucket in the [consolidated registry of work items](01-registry.md#registry-queue).
> The row about the wiki router (work item 63) is marked separately: its completion was checked not from
> someone else's note but by reading the live code of the trainable router model.
> The addition was not appended, and is deliberately not appended, to four rows that remain open and
> unverified: coverage of the warm start by the same training mode (row 30 of the table), the report on the
> actual visit of the nearest neighbours (row 33), the similarity counter (row 34) and the numeric
> projection with a verifiable error (row 44).
>
> **Correction of 9 December 2026, the same day (executor at the architect's instruction).** The sentence
> above about the four unverified rows is kept verbatim as the history of its hour and not rewritten.
> After it the architect reconciled all four with the live code, and the list of four turned out to be too
> pessimistic: two of them are already done and are now marked — coverage of the warm start by the same training
> mode (row 30 of the table: the assigned training check exists, 472 lines, two acceptances, and
> the header of the file itself names its card) and the similarity counter (row 34: the product code has
> a single counting wrapper around the similarity measure through which all real
> physical calls of the measure pass). Two remain unverified: the search's report on the actual visit of the
> nearest neighbours (row 33): there the event must be captured in the search itself, while the sign of reaching
> the neighbours is still derived from the name of the selected unit; and the numeric projection with a verifiable
> error (row 44): there the prediction remains a private internal method with scalar
> summation. The correction was made before publication, not after it, and the wrong claim about the four
> rows is the architect's own claim, not the executor's.
>
> **Closure of 9 December 2026, the same day (executor under the architect's work order).** Both sentences
> above — both about the four unverified rows and about the remaining two — are kept verbatim as the history
> of their hours and not rewritten. After them the executor read the live code of both mechanisms and ran
> the checks named by their cards on the Release build: the search's report on the actual visit of the
> nearest neighbours (row 33 of the table): 9 names out of 9 passed, failures 0; the numeric projection with a
> verifiable error (row 44): 3 names out of 3 passed, failures 0. Both rows are now
> marked in the table below, therefore **no unmarked rows remain in this table**. For each, what is closed is
> the scope assigned by its own card, not everything around it: for row 33, separate
> work items remain: switching the experiment test benches to the new event capturer, delivering the lesson number
> by the instrument for comparing translation laws, and the full number of usable records instead of the number of admissible ones
> among the inspected candidates; for row 44 what remains is keeping on hold the general replacement of the numeric kernel together with
> a consistent tolerance on several axes, confirmed by the ordinary consumer, a plan for saving and
> loading its state and a dose budget of a native repeated run. What this closure does **not**
> claim: training was not run, translation quality and speeds were not measured, the numbers of former
> experiments were not re-measured, and a passed check proves the behaviour it names, not the general
> readiness of the product.

| No. | Human name of the work item | Card | State | Identifier |
|---|---|---|---|---|
| 1 | Continuing training with saved optimizer moments | [21](21-sft-optimizer-continuity.md) | Allowed · **the named chain closed on 9 December, five links out of five**; the card stays open for a wider scope: training quality, further lessons, a machine restart, sets of real size · **there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026)**; the note does not close the wider scope of this card named in this same cell — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-mc` |
| 2 | Short lessons are admitted into a separate path of supervised training | [55](../fixes-based-on-experimentsperiments/55-supervised-ingress-length.md) | Partly accepted on 7 December | `work-fix-il` |
| 3 | Generation keeps the whole answer in the Unicode encoding | [127](codex-127-postmerge-addressed-repair-plan-2026-11-02.md) | Assigned to the architect | `work-127-m02b` |
| 4 | A prompt reaches the chosen domain and executor | [20](20-prompt-domain-e2e.md) | Partly accepted | `work-fix-e2e` |
| 5 | The correction is received by the nearest-neighbour unit that gave the answer | [74](74-knn-domain-constructor-transfer.md) | Partly accepted · this shift | `work-fix-kdp` |
| 6 | The label of a method describes its own body | [35](35-method-knn-target-scope.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-ks` |
| 7 | A static field does not get a false null-check label | [51](../fixes-based-on-experimentsperiments/51-file-label-and-pos-reader.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-fsr` |
| 8 | A new paraphrased lesson keeps the old route | [15](15-prompt-flow-retention.md) | Partly accepted | `work-fix-ret` |
| 9 | The replay buffer keeps the last lesson of a domain | [16](16-replay-domain-retention.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-n63r` |
| 10 | The correcting answer becomes a lesson of the translator | [106](106-feedback-and-transition-memory-plan-2026-10-30.md) | Partly accepted | `work-r34-fb` |
| 11 | The learned signal takes part in choosing a skill | [99](99-new-learning-consumer-transfer-addenda-2026-10-29.md) | Partly accepted | `work-r32-sr` |
| 12 | Preference training does not compute the empty tail of a sequence | [22](22-dpo-valid-length.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-pd` |
| 13 | A training batch uses one snapshot of the tokenizer | [28](28-dpo-tokenizer-snapshot.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-ts` |
| 14 | Remove the extra copy of the initial gradient in the backward pass | [61](61-initial-gradient-owned-copy.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-igc` |
| 15 | The immutable matrix of the linear layer is not transposed every time | [55](55-frozen-linear-transpose-cache.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-lft` |
| 16 | Writing a gradient does not make an extra copy | [41](41-grad-accum-copy.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-agc` |
| 17 | Rotary positions reuse the frequencies | [41](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | Allowed · **closed in the scope assigned by its own card (reconciliation of 9 December 2026)**; a remainder exists, but it is not unfinished work of the executor, it is a limit that the card itself requires: inference, the path with the key cache and windows longer than 64 positions — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-rpe` |
| 18 | The output projection computes only the needed rows of preference training | [36](36-dpo-scored-row-head.md) | Allowed · **closed in the scope assigned by its own card (reconciliation of 9 December 2026)**; a remainder exists, but it is not unfinished work of the executor, it is a limit that the card itself requires: a full pass with an empty row map — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-nh` |
| 19 | Root-mean-square normalisation does not allocate an array for each element | [30](30-broadcast-coordinate-allocation.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-rms` |
| 20 | The tokenizer chooses a pair by the actually useful merges | [40](40-bpe-realized-merge-objective.md) | Allowed · **closed in the scope assigned by its own card (reconciliation of 9 December 2026)**; a remainder exists, but it is not unfinished work of the executor, it is a limit that the card itself requires: explicit enabling by a third argument, the former form kept for all callers — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-br` |
| 21 | The feature and the label of a lesson use one parse of the source | [24](24-file-action-shared-parse.md) | Partly accepted | `work-fix-khc` |
| 22 | Supervised training learns on the answer in the assigned mask mode | [23](23-sft-response-mask.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-ms` |
| 23 | A training check of the restoration of a damaged state | [59](59-collision-repair-transfer.md) | Queue of training checks | `work-test-collision-repair` |
| 24 | A training check of the order of parts of speech | [34](34-pos-bigram-learning-coverage.md) | Queue of training checks | `work-test-pos` |
| 25 | A training check of the next node of the parse tree | [37](37-structural-knn-learning-coverage.md) | Queue of training checks | `work-test-sk` |
| 26 | A training check of the order of the stages of preference training and supervised training | [25](25-dpo-sft-order-learning-coverage.md) | Queue of training checks | `work-test-order` |
| 27 | A training check of the contextual dictionary | [18](18-contextual-dictionary-learning-coverage.md) | Queue of training checks | `work-test-tctx` |
| 28 | A training check of the translation memory and loading | [19](19-translation-memory-coverage.md) | Queue of training checks | `work-test-tmem` |
| 29 | A training check of the routing of data sets | [27](27-predicate-dataset-router-learning-coverage.md) | Queue of training checks | `work-test-e22` |
| 30 | Coverage of the warm start by the same training mode | [107](107-warm-start-learning-coverage-2026-10-30.md) | Queue of training checks · **marked as done on 9 December 2026** on the basis of the executor's reconciliation with the live code of the working tree: the assigned training check of the prepared ("warm") start exists — [the file of checks of the prepared training start](../../../../Tests/ProbeWarmStartLearningTests.cs), 472 lines, two acceptances (methods `WarmStartContinuesOneMemoryAndIsReadOnANewAndOnAPreviouslyCorrectTransition`, line 203, and `SameInputWithDifferentTargetsIsRecordedAsAConflictAndIsNotFixedByRelabelling`, line 426), and the file's own header names its card (lines 6–7). Neither a run, nor a build, nor the check itself was launched for this note — ground: the dated note in the cell of this same work item in the [consolidated registry of work items](01-registry.md#work-test-p49-warm) | `work-test-p49-warm` |
| 31 | The evaluator notices real corruption | [124](codex-124-post107-addressed-repair-plan-2026-11-02.md) | Diagnostics and reading of the results | `work-124-s01` |
| 32 | The evaluation applies one criterion of a right answer | [124](codex-124-post107-addressed-repair-plan-2026-11-02.md) | Diagnostics and reading of the results | `work-124-s13` |
| 33 | The search reports the actual visit of the nearest neighbours | [127](codex-127-postmerge-addressed-repair-plan-2026-11-02.md) | Diagnostics and reading of the results · **marked as done on 9 December 2026** on the basis of the executor's reconciliation with the live code of the working tree and of today's run of the checks named by the card: the event recorder stands inside the search itself, in its real owner — [the trainable units of the translation domain](../../../../27.TranslationDomain/TranslationTrainedUnits.cs), the executor class `ExecutorUnit` on line 338, the translation-assembly method `Execute` on line 391, the nearest-neighbour selection method `TrySelectKnnCandidate` on line 588. The search-attempt flag has three values — "unknown", "there was no attempt", "there was an attempt" (the enumeration `TranslationNeighbourSearchAttempt`, line 2161), the default value is "unknown" (line 396), and it is set at the point where the search is launched, before its outcome (lines 482 and 506), so a search attempt without a chosen answer is no longer lost, and the reason for abstaining is read from what the executor reported, and not from the name of the branch that assembled the answer (lines 539–541). The run of the [file of checks of the search visit and of the call count](../../../../Tests/ExperimentFixes/TranslationSearchVisitAndCallCountLearningTests.cs) on 9 December 2026 on the Release build: 9 names of 9 passed, failures 0, skips 0. Separate work items remain: switching the experiment test benches to this event recorder, delivering the lesson number by the instrument that compares translation laws, and the full number of suitable records in memory instead of the number of admissible ones among the inspected candidates | `work-127-m05a` |
| 34 | The similarity counter counts real calls | [127](codex-127-postmerge-addressed-repair-plan-2026-11-02.md) | Diagnostics and reading of the results · **marked as done on 9 December 2026** on the basis of the executor's reconciliation with the live code of the working tree: the product code has a single counting point — the wrapper around the similarity measure of token sets in the [training-batch builder of the translation domain](../../../../27.TranslationDomain/TranslationStructuredBatchBuilder.cs) (method `MeasureTokenSetSimilarity`, line 494), and its explanation on lines 482–485 says that all real physical calls of the measure pass through it — the string entry point (lines 281 and 287) and both product selections inside their loops (lines 335 and 413); there is no other path to the measure. No run, build or checks were launched for this note, the former experiment numbers were not recalculated — ground: the dated note in the cell of this same work item in the [consolidated registry of work items](01-registry.md#work-127-m05b) | `work-127-m05b` |
| 35 | The common report reads an addressed correction to a result | [124](codex-124-post107-addressed-repair-plan-2026-11-02.md) | Diagnostics and reading of the results | `work-124-s07` |
| 36 | Reading the step number does not copy the whole optimizer state | [58](58-optimizer-step-metadata-read.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-osr` |
| 37 | The working array of preference training is reused | [60](60-backward-softmax-scratch.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-bws` |
| 38 | A single word and a word pair have different keys | [32](32-wiki-feature-key-isolation.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-wk` |
| 39 | The checker does not learn to reject a right answer | [11](11-translation-verifier-admission.md) | Partly accepted · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-n60` |
| 40 | The checker extracts the whole requirement from the quotes | [43](43-verifier-apostrophe-learning.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-va` |
| 41 | A loop with a postcondition gets the correct training label | [10](10-nku-do-while-label.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-nku` |
| 42 | The wiki router knows the missing task classes | [14](14-wiki-routing-taxonomy.md) | Allowed · **marked as done on 9 December 2026** at the owner's instruction, after a reconciliation against the live code by a second executor: the two missing training classes are appended AFTER the negative class "the request is not about the project wiki", the first fifteen labels stayed at their former positions, the coordinate of the negative class is found by name, and a saved state of fifteen coordinates is raised to seventeen by the names of the coordinates and loses its former admission until requalification ([the trainable router model](../../../../42.ProjectWikiDomain/ProjectWikiRequestRoutingTrainableModel.cs), lines 68–92, 99–100, 276–303, 346–373, 393–416, 899–905). This note does not change the card's own barrier: including the saved training state in the product is still not admitted | `work-fix-wt` |
| 43 | Matching lesson keys do not write the pair again | [111](111-post-p55-transfer-plan-2026-11-01.md) | Diagnostics · one end-to-end check remains | `work-fix-p60` |
| 44 | A numeric projection with a checkable error | [130](codex-130-p110-numeric-projection-disposition-2026-11-02.md) | Diagnostics and reading of the results · **marked as done on 9 December 2026** in the scope assigned by the card, on the basis of the executor's reconciliation with the live code of the working tree and of today's run: the card assigned this row a single deliverable result — a qualification of the already saved numbers, without a new main run, with the budget "trainings 0, predictions 0, matrix-vector multiplications 0, encodings 0" and 44 comparisons — and this result exists: [the file of checks of the numeric qualification](../../../../Tests/ExperimentFixes/P110NumericQualificationTests.cs), 828 lines, exactly three assigned names on lines 63, 206 and 264 (the trade-off between absolute and relative error, refusal of a changed coordinate while the chosen class stays the same, refusal of non-numeric values and of an inadmissible tolerance before the comparison). The run of 9 December 2026 on the Release build: 3 names of 3 passed, failures 0, skips 0. This note does not lift the hold on the common replacement of the numeric kernel: a separate projection and an error-based tolerance are still absent in the [product file of the experimental network](../../../../35.ExperimentsV2/Core/ProbeNeuralNetwork.cs), and a consistent tolerance over several axes, a confirmed ordinary consumer, a plan for saving and loading its state and the dose budget of a native repeated run remain separate work items | `work-t110` |
| 45 | The two nearest-neighbour channels have a consistent scale | [133](codex-133-p113-channel-balance-disposition-2026-11-02.md) | Diagnostics and reading of the results | `work-t113` |
| 46 | The direction of a link is kept in the singular value decomposition | [53](../fixes-based-on-experimentsperiments/53-hierarchical-history-and-directed-svd.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-svd` |
| 47 | Causal attention does not compute the forbidden half of the matrix | [41](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | Partly accepted | `work-fix-cs` |
| 48 | Normalization sums the last axis without coordinate arrays | [44](44-rms-row-reduce.md) | Partly accepted | `work-fix-rrd` |
| 49 | The gradient of the mean over the last axis is addressed without two coordinate arrays | [41](../fixes-based-on-experimentsperiments/41-neural-learning-resource-deltas.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-mb` |
| 50 | The norm of a query to the nearest-neighbour search is computed once | [50](50-hnsw-training-query-norm.md) | Allowed · **closed in the scope assigned by its own card; there are no open rows in the bucket "The common mode is held" (reconciliation of 9 December 2026, reading of the method bodies)** — ground: the dated note about the full closure of the bucket "The common mode is held" in the [consolidated registry of work items](01-registry.md#registry-queue) | `work-fix-hnq` |
| 51 | A zero weight excludes a preference pair before computation | [135](codex-135-post113-addressed-repair-plan-2026-11-02.md) | Diagnostics and reading of the results | `work-135-r08-p114` |
| 52 | The full key also checks the closeness of the source | [111](111-post-p55-transfer-plan-2026-11-01.md) | Reading after the restoration is done | `work-fix-p62` |
| 53 | A checked contrast reaches training | [111](111-post-p55-transfer-plan-2026-11-01.md) | Admission and reading are done | `work-fix-p65` |
| 54 | The query dimension matches the trained index | [97](97-learned-knn-state-integrity-transfer-plan-2026-10-29.md) | Reading of the index is done | `work-r31-qd` |
| 55 | Full retraining re-encodes all lessons | [97](97-learned-knn-state-integrity-transfer-plan-2026-10-29.md) | The distinguishing check is done | `work-r31-rf` |
| 56 | The stop cause is measured at two trainers | [112](112-convergence-two-diseases-second-consumer-2026-11-01.md) | Both callers are checked | `work-rf10` |
| 57 | The first supervised-training step at warm-up changes the weights | [95](95-experiment-transfers-repair-plan-2026-10-29.md) | Diagnostics and reading of the results | `work-29-w1` |
| 58 | A negation survives the first-level compression | [P120](../experimets/cards/P120-semantic-compression-laws.md) | Partly accepted | `work-p120-negation` |
| 59 | The admission to changing live weights stops being a name check | [P121](../experimets/cards/P121-project-adapter-selection.md) | Assigned to the architect | `work-p121-permit` |

## 6a. How the shift of 9 December ended and where to start

The owner ordered: accept, publish and **continue the cards in another session**. Therefore this
shift is closed at the closure of the named chain of the first row of the queue, and no new cards were
started in it.

**Accepted and published in this shift, seven slices:** the version number from the live registration; cancelling the
registration when pinning the lesson set is refused; declaring the continuation path in the manifest of ready paths;
bringing three outdated expectations of the coordinator up to date; returning two substitutions that had come loose into the contract
of the training series; the correction of two unfit instruments; and the proof that two minimal lessons are connected
across two sessions. 10 red checks were analysed, and **no product defect was found among them**:
in the whole analysis the product code was edited only in the text of one explanation of the contract.

**Where the next session starts:** take the next unclosed row from the table of section 6. The first
row (continued training with saved moments) is closed on the basis of the named chain, but the card
stays open in a wider scope, so the choice between "continue its wide scope" and
"take the second row" is a decision of the architect of the next shift, and it requires reading the card against the live
code, and not against this paragraph.

**What was deliberately NOT done in this shift:** there was no full run of all checks of the project:
only the affected classes were measured; the copies of the training-series contract in the experiment test benches were not compared;
training artefacts in the project repository were neither created nor changed.

## 7. Where this is recorded

- The order of execution and the state of each work item: the file "what to do next" (`01-registry.md`),
  anchor `executor-next` and the table of 124 rows under it.
- The folder header with the dated correction of 9 December about two dead pointers: `README.md`.
- The accepted slices of this shift: the card of the domain ranking of nearest neighbours
  (`74-knn-domain-constructor-transfer.md`), the dated sections of 9 December.
- Run evidence: `qa-results\card74-generic-publish-live-version-20261209-r01\` and
  `qa-results\card74-publication-atomicity-rollback-20261209\`.
- Documents of the system design: the planning repository, branch `llm_plan3`, folder
  `llm mvp\design to code session\currentSystemDesign`.
