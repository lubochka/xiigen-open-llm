# 04. The integrity of the bytes of the evidence and a comparison with the register of the reconciliation of what is published

## The six files of evidence

For every file: the size; the SHA-256 of the content; the hash of the Git repository object counted **by my arithmetic** as the SHA-1 of `blob <size>\0<bytes>`; the same hash obtained **independently through Git** (`git rev-parse HEAD:<path>` and `git rev-parse 70a1c253…:<path>`); the number of CR bytes.

| File | Bytes | SHA-256 | Object hash, my arithmetic | Git at HEAD | Git at 70a1c253 | CR |
|---|---:|---|---|---|---|---:|
| status.json | 373 | 09ba1909e3d6a36f000ac789edec0ac64c64b40595afb73e998bdbe92efce3cb | 3ecca3a871498bd15f2dcdf767c77db823decbc3 | 3ecca3a87149… matched | matched | 0 |
| metrics.json | 9 030 | c0cf7852c68b54d77834bc9d73d5b81e2edd1243f30dbf6571a7ba186e51d674 | 3e157fad9569b55b222a507271349401baba0904 | matched | matched | 0 |
| arms.json | 16 526 | f65f13806f21e16696a0908845bd490655f14012dffbc99788dacc47d2822665 | 767c4c14ca65bd814539c01e62e94bdc6418f8c1 | matched | matched | 0 |
| before.json | 8 560 | 720285226e6dac791f4fa437d789ebc22ed4b38627635838b6565c30147bb670 | 367bbf70683d53f63fddc142d13e1f6bf62a5a7f | matched | matched | 0 |
| after.json | 10 383 | ac59882b0ea02d10cb8aeca7f3b5b9973dc2872f8b30188383c72b8ffece1099 | c33b844e9fb82556a8f58290aee0da73387f8dae | matched | matched | 0 |
| report.md | 24 562 | 425d863ee7127ce177a5279bc505f9fca91254df7ff6342185a89512eb6dd100 | a3fcff4dd7756585123d9013747db857f7100452 | matched | matched | 0 |

The conclusion: the working bytes of all six files equal the bytes published by the commit `70a1c253` and the bytes on the live tip. My arithmetic of the hash is confirmed by Git in all six cases (a check of the measuring instrument).

## The logs of the run (five files, the same commit)

| File | Bytes | SHA-256 | Object hash (my arithmetic, the first 12) | CR |
|---|---:|---|---|---:|
| build-attempt-01.log | 33 748 | b526c69e951436d6e72ce7e1376bd7339bbb819b693f0c4a4d9718243e25f621 | 33ed431ebd5f | 0 |
| head-attempt-01.txt | 41 | cedae09468145e0cb78b51dd45531866ec079ee63bfdfd2a6dcb1f7f35201340 | 6ccfee55a898 | 0 |
| run-exitcode-attempt-01.txt | 2 | 9a271f2a916b0b6ee6cecb2426f0b3206ef074578be55d9bc94f6f3fe3ab86aa | 573541ac9702 | 0 |
| run-stderr-attempt-01.log | 0 | e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855 | e69de29bb2d1 | 0 |
| run-stdout-attempt-01.log | 892 | 07d1c8226735803b26533b0cde18c1ff4c9483aab30f8434156a2ec44cbb5c64 | 34fd08940c10 | 0 |

(For an empty file the object hash `e69de29bb2d1…` is the known constant of an empty blob in Git; the match confirms the formula once more.)

## A comparison with the register of the reconciliation of what is published

The file: `experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json` (the only commit `56a427ea9de`, 2026-11-01T21:34:18+02:00; the top fields: `core_commit` = `630b2e797aed…`, `receipt_files` = 59, `total_q` = 126).

The record `q: "Q054"` (lines 169–189 of the file): `stable_id: P54-PRIMARY-01`, `old_status: DESIGNED_NOT_RUN / SHALL_IMPLEMENT`, `new_status: RESULT_RECORDED`, `meaning: published terminal/result evidence; no new qualification or run authorization`, `qualification_note`: the same text as in the index row. The section `receipts` contains **one** record:

| Field of the register | Value in the register | My value | Outcome |
|---|---|---|---|
| path | experiments-v2/RP01-MICRO/P5401/results/attempt-0001/status.json | the same file | matched |
| bytes | 373 | 373 | matched |
| sha256 | 09ba1909e3d6…e2cb | 09ba1909e3d6…e2cb | matched to the last digit |
| git_blob | 3ecca3a871498bd15f2dcdf767c77db823decbc3 | 3ecca3a871498bd15f2dcdf767c77db823decbc3 (my arithmetic and `git rev-parse`) | matched |
| reported_fields.experiment | P54-PRIMARY-01 | P54-PRIMARY-01 | matched |
| reported_fields.execution_status | COMPLETED | COMPLETED | matched |
| reported_fields.exit_code | 0 | 0 | matched |

**What the register covers:** one file, the receipt `status.json`, by three fingerprints (the size, SHA-256, the object hash) and by three fields of the content.

**What the register does not cover:** `metrics.json`, `arms.json`, `before.json`, `after.json`, `report.md` and all five logs of the run. The word `report.md` occurs in the register, but not in the record Q054 (checked by a search over the record). The register does not record the fields `subcase`, `elapsed_ms`, the counters of the calls and `problems` of the receipt. Therefore the phrase of the index row "All attempts/digests: reconciliation 116" for this row means "one attempt, one fingerprint of the receipt" and not the fingerprints of all the evidence.

## The references of the card and of other documents to the published report

- The card contains not one byte reference (a hash, a size) to `report.md` or to any evidence file; the only mention of the directory of the results is line 85 of the passport, in the future tense. There is nothing to compare "byte for byte": the reference is absent.
- The index row refers only to `status.json` (it resolves to an existing file; its bytes equal the register: above).
- `docs/plans/replanning-possible-diffs/required-changes.md` (added by the same commit `70a1c253`, +7 lines) refers to `../../../experiments-v2/RP01-MICRO/P5401/results/attempt-0001/report.md`; three levels up from `docs/plans/replanning-possible-diffs/` is the root of the repository, that is, the path is right by the count of the levels (I did not check this by executing the resolution of the path).

## The index of the queue

The index has the attributes `text: unset`, `diff: unset`; the fingerprint of the working file (`b06d839717cb…`, my arithmetic) equals `git rev-parse HEAD:<path>`, so row 254 in the working tree matches the published one.
