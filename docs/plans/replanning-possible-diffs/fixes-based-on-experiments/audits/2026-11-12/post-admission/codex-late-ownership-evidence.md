# Late delta of the audit: the saved evidence of AUDIT-F03

Date: 12 November 2026. Checked core snapshot: [f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64](https://github.com/lubochka/llm_mvp_core/commit/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64). This is a separate check of the later DRAFT; the original results of A07 and the former audit records were not changed.

**Two producer runs 14/14, the review run 13/13 and both addressed mutation failures are confirmed by the named rows of the TRX themselves.** The difference between 14 and 13 is explained by one concrete caller test. The saved receipts do not contain a full link of each DLL with the exact sources of the final snapshot; it does not follow from this that a wrong DLL was used.

## What was checked

The script [codex-late-ownership-evidence.py](codex-late-ownership-evidence.py) reads 23 pinned inputs: all 19 files of the attempt directory and four C# files. Git blob SHA and SHA256 were checked before and after the parse. The script checks result rows, TestDefinitions, TestEntries, method names, test IDs and execution IDs; it computes sums from the rows and reconciles them with Counters. The result is in [codex-late-ownership-evidence.json](codex-late-ownership-evidence.json). C#, PowerShell, native tests and training experiments were not run for this.

| Saved raw | Named rows | Passed / Failed | Real composition |
| --- | ---: | ---: | --- |
| [f03-green-01.trx](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/results/f03-green-01.trx) | 14 | 14 / 0 | 9 ownership + 4 sink + 1 caller |
| [f03-green-02-after-revert.trx](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/results/f03-green-02-after-revert.trx) | 14 | 14 / 0 | The same 14 names and test IDs |
| [f03-mutation-a-red.trx](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/results/f03-mutation-a-red.trx) | 9 | 8 / 1 | Only ownership |
| [f03-mutation-b-red.trx](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/results/f03-mutation-b-red.trx) | 9 | 8 / 1 | Only ownership |
| [review-f03-independent.trx](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/review/review-f03-independent.trx) | 13 | 13 / 0 | All 9 ownership and all 4 sink |

The reviewer did not execute `DpoStepVectorTimingTests.ObservationWrite_JudgesPublicationByActualRunTargetSoEvidenceStillReachesStorage`, test ID `485584e2-4879-9adf-a4f5-e174cc1d94a0`. No ownership case disappeared between producer and reviewer. This also does not mean a check of thirteen ordinary callers: 13 here are nine new helper checks and four former helper checks.

[Discovery](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/logs/discovery-01.log) lists the same nine ownership methods. Green01 keeps the full filter, which agrees with the 14 actual rows; green02 keeps only the placeholder `<F03+accepted+caller>`. The review log does not contain the full filter command. For these two runs the composition was established from the named rows, not reconstructed from an incomplete command line.

## Mutation failures and the final source

Mutation A, described in the log as a replacement of `FileMode.CreateNew` with `FileMode.Create`, turns red only `TwoConcurrentRunsRequestOneAddressAndOnlyOneOwnsItWhileLosersNeverTrain`, ID `8b68016d-b28c-684b-a216-cc75ed608778`. Error: one winner was expected, eight were obtained. The stack points to line 188; in the pinned final source this is indeed `Assert.Equal(1, winners);`.

Mutation B, described as disabling the check of a non-empty untracked directory, turns red only `ExistingUntrackedNonEmptyDirectoryWithoutOwnerMarkerIsNeverOverwritten`, ID `c053689a-2a69-ca35-a66d-9088abb5560d`. Error: the expected `ExperimentAttemptOwnershipRefusedException` was not thrown. The stack points to line 305, where the corresponding `Assert.Throws` is located in the final source.

All methods from the TRX are present in the sources of the snapshot. For the [ownership tests](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/Tests/ExperimentFixes/ExperimentAttemptOwnershipTests.cs) blob `963166aa5bbcae4e7c131d4bc649e8f92b1c9603` was checked; for the [sink](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/Tests/ExperimentFixes/ExperimentEvidenceSink.cs), `69372a6a6a3a63c7d62d29dbda0fcd3215715144`. The two other sources, their hashes and all selected IDs are in the JSON.

This confirms that the names, the negative controls and the concrete asserts correspond to the current source. The changed mutation snapshots/patches themselves are not saved in the attempt directory: the exact change is known from the log text. The helpers use a simulation of reaching a training step; these counters do not prove ownership before real training in each ordinary caller.

## Where evidence is lacking

The [DLL receipt](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/logs/dll-identity.txt) consists of two lines: DLL SHA256 `35636d57e8d8d85cae69136ec9a8f4765f4843e00a30f70ecae6c78faa60929b` and the base commit `f089a7d55d359ff103d0cdd9ddfb26eee346a16b`. There is no capture time, no fingerprints of the changed C# files and no separate binding of the hash to each green/mutation/review run. When working on a dirty tree, the base commit is acceptable as part of the identity, but it alone is not enough for an exact restoration of the built state.

Of the standalone producer build logs, an explicit successful terminal exists for 01, 02, 03, 04 and 06. The reviewer build also ends with `BUILD_EXIT=0`; both mutation records contain `build_exit=0` and `test_exit=1`. [Build05](https://github.com/lubochka/llm_mvp_core/blob/f95a96b324ca59a97abf4a2a3e5c5efdc4e65f64/artifacts/fbe/AUDIT-F03-ATTEMPT-OWNERSHIP/attempt-0001/logs/build-05-final-test-project.log) ends with a list of project outputs: the terminal is absent in the saved bytes. This is an incomplete receipt, not an established failed build. Build06 completed at 07:02:31Z, the second green starts at 07:03:01Z; the order is compatible with a rebuild after the revert but does not replace a link by hashes.

The commit description speaks of 21 evidence files inside the attempt. The actual pinned subtree contains **19**: 12 logs, 4 results TRX, 3 review. This composition should be used for the list of the package. The numeric discrepancy does not cancel the analysed results.

## Addressed strengthening of the acceptance

Bind the next evidence attempt to the exact source blobs or the dirty diff, the hash of each DLL used, the full literal filter, the discovery IDs and the pair build/run. Mutation patches and the return to the original state must have their own fingerprints. In the review, explicitly record the difference of the selected IDs: here one caller was missed, while the nine new ownership controls are fully covered.

When checking the remaining ordinary callers, separately prove the capture before preparation/training and a single ownership of all writes/streams/TRX; the green structural 9+4 do not replace these scenarios. The current package keeps the DRAFT status and confirms a limited mechanism with the listed limits.

Only the analytical reconciliation can be repeated like this:

```bash
python3 codex-late-ownership-evidence.py --core /path/to/f95-core --output /path/to/new-result.json
```

The output must be new: the refusal on an already existing JSON was checked separately, and the bytes were kept. The original raw are opened read-only during the reconciliation.

