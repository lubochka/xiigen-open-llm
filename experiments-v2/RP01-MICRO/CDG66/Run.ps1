# The only external entry of experiment 142: checking the measure itself on a case with
# an answer known in advance. The card COLLISION-REPAIR-KNOWN-ANSWER-VALIDATION-01
# was written before the run. Experiment 141 found a measure but recorded a limitation: a high
# consistency of the verdict does not mean that it is correct. Here the only
# studied factor is what the repair lessons after the window teach: the line Abs, as in all
# former arms, or the line Sign. The arm that teaches exactly Sign for 120 lessons
# must be better on the line Sign: this is known from the schedule and not from
# the readings. Built-in checks: arm A must entirely match the arm
# "by five" of experiment 141 (9840 values), lessons 1-170 of both arms must match each other.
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
