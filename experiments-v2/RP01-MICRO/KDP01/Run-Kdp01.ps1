# The only external entry of experiment KNN-DOMAIN-PRINCIPLES-01.
# We check an additional constructor of the trainable model: it receives an already
# trained state and an array of domain functions that score a candidate. The answer
# is still taken from the trained memory; a function only changes the order of the candidates
# already found. Five profiles, 21 arms, eight exam
# queries each on two states of the memory.
# The results directory is always new: an occupied one is not overwritten.
param(
    [string]$Experiment = 'KNN-DOMAIN-PRINCIPLES-01',
    [string]$Attempt = '01'
)

$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$p/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
"start $Experiment attempt $Attempt" | Out-File -FilePath $log -Encoding utf8

$R = "$p/results/attempt-$Attempt"
if (Test-Path -LiteralPath $R) { Say "RESULT_ROOT_OCCUPIED $R"; throw "RESULT_ROOT_OCCUPIED" }
New-Item -ItemType Directory -Force -Path $R | Out-Null
Say "result root = $R"

Say 'build'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build "$p/Kdp01.csproj" -c Release -nologo `
    > "$p/build.log" 2>&1
if ($LASTEXITCODE -ne 0) { Say "BUILD_FAILED $LASTEXITCODE"; throw "BUILD_FAILED" }
Say 'build ok'

Say 'run'
& "$p/bin/Release/net9.0/Kdp01Probe.exe" $R > "$p/run.log" 2>&1
$code = $LASTEXITCODE
Say "run exit = $code"
if ($code -ne 0) { throw "RUN_FAILED $code" }
Say 'done'
