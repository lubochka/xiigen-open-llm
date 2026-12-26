# Intermediate check of evidence storage and of the full run

**Result of a separate part of the audit: 2026-11-11.** The original checkpoint was saved before the recount was finished and is supplemented below. The main slice of the sources: `lubochka/llm_mvp_core@009bf226174441fa0fbf0336e74ad2f2b7174d92`. This is part of the current audit, not a new native run. The historical TRX files below were re-read independently with Python. The product code and the published evidence were not changed.

## Already confirmed

1. The accepted mending of `TestSuiteBatchManifest` is present in the current source. Its SHA256 `8230223d79ed198932a968cb835c837dd497efc60e85a85055d2e3ba3bab8d26` matches the recorded fingerprint of the accepted mending. The traversal now starts from the projects of the root `.sln`, not from all nested copies `*.csproj`.
2. The three raw historical TRX files of the mending are preserved and independently parsed: correction — **45 passed / 15 failed of 60**, reverse mutation — **24 / 36**, restoration — **45 / 15**. The messages of the 36 red tests of the mutation contain `TargetFramework` and `.kiro`; those of the 15 red tests after the repair contain `new_test_class_without_strong_batch_signal`, while `TargetFramework` and `.kiro` are absent. A separate file lists **119** unassigned classes. This is acceptance of a narrow mending, not a green guard and not a new green full run.
3. `ExperimentEvidenceSink` exists and protects a Git-tracked folder from regular overwriting by redirecting the check run. But in `IsPublishedEvidenceDirectory` a successful `git ls-files` with zero files returns `false` regardless of whether untracked files exist. Two calls for one such folder get the same address, and `WriteTextExactly`/`WriteBytesExactly` use overwriting. The residual defect of ownership of the first unpublished attempt from the past audit is current; one must not write «there is no sink» again.
4. The report generators of P48 and P52 still write the final result of the run themselves: «пройдено 2 из 2, код возврата 0» (passed 2 of 2, exit code 0). The current P48 already has **seven** `[Fact]` methods. `report.md` of P48 is written before the final `Assert.True(verdict.NumericallyValid)`. The corrected numerical validator is present; the false receipt about the result of the whole test run is a separate remaining problem.
5. The full historical `full-run.log` and `counts-two-ways.json` agree on **14 346 = 13 751 Passed + 501 Failed + 94 NotExecuted**. `Counters.notExecuted=0` diverges from the 94 lines and from the console total itself; the author's JSON honestly contains `two_methods_agree=false`. The full `full-suite.trx` of 22 273 912 bytes is for now unavailable through the GitHub transport used; its independent full parse is **not claimed** in this audit. The availability of the other artefacts does not remove this limitation.

## Limits of the original checkpoint

- `dotnet build`, `dotnet test`, our own native mutation and a repetition of training were not run.
- Exact comparisons of the sets of test names, an independent recount of the console, a map of the current batch prefixes and the full text of the corrections to the cards will be added by the next checkpoint.
- The numbers 501 and 36 belong to the historical run of 10 November; they must not be passed off as the state of the whole HEAD of 11 November after the later corrections.

## Result of the independent recount

The reproducible script `recompute_suite_evidence.py` was executed without .NET and without changing the inputs. The result is `suite_recomputation.json`. All **26** local files used matched the expected Git blob SHA from the pinned trees. This is a check of the integrity of the obtained material; by itself it does not prove the execution of C# on the current HEAD.

Command:

```bash
python /workspace/scratch/30e9b4ffb523/audit_work/evidence_review/recompute_suite_evidence.py
```

### What «14 346» means

From `full-run.log`, **501 Failed lines** and **94 Skipped lines** were independently extracted. All 501 full names match `counts-two-ways.json`; both the journal and the JSON give **167 distinct methods**. The final console line gives 13 751 passed, 501 failed, 94 skipped, total 14 346. In the author's JSON the same group of 94 is called `NotExecuted`, whereas `Counters.notExecuted` equals zero. Therefore the author's `two_methods_agree=false` is correct; it must not be replaced by an agreed success.

**The completeness of the set is not proven.** The journal ends with `Test Run Aborted.`. In `deadlock-and-failure-census.md`, the final correction at roughly lines 127–145, the author already withdraws the erroneous proof «the sum equals total, so the whole set was executed». Total is the number of recorded results, not an independent list of expected cases. **501 is a lower bound of the detected failures of the historical run.** This important caveat is already in the repository; declaring it again as a new finding would be wrong.

The largest group in the JSON is `CodeDocumentationRepositoryOwnedDpoTrainingPublicationCoordinatorTests`: **342** failures of the registered 501. This is a pointer for a separate analysis, not a cause of the 342 failures established by us. The historical run itself is linked to the working tree `cd7268a17721afc7d3df6a3a388b3ff9d2533ee7` with the described uncommitted edit; HEAD changed during the run. The match of the new DLL mtime with the time of the sources is not a byte-level binding of the build to the current `009bf226...`.

Two additional raw files were parsed directly: `designconversion-modelactivation.trx` — **260/260 passed**, `apidashboardwpf.trx` — **9/9 passed**. Their results are kept separately: the linked test source partly overlaps with the main project. Adding 260+9 to the main set and calling the sum the number of unique checks is not allowed.

### What «21 of 36 closed» means

| Historical raw TRX | Total rows | Passed | Failed | Cause of the red results from the messages |
|---|---:|---:|---:|---|
| `guard-mutation-reverse.trx` | 60 | 24 | 36 | All 36 contain `TargetFramework` and `.kiro` |
| `guard-after-fix.trx` | 60 | 45 | 15 | All 15 contain `new_test_class_without_strong_batch_signal`; the former exception is no longer there |
| `guard-after-restore.trx` | 60 | 45 | 15 | The same names and outcomes as after the correction |

The lists of 60 names of all three runs matched. All 36 names of the red tests of the reverse mutation matched the 36 names of this class in the historical JSON of the full run. **21 names became passed, 15 stayed failed, no former passed became failed.** Thus the heading about closing 21 red tests is confirmed by raw historical evidence, not only by the difference of the total counters. In the 15 remaining failures, **119 unique classes** were independently extracted, and they matched the separate saved list.

The current `tools/test-batches/batches.tsv` contains 33 physical lines. For all 119 names a separate check of positive `FullyQualifiedName~` terms with the `GetPositiveFilterTerms` / `ClassOrMethodFilterTermMatches` semantics of the source was performed: **none of the 119 still has a matching explicit positive term** for the main DLL. This is a static check of the current table; the full C# discovery on the present HEAD was not executed. It confirms that the specific routing remainder is current, but does not allow declaring a fresh guard result of exactly 45/15: other classes may have been added since the historical run.

`501 − 21 = 480` must not be computed to declare 480 the present number of red results of the full set. Between the runs, the scope, the tree and the completeness of execution differ.

## Current findings and withdrawn wordings

### EW-01. An unpublished attempt has no exclusive owner

**Status:** confirmed by reading the current source; a native demonstration was not performed in this audit. This is a remaining defect, already noted on 10 November.

`ExperimentEvidenceSink.cs`: `ForDeclaredDirectory` (roughly 137–165), `IsPublishedEvidenceDirectory` (252–284), `WriteTextExactly` (169–188), `WriteBytesExactly` (230–245), `ResolvePath` (194–209).

The cause is the mixing of two questions: «is the folder in Git?» and «is it free for a new run?». With Git available and zero tracked files, the code considers the folder free even when it already contains the results of an interrupted/first run. It then writes through `File.WriteAllText`/`WriteAllBytes`, that is, over the existing file. Two sequential or parallel `ForDeclaredDirectory` with one uncommitted address resolve to the same root. GUID collisions are not needed for this defect to show.

With a tracked folder the regular redirection already works; four tests of the sink check redirection, refusal, a new free folder and the preservation of content. These useful checks must not be removed, and the sink must not be called missing. However, among them there is no existing uncommitted folder, no two owners of one attempt, no restart after a failure and no agreed outer result of the run.

The repair must allocate exclusive ownership of the attempt before preparation/training, not wait for the first `WriteEvidence` through `Lazy`. A foreign or unfinished folder must be kept as evidence and cause a refusal or a new address. A deliberate continuation needs a separate checkable mode with the identity of the attempt and the boundary of the continuation.

### EW-02. The report of an experiment can still declare the result of the whole runner before it ends

**Status:** confirmed by the current source; this is a separate problem after the repair of the numerical validators.

| Current writer | Observation | Correct boundary |
|---|---|---|
| P48 `P4801WeightingCurriculumCeilingTests.cs` | Line 938 prints 2/2 and exit 0; the class now has seven `[Fact]`. `report.md` is written at 670, the last `Assert.True` at 677 | The numerical verdict really controls `learning_validity`, the hypothesis and the internal exit; this is corrected. The line about the whole build/discovery/runner still does not come from the runner |
| P52 `P5201RejectedAnnotationAddressArmsTests.cs` | Line 718 prints 2/2 and exit 0; the main check writes status/report at 524–545, another `[Fact]` starts at 736 | Before the write, the assertions of the main measurement have passed; the writer does not know the result of the neighbouring check and of the whole process |
| P49 `P4901FinitenessGovernedWarmStartTests.cs` | `status.json` with `execution_status=COMPLETED` is written at 699, the report at 721, the tail of the fingerprint checks and negative controls at 930–971 | Observations may be saved before the assert, but this must not be counted as completion of the whole check. An error after the write must have an outer final record |
| P58 `P5801CorrectiveLessonCounterExampleArmsTests.cs` | Now 16 `[Fact]`; the status is assembled from the validator `ComposeStatusPayload`; the last assert comes after the write | The old claim about a literal 2/2 and literal validity of P58 is withdrawn: there is no such current text any more. The common outer lifecycle remains, as for the other writers |

The right model is two independent results: the measurements of the specific experiment and the result of the test run. With a numerically invalid experiment, the data and the reasons must be saved before the assertion is thrown; this is a merit of the P48/P58 path, which has reached the writing of the verdict. Failures of earlier preparation and assertions require a separate outer completion of the attempt. The error arises when this intermediate record at the same time depicts the terminal success of the runner.

### BG-01. The narrow cause of the guard is corrected, a new queue of classes remains

**Status:** the mending is confirmed by the current source and by an independent recount of the historical chain fix→reverse mutation→restore. The remainder of 119 was checked statically against the current positive filters.

Do not cancel the current meaning of the `new_test_class_without_strong_batch_signal` guard. For the 119 classes, the family, the resource limits and the first match in `batches.tsv` must be defined, then discovery and the absence of superfluous owners must be checked. Adding all of them to the old weak snapshot, or a wide match that turns the remainder into a fictitiously explicit family, will hide the problem.

### BG-02. The conditions of the fallback traversal are wider than the comment describes

**Status:** a conditional risk of the current code, not a newly reproduced defect of the normal root solution.

In `TestSuiteBatchManifest.cs:2007–2016` the fallback is switched on by `declaredProjects.Count == 0`. The comment equates this with the absence of `.sln`, but `ReadSolutionDeclaredProjectFiles:2020–2062` also returns an empty list if `.sln` exists but its entries are not recognised or all paths `.csproj` have disappeared. Then the wide recursive traversal starts again, including foreign copies. The card must separate «an explicit synthetic mode without a solution» and «a solution exists but is unusable». The latter must give a diagnostic refusal, not silently widen the scope. For the current healthy `.sln` the accepted mending remains valid.

## Ready strengthenings of the cards

The texts below are prepared insertions into contracts/cards; this worker did not put them into the source branches. They do not edit skills and do not implement the product mending.

### Insertion 1. Ownership and preservation of each attempt

**Target documents:** `fixes-based-on-experiments/04-evidence-and-novelty.md`; the common experimental contract `experimets/03-metrics-and-reporting.md`. Add a reference to the common contract to P48/P49/P52/P58 and the other executable cards that create evidence.

> Before data preparation and the first training step, the run gets a separate `run_id` and exclusive ownership of the attempt directory. A zero number of files in Git does not prove a free directory. A non-empty directory, an already open attempt and a foreign owner marker are not overwritten; a repeat chooses a new address or explicitly ends the work with a diagnostic. Ownership is allocated atomically by creating a marker that fails if it already exists (`FileMode.CreateNew` or an equivalent), not by checking `Exists` before an ordinary write. The marker contains the attempt identifier, the source SHA/dirty delta, the configuration, the project/filter and the start time. An error after ownership is obtained keeps the attempt; automatic deletion of the directory in cleanup is not allowed.
>
> All writers use one allocated place: metrics, state snapshots, stdout/stderr, TRX, the report and the final status. `ResolvePath` does not allow going outside the root of the attempt; issuing a path is not counted as permission to overwrite a foreign file. One-time artefacts are created without overwrite. If the journal is deliberately appended or the owner updates an intermediate state, such an operation is defined separately; the final artefact is published only after a complete write of a temporary file in the same directory and an atomic rename with the needed conflict policy. This is a guarantee of consistent visibility, not a claim of preservation on a disk failure without a separate requirement and check.

### Insertion 2. Measurements and the terminal result of the run

**Target documents:** `fixes-based-on-experiments/03-test-and-execution-contract.md`; `experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md`; references from `experimets/cards/P48-weighting-curriculum.md`, `P49-probe-warm-start.md`, `P52-semantic-annotation.md`, `P58-feedback-learning.md`.

> The sink in the test writes the result of the measurements: the training performed, the finiteness of the state, numerical observations, the scientific conclusion and the reasons for refusal. Until the runner ends, the overall status remains `IN_PROGRESS`; the test does not write its own literals «N/N passed», the process exit code or the success of the build. Where needed, the numerical `verdict.ExitCode` is called the validator code, not the actual process exit.
>
> The final status is created by the outer owner of the run after the terminal of the process. It links the command, handle/PID, build identity, process exit, the wholly saved stdout/stderr, the raw TRX and the actual results of all chosen cases. A late assertion, a failure of a neighbouring Fact, a testhost crash and the absence of a TRX do not turn into a success of the measurements already recorded. A crashed/interrupted run gets `ABORTED`/`INCOMPLETE` with a reason; `PASSED` is admissible only with an actual successful terminal and consistent required results. A repeat after any of these outcomes creates a separate attempt. The report reads this final document; if it does not exist yet, it explicitly writes «the result of the run has not been received yet».

### Insertion 3. Completeness, counters and an honest narrowing of acceptance

**Target documents:** the same execution contracts; a future card for removing the remainder of the batch inventory.

> Before the run, the independently obtained discovery composition, the counting unit (method, parameterised case, class or project), the filter and the build are saved. After the run, the identities of the expected and observed cases are reconciled. The arithmetic `passed + failed + skipped = total` proves the consistency of the recorded rows, but not the completeness of coverage. `NotExecuted` and skipped are not counted as performed checks; a divergence between the XML Counters and the rows is kept as a divergence. On a runner crash with an unknown remainder, the result is described as a registered sample and a lower bound of failures. A historical partial repair does not recompute the full baseline by subtracting the number of closed failures.
>
> For the guard repair, the same case names are kept before/after and under the reverse mutation. The transition 36→15 is accepted only as the closing of the established cause, with 21 checks that changed their outcome; the remaining 15 and their causes stay open. The current new classes get an explicit route in `batches.tsv` without extending the immutable baseline of weak classes. The root solution is an independent source of the scope; absence, syntactic unusability and an empty composition of the solution are distinguished. The fallback recursive traversal is admissible only in an explicitly set synthetic mode.

### A small matrix that makes the insertions checkable

| Scenario | What the repair must show |
|---|---|
| Repeat of an ordinary run for a tracked attempt | Old hashes unchanged; new files in a separate attempt |
| The assigned folder already has uncommitted files | All former bytes preserved; refusal or a new address |
| Two processes get one address at the same time | Only one gets ownership; the second does not write into its files |
| Failure between the measurement and the last assertion | Measurements saved, final status not PASSED |
| The main Fact completed, the neighbouring Fact failed | The report does not state a literal N/N success |
| TRX missing, damaged, or the runner broke off | `INCOMPLETE`/`ABORTED`; completeness UNKNOWN, not «0 errors» |
| Interrupted attempt and a new run | Separate run IDs and folders; the first evidence is not deleted |
| Healthy numerical P48/P58 and a corrupted numerical control | The validator stays sensitive; the lifecycle hides neither valid nor failed data |
| `.sln` exists but gives no usable project paths | Diagnostic refusal without picking up nested copies |
| Explicit synthetic root without `.sln` | The allowed fixture works; the mode does not replace the scope of the real repository |

These scenarios do not require new long training for each branch: ownership and the terminal are checked by small infrastructure tests with a controlled process. The original experiments need an addressed native repeat after the actual implementation; the full suite is needed only to the extent of the current acceptance contract, not as a replacement for the distinguishing scenarios.

## What was handed to the parent

- The finished report and the saved intermediate checkpoint in this file.
- `recompute_suite_evidence.py` and the actually obtained `suite_recomputation.json`.
- A message to the owner of the experimental cards about the current P48/P52 terminal literals and the preserved boundary of the P48/P58 correction.
- State of a new full suite on the current HEAD: **UNKNOWN**. State of the product introduction of the proposed lifecycle repair: **not performed**.
