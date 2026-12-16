# Launching experiment 57 (passport P57, subcase P57.1), attempt 1.
# The order: an exclusive claim -> a check of an already ready terminal result ->
# a build of its own Release host -> one sequential run -> a cross comparison
# by the pinned measure score.cjs -> the terminal exit code.
# The product code and the tests are not touched. Other people's folders are not touched.

$ErrorActionPreference = 'Stop'
$H = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5701'
$R = "$H/results/attempt-0001"
$RUN = 'C:/Projects/llm_mvp_core/experiments-v2/_runners/P57-SEMANTIC-MEASUREMENT-attempt-0001'
$P125 = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01'
$BUILD_BUDGET_S = 600
$RUN_BUDGET_S = 1200
$TOTAL_BUDGET_S = 1800

New-Item -ItemType Directory -Force -Path $R | Out-Null
New-Item -ItemType Directory -Force -Path $RUN | Out-Null
$total = [System.Diagnostics.Stopwatch]::StartNew()

# 1. A terminal result already exists -> we do not launch again.
foreach ($receipt in @("$R/completion.json", "$R/failure.json")) {
    if (Test-Path -LiteralPath $receipt) {
        Write-Host "Терминальный результат уже существует: $receipt. Повторный запуск не выполняется."
        exit 0
    }
}

# 2. The exclusive claim: it is created only if it does not exist yet.
$claimPath = "$R/claim.json"
try {
    $claim = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes((@{
        experiment = 'P57.1'
        attempt    = 'attempt-0001'
        pid        = $PID
        startedUtc = (Get-Date).ToUniversalTime().ToString('o')
        host       = $H
        results    = $R
    } | ConvertTo-Json -Depth 5))
    $claim.Write($bytes, 0, $bytes.Length)
    $claim.Dispose()
} catch {
    Write-Host "Заявка уже занята другим запуском: $claimPath. Второй запуск запрещён."
    exit 3
}

$buildLog = "$RUN/build-attempt-01.log"
$runLog = "$RUN/run-attempt-01.log"
$scorerLog = "$RUN/pinned-scorer-attempt-01.log"
$exitCode = 1

try {
    # 3. Building its own host in Release. The product projects are not rebuilt.
    $buildTimer = [System.Diagnostics.Stopwatch]::StartNew()
    & dotnet build "$H/Experiment.csproj" -c Release --nologo 2>&1 | Tee-Object -FilePath $buildLog
    $buildExit = $LASTEXITCODE
    $buildTimer.Stop()
    if ($buildExit -ne 0) {
        @{ stage = 'build'; exitCode = $buildExit; seconds = $buildTimer.Elapsed.TotalSeconds } |
            ConvertTo-Json | Set-Content -LiteralPath "$R/failure.json" -Encoding utf8
        Write-Host "Сборка не удалась, код выхода $buildExit. Смотри $buildLog"
        exit $buildExit
    }
    Write-Host ("Сборка завершена за {0:N1} с (предел {1} с)." -f $buildTimer.Elapsed.TotalSeconds, $BUILD_BUDGET_S)

    # 4. One sequential run: an empty memory -> 24 before -> one training -> 24 after -> two measures.
    $runTimer = [System.Diagnostics.Stopwatch]::StartNew()
    & dotnet "$H/bin/Release/net9.0/P5701Experiment.dll" $R 2>&1 | Tee-Object -FilePath $runLog
    $exitCode = $LASTEXITCODE
    $runTimer.Stop()
    Write-Host ("Прогон завершён за {0:N1} с, код выхода {1} (предел {2} с)." -f $runTimer.Elapsed.TotalSeconds, $exitCode, $RUN_BUDGET_S)

    # 5. A cross comparison: the same pinned measure score.cjs on my new outputs.
    #    A byte-for-byte copy, the historical artifacts are not overwritten.
    $crossOk = $false
    if ($exitCode -eq 0 -and (Test-Path -LiteralPath "$R/pinned-scorer/raw-outputs.json")) {
        Copy-Item -LiteralPath "$P125/score.cjs" -Destination "$R/pinned-scorer/score.cjs" -Force
        Push-Location "$R/pinned-scorer"
        try {
            & node 'score.cjs' 2>&1 | Tee-Object -FilePath $scorerLog | Out-Null
            $scorerExit = $LASTEXITCODE
        } finally { Pop-Location }
        if ($scorerExit -eq 0 -and (Test-Path -LiteralPath "$R/pinned-scorer/scores.json")) {
            $pinned = Get-Content -LiteralPath "$R/pinned-scorer/scores.json" -Raw -Encoding utf8 | ConvertFrom-Json
            $mine = Get-Content -LiteralPath "$R/scorer-verdicts.json" -Raw -Encoding utf8 | ConvertFrom-Json
            $map = @{}
            foreach ($p in $pinned) { $map["$($p.phase)|$($p.id)"] = [bool]$p.correct }
            $agree = 0; $disagree = @()
            foreach ($m in $mine) {
                $key = "$($m.phase)|$($m.id)"
                if ($map.ContainsKey($key) -and $map[$key] -eq [bool]$m.semanticCorrect) { $agree++ }
                else { $disagree += $key }
            }
            $crossOk = ($disagree.Count -eq 0)
            @{
                smysl = 'Сверка моей реализации смысловой мерки с закреплённым score.cjs на тех же новых выходах'
                pinnedScorerFile = "$P125/score.cjs"
                pinnedScorerSha256 = (Get-FileHash -LiteralPath "$P125/score.cjs" -Algorithm SHA256).Hash.ToLower()
                rowsCompared = $mine.Count
                agreements = $agree
                disagreements = $disagree
                identical = $crossOk
            } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$R/pinned-scorer-crosscheck.json" -Encoding utf8
            Write-Host "Сверка с закреплённой меркой: совпало $agree из $($mine.Count)."
        } else {
            Write-Host "Закреплённая мерка не отработала, код выхода $scorerExit. Смотри $scorerLog"
        }
    }

    # 6. The budget and the terminal receipt of the launch.
    $total.Stop()
    @{
        buildSeconds = [math]::Round($buildTimer.Elapsed.TotalSeconds, 2)
        buildBudgetSeconds = $BUILD_BUDGET_S
        buildWithinBudget = ($buildTimer.Elapsed.TotalSeconds -le $BUILD_BUDGET_S)
        runSeconds = [math]::Round($runTimer.Elapsed.TotalSeconds, 2)
        runBudgetSeconds = $RUN_BUDGET_S
        runWithinBudget = ($runTimer.Elapsed.TotalSeconds -le $RUN_BUDGET_S)
        totalSeconds = [math]::Round($total.Elapsed.TotalSeconds, 2)
        totalBudgetSeconds = $TOTAL_BUDGET_S
        totalWithinBudget = ($total.Elapsed.TotalSeconds -le $TOTAL_BUDGET_S)
        hostExitCode = $exitCode
        pinnedScorerCrossCheckIdentical = $crossOk
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$R/run-receipt.json" -Encoding utf8
}
finally {
    if (Test-Path -LiteralPath $claimPath) { Remove-Item -LiteralPath $claimPath -Force }
}

exit $exitCode
