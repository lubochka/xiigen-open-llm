$ErrorActionPreference = 'Stop'
$h = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$h/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
'start' | Out-File -FilePath $log -Encoding utf8

Say 'build'
dotnet build "$h/Probe.csproj" -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$h/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_FAILED'; throw 'build failed' }
Say 'build ok'

Say 'run'
& dotnet "$h/bin/Release/net9.0/RestoreMinimalSet.dll" --out "$h/results" 2>&1 |
    Out-File -FilePath "$h/run.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "RUN_FAILED exit=$LASTEXITCODE"; throw 'run failed' }
Say 'DONE'
