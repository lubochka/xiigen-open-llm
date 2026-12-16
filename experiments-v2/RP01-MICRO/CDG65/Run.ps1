# The only external entry of experiment 141: the share of correct tokens instead of the margin as
# the measured quantity. The card COLLISION-REPAIR-DISCRETE-READOUT-01 was written
# before the run. Experiments 139 and 140 closed both ways of averaging and showed that
# the measured quantity itself has to be changed. Here, for the same five pairs of the sign rule,
# the share of correct tokens is recorded next to the margin; both numbers are taken from
# one pass, so no new measurements are added.
# Built-in checks: lessons 1-410 of each arm must match experiment 140
# in the fourteen former values and the five margins (7790 values each), and
# the number of measuring passes must remain equal to 14 814.
# There is one order: choose a free results directory, build, run.
# The directory is always new: an occupied one is neither overwritten nor reused.
$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$p/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
'start' | Out-File -FilePath $log -Encoding utf8

$R = $null
for ($i = 1; $i -le 99; $i++) {
    $candidate = "$p/results-{0:D2}" -f $i
    if (-not (Test-Path -LiteralPath $candidate)) { $R = $candidate; break }
}
if ($null -eq $R) { Say 'NO_FREE_RESULT_ROOT'; throw 'NO_FREE_RESULT_ROOT' }
Say "result root = $R"

Say 'build'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build "$p/host/Probe.csproj" -c Release -nologo `
    -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$p/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'CDG24 build failed; no run.' }
Say 'build ok'

Say "run acquisition then arms A and B; progress in $R/progress.log"
& dotnet "$p/host/bin/Release/net9.0/CDG24Probe.dll" $R *> "$p/run.log"
$code = $LASTEXITCODE
if ($code -ne 0) { Say "RUN_FAILED exit=$code"; throw 'CDG24 run failed; preserve evidence.' }
Say 'CDG24_DONE'
