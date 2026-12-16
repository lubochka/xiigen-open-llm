# Launching experiment P70-PRIMARY-01, subcase P70.1, the check profile D08.
# One sequential run. The product code does not change. Git is not used.
# The exclusive claim is created AFTER a successful build and BEFORE the first model call:
# a failed build does not spend the claim and does not block an honest repeated attempt,
# while a training that took place spends the claim and forbids a repeat.

$ErrorActionPreference = 'Continue'
Set-StrictMode -Off

$H    = $PSScriptRoot
$R    = Join-Path $H 'results\attempt-0001'
$Repo = (Resolve-Path (Join-Path $H '..\..\..')).Path
$Card = Join-Path $Repo 'docs\plans\replanning-possible-diffs\experimets\cards\P70-wikitrace-context.md'
$Conv = Join-Path $Repo '42.ProjectWikiDomain\WikiTraceAggregatorTrainingPipeline.cs'
$Unit = Join-Path $Repo '21.AgentInfrastructure\Logical\KnnLogicalUnit.cs'

New-Item -ItemType Directory -Force -Path $R | Out-Null
$journal = @()

function Add-Step {
    param([string]$Name, [int]$Code, [string]$Note = '')
    $script:journal += [pscustomobject]@{
        шаг = $Name; код_возврата = $Code; примечание = $Note
        время_utc = (Get-Date).ToUniversalTime().ToString('o')
    }
    Write-Host ("[шаг] {0} -> код возврата {1} {2}" -f $Name, $Code, $Note)
}

function Get-Sha256 {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return 'ФАЙЛ ОТСУТСТВУЕТ' }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Save-Journal {
    param([int]$BuildCode, [int]$RunCode, [string]$CardBefore, [string]$CardAfter)
    $summary = [pscustomobject]@{
        опыт = 'P70-PRIMARY-01 / P70.1 / D08'
        host = $H
        результаты = $R
        карточка_sha256_до = $CardBefore
        карточка_sha256_после = $CardAfter
        карточка_не_менялась = ($CardBefore -eq $CardAfter)
        преобразователь_sha256 = (Get-Sha256 $Conv)
        обучаемая_единица_sha256 = (Get-Sha256 $Unit)
        код_сборки = $BuildCode
        код_прогона = $RunCode
        шаги = $script:journal
    }
    $summary | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $R 'step-journal.json') -NoNewline -Encoding utf8
}

Write-Host '=== P7001: опыт P70.1 — исходная трасса против шаблона типа ошибки ==='

# ---------- Step 1: the fingerprint of the card before the work ----------
$cardBefore = Get-Sha256 $Card
Add-Step 'отпечаток карточки до работы' 0 $cardBefore

# ---------- Step 2: the frozen prediction must exist before the run ----------
$pred = Join-Path $R 'замороженное-предсказание.md'
if (Test-Path -LiteralPath $pred) {
    Add-Step 'замороженное предсказание на месте' 0 ((Get-Sha256 $pred))
} else {
    Add-Step 'замороженное предсказание' 1 'ОТСУТСТВУЕТ — прогон остановлен до сборки'
    Write-Host 'ОСТАНОВ: предсказание должно быть записано до первого прогона.'
    Save-Journal -BuildCode -1 -RunCode -1 -CardBefore $cardBefore -CardAfter $cardBefore
    exit 10
}

# ---------- Step 3: the Release build (before the claim: a build failure does not spend the claim) ----------
$buildOut = Join-Path $R 'build.out.txt'
$buildErr = Join-Path $R 'build.err.txt'
$proj = Join-Path $H 'Experiment.csproj'
Write-Host 'Сборка Release...'
$bp = Start-Process -FilePath 'dotnet' `
    -ArgumentList @('build', $proj, '-c', 'Release', '--nologo', '-v', 'minimal') `
    -WorkingDirectory $H -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $buildOut -RedirectStandardError $buildErr
$buildCode = $bp.ExitCode
Add-Step 'сборка Release' $buildCode
if ($buildCode -ne 0) {
    Write-Host 'ЭТАП НЕ ЗАВЕРШЁН: сборка не прошла. Последние строки вывода сборки:'
    if (Test-Path -LiteralPath $buildOut) { Get-Content -LiteralPath $buildOut | Select-Object -Last 60 | ForEach-Object { Write-Host $_ } }
    if (Test-Path -LiteralPath $buildErr) { Get-Content -LiteralPath $buildErr | Select-Object -Last 60 | ForEach-Object { Write-Host $_ } }
    Save-Journal -BuildCode $buildCode -RunCode -1 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 12
}

$dll = Join-Path $H 'bin\Release\net9.0\P7001.dll'
if (-not (Test-Path -LiteralPath $dll)) {
    Add-Step 'поиск собранной сборки' 1 ('не найдено: ' + $dll)
    Save-Journal -BuildCode $buildCode -RunCode -1 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 13
}
Add-Step 'собранная сборка найдена' 0 $dll

# ---------- Step 4: the exclusive claim before the first model call ----------
$claimPath = Join-Path $H 'execution.claim'
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $claimText = "P7001 attempt-0001`nначато_utc=" + (Get-Date).ToUniversalTime().ToString('o') + "`nPID=$PID`n"
    $claimBytes = [System.Text.Encoding]::UTF8.GetBytes($claimText)
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Dispose()
    Add-Step 'исключительная заявка создана' 0 $claimPath
} catch {
    Add-Step 'исключительная заявка' 1 'заявка уже существует — попытка занята, повтор не выполняется'
    Write-Host 'ОСТАНОВ: заявка уже существует. Существующую попытку не дублирую и не перезапускаю.'
    Save-Journal -BuildCode $buildCode -RunCode -1 -CardBefore $cardBefore -CardAfter (Get-Sha256 $Card)
    exit 11
}

# ---------- Step 5: one run ----------
$runOut = Join-Path $R 'run.out.txt'
$runErr = Join-Path $R 'run.err.txt'
Write-Host 'Прогон опыта...'
$rp = Start-Process -FilePath 'dotnet' -ArgumentList @($dll, $R) `
    -WorkingDirectory $H -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $runOut -RedirectStandardError $runErr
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
exit $runCode
