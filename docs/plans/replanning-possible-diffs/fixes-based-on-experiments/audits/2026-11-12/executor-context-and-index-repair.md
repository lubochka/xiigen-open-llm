# For the executor after the audits of 12 November: the exact scope of repair and checking

**The order of this memo was compiled before the acceptance of R01 and of part of R02.** Now the next free product transfer and the handed-over package R03 are determined by the [registry](../../01-registry.md#executor-next). [What was actually done](transfer-execution-audit.md).

The historical slice of the initial documentary edit: core `bb1c647166aa738530275a8fbadb214a869aed27`; original audit `7f8970b4`, later audit `9dc7f71c775`. At that time no new builds and tests were run. After the user's direct requirement, the repeated QA includes a fresh build, discovery and addressed tests; its actual results and limits are recorded separately in the [evidence](executor-context-evidence.md). The historical documentary phase does not forbid the assigned QA and is not presented as that QA.

**History of ce245, before the additional run:** after the verdict «NEEDS MENDING» of the second review, the executor corrected expected for `XIIGEN_EVIDENCE_SOURCE`, downgraded the unconfirmed reference to DLL bb1 and clarified 11 fields instead of 6. This was published in `ce245ae2d3a`; in that documentary phase root read the commit and the queue but did not repeat the native acceptance. The name of the commit by itself does not confirm the result of the review. The additional sample assigned then was later completed and published in `6b52307dc26`; the former pointer is not a new task. Other people's tests, results and protocol are not presented as the work of this documentary session.

## What is already proven and what remains

| Work | Confirmed scope | Next action |
|---|---|---|
| F03, bb1→ce245→6b523 | E/F86/86 and the bb1 mutations are kept. The later 51/51 and 3/3 of attempt-0004 were checked against XML/Counters and exit0 | The additional run was done. Continue only the open R01; do not declare the whole F03 and the full test set accepted |
| R01/B05, remainders | Atomic claim and single-shot write exist | Owner before fixture/setup at the real callers; a shared owner for stdout/stderr/TRX; two processes; a new invocation on a repeat; closing of the write; the bypassing writers/ResolvePath; filesystem containment and mkdir access failure |
| R02/B06 | The inner report can precede a late failure | External actual exit, required IDs and raw of one run. First short technical child controls without training |
| R03/B14/P50 | The saved positive result 2/4→4/4 remains historical | On a violation of a mandatory guard, make the verdict and the real process exit unusable; a clean replay separately from a new scientific run |
| A07/R06 | Ordinary `PlanAdmissible` and the former limited acceptance are kept | Only the after-load of two distinguishing examples, a clarification of the panel density and a comparable ordinary resource measurement |
| R05/B12-CW | The body filter by FlowRef exists; the confidence witness is still global | Scoped witness through the existing overload. Same-flow does not prove same-revision R07 |

The general F03 acceptance is not closed by this document. The `UnauthorizedAccessException` wrapper around the write was read as code; the ACL branch is not declared executed on the basis of a test of a different exception. The presence of a catch around the write does not close the creation of the directory before the try.

## Key gap: 86 tests are not equal to all users of the shared helper

The saved A/B/C contain 27+36+13=76 results in 13 classes. One of them is `ExperimentEvidenceSinkTests`; the other 12 are ordinary classes. E/F add 10 ownership cases: 86 in 14 classes. This is a correct narrow result, but the label «all callers» is excessive.

In the historical source search on bb1, 25 C# files with a reference to the sink were found: the sink itself, two files of its checks and 22 more files. Among the latter, two use only `IsPublishedEvidenceDirectory`; eight files with the factory were absent in E/F. This list of files is not a list of classes:

- `Tests/ExperimentFixes/ProbeNeuralNetworkGradientTests.cs`;
- `Tests/ExperimentFixes/TranslationBatchJsonLearningTests.cs`;
- `Tests/ExperimentFixes/TranslationBatchTypeMismatchRollbackTests.cs`;
- `Tests/ExperimentFixes/TranslationExactTopicMemoryTests.cs`;
- `Tests/ExperimentFixes/TranslationLateCorrectionAnnotationConsistencyTests.cs`;
- `Tests/ExperimentFixes/TranslationRequiredWholeTermLearningTests.cs`;
- `Tests/ExperimentFixes/TranslationSourcePolarityLearningTests.cs`;
- `Tests/ExperimentFixes/TranslationWordRoleConsistencyTests.cs`.

**Correction of the author's own coverage error:** in the file `TranslationBatchTypeMismatchRollbackTests.cs` the factory call on line 763 belongs to `LlmFromScratch.Tests.TranslationBatchTypeMismatchRollbackControlTests`, declared on line 561. The main class of the same name on line 368 does not cover this call. In attempt-0004 the main filter gave 51 cases, and the real control caller got a separate 3. The next orders need file → calling method → full class → discovered cases; it is forbidden to build a filter from the basename of the file or to add up the counts of files and classes.

Before the next edit **that changes the API/life cycle**, the author of the task compiles a caller map: file/method → factory or helper-only → lifetime → names of the writes → side effects of the preparation → selected FQN/data rows → ground for inclusion/exclusion. Then the executor reconciles discovery and the result. Properties confirmed by the saved E/F and by addressed mutations are not rechecked only for the sake of a new label. This does not change the DRAFT status of bb1 and does not replace its independent acceptance. A future edit requires a justified coverage. The word «13» is not pinned as an eternal number of callers. The exact addresses found and the limits of the search are in the [check package](executor-context-evidence.md).

## Checkable rules and good/bad examples

| Check | Bad | Right |
|---|---|---|
| CTX12-TRX: count the real cases | `grep outcome` over the whole XML gives two failures, because it also counts ResultSummary | Parse the XML namespace; take only `TestRun/Results/UnitTestResult`, match testId/executionId with the definitions and the required cases. Reconcile the Counters, including not-executed/skipped/abort. For the marker mutation here exactly 10=9+1 |
| CTX12-SCOPE: do not lose callers | The shared WriteText became single-shot; the green new ownership tests were declared sufficient; the file name was taken for the name of all its classes | Take the chain file → calling method → full class → discovery cases, including neighbouring classes of the same file. Check the contract at the real consumers, the shared fixture and a repeated invocation. Distinguish refusal/redirection of a published directory from writing a new untracked attempt |
| CTX12-FINAL: check the final build | An early run before two additional edits was declared final; a coincidence of the DLL by itself proves the revert of the mutation | After reverting the mutation, check the concrete source files, a successful fresh build, the DLL identities and the named results of the same build. Keep the first failure. A documentary commit does not change the code acceptance; if source/config/dependencies changed, retake the affected acceptance |
| CTX12-MUTATION: check the property | Any failure or compilation error is called sensitivity to the mutation | The former lawful positive passes; the reverse mutation reaches the part being repaired and breaks the expected assertion. Do not require that all guard tests turn red |
| CTX12-ENV: an independent expected accounts for the allowed input | The product lawfully reads source from the environment, the test always requires a relative path | Controlled positives for a given override and for an absent/empty/whitespace value according to the fallback contract. Expected is defined by the input and the contract, not by copying actual. Do not change the user's environment; isolate the child environment or restore the test's own scope, taking parallelism into account |
| CTX12-WAIT: observe live execution | A watchdog inside the worker was declared protection against the death of the worker; a fresh mtime was called proof of a live process | Name which failure the observer protects against. Death of the worker requires an external supervisor with a durable invocation/PID/start identity and a way to continue observation; death of the application/host itself is handled separately. Mtime is only a signal for a check. A wait timeout is not equal to a process timeout |
| CTX12-TERMINAL: the result is known by the external owner | `COMPLETED_GREEN` in the journal or report before the assertion closes the attempt without TRX | Wait for the terminal of the same handle; the external result links the actual exit, assembly, required IDs and raw. Keep journal-only as a secondary source, not raw PASS. Do not restart because of an empty log and do not end the order with the word «жду» (I am waiting) |
| CTX12-COST: count the selected command | The price of the main Fact was presented as the price of the whole class, the mutations and the fixture | Before the run: the full selection of tests and the expense of preparation/controls; after it: the actual counters. On one full successful execution of P58, main:105 calls of TrainOnExample of concrete Units and 56 direct Tokenize→Execute; full class: 261 and 104. This is conditional arithmetic of the source, not an actual ledger, unique pairs or full Flows |
| CTX12-METRIC: keep the meaning of numbers | 12/16 in two arms means identical answers; a new target means a new input | For P48, show the six answers that changed; for P49, the seen-pair/seen-input-new-target/unseen-input groups by the state of each arm. For P58, corrected e1 separately from the other seven literal Source |
| CTX12-ADMISSION: do not hide a deterioration | A positive margin or helper allocation declares the whole transfer ready | Before/after/delta of each useful axis and of each measured deterioration. Unmeasured: NOT_MEASURED. The user's threshold >5% and the CPU exception are kept; a logical repair has an exact scope of its own |
| CTX12-STOP: keep to the assignment | After NEXT, continuing the previous experiment for the sake of a nice report | Immediately execute the direct STOP/NEXT. Keep the former files. The audit date, the commit and a new instruction do not by themselves assign a repeat of PRIMARY |

For TRX, the identity of data rows and repeats is defined by discovery/the plan; one matching method name does not close a missing row. An XML error/unknown ID/duplicate/a sum inconsistent with the schema gets an explicit message; the parser does not «correct» the input by removing inconvenient rows. Instrument control: healthy 10/10; 9/1 plus summary Failed; missing/duplicate required case; malformed XML. This is a future technical check of the parser without a model, not a new training experiment.

## How to mend a test and when to hand the problem to the architect

The assigned executor of the transfer/QA **must build the product and the test project, run the selected checks, and correct technical fixtures and wrong expectations according to the independent contract**. The runtime ban for the researcher does not carry over to this executor. The general rules of [QA46](../../../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md) and [120](../../120-executor-context-and-test-repair-contract-2026-11-02.md) are kept.

1. Separate build, discovery, setup, Act, assertion, teardown and the external timeout. Name input/expected/actual and the contract, not only the failure line.
2. Correct a technical error of the allowed task and repeat the addressed check. It is forbidden to change gold according to actual, to add Skip, to weaken a boundary or to exclude a class for the sake of a green counter.
3. If the test requires non-existent training, a disputed schema, a new scientific factor or a change of the user contract, hand the architect the concrete missing input/decision. Do not hard-code the answer and do not train further at Load. This is not a reason to forbid all other allowed checks.
4. In the escalation, keep the command, source/DLL, fixture, full journal, failing identity, contract and two limited variants. The architect decides on the change of the contract; routine test repair needs no repeated permission.

The order includes in advance the necessary read-only reads of code/diff/file properties, the search for callers and XML parsing alongside build/test. Do not create an accidental ban on diagnostics only because its command did not get into the launch example. An explicit closed list from the user and the ban on reading secrets are kept; real environment values with secrets are not output. Checking the override needs known artificial values, not a dump of the machine's environment.

Temporary mutations are executed by one assigned executor with exclusive ownership of the shared build. An independent reviewer does not start a competing build in the same bin/obj: reading the result does not need it, and a new runtime run gets an agreed window. A second model/a new worktree are not chosen on one's own initiative. This is coordination of a shared resource, not a ban on transfers; after the window is freed, the assigned execution continues.

<a id="resource-wait-20261112"></a>
### Temporary waiting for a shared resource and resumption

The transfer/QA order includes builds, discovery, tests and evidence-based correction of the test. The documentary session of the author of this edit does not run them and does not impose its own ban on the executor. The current R01 is led by the existing owner; no second worker is assigned to the same work. The actual owner/handle/paths are taken from the executor's live handover, not invented from the name of the card.

| State | What to record and do | When to continue |
|---|---|---|
| Shared outputs are busy | `WAIT_RESOURCE`; ID, owner, invocation, full command/handle, PID and start identity, overlapping absolute paths, location of raw/terminal and the way of observation | Wait for the terminal of the existing process, check that exactly these paths are freed, retake the source and run the assigned build/test without new permission |
| The owner or the outcome of the process is unknown | Name what is unknown; restore the invocation through the existing launcher/session and terminal. Mtime, an identical process name and a vanished worker do not by themselves prove the outcome | After the outcome is established and the paths are freed; do not delete a foreign claim, do not kill the process and do not start a duplicate to find out the result |
| Separate outputs are proposed | A map of the absolute csproj/config/TFM/RID onto restore/assets, obj, bin, generated/copy/publish, raw/TRX, including the whole ProjectReference | Only with proven non-overlap; identical `MSBuildProjectName` need to be distinguished by the full path of the project. Otherwise a sequential window |
| Source changed during or after the build | Keep the compiler-input manifests before/after, the real DLL hashes/load paths and raw; establish which snapshot the binary belongs to | The unchanged proven DLL remains evidence of its own snapshot. A new final source requires its own acceptance; an undetermined identity downgrades only the corresponding scope |

Before the build, agree on a short window without writes to the affected compiler inputs, including untracked glob inputs. After the build, check the snapshot again; the absence of changes in the tracked Git diff does not prove that all inputs are unchanged. With a mutation control, reverting the source and a final fresh check are mandatory. Simultaneous builds do not automatically annul both histories: first check the overlap of the outputs and the actual DLL identity.

Transfers keep priority. An expected long wait allows only already assigned independent work within its former budget; by itself it does not assign PRIMARY, new training or a new factor. If the release condition is reachable in this session, wait for it and continue, rather than ending the work with a report about temporary occupancy.

## The results path and a repeated run

R01 must reconcile the existing launcher and sink, not set up a third independent coordinator. The root is allocated atomically **per invocation**, before fixture/setup; a static Lazy per type is not a policy for a new attempt. stdout/stderr/TRX, scientific raw and progress have one owner and different write rules. Raw/final are immutable; progress, if needed, has an explicitly allowed update. After the seal, writing is forbidden, including by a bypassing caller.

For the next F03 slice, choose the first free number inside `artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/` by an atomic claim; 0001/0002 are kept. A `Test-Path` check without exclusive capture does not reserve the directory. Do not overwrite or delete the old results and the foreign `review-2`. One check must not silently create a separate permanent root for each internal step: nested cases belong to one invocation and are named in the manifest. A policy of deleting evidence is not introduced by this task; routine cleanup is not a cure for the growth of directories.

Before the claim, check the availability of the assigned command/host and the path; after the claim, keep even an unfinished outcome. A directory error and a file-write error have different diagnostic stages. For a permission denial, do not change the ACL of the user's repository: first a lawful isolated test fixture/a controlled native seam. If the real ACL branch was not executed, state this; a neighbouring IOException does not prove that it passed.

## Waiting in the current Codex

If `exec_command` returned `session_id`, continue `write_stdin` with this same ID until the actual completion. If the external `functions.exec` returned `Script running with cell ID`, continue `functions.wait` with this cell ID: it is not the PID of the child process. Use a bounded wait of up to 60 seconds and short substantive updates, not empty requests and not frequent polling of files. None of these notifications by itself confirms a timeout/death of the child. After the session is restored, first link the former invocation, PID/start and the saved terminal; a new run is not a way to learn the outcome of the former one.

<a id="execution-skill-stages-20261112"></a>
## Skills: not only a list but also their application

Before each new task, read local/canonical AGENTS, CLAUDE and the mandatory stack 120 again and completely. If the output is truncated, read the missing range; a scanner/hash/list of headings is not a personal full reading. This requirement is not weakened by this addition.

| When | Files in `C:/Projects/llm_mvp_core/docs/skills/` | What to apply |
|---|---|---|
| Before setting the task | `conversation-intent-and-self-reflection-SKILL.md`, `architect-behavior-classifier-SKILL.md`, `planning-session-startup-SKILL.md`, `plan-review-SKILL.md`, `task-slice-golden-rule-SKILL.md` | The current direct order, phase, accepted scope, concrete remainder, allowed executor and next step; the research ban is not inherited by the assigned QA |
| Before choosing checks | `code-examination-SKILL.md`, `code-execution-SKILL.md`, `generated-code-review-SKILL.md`, `integration-testing-SKILL.md` | The real caller, side effects of the fixture, the full result chain, coverage of the API delta |
| On a failure | `qa-session-type-SKILL.md`, `test-integrity-SKILL.md`, `test-failure-triage-SKILL.md`, `systematic-debugging-SKILL.md`, `debug-session-SKILL.md`, `bug-to-tests-SKILL.md` | Independent expected, the right layer of repair, a distinguishing control, a concrete escalation |
| When interpreting an experiment | `experiment-design-SKILL.md`, `improvement-measurement-SKILL.md` | Comparability of A/B, exposure, full expense, separating assimilation from generalization |
| At handover and acceptance | `prompt-patch-authoring-SKILL.md`, `three-level-verification-SKILL.md`, `verification-before-completion-SKILL.md`, `human-readable-architecture-audit-SKILL.md`, `output-readability-gate-SKILL.md`, `human-communication-GLOSSARY.md` | WRONG/CORRECT, separate unit/integration/ordinary path, exact final evidence, an understandable result in Russian and honest limits |

## Copyable order for the executor

> Continue the ID assigned by the owner according to the current top block of the index and the applicable R section, keeping the already accepted part. The model is the current default one, with no replacement on your own initiative. First reread completely the rules and the skills of 120/of this addition. Name the concrete remainder, source pin, caller, result and the limit of the permission. For implementation/QA, the build, discovery, tests and evidence-based test repair are part of the task. For research/documentation, do not run them. Before a shared API edit, compile a caller manifest; before runtime, record the required FQN/data rows, the full expense fixture/controls and a unique owner/root. Keep the first failure; do not fit expected. Wait for the external terminal of the same process, parse the TRX by cases, revert the mutations and check the final source/assembly. Do not attribute a process state to logs/mtime. React to STOP/NEXT immediately. Report in Russian next to the raw of the current attempt: done, before/after on each axis, deteriorations, the checked scope, the open remainder and the next ID. Do not declare the full suite green on the basis of a filter. Run git add --all; the publication keeps authorship and distinguishes DRAFT from acceptance. The report and the commit do not assign a new experiment and do not replace the completion of the already permitted task.

`git add --all` is mandatory at the user's direct instruction. Staging does not mean authorship or acceptance: before the commit, check the staged diff and include in your own publication only the agreed scope of the task. Someone else's unfinished review is kept, is not published as your own accepted result and is not deleted for the sake of a clean status.

## Where this addition is applied

The general entries 03/90/120/45/46 get a direct mandatory inclusion. The addressed cards 100/107/11/48/109 and P48/P49/P50/P52/P58 get their own counterexample and acceptance condition. The indexes of transfers/experiments and the planning README lead here and to the existing R plan; no new work IDs and no new scientific results are created. Historical texts are kept with an explicit indication of their date/priority.

The historical limit of the initial documentary session: the sources and the saved XML were read in a targeted way, and the independent worker `/root/nov12_attempt_contract_review` checked ownership/callers. A full personal rereading of AGENTS/CLAUDE and of all mandatory skills was not completed then; there was no new native PASS. This admission is kept as the history of an error. In the repeated QA, the parent personally completed the full reading of the mandatory stack; the list and the new results are given in the [evidence](executor-context-evidence.md). Neither the reading of skills nor the addressed QA is a full acceptance of all implementations.


<!-- TRANSFER-REPAIR-MAP-20261112 -->
## Addressed strengthening after the remark about the ban on transfers

The live entries were corrected, not only the audit report. This documentary work did not run build/test/Train, did not change the sources and does not assign a new product ACCEPT. The limit of the QA executor in the cards is wider than the limit of the author of this documentary edit.

| Live card | Concrete risk and the action introduced |
|---|---|
| [03](../../03-test-and-execution-contract.md), [90](../../90-review-and-publication.md), [120](../../120-executor-context-and-test-repair-contract-2026-11-02.md), [46](../../../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md) | WAIT_RESOURCE with owner/handle/paths/resumption condition; full output graph; source/DLL identity; allowed test repair and the stages of the skills |
| [R01/R02/R03/R05/R09](post-admission/codex-repair-plan.md) | For each assigned check, the provable behaviour, the positive/negative control and the action on a failure are named; the existing owner of R01 is kept |
| [48](../../48-learned-route-body-identity.md) | Confidence gets its own witness; the body filter does not replace this check; the baseline is saved before the red assertion |
| [109](../../109-p53-p55-transfer-plan-2026-10-30.md) | The accepted A07 is not repeated; new cases after fresh-load and comparable resources of the ordinary path remain open |
| [100](../../100-neighbor-vote-divisor-transfer-2026-10-29.md) | The shared kNN requires a caller/alias/tie map and full discovery; the number of neighbours is not equal to the number of independent lessons |
| [107](../../107-warm-start-learning-coverage-2026-10-30.md) | The gain of P49 is not presented as unseen improvement; the useful result of the panel is kept and the preparation is counted |
| [11](../../11-translation-verifier-admission.md) | Success of the verifier before a late assertion does not close the ordinary output/external exit; the general suspension of N60 is not lifted |
| [P48](../../../experimets/cards/P48-weighting-curriculum.md), [P49](../../../experimets/cards/P49-probe-warm-start.md) | Paired gains/losses and phase-specific exposure are checked against the saved rows; native writer QA has separate proof |
| [P50](../../../experimets/cards/P50-graph-dependencies.md) | Synthetic 9 instead of 8 gives invalid/nonzero, healthy 8 stays the positive control; a historical ninth lesson is not claimed |
| [P52](../../../experimets/cards/P52-semantic-annotation.md), [P58](../../../experimets/cards/P58-feedback-learning.md) | cold/ceiling/learned and corrected/other are separated; the actual caller gets the owner before setup; the source-derived cost is not presented as measured |
| [45](../../../experimets/45-learning-claim-and-native-acceptance-contract-2026-11-03.md) | The useful axis and the admission of the transfer as a whole are separated; the existing regression limits are kept |
| [01](../../01-registry.md#registry-count-20261112) and the README of both indexes | All 124 rows have 5 columns: 117 + 7; 114 is the historical base; 15 later addressed entries take priority over early code estimates, KDP stays open with respect to the ordinary consumer |

The reading scope of this bounded worker: the attachment was read completely; the large canonical instructions and most skills were read in a targeted way, not completely. experiment-design, improvement-measurement and human-communication-GLOSSARY were read completely. Scanning/indexing of the other files is not declared full personal reading. This limitation does not lift the requirement of a full fresh load for the next assigned executor. The check of all 124 rows here is structural and documentary; a repeated audit of all 124 implementations and a new native acceptance were not performed.
