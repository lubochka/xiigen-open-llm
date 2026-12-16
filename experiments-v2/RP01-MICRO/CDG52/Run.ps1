# The only external entry of experiment 126: what the transfer of the repair depends on: the
# distance from the close practice to the corruption or the place of this practice in the run.
# The distance is the same in both arms, thirty lessons; the close practice in both
# is the same, ten lessons of the line Magnitude; the corruption window and the repair are the same.
# Only the length of the run before the practice differs: ten foreign lessons in the short
# arm against seventy in the long one. The long arm repeats the arm "tail
# thirty" of experiment 125 bit for bit and serves as a built-in check of the instrument.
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
