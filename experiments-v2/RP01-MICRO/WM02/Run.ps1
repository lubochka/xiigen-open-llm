# The only external entry of the balanced setup of experiment 14.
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
& dotnet restore "$p/host/WikiMarginBalanced.csproj" --configfile "$p/host/NuGet.Config" *> "$p/restore.log"
if ($LASTEXITCODE -ne 0) { Say 'RESTORE_BLOCKED'; throw 'WM02 restore failed; no run.' }
& dotnet build "$p/host/WikiMarginBalanced.csproj" -c Release --no-restore -nologo *> "$p/build.log"
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'WM02 build failed; no run.' }
Say 'build ok'

# The results directory is created only after a successful build.
New-Item -ItemType Directory -Path $R | Out-Null

$exe = "$p/host/bin/Release/net9.0/WikiMarginBalanced.dll"
foreach ($arm in @('A', 'B')) {
    Say "arm $arm"
    & dotnet $exe --arm $arm --output "$R/$arm" *> "$R/$arm-process.log"
    if ($LASTEXITCODE -ne 0) { Say "ARM_${arm}_FAILED exit=$LASTEXITCODE"; throw "WM02 arm $arm failed; preserve evidence." }
    Say "arm $arm done"
}

Say 'compare'
& python "$p/compare.py" "$R/A/report.json" "$R/B/report.json" "$R/comparison.json" *> "$R/compare.log"
if ($LASTEXITCODE -ne 0) { Say "COMPARE_FAILED exit=$LASTEXITCODE"; throw 'WM02 compare failed; preserve evidence.' }
Say 'WM02_DONE'
