# Phase 07: ResultGap, missing pattern and correction DPO

Status: PHASE_07_FIX_READY_FOR_REVIEW.

Substeps 07.02-07.05: 4 in total, 4 done, 0 remaining, 0 failed.

What was done:
- 07.02: the missing-pattern writer created a structured DPO candidate: 1 row.
- 07.03: the correction writer created a structured adaptive signal: 1 row.
- 07.04: the source/privacy route checked allowed, private/adaptive, vendor/external and quarantine cases: 4 routes.
- 07.05: the near-miss taxonomy checked plausible rejected rows and blocked generic bad output.
- 07.06: P1 corrected: writer-level paths now quarantine `generic_bad_output` before a train-ready append.
- 07.06: P2 corrected: the tests and the runner prove missing-pattern and correction writer-path rejection.

Important limits: raw private/vendor output did not become a chosen target; the common checkpoint did not mutate; the user adaptive store was not promoted; `generic_bad_output` was not written as train-ready.
