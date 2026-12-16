#requires -Version 7
<#
The launch script of the remainder of the first audit correction for the hundred and fourth experiment.

WHAT IT DOES, IN SIMPLE WORDS. It builds the experiment owner, checks that
an unknown command line key is now rejected BEFORE training, and runs
a repeated analysis of the negative controls from the already saved materials of the first
attempt. There is no training here: not a single call to the trainable memory, not a single
new lesson. Therefore the cost of the run is only the build and reading files.

What it does NOT do. It does not repeat the hundred and fourth experiment, does not touch the accepted
bytes of the first attempt and writes nothing outside its own results
directory.

The order is strictly by the execution contract of the experiments: first the exclusive attempt
receipt, then a release-mode build with the build log saved, then
the checks of refusing an unknown key, then exactly one repeated analysis, then
returning its exit code. The exit code of every step is checked immediately, and on
a non-zero one the work stops.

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
$R = Join-Path $H 'results/s02-repair-0001'
$Saved = Join-Path $H 'results/attempt-0001'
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

# Step 1. The exclusive attempt receipt. We do not duplicate an occupied attempt.
$claim = Join-Path $R 'entry.claim'
try {
    $stream = [System.IO.File]::Open($claim, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $bytes = $utf8.GetBytes("P104 остаток первого исправления аудита: три ложных допуска оценщика, отказ на неизвестный ключ, два отпечатка`nначато: $(Get-Date -Format o)`nпроцесс: $PID`nхозяин: $H`nисточник сохранённых материалов: $Saved`nрезультаты: $R`nобучение: запрещено, план 0 обучений`n")
    $stream.Write($bytes, 0, $bytes.Length)
    $stream.Dispose()
    Write-Output "расписка попытки создана: $claim"
}
catch [System.IO.IOException] {
    Write-Output "ОТКАЗ: расписка попытки уже существует, попытка занята: $claim"
    Write-Output "существующую попытку сначала читают, а не переиздают"
    exit 4
}

# The saved materials of the first attempt must be in place: the repeated analysis
# works only from them and changes nothing in them.
if (-not (Test-Path $Saved)) {
    Write-Output "ОТКАЗ: каталог сохранённой попытки не найден: $Saved"
    exit 6
}

# Step 2. A release-mode build with the build log saved.
$swBuild = [System.Diagnostics.Stopwatch]::StartNew()
$proj = Join-Path $H 'Experiment.csproj'
$buildOut = & dotnet build $proj -c Release --nologo 2>&1 | Out-String
$buildCode = $LASTEXITCODE
$swBuild.Stop()
Write-Text (Join-Path $R 'build.log') $buildOut
Write-Output "сборка: код выхода $buildCode, время $([int]$swBuild.Elapsed.TotalSeconds) с, предел 600 с"

# The exit code of the build is checked IMMEDIATELY: there can be not a single step after an unsuccessful
# build.
if ($buildCode -ne 0) {
    Write-Text (Join-Path $R 'status.json') ('{"опыт":"P104-S02-REPAIR","execution_status":"FAILED","этап":"сборка","код_выхода":' + $buildCode + '}')
    Write-Output "ОТКАЗ: сборка не прошла, дальше ничего не выполняется"
    exit $buildCode
}

$dll = Join-Path $H 'bin/Release/net9.0/P10401Host.dll'
if (-not (Test-Path $dll)) {
    Write-Output "ОТКАЗ: собранная сборка не найдена: $dll"
    exit 5
}

# Step 3. The check of refusing an unknown key. This is exactly the observation that
# an accidental training can no longer begin: the owner must refuse with code 2 and
# create not a single directory. A directory named after the key is checked separately.
$refusalCases = @(
    @{ id = 'неизвестный-ключ-nologo'; argv = @('--nologo');            ожидался_код = 2 },
    @{ id = 'неизвестный-ключ-чужой';  argv = @('--replayy', 'a', 'b'); ожидался_код = 2 },
    @{ id = 'неполный-replay';         argv = @('--replay');            ожидался_код = 2 }
)

$refusalResults = @()
$allRefused = $true
foreach ($case in $refusalCases) {
    $logPath = Join-Path $R ("refusal-" + $case.id + ".log")
    $out = & dotnet $dll @($case.argv) 2>&1 | Out-String
    $code = $LASTEXITCODE
    Write-Text $logPath $out

    # A directory named after the key must appear neither in the owner nor in the current
    # directory: this is exactly how the former accidental run created its directory.
    $strayInHost = Test-Path (Join-Path $H $case.argv[0])
    $strayHere = Test-Path (Join-Path (Get-Location) $case.argv[0])
    $matched = ($code -eq $case.ожидался_код) -and (-not $strayInHost) -and (-not $strayHere)
    if (-not $matched) { $allRefused = $false }

    $refusalResults += [ordered]@{
        проверка              = $case.id
        аргументы             = ($case.argv -join ' ')
        ожидался_код_выхода   = $case.ожидался_код
        фактический_код       = $code
        каталог_ключа_создан  = ($strayInHost -or $strayHere)
        совпало_с_ожиданием   = $matched
        журнал                = ("refusal-" + $case.id + ".log")
    }
    Write-Output ("отказ на «" + ($case.argv -join ' ') + "»: код $code, ожидался " + $case.ожидался_код + ", каталог ключа создан: " + ($strayInHost -or $strayHere))
}

Write-Text (Join-Path $R 'unknown-key-refusal.json') (([ordered]@{
    зачем = 'наблюдение того, что неизвестный ключ командной строки отвергается до входа в обучающий путь'
    смысл = 'прежде любой первый аргумент становился каталогом результатов и уходил в полный прогон с обучением; теперь похожий на ключ аргумент отвергается до создания каталога и до первого обращения к обучаемой памяти'
    обучений_в_этих_проверках = 0
    все_проверки_совпали_с_ожиданием = $allRefused
    проверки = $refusalResults
} | ConvertTo-Json -Depth 8))

if (-not $allRefused) {
    Write-Output 'ОТКАЗ: отказ на неизвестный ключ наблюдается не так, как назначено'
    exit 7
}

# Step 4. Exactly one repeated analysis from the saved materials of the first attempt.
$swRun = [System.Diagnostics.Stopwatch]::StartNew()
$runOut = & dotnet $dll --replay $Saved $R 2>&1 | Out-String
$runCode = $LASTEXITCODE
$swRun.Stop()
Write-Text (Join-Path $R 'replay-stdout.log') $runOut
Write-Output $runOut
Write-Output "повторный разбор: код выхода $runCode, время $([int]$swRun.Elapsed.TotalSeconds) с, предел 900 с"

# Step 5. The receipt is closed with the actual outcome, and the owner's code is returned.
Write-Text (Join-Path $R 'exit.json') (([ordered]@{
    опыт                      = 'P104-S02-REPAIR'
    процесс                   = $PID
    код_выхода_сборки         = $buildCode
    код_выхода_повторного_разбора = $runCode
    отказ_на_неизвестный_ключ_наблюдён = $allRefused
    секунд_сборка             = [int]$swBuild.Elapsed.TotalSeconds
    секунд_повторный_разбор   = [int]$swRun.Elapsed.TotalSeconds
    обучений                  = 0
    обращений_к_обучаемой_памяти = 0
    предел_сборка_с           = 600
    предел_запуск_с           = 900
} | ConvertTo-Json -Depth 6))

exit $runCode
