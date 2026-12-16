$ErrorActionPreference = 'Stop'
# The full cycle of LF-03 in one process: build A, build B, then arm A and arm B.
# The order is A -> B, without repeats and without swapping.
$h = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LF-03'
$r = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/LF-03-01'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$h/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }

'start' | Out-File -FilePath $log -Encoding utf8

Say 'build A'
dotnet build "$h/Runner.csproj" -c Release -p:Variant=A 2>&1 | Out-File -FilePath "$h/build-A.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'A_BUILD_FAILED'; throw 'A build failed; no run.' }

Say 'build B'
dotnet build "$h/Runner.csproj" -c Release -p:Variant=B 2>&1 | Out-File -FilePath "$h/build-B.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'B_BUILD_FAILED'; throw 'B build failed; no run.' }

Say 'arm A start'
& dotnet "$h/bin/A/Release/net9.0/N62Runner.dll" --arm A "$r/A" 2>&1 | Out-File -FilePath "$h/run-A.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "ARM_A_FAILED exit=$LASTEXITCODE"; throw 'A failed; preserve evidence; no B or retry.' }
Say 'arm A done'

Say 'arm B start'
& dotnet "$h/bin/B/Release/net9.0/N62Runner.dll" --arm B "$r/B" 2>&1 | Out-File -FilePath "$h/run-B.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "ARM_B_FAILED exit=$LASTEXITCODE"; throw 'B failed; preserve evidence; no retry.' }
Say 'arm B done'
Say 'BOTH_ARMS_DONE'
