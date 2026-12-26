# Late check of the implementation of attempt ownership

Date: 12 November 2026. Reviewer: Codex, researcher of attempt execution. Checked commit: [f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64](https://github.com/lubochka/llm_mvp_core/commit/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64), DRAFT AUDIT-F03.

**The new sink really corrects the former unhindered capture of an occupied untracked directory and the replacement of one name through its `WriteTextExactly`/`WriteBytesExactly`. The old description of the sink on f089 no longer describes the current implementation.** At the same time, the new mechanism does not yet ensure capture before training for each ordinary caller, a ban on all writes after completion and an impassable boundary of the write root. Below are four concrete remainders; this is a continuation of B05, not a cancellation of the useful partial repair.

The exact bytes of the new sink and of the ownership tests were checked. P58 was additionally read by the immutable URL of the new commit and matched the former blob; the Dpo caller was read from the pinned file of the new snapshot. [Manifest of the sources](codex-late-ownership-source-manifest.json), [four limited observations](codex-late-ownership-counterexamples.json), [program](codex-late-ownership-counterexamples.py). C#, PowerShell or the model were not executed here. The old f089 counterexamples and their pins are not changed.

## What the new code already does

In [ExperimentEvidenceSink.cs](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/Tests/ExperimentFixes/ExperimentEvidenceSink.cs) the factory separately checks occupancy (283–312); `DescribeOccupiedAttempt` refuses a marker and a non-empty directory without a marker (625–655); `TryCaptureAttemptOwnership` creates the marker through `FileMode.CreateNew` (685–733). This is a useful atomic reservation of the name. The handle is closed on leaving capture; the existence of a permanent marker keeps the reservation but by itself does not distinguish an active process from a dead one.

Writes through `WriteSingleShotBytes` create a separate temporary file and use `File.Move` without permission to replace (503–549). An ordinary attempt at a second write of the same name gets an explicit refusal. `WriteOwnerStatus` and `AppendJournalLine` are singled out as separately modifiable writes (439–475). The relative-path check appeared in all these methods. The already accepted published redirect/refusal and byte fidelity should not be returned to the status of missing.

The saved native results were analysed by a separate worker: [raw check of AUDIT-F03](codex-late-ownership-evidence.md). The producer twice got 14/14 = nine new ownership, four former sink and one Dpo publication caller; the reviewer got exactly the same nine plus four, 13/13. This is not a run of thirteen ordinary callers. Both addressed mutations indeed turn their named checks red. The limits of the link of the sources with the DLL and the difference of 19 actual raw files versus 21 in the commit description are kept in that sub-report.

## Four exact remainders

### L1. Case in the guard allows a write into a neighbouring directory on a case-sensitive FS

Lines 599–618 normalize the path and then use `StringComparison.OrdinalIgnoreCase` regardless of the file system. For root `/.../attempt`, the relative name `../ATTEMPT/foreign.json` becomes `/.../ATTEMPT/foreign.json` and passes this comparison. On the checked case-sensitive POSIX FS, `attempt` and `ATTEMPT` are different directories; the file projection created the file precisely in the neighbouring one. The lawful `nested/legal.json` is accepted, the ordinary `../foreign/file.json` is rejected; the distinguishing case is needed in addition.

This is a concrete violation of the promised boundary, not a claim of the same collision on every Windows FS. The correction must take into account the real path-comparison rules on the supported FS. Separately define the policy for symbolic links/reparse points: a single string prefix is not enough for a physical boundary. Native control: case-sensitive sibling, a lawful nested path and an ordinary exit upwards, Train=0.

### L2. `CompleteAttempt` does not close the later writes of this owner

`CompleteAttempt` (484–487) merely creates a one-time completion file. `WriteSingleShotBytes` (503–549), `ResolvePath` (392–404), `WriteOwnerStatus` and `AppendJournalLine` do not check completion or the owner state. Therefore the sequence «CompleteAttempt → WriteTextExactly with a new name» stays allowed. A refused repeated write of the completion under *the same name* does not prove that the attempt is closed.

The file projection demonstrates this exact remainder while keeping the positive property: a repeated completion name is rejected, but a new raw after completion is created. It models the successful branch for a missing target; the internals of `File.Move` and the native lifecycle were not executed. The acceptance of the repair must check a single state gate for all write channels and the absence of byte changes after closing. The external finalizer is still responsible for the actual child exit; the local completion does not become its replacement.

### L3. The issued path allows bypassing the single-shot write

`ResolvePath` (392–404) returns the path of an existing raw without a reservation and without a refusal for an already created name. Therefore, after a lawful `WriteTextExactly("frozen-raw.json", original)`, a call of `File.WriteAllText(sink.ResolvePath("frozen-raw.json"), replacement)` replaces the raw. The same accessor accepts the name of the owner marker. `EnsureWriteRootDirectory` (411–420) gives out the whole root and does not restrict the caller's later operations.

This is a reproducible bypass of the public API, not a claim that the current ordinary test has already overwritten a concrete frozen raw. The existence of a real channel of bypassing writers is confirmed by [DpoStepVectorTimingTests.cs](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/Tests/DpoStepVectorTimingTests.cs): `NewRoot` gets the root through the sink (298–315), and another Fact writes through `File.WriteAllBytes`/`File.WriteAllText` (127–132) and passes the root to the next runner. The green fourteenth publication case is a different method and does not check this chain for a repeated write or closing.

Repair plan: list the real path/root consumers and route their writes through the same owner/state/immutable contract. Keeping an escape hatch requires an explicitly limited trusted contract; it must not at the same time be counted as proof that all raw are single-shot. The native negative control must go through the accessor and the real way the caller writes, not merely call `WriteTextExactly` once more.

### L4. In the ordinary P58 the marker still appears after setup Train

In [P5801CorrectiveLessonCounterExampleArmsTests.cs](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/Tests/ExperimentFixes/P5801CorrectiveLessonCounterExampleArmsTests.cs) the sink stays `Lazy` (145–146); the only `Evidence.Value` is inside `WriteEvidence` (160). For a fresh class/process that runs the main Fact, the cold panel is read at 593, setup is trained at 612, the repeated panel is read at 613, and only the first write at 619 calls the factory. Consequently, the new internal factory claim does not move the ordinary entry ahead of preparation and training.

The new helper `OwnThenTrain` in the ownership tests (123–131) itself explicitly calls the factory before the synthetic counter. Its green result is useful but does not prove the same order in the unchanged callers. This remainder is already confirmed by reading the concrete ordinary method; it is more precise than the wording «all 13 regressions are UNRUN for now». The claim must be performed in entry/fixture before the first model operation, and a losing/erroneous entry must be checked with zero setup/model counters. Then assign a limited ordinary regression with a dose known in advance. FIX-P56 and Learn07 were not changed by this commit and require separate coverage.

## Seven caveats of the DRAFT: what to do with them

| Caveat of the commit | Checked meaning and limit |
|---|---|
| Launcher stdout/TRX do not yet have a common owner with the C# writer | The new sink uses a process-static run ID/environment variables but does not connect the lifetime of the existing launcher. Keep the single executor as the owner of the external result; the marker is a partial mechanism, not a new terminal. |
| A thread race of one process was checked | The test has eight `Thread` and `Barrier`, lines 143–184. Separate OS processes were not started by this control. The next small native case must distinguish processes and their run IDs. |
| Six binding fields of the marker are not asserted | The payload contains source/dirty/build/project/filter and the run identity (744–759); the tests mainly assert the existence of the marker. The fields of seeded foreign markers are not a check of the producer payload. Check the expected values and the link with the actual child/build. |
| Former callers become non-repeatable on an uncommitted directory | A second piece of evidence with the same name through the same sink now refuses. A new factory with default redirect can get a new root; it should not be claimed that any repeat necessarily fails. Check the address and the policy of each caller, without weakening the preservation of old bytes. |
| Two directories under training-artifacts need analysis | Compare contains two chains of three files each, including the owner marker. This is already published history; this audit deletes nothing. What is needed is an explicit classification of the purpose of these files, not an automatic cleanup for the sake of a clean report. |
| Permission failure is not wrapped | In `WriteSingleShotBytes` only `IOException` is caught (530); `UnauthorizedAccessException` does not get this wrapping, and the creation of the parent dir stands before the try. The failure stays visible, but diagnostics and cleanup are not covered by the common branch. |
| The regression of thirteen callers was not run | The 13/13 of the reviewer belong to helper tests, and the producer adds only one publication caller. The full list/dose of the new selected regression must be assigned before the run; L4 already shows a separate source defect of order, which counts alone cannot close. |

## How to continue and what to keep

R01 stays first, but its current content has changed: keep the implemented marker reservation, occupied checks and non-replacing sink writes; close L1–L4, pass the single context of the existing executor to the actual writers and distinguish active/closed/abandoned. Next, R02 links the real child, required IDs, stdout/stderr/TRX, build identity and the final outcome. B14/P50 stays the next subject step. The accepted A07 is not affected by this delta.

Analytical repeat:

```bash
python3 codex-late-ownership-counterexamples.py --source-dir /path/to/pinned-flat-sources --output /path/to/new-f95-result.json
```

Three executable inputs are listed in the program and the manifest. The four records L1–L4 are filesystem/source projections, not four C# tests and not a new acceptance. The repeat gave byte for byte the same JSON; an attempt to occupy an existing output was refused before the probes, and the bytes were kept. [Check of the tool](codex-late-ownership-tool-validation.json).
