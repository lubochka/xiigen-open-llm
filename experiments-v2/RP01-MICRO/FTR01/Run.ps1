# The only external entry of the repeat of experiment 02: the same saving on a transposed
# frozen matrix, but on a really trained start.
# There is one order: choose a free results directory, build, run arm A,
# run arm B, compare. The directory is always new: an occupied one is not overwritten.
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
dotnet build "$p/Runner.csproj" -c Release -nologo `
    -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$p/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'FTR01 build failed; no run.' }
Say 'build ok'

# The results directory is created only after a successful build: a failed build
# must not spend an attempt number.
New-Item -ItemType Directory -Path $R | Out-Null

$exe = "$p/bin/Release/net9.0/FTR01.dll"

# Arm A: the frozen matrix is transposed anew at every access.
Say 'arm A: no cache'
& dotnet $exe A "$R/A.json" *> "$R/arm-A.log"
if ($LASTEXITCODE -ne 0) { Say "ARM_A_FAILED exit=$LASTEXITCODE"; throw 'FTR01 arm A failed; preserve evidence.' }
Say 'arm A done'

# Arm B: the same matrix is transposed once, after that the ready one is taken.
Say 'arm B: cached transpose'
& dotnet $exe B "$R/B.json" *> "$R/arm-B.log"
if ($LASTEXITCODE -ne 0) { Say "ARM_B_FAILED exit=$LASTEXITCODE"; throw 'FTR01 arm B failed; preserve evidence.' }
Say 'arm B done'

# Comparison: is the start shared, is the course of training the same, what is the separate cost.
Say 'compare'
& python "$p/compare.py" "$R/A.json" "$R/B.json" "$R/verdict.json" *> "$R/compare.log"
if ($LASTEXITCODE -ne 0) { Say "COMPARE_FAILED exit=$LASTEXITCODE"; throw 'FTR01 compare failed; preserve evidence.' }
Say 'FTR01_DONE'
