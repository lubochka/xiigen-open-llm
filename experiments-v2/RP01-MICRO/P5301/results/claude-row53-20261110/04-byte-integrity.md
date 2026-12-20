# Question 8. The integrity of the bytes: the receipt of the experiment against the register of the reconciliation

The register: `experiments-v2/_audits/2026-11-01-post89-execution-boundary-audit/registry-reconciliation.json` (sha256 `c89b7a6e…c41074`, 50 579 bytes, 1119 lines, CR 0). The top-level fields: `core_commit=630b2e797aedddd960d8b614386f57cc950a8526`, `planning_commit=1384e8150f4b75e1d8eedee662b2ae29e3820150`, `initial_source_commit=c4d05a27963fc3edb59f5f75bb097a1fc9936654`, `total_q=126`, `next=Q093 / P93-PRIMARY-01`.

## The record of the register for this row

`rows[5]`: `q=Q053`, `stable_id=P53-PRIMARY-01`, `old_status=DESIGNED_NOT_RUN / SHALL_IMPLEMENT`, `new_status=RESULT_RECORDED`, `qualification_note=«The fields of the original evidence are preserved; this pass does not re-attest the quality or the transfer.»`, one receipt:

| Field of the register | Value in the register | My measurement | Agreed |
|---|---|---|---|
| `path` | `experiments-v2/RP01-MICRO/P5301/results/attempt-0001/status.json` | the file exists | yes |
| `bytes` | 305 | `stat -c %s` -> 305 | yes |
| `sha256` | `73ada8277d850db973b0bbf1d775255dae965c1ea395bef4482d8a383ec0060c` | `sha256sum` and Python `hashlib.sha256` -> the same | yes |
| `git_blob` | `a4fd947de2ccb05bcf13d3b07c29d05ecc9866ad` | **by arithmetic**: Python `sha1(b"blob 305\0" + байты)` (plus the bytes) -> `a4fd947de2ccb05bcf13d3b07c29d05ecc9866ad`; also `git hash-object` (without `-w`) and `git ls-tree HEAD` -> the same | yes |
| `reported_fields.experiment` | `P53-PRIMARY-01` | `status.json` | yes |
| `reported_fields.execution_status` | `COMPLETED` | `status.json` | yes |
| `reported_fields.exit_code` | 0 | `status.json`; independently `run-exitcode-attempt-01.txt` = `0` | yes |

There are no other mentions of `P53`/`Q053` in the register (a walk over all the fields by a script: only `rows[5]`).

## The other five evidence files: the register does not cover them

The register reconciles only `status.json`. For the other files there are my fingerprints, computed arithmetically (`sha1("blob <длина>\0" + байты)`, with the length and the bytes) and compared with the tree of the tip:

| File | Bytes | sha256 | blob (my calculation) = `git ls-tree HEAD` |
|---|---:|---|---|
| `after.json` | 14 111 | `9bddc87e…1c4157` | `cc50be7b4357e9d205dfafda611404667b1d1457`: equal |
| `arms.json` | 47 921 | `e0b8567a…fca814` | `69e5ffadbf4bc70564cff7e9b7a3d900ca63042b`: equal |
| `before.json` | 10 284 | `72d05196…b57a7` | `bf6c4a1225be115776eafd4ac4d409233e018c12`: equal |
| `metrics.json` | 9 217 | `8bf7c1bb…082a62` | `4ebfb54c5318499c5aaef08c3390a55265b8aa88`: equal |
| `report.md` | 24 768 | `f6fa3337…668c3e2a` | `db4f4bfc6e513bf06cc4a34c0d12b7647900274c`: equal |
| `status.json` | 305 | `73ada827…060c` | `a4fd947de2ccb05bcf13d3b07c29d05ecc9866ad`: equal |

All six files: 0 carriage returns, the last byte is `0a` (see `00-pre-work-state.md`).

## The chronology and the immutability

- The evidence was first published by the commit `d190722004b` (30 October 2026, 09:36:29 +02:00): 16 files, +3987 lines, among them all six evidence files, the host of the experiment and five launch logs.
- After it **not one commit touched** the directory `results/attempt-0001`: `git log d190722004b..HEAD -- <directory> | wc -l` -> 0. The working tree is clean (`git status --porcelain` on the directory is empty).
- The card (line 86) refers to `report.md` at the address of the commit `aab5e5143f2516b92b42ce82606759bb6b4ef0b2`; this commit exists locally (30 October, 09:56:19 +02:00), and `git show aab5e514…:…/report.md | sha256sum` = `f6fa3337…668c3e2a` = the current file. The reference of the card is correct byte for byte.
- By its folder the register is recorded on 1 November (the work order says "2 November"; the difference is the date of the folder against the date of the record, it is insignificant for the conclusion). It cannot know about events later than its date, but after it nothing happened to these files anyway, so there was nothing to know.

## The index of the experiments: the blind spot of the comparison is confirmed

`git check-attr -a -- docs/plans/replanning-possible-diffs/experimets/cards/00-execution-index.md` -> `diff: unset`, `text: unset`. Therefore the comparison was made in my own way: `git show HEAD:<path> | sha256sum` = `5627c2d5…3967d2` = `sha256sum` of the working file. The index in the working tree equals the tip.

**The conclusion on question 8:** all the fields of the register for this row matched my measurements, including the fingerprint of the repository object counted by arithmetic; the evidence has not changed since the first publication on 30 October; the reference of the card to the published version of the report is correct.
Limitation: the register covers one file of the six; the integrity of the other five is proven by my comparison with the tree of the tip and not by the register.
