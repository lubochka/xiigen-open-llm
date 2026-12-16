$ErrorActionPreference = 'Stop'
# Only the run of the N62-R2 arms. Builds A and B are already done and successful; there has been no training yet,
# so this is the first attempt and not a repeat. The order is A -> B, without repeats and without B->A.
$TaskHostRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N62-R2'
$TaskResultRoot = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R2-01'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH

& dotnet "$TaskHostRoot/bin/A/Release/net9.0/N62Runner.dll" --arm A "$TaskResultRoot/A" 2>&1 |
    Out-File -FilePath "$TaskHostRoot/run-A.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "A failed; preserve partial evidence; no B or retry." }
'ARM_A_DONE' | Out-File -FilePath "$TaskHostRoot/arms.status" -Encoding utf8

& dotnet "$TaskHostRoot/bin/B/Release/net9.0/N62Runner.dll" --arm B "$TaskResultRoot/B" 2>&1 |
    Out-File -FilePath "$TaskHostRoot/run-B.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "B failed; preserve partial evidence; no retry." }
'BOTH_ARMS_DONE' | Out-File -FilePath "$TaskHostRoot/arms.status" -Encoding utf8
