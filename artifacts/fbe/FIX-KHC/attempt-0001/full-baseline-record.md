# Full run of the check project on 12 November: the measured state and the counter trap

Run date: 12 November 2026; the directory was taken at 17:30:13 with zero occupancy,
the summary line in the log is at 18:23. The run is mine, within the work on the single
parse for the feature and the label of a lesson (work identifier FIX-KHC), but its value
is separate: this is a measurement of the state of the whole check project.

## Numbers counted by listing the result rows

| Indicator | Value |
|---:|---|
| total result rows | **14 694** |
| passed | **14 126** |
| failed | **473** |
| not executed | **95** |
| duration | **53 minutes 28 seconds** |

The sum agrees exactly: 14 126 + 473 + 95 = 14 694. There are zero nested rows (cases
of data sets) in the file, that is, each row is a separate result.
The counters element states the same numbers, and they agree with the listing.

**All checks were executed.** The run did not break off in the middle: it reached the
summary line and printed it.

## What there was after the summary line, word for word

In the run log, right before the summary line and after it:

```
The active test run was aborted. Reason: Test host process crashed
Results File: ...\full-full-baseline-before-transfer.trx
Failed!  - Failed:   473, Passed: 14126, Skipped:    95, Total: 14694, Duration: 53 m 28 s
Test Run Aborted.
```

After that the process hung for about fourteen minutes and was killed by the exact
identifier **18172** with flat processor time: 6 765.6 → 6 765.7
seconds between two measurements. That is, no work was going on: the process teardown was hanging,
not some check.

## A TRAP that must be remembered

**The counters of the result file of a killed run are internally indistinguishable from those of a**
**completed one.** In this very file the summary and the counters look like this:

```
result summary: outcome = Failed
counters: total=14694 executed=14599 passed=14126 failed=473
          error=0 timeout=0 aborted=0 inconclusive=0 passedButRunAborted=0
          notRunnable=0 notExecuted=0 disconnected=0 warning=0
```

Note: `aborted="0"`, `passedButRunAborted="0"`, `notExecuted="0"` —
that is, **there is not a single sign of an interruption in the result file**, although the run
was interrupted. The only honest sign of the interruption lies in the run LOG,
in the line "Test Run Aborted" and the cause "Test host process crashed".

A separate subtlety of the numbers: `notExecuted` in the counters equals zero, while the rows with
the outcome "not executed" number 95. That is, this counter field does not agree with the
listing either, although the three main fields agree.

**The rule derived from this case.** A run counts as having taken place by
**the summary line in the log**, not by the appearance of the result file and not by the
end of the process. If the process hangs after the summary line: take two measurements of
processor time, make sure it is flat, name the exact identifier,
kill the process and record that the result file was flushed at the kill. Then the run
stays proven, and the interruption is named.

## Why this baseline matters separately from my transfer

The baseline recorded in the project rules, "at least 1488 passed, 0 failed",
is outdated: today's measurement gives 14 694 rows and 473 failures. The numbers of
10 November (total 14 346, failed 501) are taken from a run interrupted in the same way,
so they must be read with the same caveat. This is the second independent measurement
of the state of the project in three days.

**Repairing these 473 failures is not my work**; they have nothing to do with the transfer, and
I do not declare them green. For the gate of the transfer this baseline is not used as the "before" side:
the second executor and I are editing one test project at the same time,
and that executor's repairs would get into the reconciliation as mine. The "before" side is taken separately over
the dependency cone of the edit.
