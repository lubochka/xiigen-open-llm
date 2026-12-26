# Where the files of this directory came from

In the correspondence of 11 November 2026 the owner handed over two archives of the transfer audit:
`XIIGEN_Audit_2026-11-11_Checkpoint_03_Package.zip` (51 652 bytes) and
`XIIGEN_Audit_2026-11-11_Checkpoints_01-02.zip` (17 226 bytes). Both were unpacked
byte for byte, without edits, into two directories next to this file — one per archive,
so that the origin of each file stays visible:

- `received-package-checkpoints-01-02/` — 6 files from the second archive, among them
  the auditor's rule history (`audit_work/notes/rules_history.md`) and his check
  of the availability of the environment (`audit_work/runtime_preflight.json`);
- `received-package-checkpoint-03/` — 14 files from the first archive: working
  recomputations, two ready additions to the cards and a separate check of the storage
  of evidence (`audit_work/evidence_review/evidence_writer_review.md`, 31 426 bytes).

The three final documents (`checkpoint-01.md`, `checkpoint-02.md`,
`checkpoint-03.md`) next to this file were published by the auditor himself in commit
`0dd69c4a95e` on 11 November at 23:09. Their text coincides with the copies from the archive, except for
two lines added by the auditor at publication: a dated note saying
that this is a historical checkpoint prepared before his intermediate
publication. Checked by a comparison after removing the line-ending differences:
the difference is exactly this note and the Windows line endings.

## How to handle this material

This is **evidentiary material**, not a work task: the task is given by the owner.
The conclusions of the audit are checked again against the live code; the «file:line» bindings from
the package are unstable — the place in the code is found by a text search.

The recomputation scripts (`*.py`) came from an external source together with the archives and in
this shift **were not executed**. They are kept as evidence of what the auditor
used to compute his numbers, not as a project tool.

The limits named by the auditor himself: he made no .NET run at all,
there are no `dotnet` and `pwsh` executables in his environment, his repeats of the training loop are
an equivalent recomputation in Python, not a native run; the full results file
of the run, 22 273 912 bytes in size, he could not obtain. Therefore not a single
line of his package is a native acceptance.

Analysis of the findings and the order of work: the board
`docs/plans/replanning-possible-diffs/claude-audit-board-2026-11-11.md`.

## One difference from the received bytes, and it is recorded here honestly

Three files of the package ended with an extra empty line. The whitespace gate of the repository
(`git -c core.whitespace=cr-at-eol diff --cached --check`) rejects such a
commit, and this is not a false alarm: the empty line at the end really is there.
I did not replace the repository policy for the sake of three files — that is a decision
of the owner, not mine. Therefore in each of the three files **exactly one byte** was removed:
the final line break. Not a single line of text, not a single number and not a single
claim of the audit changed; this was checked by a comparison after removing
the trailing empty lines — the content coincided completely.

The fingerprints are recorded so that the received bytes can be restored and
checked: it is enough to append one line break to the stored file.

| Package file | Fingerprint of the received file | Fingerprint of the stored file |
|---|---|---|
| `received-package-checkpoint-03/audit_work/evidence_review/evidence_writer_review.md` | `477f7aaa7e3fc0a69301774399d283148134078286ed5021db823a4e66ae8c99` | `42c7d70d6d6577881dbe28486b3fb46de3d2899167d179abe5f82b0e848ba3b1` |
| `received-package-checkpoint-03/audit_work/root_amendments/106-correction-provenance-addendum.md` | `0b62d26ff81db259933269c19329890d92a004a34ef4d9c6115c03d24554acd2` | `4c865eb2bef729ffc1979d402965ef8b1b72c27b484cbf2491a50f1201adb5ff` |
| `received-package-checkpoint-03/audit_work/root_amendments/15-active-target-addendum.md` | `09039cabb16a5391c148edef7cd99a9a9a6c1d99bff2f672ff58156a6915c43a` | `455f3ade7319aaed37caca26ecd552641e37178a99b2f683f8614473d677b39a` |

The other 19 files of both archives are stored byte for byte as received.
