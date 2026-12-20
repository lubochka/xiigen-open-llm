# How to read freeze-before-run.txt

The file of the recording of the hashes is not overwritten. Its first line got glued: in PowerShell a comma binds stronger than `+`, therefore three fields got into one line through a space. The values did not change from this.

| Field of the first line | Value | Meaning |
|---|---|---|
| `freezeUtc` | 2026-10-20T08:37:29.4987939Z | When the hashes were taken, the time in UTC |
| `head` | 7c57183670ccaf554a47c0a4f44cabadde8c303d | The commit of the working copy at this moment |
| `branch` | codex/dpo-implementation | The branch |

The other 10 lines are SHA256 and a path: the passport of the experiment, the lessons and the tasks, the right answers, the copies A and B, the common input, the launcher and its csproj, and also two product files (`FileActionKnn.cs` and `SemanticCompilerFacade.cs`).

The file was written by the first command of the recording and of the build. The second command, which was to rewrite the recording without the field `branch`, did not get to the writing: the file has `branch`, and only the first one wrote it.

Before every step of the launch the script `run-nku01.ps1` computed these 10 hashes anew: all 10 coincided before the build, before the arms and before the comparison (see `run-log.txt`).
