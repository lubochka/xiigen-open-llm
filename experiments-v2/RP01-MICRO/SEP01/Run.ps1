# The only external entry of experiment 133: is the divergence of the separator
# between the training and the measurement enough to explain the only wrong position
# of the trained model. The card SEPARATOR-FORMAT-MISMATCH-01 was written before the run.
# The acquiring phase and the material are the same as in experiment 132; only one thing is new:
# the same trained model is additionally read in the training format
# (prompt + a line feed + the answer) and not only in the panel format (end to end).
# The built-in checks: the match of the panel readings with experiment 132, the byte-for-byte
# match of the trained states, the preservation of the prefix on encoding and
# the match of the target answer tokens in the two formats.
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
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'SEP01 build failed; no run.' }
Say 'build ok'

Say "run two producer phases in both formats; progress in $R/progress.log"
& dotnet "$p/host/bin/Release/net9.0/CDG24Probe.dll" $R *> "$p/run.log"
$code = $LASTEXITCODE
if ($code -ne 0) { Say "RUN_FAILED exit=$code"; throw 'SEP01 run failed; preserve evidence.' }
Say 'SEP01_DONE'
