# The integrity of the bytes: question 8

An analysis of the fifty-second row of the queue of experiments (identifier Q052). The receipt of the experiment is `experiments-v2/RP01-MICRO/P5201/results/attempt-0001/status.json`. The register of the reconciliation of the fingerprints is `experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json`, the row `rows[4]` (q = Q052, stable_id = P52-PRIMARY-01, new_status = RESULT_RECORDED).

## What the register says

- the path: `experiments-v2/RP01-MICRO/P5201/results/attempt-0001/status.json`
- bytes: 850
- sha256: `4c793e60f48bedca70c4665b6d2267f6123e99ea428a4966b09946c10b386846`
- git_blob: `311a861bafd27212380d5122f2ef8525db803497`
- reported_fields: experiment P52-PRIMARY-01, execution_status COMPLETED, learning_validity VALID_FOR_NAMED_UNIT, contrast_verdict NO_CONTRAST_ON_ANSWERS_ADDRESS_DIFFERS, exit_code 9
- qualification_note: "exit_code=9; no contrast in the final answers. The completion of a measurement does not equal a confirmation of the hypothesis."

Evidence: `python json.load(...)['rows'][4]` -> the fields above.

## What I counted (by arithmetic, without git write commands)

| Quantity | My calculation | Register | Matched |
|---|---|---|---|
| File size | 850 bytes (`len(bytes)`) | 850 | yes |
| SHA-256 | `4c793e60f48bedca70c4665b6d2267f6123e99ea428a4966b09946c10b386846` (`hashlib.sha256`) | the same | yes |
| Fingerprint of the repository object | `311a861bafd27212380d5122f2ef8525db803497` = SHA-1 of the bytes `"blob 850\0"` + the content (`hashlib.sha1`) | the same | yes |
| Line endings | 13 line feeds, 0 carriage returns | — | — |

Evidence: the python output -> `bytes 850`, `sha256 4c793e60…`, `git-blob-sha1 311a861b…`, `crlf 0 lf 13`.

A cross-check against the tree of the repository (reading only): `git ls-tree HEAD <path>` -> `100644 blob 311a861bafd27212380d5122f2ef8525db803497`; the same blob is at the publication commit cbf3b1d834c and at the commit of the register 630b2e797ae. `git hash-object` without writing gave the same fingerprint in the file `00-pre-work-state.md`.

The fields of the receipt match `reported_fields` of the register in all five values.

Evidence: `cat attempt-0001/status.json` -> `"exit_code": 9`, `"contrast_verdict": "NO_CONTRAST_ON_ANSWERS_ADDRESS_DIFFERS"`, `"execution_status": "COMPLETED"`, `"learning_validity": "VALID_FOR_NAMED_UNIT"`, `"experiment": "P52-PRIMARY-01"`.

## The evidence was not changed after publication

All six files of the first attempt are tracked by git and have exactly one commit in their history, the publication cbf3b1d834c (30.10). So after the publication they did not change. All seven files of the second attempt (including `raw/run-train.stdout.txt`) and the source file `src/RejectedAnnotationAddressArms.cs` have exactly one commit, 8095693765f (09.11).

Evidence: `git log --format=%h -- results/attempt-0001` -> one line; `git log --format=%h -- results/attempt-0002 src` -> one line.

## What the register does not cover

The register is dated 01.11 and contains only the receipt of the first attempt; the second attempt (09.11) is not in it and could not be. Therefore the phrase of the index row "All attempts/digests: reconciliation 116" has been wrong since 09.11: the reconciliation does not contain the second attempt.

Evidence: `json.dumps(registry).count('P5201')` -> 1.

Limitation: I reconciled only the row of this receipt; the common fields of the register (receipt_files 59, total_q 126, core_commit 630b2e797ae) were not checked.
