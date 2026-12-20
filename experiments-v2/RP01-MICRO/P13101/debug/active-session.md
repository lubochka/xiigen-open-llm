# Q131: the preparation of the only PRIMARY

2026-11-03. EXECUTION_EXPERIMENT; worker /root/experiment_131.

H1 CONFIRMED: Get-Command git returned multiple Application.Source values; assignment to ProcessStartInfo.FileName joined both paths. Process.Start failed before PID. Evidence: results/attempt-0001/process/git-head/finished.json, OriginalError gives both full git.exe paths; Pid=null. No build/test/native call occurred.

Repair: Resolve-Executable selects First1 and verifies Leaf. Parent explicitly authorized ResumePreparation in a new continuation directory within attempt-0001; original claim/status/exit remain unchanged. Build/check deadline remains 2026-11-03T14:21:10.1908230Z; total deadline remains 14:36:10.1908230Z. No second PRIMARY and no automatic model replay.

Next: run ResumePreparation and inspect original handle to terminal. Skills systematic-debugging and debug-session fully read. Debug journal is under the authorized P13101 path; the skill's default .claude/debug location is outside the permitted write scope.
