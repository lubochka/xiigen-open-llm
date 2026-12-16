# Launching the experiment "did the feedback become a lesson or only a status"
# (experiment number 58, subcase 58.1), attempt 01.
#
# The order: a check of the pinned reference -> a check of an already ready terminal result ->
# an exclusive claim -> a build of its own host in Release -> one sequential run ->
# the terminal exit code.
#
# The product code, the product tests and other people's experiment folders are not touched.
# The build of the host pulls in the product project by a reference only to read its types.

$ErrorActionPreference = 'Stop'
$H   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5801'
$R   = "$H/results/attempt-0001"
$RUN = 'C:/Projects/llm_mvp_core/experiments-v2/_runners/P58-FEEDBACK-LEARNING-attempt-0001'
$BUILD_BUDGET_S = 600
$RUN_BUDGET_S   = 900
$TOTAL_BUDGET_S = 1800

New-Item -ItemType Directory -Force -Path $R   | Out-Null
New-Item -ItemType Directory -Force -Path $RUN | Out-Null
$total = [System.Diagnostics.Stopwatch]::StartNew()

# 1. The reference must exist BEFORE the run: the host does not create it.
if (-not (Test-Path -LiteralPath "$R/before.json")) {
    Write-Host "Эталон $R/before.json отсутствует. Он закрепляется до прогона; запуск запрещён."
    exit 2
}

# 2. A terminal result of the run already exists -> we do not launch again.
foreach ($receipt in @("$R/completion.json", "$R/failure.json")) {
    if (Test-Path -LiteralPath $receipt) {
        Write-Host "Терминальный результат уже существует: $receipt. Повторный запуск не выполняется."
        exit 0
    }
}

# 3. The exclusive claim: it is created only if it does not exist yet.
$claimPath = "$R/claim.json"
try {
    $claim = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $bytes = [System.Text.Encoding]::UTF8.GetBytes((@{
        experiment = 'P58.1'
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
$runLog   = "$RUN/run-attempt-01.log"
$exitCode = 1

try {
    # 4. Building its own host in Release.
    #    A failure of the build is not yet a terminal failure of the experiment: the receipt is written
    #    as a separate file, so that a repair and a repeated launch stay possible.
    $buildTimer = [System.Diagnostics.Stopwatch]::StartNew()
    & dotnet build "$H/Experiment.csproj" -c Release --nologo 2>&1 | Tee-Object -FilePath $buildLog
    $buildExit = $LASTEXITCODE
    $buildTimer.Stop()
    if ($buildExit -ne 0) {
        @{
            stage    = 'build'
            exitCode = $buildExit
            seconds  = [math]::Round($buildTimer.Elapsed.TotalSeconds, 2)
            log      = $buildLog
        } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$R/build-failure.json" -Encoding utf8
        Write-Host "Сборка не удалась, код выхода $buildExit. Смотри $buildLog"
        exit $buildExit
    }
    Write-Host ("Сборка завершена за {0:N1} с (предел {1} с)." -f $buildTimer.Elapsed.TotalSeconds, $BUILD_BUDGET_S)
    if (Test-Path -LiteralPath "$R/build-failure.json") { Remove-Item -LiteralPath "$R/build-failure.json" -Force }

    # 5. One sequential run of the host.
    $runTimer = [System.Diagnostics.Stopwatch]::StartNew()
    & dotnet "$H/bin/Release/net9.0/P5801Experiment.dll" $R 2>&1 | Tee-Object -FilePath $runLog
    $exitCode = $LASTEXITCODE
    $runTimer.Stop()
    Write-Host ("Прогон завершён за {0:N1} с, код выхода {1} (предел {2} с)." -f $runTimer.Elapsed.TotalSeconds, $exitCode, $RUN_BUDGET_S)

    # 6. The budget and the terminal receipt.
    $total.Stop()
    $receipt = @{
        buildSeconds       = [math]::Round($buildTimer.Elapsed.TotalSeconds, 2)
        buildBudgetSeconds = $BUILD_BUDGET_S
        buildWithinBudget  = ($buildTimer.Elapsed.TotalSeconds -le $BUILD_BUDGET_S)
        runSeconds         = [math]::Round($runTimer.Elapsed.TotalSeconds, 2)
        runBudgetSeconds   = $RUN_BUDGET_S
        runWithinBudget    = ($runTimer.Elapsed.TotalSeconds -le $RUN_BUDGET_S)
        totalSeconds       = [math]::Round($total.Elapsed.TotalSeconds, 2)
        totalBudgetSeconds = $TOTAL_BUDGET_S
        totalWithinBudget  = ($total.Elapsed.TotalSeconds -le $TOTAL_BUDGET_S)
        hostExitCode       = $exitCode
        buildLog           = $buildLog
        runLog             = $runLog
    }
    $receipt | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$R/run-receipt.json" -Encoding utf8

    if ($exitCode -eq 0) {
        @{
            stage       = 'run'
            exitCode    = 0
            finishedUtc = (Get-Date).ToUniversalTime().ToString('o')
        } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$R/completion.json" -Encoding utf8
    } else {
        @{
            stage    = 'run'
            exitCode = $exitCode
            log      = $runLog
        } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$R/failure.json" -Encoding utf8
    }
}
finally {
    if (Test-Path -LiteralPath $claimPath) { Remove-Item -LiteralPath $claimPath -Force }
}

exit $exitCode
