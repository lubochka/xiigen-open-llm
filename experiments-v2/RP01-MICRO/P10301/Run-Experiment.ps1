#requires -Version 7
<#
The launch script of experiment P103-PRIMARY-01.

The order is strictly by the execution contract: first the exclusive attempt receipt,
then a release-mode build with the build log saved, then EXACTLY ONE
launch of the owner, then returning its exit code.

About the encoding. The output encoding is set by the very first line, BEFORE any write.
If this is not done, a single-byte code page irreversibly turns
Cyrillic into a question mark, and the run log perishes at birth. The log
of the owner is written by the owner itself with its own stream and not by redirecting the console.
#>

# The output encoding comes first of all, before the first write of anything.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
[Console]::InputEncoding  = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding           = [System.Text.UTF8Encoding]::new($false)
$ErrorActionPreference    = 'Stop'

$H = $PSScriptRoot
$R = Join-Path $H 'results/attempt-0001'
$null = New-Item -ItemType Directory -Force -Path $R

$utf8 = [System.Text.UTF8Encoding]::new($false)

# Our own writing of text: without a byte order mark and with a single line feed.
function Write-Text([string]$Path, [string]$Text) {
    $normalized = $Text -replace "`r`n", "`n"
    if (-not $normalized.EndsWith("`n")) { $normalized += "`n" }
    [System.IO.File]::WriteAllText($Path, $normalized, $utf8)
}

# Step 1. The exclusive attempt receipt BEFORE the first call to the model.
# We do not duplicate an occupied or unclear attempt: a repeated launch must fail.
$claim = Join-Path $R 'entry.claim'
try {
    $stream = [System.IO.File]::Open($claim, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $bytes = $utf8.GetBytes("P103-PRIMARY-01`r`nначато: $(Get-Date -Format o)`r`nпроцесс: $PID`r`nхозяин: $H`r`nрезультаты: $R`r`n")
    $stream.Write($bytes, 0, $bytes.Length)
    $stream.Dispose()
    Write-Output "расписка попытки создана: $claim"
}
catch [System.IO.IOException] {
    Write-Output "ОТКАЗ: расписка попытки уже существует, попытка занята: $claim"
    Write-Output "существующую попытку сначала читают, а не переиздают"
    exit 4
}

# Step 2. A release-mode build with the build log saved.
$swBuild = [System.Diagnostics.Stopwatch]::StartNew()
$proj = Join-Path $H 'Experiment.csproj'
$buildOut = & dotnet build $proj -c Release --nologo 2>&1 | Out-String
$buildCode = $LASTEXITCODE
$swBuild.Stop()
Write-Text (Join-Path $R 'build.log') $buildOut
Write-Output "сборка: код выхода $buildCode, время $([int]$swBuild.Elapsed.TotalSeconds) с, предел 600 с"

# The exit code of the build is checked IMMEDIATELY: there can be neither a launch nor anything else
# after an unsuccessful build.
if ($buildCode -ne 0) {
    Write-Text (Join-Path $R 'status.json') ('{"опыт":"P103-PRIMARY-01","execution_status":"FAILED","этап":"сборка","код_выхода":' + $buildCode + '}')
    Write-Output "ОТКАЗ: сборка не прошла, запуск не выполняется"
    exit $buildCode
}

# Step 3. Exactly one launch of the owner. The path to the build is taken from the same project.
$dll = Join-Path $H 'bin/Release/net9.0/P10301Host.dll'
if (-not (Test-Path $dll)) {
    Write-Output "ОТКАЗ: собранная сборка не найдена: $dll"
    exit 5
}

$swRun = [System.Diagnostics.Stopwatch]::StartNew()
$runOut = & dotnet $dll $R 2>&1 | Out-String
$runCode = $LASTEXITCODE
$swRun.Stop()
Write-Text (Join-Path $R 'runtime-stdout.log') $runOut
Write-Output "запуск: код выхода $runCode, время $([int]$swRun.Elapsed.TotalSeconds) с, предел 900 с"

# Step 4. The receipt is closed with the actual outcome, and the owner's code is returned.
Write-Text (Join-Path $R 'exit.json') (@"
{
  "опыт": "P103-PRIMARY-01",
  "процесс": $PID,
  "код_выхода_сборки": $buildCode,
  "код_выхода_запуска": $runCode,
  "секунд_сборка": $([int]$swBuild.Elapsed.TotalSeconds),
  "секунд_запуск": $([int]$swRun.Elapsed.TotalSeconds),
  "предел_сборка_с": 600,
  "предел_запуск_с": 900,
  "предел_всего_с": 1800
}
"@)

exit $runCode
