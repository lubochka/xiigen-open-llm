# The only external entry of experiment 143: what exactly the model remembers: a name or
# a rule. The card COLLISION-REPAIR-NAME-VERSUS-RULE-01 was written before the run.
# Experiment 142 found that the transfer to pairs with the same rule depends strongly on
# the similarity of the name. Here there are twelve measured pairs, and they form a two by
# two square: the same rule or another, a name with "Sign" or without it. Neither
# arm teaches the doubling rule. The section is shortened from 240 to 120 lessons, an arm is 290 instead of 410.
# Built-in checks: lessons 1-290 of arm A must match the same arm
# of experiment 142, lessons 1-111 of both arms must match each other (the boundary is derived from the code:
# the first lesson with the label corrected is the 112th).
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
