# Correction plan after the audit of transfers and the acceptance of A07

<!-- CURRENT-EXECUTOR-20261112-BB1 -->
**The current order of transfer and engineering acceptance** is published in the [registry](../../../01-registry.md#executor-next). The assigned part of R01 and the checked parts of R02 are done. R03 was returned to `adbcdecbd50` with respect to the source of statuses and the check of write completion. [Saved XML, seven cases of R03 and the ordinary P50 process](../transfer-execution-audit.md).

**Clarification on P50 after the acceptance of the write.** In `476c3e32c44`, P5001/attempt-0003 checks the presence and readability of six declared JSON files. In `97c03a5f103`, with the full set the process returned 0. When `before.json` was omitted, the procedure stayed usable, the process returned 6 and named the file. For the incoming card, this is an example of a check of a result-write error. A claim about six performed substitutions or about the quality of the trained model would go beyond this observation. [Protocol of both outcomes](<../../../../../../../artifacts/fbe/R03-B14-ADMISSIBILITY/attempt-0001/починка-прибора-и-отметки/журнал-ступени-4-прогоны.log>).

Date: 12 November 2026. Main checked product: `f089a7d55d359ff103d0cdd9ddfb26eee346a16b`; later separately checked ownership delta: `f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64`; planning: `60a43da35df6452299134e1827014d6dc06e97e0`. [Audit and evidence limits](codex-audit.md).

The original plan B05–B14 is kept below. For actions on the unclosed parts, use the current acceptance scope at the link above.

The names of new fields, outcome and proposed tests below are a designed contract unless an existing implementation is named directly. They are not presented as already existing APIs. The numbers of the future dose are the limits of the proposal, not a record of actual execution.

## 1. Order of work and expected result

<!-- TRANSFER-RESOURCE-REPAIR-20261112 -->
**Scope of the future assigned execution.** Implementation/QA of these repairs includes builds, discovery, addressed tests and their evidence-based adaptation. The current documentary edit does not run them. A shared busy `bin/obj` is a temporary [wait for the owner with resumption](../executor-context-and-index-repair.md#resource-wait-20261112), not a ground for stopping all transfers. The existing R01 is not duplicated; the next linked work is R02/B06, then R03/B14. Another ID directly assigned by the user keeps its owner.

| Card | What exactly the test must prove | What to do on a failure |
|---|---|---|
| R01/B05 | The real caller gets the owner **before** setup; the loser makes no model call; a sealed/escape/bypassing write does not change bytes; the lawful caller works. The eight caller classes 51/51 and the separate 3/3 already have their saved results | Mend owner/caller/fixture in the assigned scope, keeping the first failure and the accepted mechanism. A new shared API requires a caller manifest; a synthetic helper does not replace the ordinary entry |
| R02/B06 | Inner success with a late nonzero child, missing/corrupt TRX and a missing required identity does not become a full PASS; a full successful package is accepted | Check the real external return and the source of the counter. Do not mend the expectation to «green» and do not delete useful partial raw |
| R03/B14 | The saved negative harness contains 8 lessons with 9 assigned and returns 4. The healthy one returns 0. Both have zero trainer calls | For the ordinary P50, after a valid procedure, the stage write and the real process code are checked separately. [Outcomes](../transfer-execution-audit.md) |
| R05 /48 | The other flow FLOW-02 does not raise the confidence of the chosen FLOW-01; A's and B's own queries pass; the ordinary result and fresh-load keep this distinction | Use the existing scoped search. Do not change threshold/gold. Save the baseline snapshots before the red assertion; do not add extra doses or a new scientific factor |
| R09 | CE from logits and `p−y` agree under saturation, a common shift and on all real parameter blocks; large equal float logits do not lose ln2 | Correct the objective/the numeric order and the independently justified epsilon/tolerance. Keep the old loss values as the old formula; do not call the formula control a training gain |

For each row, use the skill stages from the [live table](../executor-context-and-index-repair.md#execution-skill-stages-20261112): task setup → code/callers → choice of tests → triage → final check → handover. A disputed expected, a new user goal or a training dose are escalated with input/expected/actual and the source of the contract; an ordinary error of import, filter, XML parsing or fixture is corrected by the executor. A fresh build is accepted by compiler-input/DLL/result identity; an old TRX and a new file date do not replace this.

| Queue | Work | Ground / owner | What will count as completion |
|---|---|---|---|
| 1 | R01: attempt owner | B05; existing launcher → direct C# writers | One owner before setup; the former bytes intact; the loser does not start work |
| 2 | R02: external result and raw provenance | B06, part of B07 | Real process exit + required IDs + raw of one run; a missing TRX does not turn into completeness |
| 3 | R03: mandatory restrictions of P50 | B14 | A guard violation makes the procedure unusable and gives a nonzero exit with the raw kept |
| In parallel, without training | R04: measuring instruments and conclusions of experiments | B03/B15/B16, P48/P58 | Independent ceiling, full price of the selector, row-level exposure and exact wording of the result |
| After the infrastructure acceptance | R05: confidence witness | B12-CW, card 48 | Candidate, its own witness and body agree; the negative ordinary case fails on the old code |
| Separate remainder of A07 | R06: restoration and admission limits | B01, card 109 | New distinguishing examples pass through the ordinary path and fresh-load; the former acceptance is kept |
| Separate product package | R07: active revision | B11 | Atomic membership of weights/witness/body in one active revision while keeping history |
| Separate product package | R08: the actually issued answer | B10 | A genuine issuance receipt and verifiable idempotency of the correction |
| After the objective is agreed | R09: loss/gradient | B04 | One mathematical objective and an independent finite difference on the real parameters |
| After R06 for the planner | R10: resources and Wiki epochs | B13/B02 | Comparable ordinary A/B and correct units; early-stop without hardcoding a concrete experiment |
| The infrastructure part can be done in parallel | R11: inventory and completeness of execution | B08/B09/B07 | Real projects fail closed; each selected ID has membership and an external result |

This queue keeps the movement towards B05 accepted on the board. Three independent changes — the scientific formula, the active revision and the provenance of the correction — should not be combined into one big patch: they have different state owners and different negative controls.

## R01. Pass the exclusive ownership of the existing executor to all writers

**Already implemented by the later f95.** The sink distinguishes occupied/untracked, captures the marker through CreateNew and keeps single-shot evidence by a non-overwriting rename. These changes must not be written again or declared missing. [Later check](codex-late-ownership-review.md), [saved results](codex-late-ownership-evidence.md).

**Current reason for continuing.** P58 first gets the Lazy sink after TrainBatch; the synthetic OwnThenTrain does not check this caller. FIX-P56 uses the former separate static writer; Learn07 has shared artifacts. The new CompleteAttempt does not forbid later operations of the same sink; the string-based OrdinalIgnoreCase containment is insufficient on a case-sensitive FS. The external stdout/TRX do not belong to this owner. The existing `scripts/experiment-launcher/ExperimentLauncher.psm1` already holds a live claim: reconcile its context with the new sink, and do not add a third unrelated coordinator. The [historical f089 counterexamples](codex-attempt-review.md) are kept only in their own scope.

**Addresses of the change.** `Tests/ExperimentFixes/ExperimentEvidenceSink.cs`, its factory/callers and tests; the writer in `TranslationRequiredWholeTermOrdinaryPathTests.cs`; `Tests/Learn07RollbackRunnerTests.cs`; the existing executor/run context and bridge in testhost. First compile an exact list of the ways of writing: text, bytes, JSON, checkpoint, the path through `ResolvePath`, the bypassing `File.Write*`. Do not declare the shared sink sufficient while a writer bypasses it.

**Contract.**

- The executor assigns the invocation identity and root, and holds the atomically obtained owner handle until the external closing. A check of the existence of a name or a timestamp does not replace the claim.
- The context is available before fixture/setup and the first model call. A direct entry without it refuses before the work or uses an explicitly assigned synthetic context with the same ownership. An environment error must not be detected only after Train.
- All writers accept one context and check root containment, invocation identity and the allowed state. A foreign absolute path, `..`, a write after closing and a repeated finalization are rejected before the file is changed.
- A new run does not continue someone else's unfinished attempt. Recovery is a separate explicit transition of the same owner, keeping the existing bytes and history; «the file is not under Git» does not mean «it may be replaced».
- Raw are kept under immutable names or versions. Final documents are created exclusively. Live progress/checkpoint writes, if needed, have their own explicitly described policy; they do not replace sealed raw or the final terminal.
- The existing published redirect/refusal and byte fidelity are kept. The new run root is not used for silently rewriting the frozen PRIMARY.

**Acceptance first with Train=0.** Keep the already existing ownership tests and their lawful positives. Add exactly the remainders: two **processes** instead of one thread race; the binding fields of the marker and their link with the real executor; the owner before fixture/setup at the ordinary P58 entry; a ban on WriteText/WriteBytes/status/journal/ResolvePath after CompleteAttempt; the impossibility of replacing an existing raw through ResolvePath and the caller's ordinary replacing write; a case-distinct sibling on a case-sensitive FS; unchanged raw with bypassing writers. The path-containment check must correspond to the file system, not always ignore case. Do not consider a saved marker independent proof of a live process: ACTIVE/ABANDONED are distinguished only with sufficient external evidence.

The real executor→testhost→writer path also keeps the cases: occupied untracked, two claimants for one root, a repeat of a logical invocation in one host, a closed and an interrupted attempt, a refused write after the claim, escape/absolute path and a bypass through `ResolvePath`. For the losing owner, callback/setup/Train are zero; the first owner keeps its bytes. A separate successful control confirms that the lawful writer continues to work.

An artificial reverse mutation that brings back a shared root or a replacing final `WriteAllText` must break a concrete check. After the infrastructure acceptance: one assigned regression of FIX-P56 and the ordinary consumer of the sink through the same executor. The exact native command, the discovered IDs and its full dose are recorded before the run. A repeat of all scientific PRIMARY is not needed for this repair.

## R02. Take the final outcome out of the measuring test

**Reason.** P58 and Learn07 can write a useful measurement before a late assertion. This is admissible raw, but the inner document does not know the future exit, teardown or a neighbouring case. The summarizer additionally counts a journal-only row as read when the TRX is missing. [Source review](codex-attempt-review.md).

**Addresses.** The existing launcher terminal builder, the P58/Learn07 writers, `tools/test-batches/summarize-test-batches.ps1`, the contract of cards 03/90. Do not correct back the already honest Learn07 `ExitCode=null`.

The inner evidence keeps the scientific observation and local usability. The external finalizer, after the real end of the child process, links:

1. Source commit and dirty identity, build/assembly hash, configuration, exact command and selector.
2. Required test identities and the expected multiplicity, assigned before execution; the actually obtained identities, repeats, omissions and unexpected cases.
3. The real exit/abort/timeout, stdout/stderr/TRX with paths and hashes, the observed completion of cleanup.
4. The result of execution, the usability of the scientific conclusion and the product admission, separately.

A nonzero exit with useful metrics is FAILED/INCOMPLETE, a scientific negative result with a correct procedure is a valid negative result, missing raw is incompleteness of evidence. Pin the names of the concrete enums in the existing outcome contract; do not multiply parallel reference lists.

The summarizer must show the source of each counter. The journal fallback is allowed as labelled secondary information `JOURNAL_ONLY/NOT_PROVEN_RAW`; it does not increase the number of raw confirmed as read and does not close missing IDs. Check the leaf and batch branches separately.

**Acceptance with Train=0.** An artificial real child: full success; inner exit=0 with actual exit≠0; a late assertion; timeout/kill without finally; a missing TRX; an unreadable TRX; a missing required ID; a duplicate ID instead of another required one; incomplete teardown. Saved raw are not deleted on a negative outcome. The successful case requires consistency of source, assembly, child, results and terminal. The Python C6 result of this audit is an illustration of the boundary, not native acceptance of this implementation.

## R03. P50: mandatory restrictions determine usability and exit

**Address.** `experiments-v2/RP01-MICRO/P5001/attempt-0002/Program.cs` and the existing builder/serializer of results. Frozen attempt-0002 is kept; the corrected execution gets a new assigned address. [Fresh source counterexample](codex-cross-check.json).

The outcome builder first evaluates the mandatory execution conditions: the assigned dose, the allowed steps, the full composition of stages, the finiteness of measurements and the sufficiency of inputs. On a violation, the procedure cannot get VALID/SUPPORTED just for a good answer count. The scientific hypothesis is evaluated inside an admissible procedure; diagnostic metrics are kept, but a positive admission is not issued.

One result feeds the JSON, the report and the real process return. It is not enough to replace a string in the serializer while leaving `return 0`. A serialization error itself gives the external non-success of R02.

**Small replay without training.** Extract a pure decision on saved/artificial data in the already existing structure; do not invent a ready CLI option. Through the real executable entry, check the healthy fixture; only lessons 8→9; unknown step; missing stage; non-finite metric. In all damaged variants: learner_calls=0, unusability and a nonzero actual exit. The healthy saved result stays a historical useful observation; it is not rewritten with a new evaluation as if that had been recorded then.

The field `sweepIsMonotoneRising` currently compares only the endpoints. Either call it endpoint gain or, for a monotonicity requirement, check every transition. The series 2,4,1,4 distinguishes these meanings. The new rule is not introduced retroactively without stating the change of the contract.

## R04. Correct the measuring instruments, exposure and the full price of the selection

**Already done in this audit:** the numbers were recomputed, the changes of N33/N60 were published, v1 was kept, v2 pins the producer helpers. **Still to do:** accept the corrected writers and their small controls. [Recomputation](codex-post-admission-experiment-review.md).

| Area | Change of the measurement owner | Negative and positive control |
|---|---|---|
| P52 | Compute the ceiling independently from gold frequency, separately from cold actual. On the present panel ceiling=2/4, cold=0/4 | A broken cold predictor does not change the ceiling; a balanced gold panel gives 2/4 regardless of actual |
| P49 | Count by the actual state/phase: exact pair seen; input seen/target new; input unseen. Keep the membership ledger and the normalization/alias policies | The same input with a new target stays seen-input; a really new input goes into the third group; repeated training changes the exposure of the later phase |
| P48 | Keep paired rows, gains/losses and the full actual outputs next to the aggregate | A swap of gains and losses at the former 12/16 is revealed by the table; identical rows give zero changes |
| P58 | Mark the corrected e1 separately from the other Source; output the actual route/adapter | 1/1 exact-source is not presented as transfer to the other 7; the zero remainder does not erase the useful assimilation of the correction |
| Price of the selector | The dose is derived from discovery and producer/setup/control paths, then reconciled with actual counters | An additional Fact/repeat increases the price; a change of helper cardinality is detected by the pin/structural control |

For P58, the current result 1+7 is only a literal comparison of Source. For a claim of an independent held-out set, separately prove the absence of overlaps of normalized keys, aliases and source family across **all** setup/correction/control exposure. If such a set is not yet assigned, keep the status «not verified». Do not retroactively rename an unobtained generalization into a success.

The full source-derived price of the current successful single selection: P58 261 Unit calls /104 direct reads, P52 36/28. It does not replace fresh native discovery and the actual count. The ledger distinguishes batch calls, Unit examples, unique pairs, direct reads, full orchestrator calls, Save/Load, verifier and retries. The same rule applies to other cards; do not transfer these numbers to a neighbouring class.

Correcting this contract does not require repeating the training: first pure saved-row checks and generated synthetic fixtures. If the writer changes, check the real writer on a limited assigned input and keep the new attempt identity.

## R05. The confirming witness belongs to the chosen FlowRef

**Address.** `42.ProjectWikiDomain/PromptFlowGroundingModel.TryGround`, the existing `OrchestrationKnnStore.FindNearestWithScore` overload with FlowRef; the ordinary consumer in `Tests/OrchestrationPlanTests.cs`. [Fresh counterexample](codex-product-review.md), [current card 48](../../../48-learned-route-body-identity.md).

The minimal edit passes the chosen `best.FlowRef` into the confirming search. Keep the two-argument API for its lawful callers, ranking, query, finite/positive guards, the confidence formula, thresholds and the present body filtering. The absence of the candidate's own witness means a refusal of this candidate, not a global fallback.

One ordinary result must make it possible to check the chosen candidate, witness PairId/FlowRef/score and body PairId/FlowRef/full text. A direct helper is allowed for additional diagnostics but does not replace `GeneratePlanAsync` through the ordinary facade.

**Distinguishing scenario.** State A/FLOW-01/alpha, then A+B/FLOW-02/beta; query `beta FLOW-01`. On the old code, adding B unlawfully supports A; after the repair, own-score A=0 does not turn into admission. A's and B's own positive queries are kept. Repeat the opposite preparation order and a fresh load of both states. Record the Empty/zero neighbour cases separately: a foreign witness does not prove the removal of all limits of B12.

The former proposal stays **2 single-element batches /17 Generate /2 Save /5 Load**; the exact breakdown is kept in the [previous confidence review](../codex-flow-confidence-review.md). Before execution, recheck the applicability to the final build. Save S-A/S-AB and the baseline outputs **before** the expected failing assertion; after Load, Train=0. Otherwise the red test deprives the candidate of the necessary baseline snapshots and creates hidden repeated training. The scoped→global mutation must again violate a concrete negative oracle. Added regression classes have their own budget.

Same-flow does not solve same-revision: this limit is closed by R07.

## R06. Complete the remainder of A07 without a repeated repair of the accepted wiring

**Keep:** the ordinary call `PlanAdmissible`, the existing admission, the scope EN_RU≤8 without singles, the current tie/positive/fallback controls, 30+4 saved Passed and the sensitivity of the five named failures. [Acceptance and limits](codex-product-review.md).

Add to the two new distinguishing ordinary examples a check through a fresh Save/Load boundary. The oracle is the full literal final answer and the actual path, not only equality counts in the snapshot. Check both ambiguous cases, the lawful positive example and the honest absence of an admissible plan. For baseline/candidate, use matching states and the public orchestrator already used by the ProductPath tests.

The presence of a receipt does not equal the presence of a reusable checkpoint. First check the concrete snapshot IDs/bytes and the ability to load them; if they are missing, assign the preparation and include it in the whole dose. After the restoration, do not train the state further for the sake of the expected text.

The current implementation keeps the state by the exact number of phrases. The 0/1/2+ optimization is a separate decision, not an unfinished wiring row. If it is done, prove again the sufficiency of the state for the **concrete** monotonic predicate and comparison; the coverage-first invariant is kept. Do not pass an arbitrary content-dependent predicate under the former proof. The audit's exhaustive search over 33 866 graphs is useful as a separate oracle but does not replace native and ordinary checks of the new implementation.

The resource remainder is moved to R10; an unproven resource gain does not revoke the independent logical correction.

## R07. The active revision links weights, witness and body

**Status:** a kept open contract of B11, without a new native check by this audit. Owners: `PromptFlowGroundingModel`, `OrchestrationKnnStore`, checkpoint contracts/`OrchestrationPlanMachine`, existing retention tests and card 48. [Previous addressed setup](../codex-repair-plan.md).

The model of the active group must explicitly link FlowRef, RevisionId, the current target/body and MemberPairIds. Align the concrete schema with the existing contracts. A new target must not be blocked forever by old history; at the same time, the body of another revision does not become lawful only because FlowRef coincides.

The update of weights, pairs and the active pointer is atomic for the observer and the checkpoint. The search for the witness and the body is restricted to one active group. Historical pairs are kept for reproducibility; deleting inconvenient history does not replace the choice of the active revision. An old snapshot without unambiguous membership gets an explicit migration/refusal outcome; the revision must not be guessed by PairId, enumeration order or write time.

**Acceptance:** B1→B2 and the reverse order, a return to the former target, no loss of an unrelated flow, retention before/after saving and fresh-load, the invariant of revision coincidence for weights/witness/body. Baseline/candidate must show full ordinary outputs. The former estimate of one order — 5 batches/25 reads/1 Save/1 Load — stays a proposal; the reverse order and additional controls are counted separately. The native command and the actual availability of checkpoints are assigned before execution.

## R08. The correction relies on a genuine actually issued answer

**Status:** a kept open contract of B10; P58 confirms the usefulness of its own erroneous answer in its micro scope but does not implement end-to-end provenance of the product.

**Addresses:** `TranslationMachine.InlineTranslationOrchestrator.RunAsync`, `TranslationCorrectionLearningAdapter`, the existing conditional `TrainStructuredBatchAsync`, publication/checkpoint state and `TranslationCorrectiveLearningTests`.

The issuance receipt is created by the ordinary issuing path and links request/input, direction, topic/receiver, state identity, the actual output and a consistent proof of its provenance. A legitimate echo can be the actual answer: it must not be forbidden only because it equals the input. A client field actual without a genuine receipt does not become evidence.

First, authenticity and the immutability of the payload are checked. For an already known genuine delivery, the saved outcome is returned without Train, including after a state-version change and restore. For a new delivery, the expected-state CAS is applied before the change; the loser does not train. A substituted payload with the former ID does not get a successful duplicate outcome.

**Acceptance:** genuine echo; a foreign request/direction/topic/receiver/state; a forged actual; duplicate before/after Save/Load; CAS loser; a crash around the durable write of state+outcome. If the crash does not allow the commit state to be established, the result is UNKNOWN_COMMIT_STATE and automatic retrain is forbidden; in-memory CAS is not declared exactly-once under an arbitrary crash.

The previously assigned training scenario 10 lessons/60 flow calls/8 verifier/2 Save/3 Load keeps its own scope. The new structural and commit probes have a separate ledger. The real issuer→adapter→commit→reload path is checked as a whole; a synthetic DTO is sufficient only for a local negative control.

## R09. Make the returned loss consistent with p−y

**Address:** `35.ExperimentsV2/Core/ProbeNeuralNetwork.TrainStep`, the existing gradient tests and loss consumers. [Fresh formulas and numbers](codex-cross-check.json).

Compute the cross-entropy from logits stably, keeping the computational order: `(max(logits) − logit_target) + log(sum(exp(logits−max)))`. The difference with the target is computed before the log term is added: the direct float order `max + log(sum) − target` can lose the small addend on large common logits. The softmax cross-entropy gradient `p−y` is kept. If a restriction is needed only for visualization, store a separately labelled display quantity; it is not called the objective of the step.

When the reported loss changes, check the consumers of stopping, comparisons and reports. The old frozen values stay observations of the old formula; do not rename them into a measured new CE.

**Acceptance without scientific training:** logits [0,-20] → CE≈20.000000002; equal logits [1e8,1e8] → ln2≈0.69314718 and invariance to a common shift; the ordinary region; finite extremes and the assigned behaviour for non-finite input; central finite differences over all trainable blocks in a fixed state away from the ReLU/argmax boundaries. Dtype, epsilon and tolerances are chosen before reading the candidate result and are justified by numeric precision. One former W2 oracle of P48 in the ordinary region does not close saturation and the other blocks. The sequence of updates stays relative to one copy of the original weights.

## R10. Measure the ordinary resource comparably; separately correct the Wiki units

### Planner

The current caps 10 400/14 300 and the saved component readings 9 864/13 552 are real guards. They must not be called missing. Nor do they prove a whole-path overhead below 5%.

Assign one ordinary caller, identical loaded state, panel, source/build/config, warmup, boundaries of the allocation/time counters and alternation old/new. Keep each repeat and the actual adapter/route. Exact-source preemption and going out of scope are separate rows; they must not be included in the helper window as if the ordinary path had gone through the planner.

The panel distinguishes the number of matching phrases and the size of the extraneous phrase-map. DenseEdges14 is a named control. For a denser case, first check reachability through the real producer and arrival at the planner. The combinatorial 27 proper phrases of length 2–7 are not presented as an already executed native state.

The share is computed as `(new−old)/old` only for comparable windows. The old denominator 239 488 and the mixed helper/ordinary queries are not used for a new conclusion. If exactly a strict 5% cap is adopted, the threshold and the rounding follow from it, not from a convenient margin; the absolute cap and the percentage guard are named separately. The median does not protect the tail: either assign a tail/max criterion in advance or explicitly limit the conclusion to the median.

### Wiki

The inherited replay of WC01 showed updates 2,2,2,1, then 14 zero epochs: 7 updates and 4 active epochs out of 18. In this session the whole WC01 was not executed again. Correct the documents and counters, do not replace updates with epochs and do not derive runtime speed from the Python replay.

For a deterministic unchanged order, a stop after the **first complete zero-update epoch** is admissible, keeping the maximum cap. This is not a hardcode of four epochs: to detect that the changes stopped after four active epochs, the next complete epoch must be observed. With shuffle/stochastic/scheduler, reconsider the sufficiency condition.

Acceptance: exact weights and predictions, presented/update counts; a late zero-update; no zero-update up to the cap; an explicit empty TRAIN contract. The accepted extraction of Featurize is kept. If a claim of reduced resource use of this operation is needed, the rollback mutation must violate the operation's own resource measurement/counter; a green quality check does not prove such a claim.

## R11. Do not widen the inventory on a solution error; assemble honest completeness

**Addresses:** `Tests/TestSuiteBatchManifest.cs`, `TestSuiteBatchInventoryGuardTests`, `tools/test-batches/batches.tsv` and the external R02. [Current four file fixtures](codex-attempt-counterexamples.json).

The reader separately returns the fact of a found solution, the declared paths, the missing projects and the parse errors. For a real present solution, zero usable projects is a diagnostic failure/incomplete inventory. The wide recursive fallback is allowed for an explicitly synthetic mode without a solution, not on the basis of one `Count=0`.

**Small infrastructure cases:** no-solution synthetic; an empty real solution; all declared projects missing; malformed/unsupported entry; a valid solution with a neighbouring foreign-copy. The positive branches are kept; the faulty real branch does not include foreign project candidates. This is a check of enumeration; the number of native executions is not derived from it.

The 119 previously found unlabelled classes need a fresh confirmation of the list on the final source/build, then a semantic family and a resource/serialization owner for each. Check exactly one first-match route against the actual discovery. Do not close the list with a wide prefix or a weak baseline group for the sake of a counter.

The historical 13 751 pass/501 fail/94 not-executed belong to 14 346 saved rows of an interrupted run. 501 is not the current baseline, and 501−21 is not a new number of failures. The group of 342 failures of one coordinator requires representative triage by stack/input/state; a common class does not prove a single cause. Before a new full run, take the exact required inventory and assign its dose. When a full run is really started, compare identities and multiplicity, skipped/not-run/duplicates and the actual terminal, not only the sum of the TRX counters.

## 2. How the card changes prevent the repetition of errors

The current cards 03/90/109/48 and planning N33/N60 have already received addressed additions. For the next edited card, use the corresponding checkable contract instead of automatically inserting a big general checklist:

| Cause of the error | What must be in the card before execution | How to check it |
|---|---|---|
| The helper was corrected, the ordinary consumer stayed the same | The concrete public entry and the actual path to the changed owner | A distinguishing literal ordinary result and the reverse mutation |
| A correct field was taken for the consistency of the whole result | Owners of candidate/witness/body, revision and issuance | Own positive and foreign/outdated negative before and after Load |
| An improvement on an already learned example was called transfer | Exposure at the moment of reading across all setup/correction/control | Row membership and separate denominators |
| A partial expense was called the price of the command | The full selector/discovery, producer cardinality and all controls | Source-derived budget plus actual counters of the same build |
| The report was written before the process failure | Who owns the root and who closes the external result | Late-fail/missing raw/required ID with a real child |
| An old conclusion outlived an already accepted mending | Source pin and the exact area of supersession | A fresh caller/test/raw, the preserved historical text and a dated correction |
| A wrong instrument returns a convincing number | An independent oracle, a positive and a distinguishing negative control | Ceiling from gold, finite difference, full enumeration or a trace of the corresponding area |

Not every card needs every method. For example, after-load is mandatory where the claim includes restoring the state; a resource measurement is mandatory where a resource gain is promised. The point of the additions is a checkable link between the claim and the behaviour, not a new layer of reporting.

## 3. The output of every executable repair

A sufficient package contains a concrete source diff, exact test identities on the final build, baseline/candidate observations in its own area, a distinguishing negative control, the full actual dose, immutable raw and an external terminal. The card is updated according to the actually accepted scope; neighbouring old acceptances are preserved.

When the source pin changes, first check the affected dependencies; do not carry old JSON over to a new HEAD by simply changing the date. If the native environment, a snapshot or raw is missing, explicitly leave the corresponding acceptance item UNRUN/INCOMPLETE and preserve the useful part that was done.

The historical sequence of this plan is clarified on the basis of the actual runs in the [registry](../../../01-registry.md#executor-next). The next free transfer is named there.
