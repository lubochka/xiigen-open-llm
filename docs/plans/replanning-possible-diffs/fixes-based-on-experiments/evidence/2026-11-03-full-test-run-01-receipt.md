# Receipt of the full run of the checks, 3 November 2026, run No. 1

## Clarification for the reader and the executor after the reconciliation with the P125 audit

The original evidence below is kept as the author's report about a concrete run; it is not a new run of this documentary session. In the check of 3 November on core c5e71139, the files `scratchpad/trx/full-run-01.trx` and `scratchpad/test-run-01.txt` were not found at the given addresses. Therefore the numbers 15615/628/95 are confirmed here by the published receipt, but not by an independent recount of the TRX. The absence of the files now does not prove that the historical run did not take place. A repetition of the whole set for the sake of paperwork is not assigned; first restore access to the original artifacts or perform the already ordered addressed acceptance with a new receipt.

Corrections of interpretation that take priority over the former wording below:

- In the table of 14 classes, two have failures, therefore **12 are fully green according to the table**, not 11. This is a recount of the table, not a new test result. The seven failures belong to 24 files and need not coincide with the three failures in the 14 new classes.
- An assertion failure marks the stage of observation. It does not prove «an implementation breakage» and does not exclude a wrong setup/fixture. Establish the cause along the path entry→action→failure and against the independent contract; the absence of an edit in a file does not prove the absence of a causal link.
- The blanket rule «changing an expectation requires the owner's written permission» is not in force. In an assigned repair, a wrong test is adapted according to the already approved contract, keeping the original failure and the distinguishing control. A decision of the owner is needed when the requirement itself changes. Apply [46](../../experimets/46-qa-execution-test-repair-and-fresh-results-2026-11-03.md) and test-failure-triage.
- Evidence that depends on the machine remains evidence about the named machine and time. The problem of the 149 rewritten files is the change of saved bytes and the unlimited transfer of the conclusion to other machines; store the new result separately and state the source. These files were not recounted in this reconciliation.

## The author's original receipt

This is a **receipt of an actual run**, not a conclusion about the quality of the product. It is written according to the requirements of
contract 45 (items 29–30): the command, the working directory, the configuration, the head and the local delta,
the identity of the build being run, the start and end time, the exit code, the full log and the numbers
of discovered, executed and skipped checks.

The main thing in one sentence: **for the first time in the session, the checks were really built and really**
**run**. The result is not green: 628 failed with 15615 passed, and of these 628, exactly 7 involve my files of this
session.

## Identity of the run

| What | Value |
|---|---|
| Build command | `dotnet build Tests/LlmFromScratch.Tests.csproj --nologo -v q -clp:ErrorsOnly` |
| Run command | `dotnet test Tests/LlmFromScratch.Tests.csproj --no-build --configuration Debug --logger "trx;LogFileName=full-run-01.trx"` |
| Working directory | `C:\Projects\llm_mvp_core` |
| Configuration | `Debug` (named explicitly; no option was passed at build time, this is the default value) |
| Head at build time | `9d4d79d27f18066ce3a346fac2a5eea156304f62` |
| Head when the receipt was written | `c9ad1583b6a8ce881d67f8a59a7a553d2e15723d` |
| Change of sources after the build | **one** source code file changed — the check file about the lost update of the version, and it was in this build; the other published paths are documents, skills, cards, settings |
| Test assembly | `Tests/bin/Debug/net9.0/LlmFromScratch.Tests.dll`, write time 2026-11-03 08:17:16 |
| Fingerprint of the assembly | `12a1f1e27d1a8e3448089029206b10a424de0548603c715a97625d95798e7691` |
| Fingerprint of the debug file | `95e2fdfa9b2ed72f969f3fa038d3e3c485eb41112af8ab7d1db3c31fcbff1fa2` |
| Start of the run | 2026-11-03 06:18:34 Universal Time |
| End of the run | 2026-11-03 08:11:16 Universal Time |
| Duration | 1 hour 52 minutes |
| Exit code of the run | 1 |
| Log | `scratchpad/test-run-01.txt`, 793 825 bytes (outside the repository, under the rule on temporary surfaces) |
| Results file | `scratchpad/trx/full-run-01.trx`, 25 729 217 bytes |

The no-rebuild option was applied lawfully: a successful build of exactly this state was performed
immediately before the run, and the identity of the build being run is recorded above.

## Build numbers

| Build | Errors | Warnings | Time | Exit code |
|---|---|---|---|---|
| Before the mending | **1** | 242 | 4 min 53 s | 1 |
| After the mending | **0** | 160 | 2 min 15 s | 0 |

The only error: `Tests/ExperimentFixes/TranslationStateVersionLostUpdateTests.cs(118,13):
error CS1739: The best overload for 'EvaluateAsync' does not have a parameter named
'expectedStateVersion'`. The class wording under contract 45: **the tests did not reach the run** —
this is a compiler error, not an assertion failure.

## Figures of the run

| Quantity | Value |
|---|---|
| Discovered | **16338** |
| Executed | **16243** |
| Passed | **15615** |
| Failed | **628** |
| Skipped | **95** |
| Distinct failed classes | 54 |

Comparison with the reference from the project instructions («at least 1488 passed, zero failed»):
ten times more passed than the reference, but **zero failed is not reached**, therefore the gate
of zero regression is not passed. Separately and honestly: the reference 1488 belongs to 28 May 2026 and
cannot serve as the comparison base for the current set of 16338 checks; a measured base at the start of
this session does not exist, because the set was never run in it. Therefore **this receipt**
**is the first measured base**: 16338 discovered, 15615 passed, 628 failed, 95 skipped.

## Fourteen classes of checks added in the session: discovered, executed, result

| Check class | Discovered | Passed | Failed | Result |
|---|---|---|---|---|
| Finalizer of the mandatory control (P11501) | 10 | 10 | 0 | executed, green |
| Finalizer of the run completion (P11701) | 34 | 34 | 0 | executed, green |
| Recording of the losing translation candidate | 8 | 7 | **1** | executed, one failure |
| Lost update of the version number | 4 | 4 | 0 | executed, green |
| Acceptance of a collision of translation writers | 5 | 3 | **2** | executed, two failures |
| Word statistics of the corpus | 12 | 12 | 0 | executed, green |
| Consumption of admitted training material | 7 | 7 | 0 | executed, green |
| Origin of the ends of a training pair | 8 | 8 | 0 | executed, green |
| Reconciliation of the nearest-example memory with the log | 8 | 8 | 0 | executed, green |
| Owner identity when the weights change | 6 | 6 | 0 | executed, green |
| Contract discriminator by the identity of the base type | 6 | 6 | 0 | executed, green |
| Exceptions of function words by polarity | 5 | 5 | 0 | executed, green |
| Extension of the version number to a long integer | 3 | 3 | 0 | executed, green |
| Scene geometry at the visual critic | 8 | 8 | 0 | executed, green |

None of the fourteen classes remained undiscovered and none remained unexecuted:
the discovery check is passed completely. Eleven of the fourteen are fully green.

## Where the failures are: mine and not mine

Of the 628 failures, **7** fall on 24 check files of this session. The remaining **621** are outside
the files changed in this session; the largest cluster is the family of checks of the publication of preference
training on code documentation: 342 + 80 + 21 + 20 + 12 + 7 + 5 = 487 failures.

The root cause of the largest cluster has been read and named; the mending has not started: the parameterised
case `ExecuteFromPreparedBaselineAsync_ChangedInputsCloseBeforeEffects` fails on the assertion about
the refusal code string — expected `..._OWNED_DPO_TRAINING_ATTEMPT_RECOVERY_REQU...`, got
`..._OWNED_DPO_TRAINING_PUBLICATION_TRAINING_...` (divergence from position 49), 13 seconds per
case. A failure on an assertion, that is, the class «implementation breakage»; the area is foreign and was not changed in this
session. The expectation was not touched: changing an expectation requires the owner's written permission.

## My seven failures: what was expected, what was got, class

| Check | Expected | Got | Class |
|---|---|---|---|
| The losing candidate is saved and restored | `STATE_VERSION_CHANGED_DURING_TRAINING` | `CANDIDATE_PERSISTENCE_FAILED` | assertion failure, root cause not established |
| A late cancellation publishes nothing and keeps the paid-for candidate | `CANCELLED` | `CANDIDATE_PERSISTENCE_FAILED` | the same |
| A late collision applies the lesson exactly once | `STATE_VERSION_CHANGED_DURING_TRAINING` | `CANDIDATE_PERSISTENCE_FAILED` | the same |
| Foreign provenance in the key does not raise the ordinary threshold | `другой выученный ответ` (another learned answer) | `alpha beta` | assertion failure, root cause not established |
| Tense rules survive the disappearance of the provenance segment | substring `RULE:TENSE_PAST` | a string without it | the same |
| The imported checkpoint keeps the lesson under a canonical key | substring `RULE:TENSE_PAST` | a string without it | the same |
| Exam content under a new name in training is rejected before training | `CAPABILITY_MATERIAL_FORBIDDEN_CONTENT_OVE…` | `CAPABILITY_MATERIAL_LINEAGE_CONTRADICTS_C…` | the same |

All seven fail **on the assertion**, not before the action, therefore the class «preparation breakage»
is excluded by the line number of the failure. The first three give one and the same actual code
`CANDIDATE_PERSISTENCE_FAILED` — this is a sign of one common root cause in the saving of the losing
candidate, not of three independent defects. Not a single expectation was changed or weakened:
under the owner's rule, changing an expectation requires her written permission, and until the root cause is established
the mending does not start at all.

## Side effect of the run, named explicitly

The run changed **149** recorded evidence files in the artifacts directory of the extensions — one
line in each, for example `"installed_runtime_detected_hosts": 0` → `1`. This is not my edit
and not a manual edit: the set of checks rewrites recorded evidence according to the state of the machine
on which it runs. I publish these files under the current rule of publishing the whole tree, but
the authorship of their content belongs to the set of checks and to the line that maintains these artifacts.
Separately, I note this as a question of reproducibility: recorded evidence that depends on the
machine stops being evidence.

## What this receipt does NOT prove

It is not proven that the 621 foreign failures appeared in this session: the set had not been run since 2 November, and
the recorded reference belongs to May, therefore «it was green before us» is an assumption confirmed by nothing,
and I do not make it. The root cause of none of my seven failures is proven — it
is read as the next step. It is not proven that the 160 build warnings are harmless: they were not
analysed.

## Addition of 3 November 2026 after the P128 audit — the original receipt above is kept

Check on core `f8784df037b59cf878889eef4d0956f5d0c985e7`: [audit 145](../codex-145-post128-transfer-and-experiment-audit-2026-11-03.md), [native QA146](../codex-146-post128-addressed-repair-plan-2026-11-03.md#r128-06).

1. According to this receipt's own table above, **12 of 14 classes** are green, in total 124 discovered/121 passed/3 failed. The former «11» is an arithmetic error. The seven failures in the affected session files count a different set; there is no contradiction with the three in the new 14 classes.
2. An assertion failure proves that the assertion was reached, but by itself does not exclude a wrong setup/fixture/contract. The new lineage check found the loss of SourceRowId through rows[0]; first the permitted positive case is corrected, then the original overlap is checked; expected is not adjusted. For the three candidate failures, the BOM/hash cause is confirmed by the source; a fresh native check after the correction is still needed.
3. Editing a wrong test is admissible according to an independent, already approved contract, without permission for each assertion, in line with 45/46. A dispute about the product requirement itself is a separate question.
4. These numbers remain a historical Debug run. The new audit did not receive the raw TRX/DLL and does not pass off a recount of the table as an independent analysis of 16338 results. The next assigned acceptance is Release, a fresh run directory and the available raw result/log with hash/size/source/DLLidentity.
5. The 149 changed tracked paths of this receipt do not equal the number of published artifacts: in commit `4736a94`, 113 of all 149 paths belong to artifacts. The different scopes of counting are kept explicit; new tests do not overwrite historical files.
