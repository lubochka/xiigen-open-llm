# The only entry of the hundredth experiment "Exactly K candidates at equal weights".
# The order by the execution contract (document 34): an exclusive claim before the first
# call to the model, a check of an already existing final result,
# a release build of the owner with the log saved, one launch, returning its code.
# This script does not touch Git at all.

$ErrorActionPreference = 'Stop'
$host_dir = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10001'
$result   = "$host_dir/results/attempt-0001"
New-Item -ItemType Directory -Force -Path $result | Out-Null
New-Item -ItemType Directory -Force -Path "$result/state" | Out-Null

# An already saved final result is not reissued.
$statusPath = "$result/status.json"
if (Test-Path -LiteralPath $statusPath) {
    $existing = Get-Content -LiteralPath $statusPath -Raw | ConvertFrom-Json
    if ($existing.execution_status -eq 'COMPLETED') {
        Write-Output 'TERMINAL_RECEIPT_EXISTS: попытка уже завершена, повторный запуск не выполняется'
        exit 0
    }
}

# The exclusive claim: it is created before the first call to the model.
$claimPath = "$result/entry.claim"
if (-not (Test-Path -LiteralPath $claimPath)) {
    $claim = [ordered]@{
        experiment  = 'P100-PRIMARY-01'
        queue_row   = 'сотая строка единого указателя'
        host        = $host_dir
        started_utc = (Get-Date).ToUniversalTime().ToString('o')
        process_id  = $PID
        machine     = $env:COMPUTERNAME
    } | ConvertTo-Json
    [System.IO.File]::WriteAllText($claimPath, ($claim -replace "`r`n", "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))
} else {
    Write-Output 'CLAIM_EXISTS: заявка уже создана, продолжается та же попытка'
}

# A release build of the owner with the log saved.
$buildStarted = Get-Date
$buildOut = & dotnet build "$host_dir/Experiment.csproj" -c Release --nologo 2>&1
$buildCode = $LASTEXITCODE
$buildText = ($buildOut | Out-String) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText("$result/build-1.stdout.log", $buildText, (New-Object System.Text.UTF8Encoding($false)))
$buildReceipt = [ordered]@{
    exit_code        = $buildCode
    started_utc      = $buildStarted.ToUniversalTime().ToString('o')
    elapsed_seconds  = ((Get-Date) - $buildStarted).TotalSeconds
    configuration    = 'Release'
} | ConvertTo-Json
[System.IO.File]::WriteAllText("$result/build-1.receipt.json", ($buildReceipt -replace "`r`n", "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))
if ($buildCode -ne 0) {
    Write-Output "BUILD_FAILED: код выхода $buildCode"
    exit 2
}

# One launch of the built owner.
$runStarted = Get-Date
$dll = "$host_dir/bin/Release/net9.0/P10001Experiment.dll"
$runOut = & dotnet $dll 2>&1
$runCode = $LASTEXITCODE
$runText = ($runOut | Out-String) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText("$result/runtime.stdout.log", $runText, (New-Object System.Text.UTF8Encoding($false)))

$exit = [ordered]@{
    exit_code       = $runCode
    started_utc     = $runStarted.ToUniversalTime().ToString('o')
    finished_utc    = (Get-Date).ToUniversalTime().ToString('o')
    elapsed_seconds = ((Get-Date) - $runStarted).TotalSeconds
    entry           = "$host_dir/Run-Experiment.ps1"
    runner_pid      = $PID
} | ConvertTo-Json
[System.IO.File]::WriteAllText("$result/exit.json", ($exit -replace "`r`n", "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))

Write-Output "RUN_EXIT_CODE: $runCode"
exit $runCode
