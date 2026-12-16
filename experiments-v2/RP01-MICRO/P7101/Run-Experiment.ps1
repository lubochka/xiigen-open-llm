# Launching experiment 71 ("the model's difficulty on different alphabets of events"),
# passport P71-PRIMARY-01, subcase P71.1, the check profile D08.
#
# One sequential run. The product code does not change. Git is not used.
# The order of the steps is set by the work order: first the exclusive claim, then a check of an already
# ready receipt of this attempt, then a Release build, then one run.
# The limits: the build no longer than 600 s, the run no longer than 1200 s, all together no longer than 1800 s.
# Reaching a limit is an honest partial result; the dose is not raised.

$ErrorActionPreference = 'Continue'
Set-StrictMode -Off

# The directory of the experiment host is the directory of the script itself.
$H = $PSScriptRoot
# The directory of the readings of the assigned attempt.
$R = Join-Path $H 'results\attempt-0001'
# The root of the repository: three levels up from the host.
$Repo = (Resolve-Path (Join-Path $H '..\..\..')).Path
# The card of the passport of this experiment.
$Card = Join-Path $Repo 'docs\plans\replanning-possible-diffs\experimets\cards\P71-perplexity-alphabet.md'
# The native teacher called by a reference from the product project.
$Teacher = Join-Path $Repo '12.SemanticCompiler\Prediction\NgramPredictor.cs'
# The original of the copied labeller, for comparing the copy with the source.
$Origin = Join-Path $Repo '35.ExperimentsV2\Infrastructure\SemanticTokenizerPipeline.cs'

# The directory of the readings must exist before the first write.
New-Item -ItemType Directory -Force -Path $R | Out-Null
# The log of the steps with the return codes.
$journal = @()
# A common stopwatch for the whole experiment, so that the limit "1800 s in total" is visible.
$totalWatch = [System.Diagnostics.Stopwatch]::StartNew()

# Adds a step to the log and prints it in human language.
function Add-Step {
    param([string]$Name, [int]$Code, [string]$Note = '')
    $script:journal += [pscustomobject]@{
        шаг = $Name; код_возврата = $Code; примечание = $Note
        время_utc = (Get-Date).ToUniversalTime().ToString('o')
        секунд_от_начала = [math]::Round($script:totalWatch.Elapsed.TotalSeconds, 3)
    }
    Write-Host ("[шаг] {0} -> код возврата {1} {2}" -f $Name, $Code, $Note)
}

# The fingerprint of the bytes of a file; the absence of a file is recorded in words.
function Get-Sha256 {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return 'ФАЙЛ ОТСУТСТВУЕТ' }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# Writes the log of the steps into the readings.
function Save-Journal {
    param([int]$BuildCode, [int]$RunCode, [string]$CardBefore, [string]$CardAfter)
    $summary = [pscustomobject]@{
        опыт = 'P71-PRIMARY-01 / P71.1 / D08'
        host = $H
        результаты = $R
        снимок_паспорта = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
        карточка_sha256_до = $CardBefore
        карточка_sha256_после = $CardAfter
        карточка_не_менялась = ($CardBefore -eq $CardAfter)
        учитель_sha256 = (Get-Sha256 $Teacher)
        оригинал_разметчика_sha256 = (Get-Sha256 $Origin)
        копия_разметчика_sha256 = (Get-Sha256 (Join-Path $H 'src\SemanticTokenizerPipeline.cs'))
        переходник_пробника_sha256 = (Get-Sha256 (Join-Path $H 'src\ProbeAdapter.cs'))
        программа_sha256 = (Get-Sha256 (Join-Path $H 'Program.cs'))
        код_сборки = $BuildCode
        код_прогона = $RunCode
        всего_секунд = [math]::Round($script:totalWatch.Elapsed.TotalSeconds, 3)
        предел_всего_секунд = 1800
        шаги = $script:journal
    }
    $summary | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $R 'step-journal.json') -NoNewline -Encoding utf8
}

Write-Host '=== P7101: опыт 71 — один фактор, алфавит событий (уровень 2 против уровня 3) ==='

# ---------- Step 1: the fingerprint of the card before the work ----------
$cardBefore = Get-Sha256 $Card
Add-Step 'отпечаток карточки до работы' 0 $cardBefore

# ---------- Step 2: the exclusive claim ----------
# The claim is created first, as the work order prescribed: a second attempt on the same host
# will not begin while the claim file exists.
$claimPath = Join-Path $H 'execution.claim'
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $claimText = "P7101 attempt-0001`nначато_utc=" + (Get-Date).ToUniversalTime().ToString('o') + "`nPID=$PID`n"
    $claimBytes = [System.Text.Encoding]::UTF8.GetBytes($claimText)
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Dispose()
    Add-Step 'исключительная заявка создана' 0 $claimPath
} catch {
    Add-Step 'исключительная заявка' 1 'заявка уже существует — попытка занята, повтор не выполняется'
    Write-Host 'ОСТАНОВ: заявка уже существует. Существующую попытку не дублирую и не перезапускаю.'
    Save-Journal -BuildCode -1 -RunCode -1 -CardBefore $cardBefore -CardAfter $cardBefore
    exit 11
}

# ---------- Step 3: a check of an already ready receipt of this attempt ----------
# The receipt is a state file with a filled execution state.
# If it already exists, we do not reissue a paid attempt.
$receipt = Join-Path $R 'status.json'
if (Test-Path -LiteralPath $receipt) {
    $receiptText = Get-Content -LiteralPath $receipt -Raw
    Add-Step 'готовая расписка этой попытки' 1 'status.json уже существует — результат есть, повтор не выполняется'
    Write-Host 'ОСТАНОВ: расписка этой попытки уже записана. Содержимое:'
    Write-Host $receiptText
    Save-Journal -BuildCode -1 -RunCode -1 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 14
}
Add-Step 'готовой расписки этой попытки нет' 0 'можно собирать и прогонять'

# ---------- Step 4: the Release build, limit 600 s ----------
$buildOut = Join-Path $R 'build.out.txt'
$buildErr = Join-Path $R 'build.err.txt'
$proj = Join-Path $H 'Experiment.csproj'
Write-Host 'Сборка Release...'
$bp = Start-Process -FilePath 'dotnet' `
    -ArgumentList @('build', $proj, '-c', 'Release', '--nologo', '-v', 'minimal') `
    -WorkingDirectory $H -NoNewWindow -PassThru `
    -RedirectStandardOutput $buildOut -RedirectStandardError $buildErr
if (-not $bp.WaitForExit(600000)) {
    try { $bp.Kill($true) } catch { }
    Add-Step 'сборка Release' 124 'ПРЕДЕЛ 600 с достигнут — этап не завершён, доза не повышается'
    Save-Journal -BuildCode 124 -RunCode -1 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 124
}
$buildCode = $bp.ExitCode
Add-Step 'сборка Release' $buildCode
if ($buildCode -ne 0) {
    Write-Host 'ЭТАП НЕ ЗАВЕРШЁН: сборка не прошла. Последние строки вывода сборки:'
    if (Test-Path -LiteralPath $buildOut) { Get-Content -LiteralPath $buildOut | Select-Object -Last 60 | ForEach-Object { Write-Host $_ } }
    if (Test-Path -LiteralPath $buildErr) { Get-Content -LiteralPath $buildErr | Select-Object -Last 60 | ForEach-Object { Write-Host $_ } }
    Save-Journal -BuildCode $buildCode -RunCode -1 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 12
}

# The built program of the experiment must exist.
$dll = Join-Path $H 'bin\Release\net9.0\P7101.dll'
if (-not (Test-Path -LiteralPath $dll)) {
    Add-Step 'поиск собранной сборки' 1 ('не найдено: ' + $dll)
    Save-Journal -BuildCode $buildCode -RunCode -1 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 13
}
Add-Step 'собранная сборка найдена' 0 $dll

# ---------- Step 5: one run, limit 1200 s ----------
$runOut = Join-Path $R 'run.out.txt'
$runErr = Join-Path $R 'run.err.txt'
Write-Host 'Прогон опыта...'
$rp = Start-Process -FilePath 'dotnet' -ArgumentList @($dll, $R) `
    -WorkingDirectory $H -NoNewWindow -PassThru `
    -RedirectStandardOutput $runOut -RedirectStandardError $runErr
if (-not $rp.WaitForExit(1200000)) {
    try { $rp.Kill($true) } catch { }
    Add-Step 'прогон опыта' 124 'ПРЕДЕЛ 1200 с достигнут — этап не завершён, доза не повышается'
    Save-Journal -BuildCode $buildCode -RunCode 124 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 124
}
$runCode = $rp.ExitCode
Add-Step 'прогон опыта' $runCode
if (Test-Path -LiteralPath $runOut) { Get-Content -LiteralPath $runOut | ForEach-Object { Write-Host $_ } }
if ($runCode -ne 0 -and (Test-Path -LiteralPath $runErr)) {
    Write-Host 'Поток ошибок прогона:'
    Get-Content -LiteralPath $runErr | Select-Object -Last 60 | ForEach-Object { Write-Host $_ }
}

# ---------- Step 6: the fingerprint of the card after the work ----------
$cardAfter = Get-Sha256 $Card
$cardSame = ($cardBefore -eq $cardAfter)
Add-Step 'отпечаток карточки после работы' $(if ($cardSame) { 0 } else { 1 }) ($cardAfter + ' совпадает=' + $cardSame)

# ---------- Step 7: the log of the steps ----------
Save-Journal -BuildCode $buildCode -RunCode $runCode -CardBefore $cardBefore -CardAfter $cardAfter

Write-Host '=== Итог шагов ==='
$journal | ForEach-Object { Write-Host ("  {0}: {1} {2}" -f $_.шаг, $_.код_возврата, $_.примечание) }
Write-Host ("Карточка не менялась: " + $cardSame)
Write-Host ("Всего секунд: " + [math]::Round($totalWatch.Elapsed.TotalSeconds, 3) + " из предела 1800")
exit $runCode
