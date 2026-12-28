# Restore of two donors and a regular read of two answer boundaries

Order: to return to disk two files of trained weights, corrupted by re-encoding of
line breaks, and then, with the regular reader, to read off the quality of the former and of the product
answer boundary on the same weights, without retraining.

Work surface: `C:\Projects\llm_mvp_core`, branch `codex/dpo-implementation`.
No write to the history repository was performed: the architect does the publication.

## Part 1. Reconciliation of the numbers and a check of the attributes before copying

The numbers from the order were reconciled against the disk and matched completely.

| File | Observed in the working tree before the restore | Storage object |
|---|---|---|
| `producer-abs.bin` | 47 899 154 bytes, `e4a62e36ff3d5a78999b90023fb4f9cb369c6e8dcbc4a4e1edbdfe804063a987` | 47 899 519 bytes, `59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f` |
| `producer-sign.bin` | 47 899 151 bytes, `2216c8aa570f487e9cfadca32dafcdb10499c3e5ecb4e44cd6e7b13eec3ab34a` | 47 899 519 bytes, `af714d961cc8d2cdc22a245afe3202e71564e9c5ac5f50dd09a8f7af4db426e4` |

For both storage objects the file name equals the fingerprint of its content, that is,
the objects are not damaged.

**The text transformation for these paths is turned off.** `git check-attr -a` gives
`text: unset` and `diff: unset` with `filter: lfs`; the source rule is line 45
of the file `.gitattributes` (`*.bin filter=lfs diff=lfs merge=lfs -text`), and the setting
`core.autocrlf` equals `false`. So the next checkout of these files will no longer
corrupt them, and an edit of `.gitattributes` is not needed. The full output is in
`02-проверка-атрибутов.txt`.

**The origin of the objects was checked separately, and an important clarification to the order was found here.**
The objects from the table are not just objects that fit by size:
the history of these very paths recorded them before the damage. Commit `b6c0fff7d5` (25 October
2026, "Experiment 133…") assigned objects of 47 899 519 bytes to both paths, and commit
`187b54b884` (2 November 2026, «local bin files») replaced them with shortened ones. Therefore
**the corrupted version is now recorded at the head of the branch as canon**: after
the restore the working files lawfully differ from the head, and it is exactly this
difference that the architect is to publish. The full analysis is in
`03-происхождение-объектов.txt`.

## Part 2. Restore and two mandatory checks

Action: a byte-by-byte copy of the storage object in place of the working file.

The first check is the full fingerprint of the restored working file: for
`producer-abs.bin`, 47 899 519 bytes and
`59810def905c4ead2f22985c5e1d525f59feb45590256eca8b492a293206d44f` were obtained; for
`producer-sign.bin`, 47 899 519 bytes and
`af714d961cc8d2cdc22a245afe3202e71564e9c5ac5f50dd09a8f7af4db426e4`. Both equal the
expected ones.

The second check is the storage pointer that would be set for the file
(`git lfs pointer --file`, read only): for each file it names the same
full fingerprint and the same size 47 899 519. The full output is in
`04-проверка-после-восстановления.txt`.

## Part 3. Regular read of two answer boundaries

The reader is the product one: `SupervisedResponseReadout`, which takes the format from the
single owner of the training format `SupervisedTextSequence`
(`14.ContinuousLearning/Training/SupervisedTextSequence.cs`). The read is one
model call with training turned off. The snapshot is loaded the same way as the product path
opens it: first the adapter is attached according to the declared
settings, otherwise the 55 named parameter groups of the snapshot would not match the 39 of a
fresh model.

The run command and the full log are in `06-журнал-прогона-чтения.log`; the result
file is `chtenie-q06.trx`. Result: `Passed: 2, Failed: 0`, exit code 0.

| Row | Former boundary (end to end, without a separator) | Product boundary (through a line break) |
|---|---|---|
| Abs | 22/23, the first answer position is wrong | 23/23, no wrong ones |
| Sign | 20/21, the first answer position is wrong | 21/21, no wrong ones |

False errors 2 → 0. This is a reproduction of an already proven experiment on the
restored weights, not a new discovery: the numbers were reconciled as expectations.

**Updates during the read: zero, and this is an observation, not a declaration.** The fingerprint
of the full dump of the model state before and after both reads matches and equals
the fingerprint of the snapshot file itself: `59810def…` for Abs and `af714d96…` for Sign. Not a
single weight changed by a single bit. Exactly 55
named parameter groups were observed in both snapshots, as the card requires. The numbers are in
`05-чтение-двух-границ.json`.

### A separate assigned check of the provenance harness

`Tests/ProvenanceTestFactory` joins the query and the answer with a line break
**with its own code** and does not take the joining from the single owner of the format.
The source number of a training row is the fingerprint of exactly this joined text,
so a divergence of the two assemblers would mean that the provenance describes other
bytes than the ones on which training went. The check compares both assemblers on the exact
bytes on both Q06 pairs and passes. The quality mode was not added to it: this is a
separate check without a model call.

The code of both checks is in `Tests/ExperimentFixes/SupervisedDonorBoundaryReadoutTests.cs`.

## Caveats and limits

- The run was built on a tree with someone else's unpublished edit
  `04.TrainingLoop/Trainer.cs`. A separate analysis of why this did not influence the
  observed numbers, and of what exactly remains unproven, is in
  `07-наблюдение-сборка-на-общем-дереве.md`.
- The other damaged paths of this class (6060 according to the audit) were not repaired:
  they did not interfere with this check.
- The publication was not performed: the write to the history repository is up to the architect.
  After the restore both files lawfully diverge from the head of the branch, because
  it is exactly the corrupted version that is recorded at the head.
