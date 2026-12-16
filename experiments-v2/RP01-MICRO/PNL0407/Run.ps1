# The only external entry of the diagnostic panel for experiments 04, 05, 06 and 07.
# The panel trains nothing: it only reads states already saved.
# There is one order: choose a free results directory, build, run.
# The panel itself creates the directory and refuses to work if it is already occupied.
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

# Variant A is the unchanged one: the only place where the arms of the experiments differed is
# the training step, and the panel does not call it at all.
Say 'build'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build "$p/Runner.csproj" -c Release -nologo -p:Variant=A 2>&1 |
    Out-File -FilePath "$p/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'PNL0407 build failed; no run.' }
Say 'build ok'

Say "read saved states; progress in $R/progress.log"
& dotnet "$p/bin/A/Release/net9.0/PanelRunner.dll" $R *> "$p/run.log"
$code = $LASTEXITCODE
if ($code -ne 0) { Say "RUN_FAILED exit=$code"; throw 'PNL0407 run failed; preserve evidence.' }
Say 'PNL0407_DONE'
