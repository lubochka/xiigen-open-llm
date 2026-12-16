#requires -Version 7
<#
The launch script of the hundred and fourth experiment, the subcase "strict admission before choosing
the best".

The order is strictly by the execution contract of the experiments: first the exclusive attempt
receipt, then a release-mode build with the build log saved, then
EXACTLY ONE launch of the owner, then returning its exit code. The exit code of every
step is checked immediately, and on a non-zero one the work stops.

About the encoding. The output encoding is set by the very first line, BEFORE any write.
If this is not done, a single-byte code page irreversibly turns
Cyrillic into a question mark, and the run log perishes at birth.
#>

# The output encoding comes first of all, before the first write of anything.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
[Console]::InputEncoding  = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding           = [System.Text.UTF8Encoding]::new($false)
$ErrorActionPreference    = 'Stop'

$H = $PSScriptRoot
$R = Join-Path $H 'results/attempt-0002'
$null = New-Item -ItemType Directory -Force -Path $R

$utf8 = [System.Text.UTF8Encoding]::new($false)

# Our own writing of text: without a byte order mark, a single line feed, without
# trailing spaces. In this way the evidence is born fit for publication at once.
function Write-Text([string]$Path, [string]$Text) {
    $normalized = $Text -replace "`r`n", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_ -replace '[ \t]+$', '' }
    $joined = ($lines -join "`n")
    if (-not $joined.EndsWith("`n")) { $joined += "`n" }
    [System.IO.File]::WriteAllText($Path, $joined, $utf8)
}

# Step 1. The exclusive attempt receipt BEFORE the first call to the trainable memory.
# We do not duplicate an occupied or unclear attempt: a repeated launch must fail.
$claim = Join-Path $R 'entry.claim'
try {
    $stream = [System.IO.File]::Open($claim, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $bytes = $utf8.GetBytes("P104-PRIMARY-01 (подслучай жёсткого допуска, профиль последовательности действий потока)`nначато: $(Get-Date -Format o)`nпроцесс: $PID`nхозяин: $H`nрезультаты: $R`n")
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

# The exit code of the build is checked IMMEDIATELY: there can be neither a launch nor anything else after
# an unsuccessful build.
if ($buildCode -ne 0) {
    Write-Text (Join-Path $R 'status.json') ('{"опыт":"P104-PRIMARY-01","execution_status":"FAILED","этап":"сборка","код_выхода":' + $buildCode + '}')
    Write-Output "ОТКАЗ: сборка не прошла, запуск не выполняется"
    exit $buildCode
}

# Step 3. Exactly one launch of the owner. The results directory is passed as the first
# argument: the owner writes nothing outside it.
$dll = Join-Path $H 'bin/Release/net9.0/P10401Host.dll'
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
  "опыт": "P104-PRIMARY-01",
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
