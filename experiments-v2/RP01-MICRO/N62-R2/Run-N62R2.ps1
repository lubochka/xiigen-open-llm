$ErrorActionPreference = 'Stop'
# The assigned commands of the card for N62-R2. The order is A -> B, without repeats and without B->A.
$SelectedId = 'N62-R2'
$TaskHostRoot = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/$SelectedId"
$TaskResultRoot = "C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/$SelectedId-01"
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH

dotnet build "$TaskHostRoot/Runner.csproj" -c Release -p:Variant=A 2>&1 |
    Out-File -FilePath "$TaskHostRoot/build-A.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "A build failed; no run." }

dotnet build "$TaskHostRoot/Runner.csproj" -c Release -p:Variant=B 2>&1 |
    Out-File -FilePath "$TaskHostRoot/build-B.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "B build failed; no run." }

dotnet "$TaskHostRoot/bin/A/Release/net9.0/N62Runner.dll" --arm A "$TaskResultRoot/A" 2>&1 |
    Out-File -FilePath "$TaskHostRoot/run-A.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "A failed; preserve partial evidence; no B or retry." }

dotnet "$TaskHostRoot/bin/B/Release/net9.0/N62Runner.dll" --arm B "$TaskResultRoot/B" 2>&1 |
    Out-File -FilePath "$TaskHostRoot/run-B.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "B failed; preserve partial evidence; no retry." }

Write-Output 'N62R2_BOTH_ARMS_COMPLETED'
