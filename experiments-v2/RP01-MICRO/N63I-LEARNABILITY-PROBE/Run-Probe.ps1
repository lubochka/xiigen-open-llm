$ErrorActionPreference = 'Stop'
$h = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63I-LEARNABILITY-PROBE'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$h/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
'start' | Out-File -FilePath $log -Encoding utf8

Say 'build'
dotnet build "$h/Probe.csproj" -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$h/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_FAILED'; throw 'probe build failed' }
Say 'build ok'

Say 'run'
& dotnet "$h/bin/Release/net9.0/N63ILearnabilityProbe.dll" --out "$h/probe-result.json" 2>&1 |
    Out-File -FilePath "$h/run.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "RUN_FAILED exit=$LASTEXITCODE"; throw 'probe run failed' }
Say 'PROBE_DONE'
