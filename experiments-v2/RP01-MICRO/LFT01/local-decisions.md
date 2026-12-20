# Local decisions on starting NEURAL-FROZEN-TRANSPOSE-01

20 October 2026. The file is created by the permission of Luba: "If you know how to resolve the conflict, then a local file may be kept". The card of the experiment did not change.

## 1. Where to write the results: a contradiction of the sources

Two sources pointed at different folders of results:

- the card `docs/plans/replanning-possible-diffs/experimets/cards/NEURAL-FROZEN-TRANSPOSE-01.md`: `docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/NEURAL-FROZEN-TRANSPOSE-01`, with the direct reservation "The limitations of the Wiki do not refer to this";
- the README of the helper in its own package: `results/NEURAL-FROZEN-TRANSPOSE-01` inside the planning package, and it calls the folder of the repository protected.

**The decision: the folder from the card.** The card is the working assignment of the experiment and resolves the contradiction explicitly; the README of the helper describes its own assignment. The actual run went with `--results-root` from the card.

## 2. The limit of the Windows path length of 260 characters

`Run.ps1` copies 43 files from the package of the helper. The full path to the source
`…/scaffold/experiments-v2/RP01-MICRO/NEURAL-FROZEN-TRANSPOSE-01/src/00.Core/SnapshotExceptionGraphClassifier.cs`
has 271 characters, and the first attempt stopped at `Copy-Item` with "Cannot find path": the file exists, but its path is longer than the limit. It did not come to the training.

**The decision: substitute a short drive letter with the command `subst` for the folder of the package of the helper and copy the files in advance to their target addresses**, after which the ordinary `Run.ps1` found everything in place. This is done by the auxiliary `Prepare-ShortPath.ps1`; its log is `prepare-short-path.log` (35 copied, 8 already in place, 0 absent, the substitution of the drive is removed).

Rejected ways: an edit of `Run.ps1` or of the card, they must not be changed; copying from the live repository, `run.py` compares sha256 with the manifest and would fail with `EXPERIMENT_SOURCE_CHANGED_AFTER_PREPARATION`, and the changed `Linear.cs` is only in the package of the helper; switching on long paths in Windows, a system change that requires a separate permission.

`Prepare-ShortPath.ps1` is an operation beyond the budget of the card, it is stated separately in the report.

## 3. The recording of `Run.ps1` before the order to start

`Run.ps1` was written word for word from the card at the stage of studying the folder, that is, earlier than the order to start. Luba noted this: "I asked to study the folder and not to begin the work". The file is left as it is: a deletion is also a recording, and the rules forbid deleting files of experiments.
