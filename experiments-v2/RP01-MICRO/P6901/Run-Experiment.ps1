# Launching experiment P69-PRIMARY-01, subcase 69.1.
# One sequential run. The product code does not change. Git is not used for writing.
# The line ends are not normalised in any file.

$ErrorActionPreference = 'Continue'
Set-StrictMode -Off

$H    = $PSScriptRoot
$R    = Join-Path $H 'results\attempt-0001'
$Repo = (Resolve-Path (Join-Path $H '..\..\..')).Path
$Card = Join-Path $Repo 'docs\plans\replanning-possible-diffs\experimets\cards\P69-graphrag-context.md'
$Prod = Join-Path $Repo '05.Embeddings\EmbeddingModel.cs'
$Copy = Join-Path $H 'src\ExperimentalEmbeddingWindowModel.cs'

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

Write-Host '=== P6901: опыт 69.1, обрезка контекста и выученный ответ ==='

# ---------- Step 1: the exclusive claim before the first model call ----------
$claimPath = Join-Path $H 'execution.claim'
try {
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $claimText = "P6901 attempt-0001`nначато_utc=" + (Get-Date).ToUniversalTime().ToString('o') + "`nPID=$PID`n"
    $claimBytes = [System.Text.Encoding]::UTF8.GetBytes($claimText)
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Dispose()
    Add-Step 'исключительная заявка создана' 0 $claimPath
} catch {
    Add-Step 'исключительная заявка' 1 'заявка уже существует — попытка занята, повтор не выполняется'
    Write-Host 'ОСТАНОВ: заявка уже существует. Существующую попытку не дублирую и не перезапускаю.'
    $journal | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $R 'step-journal.json') -NoNewline
    exit 11
}

# ---------- Step 2: the fingerprint of the card before the work ----------
$cardBefore = Get-Sha256 $Card
Add-Step 'отпечаток карточки до работы' 0 $cardBefore

# ---------- Step 3: the reverse substitution, the proof of the only factor ----------
$revOut = Join-Path $R 'обратная-подстановка.txt'
try {
    $copyText = [System.IO.File]::ReadAllText($Copy)
    $prodText = [System.IO.File]::ReadAllText($Prod)

    # 3.1 remove the explanatory blocks of the experiment (including the control counters and the choice of the window)
    $rev = [regex]::Replace($copyText, '(?ms)^// ===EXPERIMENT-NOTE-BEGIN===\r?\n.*?^// ===EXPERIMENT-NOTE-END===\r?\n', '')
    # 3.2 return the window expression to the product form
    $rev = $rev.Replace('SelectWindow(toks)', 'toks.Take(_maxLen).ToList()')
    # 3.3 return the class name and the constructor name
    $rev = $rev.Replace('ExperimentalEmbeddingWindowModel', 'EmbeddingModel')

    $revLines  = $rev      -split '\r?\n'
    $prodLines = $prodText -split '\r?\n'

    $lines = @()
    $lines += 'Обратная подстановка узкой копии и сравнение с продуктовым файлом строка в строку.'
    $lines += ("продуктовый файл: " + $Prod)
    $lines += ("узкая копия:      " + $Copy)
    $lines += ("sha256 продуктового файла: " + (Get-Sha256 $Prod))
    $lines += ("sha256 узкой копии:        " + (Get-Sha256 $Copy))
    $lines += ''
    $lines += 'Что отменено обратной подстановкой: поясняющие блоки опыта, счётчики контроля'
    $lines += 'резервного пути, поле выбора плеча, метод выбора окна, имя класса, имя конструктора.'
    $lines += 'Что НЕ отменялось намеренно: пространство имён и подключение продуктового пространства.'
    $lines += 'Ожидаются только эти названные технические строки.'
    $lines += ''
    $lines += ("строк после подстановки: " + $revLines.Count + "; строк в продукте: " + $prodLines.Count)
    $lines += ''
    $lines += 'РАЗЛИЧИЯ (<= только в продукте, => только после подстановки):'

    $diff = Compare-Object -ReferenceObject $prodLines -DifferenceObject $revLines -SyncWindow 20
    if ($null -eq $diff -or $diff.Count -eq 0) {
        $lines += '  различий нет'
        $diffCount = 0
    } else {
        foreach ($d in $diff) { $lines += ("  " + $d.SideIndicator + " " + $d.InputObject) }
        $diffCount = $diff.Count
    }
    [System.IO.File]::WriteAllLines($revOut, $lines)
    Add-Step 'обратная подстановка выполнена' 0 ("различий: " + $diffCount)
    Get-Content -LiteralPath $revOut | Select-Object -Last 40 | ForEach-Object { Write-Host $_ }
} catch {
    Add-Step 'обратная подстановка' 1 $_.Exception.Message
}

# ---------- Step 4: the Release build ----------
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
    if (Test-Path -LiteralPath $buildOut) { Get-Content -LiteralPath $buildOut | Select-Object -Last 40 | ForEach-Object { Write-Host $_ } }
    if (Test-Path -LiteralPath $buildErr) { Get-Content -LiteralPath $buildErr | Select-Object -Last 40 | ForEach-Object { Write-Host $_ } }
    $journal | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $R 'step-journal.json') -NoNewline
    exit 12
}

# ---------- Step 5: one run ----------
$dll = Join-Path $H 'bin\Release\net9.0\P6901.dll'
if (-not (Test-Path -LiteralPath $dll)) {
    Add-Step 'поиск собранной сборки' 1 ('не найдено: ' + $dll)
    $journal | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $R 'step-journal.json') -NoNewline
    exit 13
}
Add-Step 'собранная сборка найдена' 0 $dll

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
    Get-Content -LiteralPath $runErr | Select-Object -Last 40 | ForEach-Object { Write-Host $_ }
}

# ---------- Step 6: the fingerprint of the card after the work ----------
$cardAfter = Get-Sha256 $Card
$cardSame = ($cardBefore -eq $cardAfter)
Add-Step 'отпечаток карточки после работы' $(if ($cardSame) { 0 } else { 1 }) ($cardAfter + ' совпадает=' + $cardSame)

# ---------- Step 7: the log ----------
$summary = [pscustomobject]@{
    опыт = 'P69-PRIMARY-01 / 69.1'
    host = $H
    результаты = $R
    карточка_sha256_до = $cardBefore
    карточка_sha256_после = $cardAfter
    карточка_не_менялась = $cardSame
    продуктовый_файл_sha256 = (Get-Sha256 $Prod)
    узкая_копия_sha256 = (Get-Sha256 $Copy)
    код_сборки = $buildCode
    код_прогона = $runCode
    шаги = $journal
}
$summary | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $R 'step-journal.json') -NoNewline

Write-Host '=== Итог шагов ==='
$journal | ForEach-Object { Write-Host ("  {0}: {1} {2}" -f $_.шаг, $_.код_возврата, $_.примечание) }
Write-Host ("Карточка не менялась: " + $cardSame)
exit $runCode
