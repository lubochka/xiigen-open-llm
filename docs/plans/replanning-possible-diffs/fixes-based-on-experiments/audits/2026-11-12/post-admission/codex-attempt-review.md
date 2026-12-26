# Ownership of the attempt and the final result after the acceptance of the phrase transfer

> **The scope of this memo is f089.** Before the final publication, F03 appeared at f95: claim, occupied check and single-shot write are already implemented. The current remainders are checked in the [later addition](codex-late-ownership-review.md); the old C1/C2 and the text below are not used as proof of the absence of these mechanisms in the new code.

Date: 12 November 2026, Asia/Jerusalem. Author: Codex, researcher of the attempt and the run. Source slice: `llm_mvp_core@f089a7d55d359ff103d0cdd9ddfb26eee346a16b`, branch `codex/dpo-implementation`.

**Conclusion. The next work on exclusive ownership of the attempt remains justified. The already existing external launcher protects its own runs, but these guarantees do not reach the direct C# writers.** They need to be attached to the common model of the owner and the final result, keeping the already corrected protection of published files. This memo does not propose a new coordination layer on top of the launcher.

This is a fresh check of the sources, local file counterexamples and a concretization of the plan. **C# and PowerShell were not run here; the acceptance of the repair is not declared.** The availability of `dotnet` and `pwsh` was checked: both are absent. The model was not trained; the original product, the saved experiments and their results were not changed.

## 1. What is confirmed, what is clarified

| Area | Observation on the current slice | Practical meaning |
|---|---|---|
| F03/B05, shared C# sink | `git ls-files` with a successful empty answer means «not published», after which the former path is returned. The content of a non-empty untracked directory is not checked in this branch. | Publication protection exists; there is no exclusive owner of a new/interrupted attempt. |
| F03/B05, writer FIX-P56 | The path is held in `static Lazy<string>`, and the write uses `File.WriteAllText`. The first path inside the training Fact is requested only after `TrainStructuredBatchAsync`. | A new process usually gets a separate directory. A repeated logical call of the same writer in the same loaded type gets the former root; a refused write can come after training. |
| External launcher | `entry.claim` is opened with `FileShare.None`; the stage journal is created through `CreateNew`; the terminal is built after `Invoke-LauncherStage`. | It is wrong to say «there is no lock or external terminal in the repository at all». What must be checked is the coverage of the concrete entry. |
| B06, P58 | Early assertions stand before `DecideReceipt` and the final write; `status.json` and `report.md` are written before the last assertion. | The corrected validator is more honest than the former constants but is not the actual terminal of the whole xUnit process. |
| B06, Learn07 | The inner `ExitCode` is already `null`, and the report explicitly refers to the external TRX. But shared artifacts and parent-review are written before the test's own last assertions. | The correction of `ExitCode=null` is kept. The write address and the premature interpretation of parent acceptance remain as separate issues. |
| Summarizer | When the TRX is absent, journal counters are used; with `COMPLETED_*`, `OpenCount=0` and `ReadableBatchCount=1` remain. | The summary can look read and complete without the source result. This is a defect of evidence provenance, not a proven PASS of the native runner itself. |
| B09, inventory | The absence of `.sln` and a present `.sln` with zero existing declared projects give the same empty list; then the recursive traversal is switched on. | The positive restriction for a non-empty solution already works. But an empty/corrupted solution or all projects missing again admit extraneous project candidates. |

All rows were re-examined against the current bytes. The previously published F03/B05, B06 and B09 remain the former findings, clarified by new counterexamples; the table does not present them as seven newly discovered defects.

## 2. The exact cause of the loss of the sole owner

[`ExperimentEvidenceSink`](../../../../../../../Tests/ExperimentFixes/ExperimentEvidenceSink.cs), lines 139–149, 169–179 and 251–268: the factory asks only about tracked files. On zero it returns the same directory. `WriteTextExactly` creates the missing directories and replaces the target file. Two independent calls of the factory can both succeed before the first write; the subsequent sequence «A wrote → B wrote» loses the content of A. Not even a timing race is needed for this counterexample. An already existing untracked file does not change the result of the successful Git query either.

The fallback when Git is unavailable differs: lines 271–288 consider a non-empty directory published. Therefore the defect must not be generalized to any non-empty directory and any way of running. What is needed is exactly an available Git check with zero tracked files, or two still empty targets before the write.

[`ExperimentEvidenceSinkTests`](../../../../../../../Tests/ExperimentFixes/ExperimentEvidenceSinkTests.cs), lines 54–212: four Facts check the redirection of a published attempt, the refusal for it, a fresh unpublished directory and the accuracy of bytes. They do not check occupied untracked, two factory calls, the life of the owner handle, a closed attempt and the losing owner before setup. Therefore their saved PASS must not be read as protection against competing writers. At the same time, these four properties themselves are useful and must stay green after the repair.

[`TranslationRequiredWholeTermOrdinaryPathTests`](../../../../../../../Tests/ExperimentFixes/TranslationRequiredWholeTermOrdinaryPathTests.cs), lines 234, 255, 516, 549–586: timestamp+PID is computed once for the loaded type. For a repeated call with the same file name in this type, the address coincides again; `CreateDirectory` accepts the existing path, `WriteAllText` replaces the file. **It is not claimed that ordinary xUnit has already repeated one Fact inside a process or that the two last published runs collided.** This is a checked source-level remainder of the contract, not a report of a new observed loss of results.

## 3. The existing launcher is the basis of the repair, not a missing component

[`ExperimentLauncher.psm1`](../../../../../../../scripts/experiment-launcher/ExperimentLauncher.psm1) already contains:

- lines 435–437: a live exclusive handle `entry.claim`, not a check of the existence of a name;
- lines 154–160 and 195–196: `CreateNew` for the stage journal;
- lines 461–476: a ban on continuing with an unclosed stage and the handling of an existing terminal;
- lines 509–546: the start of the child, the parse of its result and only then the forming of the terminal;
- lines 554–565: the write of the entry outcome, the closing of the allowed guards and the release of the handle.

This implementation is not called by the factory `ExperimentEvidenceSink` or by the writer FIX-P56; the checked C# files do not accept its invocation/owner. Therefore the closing of Q03/launcher stays correct in its own scope but does not close B05 for the direct `dotnet test`.

The first step of the repair is to choose the existing owner of execution and pass its identity to the C# writer through one defined run context. Do not add an independent timestamp allocator to each test. The mere presence of one `FileShare.None` in the repository search is not proof of coverage of the other entries; the native case must go through the same path by which these tests are run.

## 4. The result of the procedure is not computed inside the measuring test

[`P5801CorrectiveLessonCounterExampleArmsTests`](../../../../../../../Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs): the early checks of training and of the presence of the wrong row stand in 661–675, `DecideReceipt` in 697–698, status/report in 901–908, the last check in 913–914. The inner document reflects the decision of this validator. It does not know the future outcome of the report write, of a neighbouring Fact, of fixture teardown, of the process and of TRX. On no-contrast, the path ends before the full status; the already written setup/train-control should not be erased or renamed into a successful complete attempt.

[`Learn07RollbackRunnerTests`](../../../../../../../Tests/Learn07RollbackRunnerTests.cs), lines 108–111, already honestly writes `ExitCode:null` for in-process probes. The former remark «any such writer substitutes a zero exit» would be outdated here. At the same time, lines 39–41 choose a shared fixed artifact root, 168–173 publish the report/validation/parent-review/state patch, and the artifact checks are performed after that, in 175–176. The last assertion can still fail. The label `ACCEPTED_FOR_PHASE_COMMIT_WITH_LIMITATIONS` is the local content of the document; it must not close the external acceptance.

The external result must bind the actual exit of the process, the full required-test inventory, the obtained IDs/multiplicity, the SHA of the sources and of the assembly, the commands and the hashes of stdout/stderr/TRX. On a late failure, the useful raw stays, but the external result is FAILED/INCOMPLETE, not the zero from the inner JSON. Technical validity, a scientific negative result and product admission remain different fields.

## 5. Two narrow counterexamples to the reporting and the inventory

### 5.1. Missing TRX

In [`summarize-test-batches.ps1`](../../../../../../../tools/test-batches/summarize-test-batches.ps1) the missing-file fallback is present both for leaf (409–414) and for batch (536–541). The state from the journal separately decides whether to increase OpenCount and ReadableBatchCount (548–560).

Fixture: one row `COMPLETED_GREEN`, `total=1`, `passed=1`, the rest zeros; the TRX path is missing. Translating exactly these branches into Python gives `passed=1`, `OpenCount=0`, `ReadableBatchCount=1` with `trx_exists=false`. The journal must be kept as a secondary source but marked `JOURNAL_ONLY/NOT_PROVEN_RAW`, and readable/accepted must not be raised. The existing self-check with real synthetic TRX and a timeout leaf (749–786) does not check this missing-TRX combination.

### 5.2. Empty solution fallback

[`TestSuiteBatchManifest.cs`](../../../../../../../Tests/TestSuiteBatchManifest.cs), lines 2007–2016: the recursive fallback is chosen when `declaredProjects.Count == 0`. The reader 2020–2057 does not distinguish the absence of a solution from a present solution without suitable existing `.csproj`; it simply skips missing declared projects.

The file fixtures confirm two different situations: without `.sln` the wide search is needed by synthetic tests; with an empty `.sln` or a single declaration of a missing project, it again switches on `artifacts/foreign-copy/Foreign.csproj`. A non-empty correct solution selects only the declared project; the positive correction is kept. The counterexample proves an error of candidate enumeration, **not a current corruption of the canonical solution, not an additional run of a foreign project and not a new number of failed native tests**.

Minimal plan: return separate information on `solution found`, the declared paths, the missing paths and the parse errors. For a real solution, the absence of usable projects means a diagnostic refusal/an incomplete inventory. The synthetic fallback is switched on by an explicit parameter for the synthetic root. New assertions do not weaken the list of real projects.

## 6. A short reproducible check

Artifacts: [program](codex-attempt-counterexamples.py), [result](codex-attempt-counterexamples.json). The program first checks the Git blob SHA of eight sources at slice `f089a7d`; if a source has changed, it refuses to continue. Then it works only in a temporary directory.

```bash
python3 codex-attempt-counterexamples.py --repo-root /path/to/llm_mvp_core --output attempt-counterexamples.json
```

11 observation records were obtained, combined into eight scenarios C1–C8. C8 contains four solution variants. C1–C4 and C8 are file execution of the translated branches; C5 is only a positive reference control of exclusive creation; C6 is a real Python child that writes inner exit=0 and ends with exit=7; C7 is a translation of a concrete PowerShell branch. This is **not 11 C# tests, not a new acceptance of the launcher and not a result of the repair**. The sources and their SHA are listed in the JSON; Train=0.

The receipt generator itself creates the output file exclusively, before the probes are started, and refuses when the file already exists. The [addressed check of the tool](codex-attempt-tool-validation.json) confirmed a non-zero exit and unchanged old bytes for an occupied output; for a free output, the result was reproduced without a change in the observations. An error after the capture leaves an unfinished file, which should not be taken for a finished JSON receipt.

## 7. Acceptance of the next repair

In an order sufficient for this finding:

1. Restore one run context of the existing executor; capture the owner before the fixture/setup/model call; define all writer roots and the closing rules. A direct xUnit command must get this same context or explicitly refuse before the work.
2. Add native infrastructure cases without a model: occupied untracked root; two owners of one address; a repeat inside one host; sealed/abandoned attempt; a refusal of the writer after the capture; both ways of saving bytes and a bypass through `ResolvePath`; a wrong path/a path going outside the root. For the loser, all setup/Train counters equal zero; the former hashes are unchanged.
3. On an artificial child, check full success, a late assertion/non-zero exit, timeout/abort, missing TRX, a missing required test and incomplete teardown. The list of expected IDs is recorded before the run, and the conclusion is drawn from the results of the same child/assembly.
4. Connect FIX-P56 and the existing consumer of the shared sink to this same path. Use the allowed limited regression after checking the infrastructure; do not repeat historical PRIMARY for the sake of a report. Separately correct the fixed artifact writer of Learn07.
5. Check three inventory cases: no solution in an explicitly synthetic mode; an empty/corrupted real solution; a correct solution with a foreign-copy next to it. The first and the third are lawful controls, the second is a diagnostic refusal without widening the coverage.
6. Perform the check on the final build and record the full terminal. As long as the native cases are not executed, the status is a repair plan and a source-level confirmed remainder.

## 8. Limits of the reading and of the changes

The completely read `qa-session-type` and `systematic-debugging` were applied; in `test-integrity`, the sections relevant to this audit were read: on branch execution, the scope of evidence, the correction of assertions and the evidence format. AGENTS/CLAUDE were read in a targeted way, without a claim of a full rereading of 13 090 lines. Their rules on preserving the result of the analysis, source freshness, a narrow acceptance contract and the ban on counting a process ledger as execution of the product were used here. The full library of skills and the whole test suite were not audited.

Additions to cards 03 and 90 were prepared. Old texts, saved results and skills are not rewritten. The parent performs the publication and the reconciliation of the remote branch; this worker did not commit or push changes.
