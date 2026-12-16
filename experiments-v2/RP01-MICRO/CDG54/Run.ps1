# The only external entry of experiment 128: is the gap between the close practice and
# the corruption counted by the number of lessons or by the size of the weight shift. The text, the length and
# the place of the gap are the same in both arms: thirty lessons of the foreign distant
# line Negate after ten lessons of the line Magnitude. Only
# the learning rate on these thirty lessons differs: the rate of this thread against a hundredth
# of it. The number of updates is the same, the movement of the weights differs by about
# a hundred times. The arm at the thread's rate repeats the long arm of experiment 126
# bit for bit and serves as a built-in check of the instrument.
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
