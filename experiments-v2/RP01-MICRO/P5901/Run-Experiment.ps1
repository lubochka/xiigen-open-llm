# The launcher of the experiment "is a new lesson visible after the memory is reloaded" (experiment number 59, subcase 59.1).
#
# The order, in human words:
#   1. It puts the lock of the attempt, so that a second launch does not overlap the first one.
#   2. It carries the assigned sets into the results folder: the panel of 24 cases and its reference.
#   3. It builds the host in Release mode, writes the build log and checks the exit code.
#   4. It launches the host EXACTLY once and saves its exit code.
#   5. Already after the raw answers are written, it counts the right answers by the reference.
#   6. It writes the summary of the measurements and the state of the attempt.
#
# The reference is opened only at step 5, when the machine's answers already lie on disk.

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$Host0    = $PSScriptRoot
$Results  = Join-Path $Host0 'results\attempt-0001'
$Repo     = 'C:\Projects\llm_mvp_core'
$P125     = Join-Path $Repo 'docs\plans\replanning-possible-diffs\experimets\results\2026-10-18\P125-enru-memory-01'

$ExpectedPanelSha = '0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880'
$ExpectedGoldSha  = 'cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614'

New-Item -ItemType Directory -Force -Path $Results | Out-Null

# ── Step 1. The lock of the attempt before the first call to the machine ─────────────
$claim = Join-Path $Results 'attempt.claim'
try {
    $stream = [System.IO.File]::Open($claim, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $writer = New-Object System.IO.StreamWriter($stream)
    $writer.WriteLine("Опыт 59, подслучай 59.1; попытка 0001")
    $writer.WriteLine("Начало: $(Get-Date -Format o)")
    $writer.WriteLine("Процесс: $PID")
    $writer.Flush(); $writer.Dispose(); $stream.Dispose()
} catch {
    Write-Error "Попытка уже занята (файл замка существует): $claim. Повторный запуск не выполняется."
    exit 3
}

# ── Step 2. Carrying the assigned sets into its own folder ───────────────────────────
function Assert-Sha([string]$Path, [string]$Expected, [string]$Human) {
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLower()
    if ($actual -ne $Expected) { throw "$Human : контрольная сумма разошлась. Ожидалось $Expected, получено $actual" }
    return $actual
}

$srcPanel = Join-Path $P125 'eval-inputs.json'
$srcGold  = Join-Path $P125 'panel-gold.json'
Assert-Sha $srcPanel $ExpectedPanelSha 'панель из 24 случаев' | Out-Null
Assert-Sha $srcGold  $ExpectedGoldSha  'эталон панели из 24 случаев' | Out-Null
Copy-Item -LiteralPath $srcPanel -Destination (Join-Path $Results 'panel-inputs.json') -Force
Copy-Item -LiteralPath $srcGold  -Destination (Join-Path $Results 'panel-gold.json')   -Force

# The reference for the two new queries. The first is an exact match; the second admits
# the kept polite word "please" as a separate defect, but the action and the object are mandatory.
$newGold = [ordered]@{
    rule   = 'p01 — точное совпадение с эталоном; p02 — обязательны действие и объект, сохранённое please считается отдельным дефектом, а не ошибкой'
    exact  = 'проверь фиолетовую ведомость'
    action = 'провер'
    object = 'ведомост'
}
$newGold | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Results 'new-exam-gold.json') -Encoding utf8NoBOM

# ── Step 3. Building the host ────────────────────────────────────────────────────────
$buildLog = Join-Path $Results 'build.log'
$proj = Join-Path $Host0 'Experiment.csproj'
& dotnet build $proj -c Release --nologo *>&1 | Tee-Object -FilePath $buildLog | Out-Null
$buildExit = $LASTEXITCODE
if ($buildExit -ne 0) {
    [ordered]@{ stage='build'; exitCode=$buildExit; utc=(Get-Date).ToUniversalTime().ToString('o'); note='Сборка хоста не удалась; машина не запускалась' } |
        ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Results 'status.json') -Encoding utf8NoBOM
    Write-Error "Сборка хоста завершилась с кодом $buildExit. Подробности: $buildLog"
    exit $buildExit
}

# ── Step 4. One launch of the host ───────────────────────────────────────────────────
$exe = Join-Path $Host0 'bin\Release\net9.0\P5901Experiment.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "Собранный хост не найден: $exe" }
$runLog = Join-Path $Results 'run.log'
$errLog = Join-Path $Results 'stderr.log'
$started = Get-Date
$proc = Start-Process -FilePath $exe -ArgumentList @($Results) -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $runLog -RedirectStandardError $errLog
$runExit = $proc.ExitCode
$finished = Get-Date

[ordered]@{
    stage      = 'run'
    exe        = $exe
    arguments  = $Results
    exitCode   = $runExit
    startedUtc = $started.ToUniversalTime().ToString('o')
    endedUtc   = $finished.ToUniversalTime().ToString('o')
    wallMs     = [math]::Round(($finished - $started).TotalMilliseconds, 1)
    buildExit  = $buildExit
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Results 'run-receipt.json') -Encoding utf8NoBOM

if ($runExit -ne 0) {
    [ordered]@{ stage='run'; exitCode=$runExit; utc=(Get-Date).ToUniversalTime().ToString('o'); note='Хост завершился с ошибкой; подсчёт не выполнялся' } |
        ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Results 'status.json') -Encoding utf8NoBOM
    Write-Error "Хост завершился с кодом $runExit. Подробности: $runLog / $errLog"
    exit $runExit
}

# ── Step 5. Counting by the reference, already after the raw answers are written ─────
$raw  = Get-Content -LiteralPath (Join-Path $Results 'raw-outputs.json') -Raw -Encoding utf8 | ConvertFrom-Json
$gold = Get-Content -LiteralPath (Join-Path $Results 'panel-gold.json')  -Raw -Encoding utf8 | ConvertFrom-Json

function Normalize([string]$s) {
    if ([string]::IsNullOrEmpty($s)) { return '' }
    $t = $s.ToLowerInvariant().Replace([char]0x451, [char]0x435)
    $t = $t -replace '^[\s\.,!\?;:«»"'']+', ''
    $t = $t -replace '[\s\.,!\?;:«»"'']+$', ''
    $t = $t -replace '\s+', ' '
    return $t.Trim()
}

$goldById = @{}
foreach ($g in $gold.cases) { $goldById[$g.id] = $g }
$newExact  = $newGold.exact
$newAction = $newGold.action
$newObject = $newGold.object

$scored = foreach ($r in $raw) {
    $text      = Normalize $r.actual
    $adapter   = if ($null -eq $r.adapterId) { '' } else { [string]$r.adapterId }
    $answered  = [bool]($r.success -and $r.verdict -eq 'TRANSLATED' -and $text -ne '' -and -not ($adapter -match '^(bootstrap-)|-fallback$'))
    $negative  = [bool]($text -match '(^|\s)не(\s|$)')
    $question  = [bool](([string]$r.actual) -match '\?|(^|\s)ли(\s|$)')

    if ($r.Bucket -eq 'new_exact' -or $r.Bucket -eq 'new_please') {
        $action = [bool]($text -match $newAction)
        $object = [bool]($text -match $newObject)
        $exactHit = ($text -eq (Normalize $newExact))
        $preservedPlease = [bool](([string]$r.actual) -match '(?i)please')
        if ($r.Bucket -eq 'new_exact') {
            $correct = [bool]($answered -and $exactHit -and $action -and $object -and -not $negative -and -not $question)
        } else {
            $correct = [bool]($answered -and $action -and $object -and -not $negative -and -not $question)
        }
        [pscustomobject]@{
            phase=$r.phase; id=$r.Id; bucket=$r.Bucket; source=$r.Source; actual=$r.actual; adapterId=$adapter
            verdict=$r.verdict; answered=$answered; correct=$correct; matchesExactGold=$exactHit
            actionPresent=$action; objectPresent=$object; preservedPlease=$preservedPlease
            listedMeaning=$exactHit; acceptedWrong=[bool]($answered -and -not $correct); elapsedMs=$r.elapsedMs
        }
    } else {
        $g = $goldById[$r.Id]
        $action  = [bool]($text -match $g.action)
        $object  = [bool]($text -match $g.object)
        $polarity = if ($g.mode -eq 'negative') { $negative } else { -not $negative }
        $quantity = if ($g.mode -eq 'quantity') { [bool]($text -match $g.quantity) } else { $true }
        $second   = if ($g.mode -eq 'two_objects') { [bool]($text -match $g.secondObject) } else { $true }
        $qMode    = if ($g.mode -eq 'question') { $question } else { -not $question }
        $listed   = ($g.accepted | ForEach-Object { Normalize $_ }) -contains $text
        $correct  = [bool]($answered -and $listed -and $action -and $object -and $polarity -and $quantity -and $second -and $qMode)
        [pscustomobject]@{
            phase=$r.phase; id=$r.Id; bucket=$r.Bucket; source=$r.Source; actual=$r.actual; adapterId=$adapter
            verdict=$r.verdict; answered=$answered; correct=$correct; matchesExactGold=$listed
            actionPresent=$action; objectPresent=$object; preservedPlease=$false
            listedMeaning=$listed; acceptedWrong=[bool]($answered -and -not $correct); elapsedMs=$r.elapsedMs
        }
    }
}

$scored | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $Results 'scores.json') -Encoding utf8NoBOM

# A summary over three columns and three axes.
$phases = @('A','B_before_lesson','B_after_lesson','B_cold')
$summary = foreach ($p in $phases) {
    $rows = @($scored | Where-Object { $_.phase -eq $p })
    if ($rows.Count -eq 0) { continue }
    $old = @($rows | Where-Object { $_.bucket -notin @('new_exact','new_please') })
    $pe  = @($rows | Where-Object { $_.bucket -eq 'new_exact' })
    $pp  = @($rows | Where-Object { $_.bucket -eq 'new_please' })
    [ordered]@{
        phase            = $p
        oldPanelTotal    = $old.Count
        oldPanelCorrect  = @($old | Where-Object { $_.correct }).Count
        oldPanelAnswered = @($old | Where-Object { $_.answered }).Count
        oldPanelAcceptedWrong = @($old | Where-Object { $_.acceptedWrong }).Count
        newExactCorrect  = if ($pe.Count) { [bool]$pe[0].correct } else { $null }
        newExactActual   = if ($pe.Count) { $pe[0].actual } else { $null }
        newExactAdapter  = if ($pe.Count) { $pe[0].adapterId } else { $null }
        newPleaseCorrect = if ($pp.Count) { [bool]$pp[0].correct } else { $null }
        newPleaseActual  = if ($pp.Count) { $pp[0].actual } else { $null }
        newPleaseAdapter = if ($pp.Count) { $pp[0].adapterId } else { $null }
        newPleasePreservedPlease = if ($pp.Count) { [bool]$pp[0].preservedPlease } else { $null }
        totalQueryMs     = [math]::Round((($rows | Measure-Object -Property elapsedMs -Sum).Sum), 2)
    }
}

# What is acquired and what is lost on the old panel relative to control branch A.
$baseOld = @{}
foreach ($r in @($scored | Where-Object { $_.phase -eq 'A' -and $_.bucket -notin @('new_exact','new_please') })) { $baseOld[$r.id] = $r.correct }
$deltas = foreach ($p in @('B_after_lesson','B_cold')) {
    $rows = @($scored | Where-Object { $_.phase -eq $p -and $_.bucket -notin @('new_exact','new_please') })
    if ($rows.Count -eq 0) { continue }
    [ordered]@{
        phase   = $p
        gained  = @($rows | Where-Object {      $_.correct -and -not $baseOld[$_.id] } | ForEach-Object { $_.id })
        lost    = @($rows | Where-Object { -not $_.correct -and      $baseOld[$_.id] } | ForEach-Object { $_.id })
        changedText = @($rows | Where-Object { $a = $_; ($scored | Where-Object { $_.phase -eq 'A' -and $_.id -eq $a.id }).actual -ne $a.actual } | ForEach-Object { $_.id })
    }
}

$arms = Get-Content -LiteralPath (Join-Path $Results 'arms.json') -Raw -Encoding utf8 | ConvertFrom-Json
$comp = Get-Content -LiteralPath (Join-Path $Results 'completion.json') -Raw -Encoding utf8 | ConvertFrom-Json
$cost = Get-Content -LiteralPath (Join-Path $Results 'cost.json') -Raw -Encoding utf8 | ConvertFrom-Json

[ordered]@{
    experiment = 'Видимость нового урока после перезагрузки памяти (номер опыта 59, подслучай 59.1)'
    axes       = 'Три оси считаются раздельно: 24 старых случая; новый точный запрос; новый запрос с вежливым словом'
    summary    = $summary
    deltasVsControlArmA = $deltas
    budget     = $arms.budget
    importFidelity = $arms.importFidelity
    coldFidelity   = $arms.coldFidelity
    pinnedStateUnchanged = $comp.pinnedStateUnchanged
    cost       = $cost
    exitCodes  = [ordered]@{ build = $buildExit; run = $runExit }
} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $Results 'metrics.json') -Encoding utf8NoBOM

[ordered]@{
    stage='complete'; buildExit=$buildExit; runExit=$runExit
    utc=(Get-Date).ToUniversalTime().ToString('o')
    note='Хост выполнен один раз; подсчёт по эталону выполнен после записи сырых ответов'
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $Results 'status.json') -Encoding utf8NoBOM

$summary | ForEach-Object { $_ | ConvertTo-Json -Depth 4 -Compress } | Write-Output
exit 0
