$ErrorActionPreference = 'Stop'
# Launch of the diagnostic instrument for experiment N63-AR-CAP. First the build, then one run.
$h = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63R-PROBE'
$R = "$h/results"
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$h/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
'start' | Out-File -FilePath $log -Encoding utf8

if (Test-Path -LiteralPath $R) { Say 'EXISTS_OR_UNKNOWN: result root already present'; throw 'EXISTS_OR_UNKNOWN' }

Say 'build'
dotnet build "$h/Probe.csproj" -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$h/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'N63R probe build failed; no run.' }
Say 'build ok'

Say 'run probe'
& dotnet "$h/bin/Release/net9.0/N63RProbe.dll" --out $R 2>&1 |
    Out-File -FilePath "$h/run.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say "RUN_FAILED exit=$LASTEXITCODE"; throw 'N63R probe run failed; preserve evidence.' }
Say 'PROBE_DONE'
