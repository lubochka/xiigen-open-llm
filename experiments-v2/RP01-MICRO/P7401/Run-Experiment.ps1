# The script of one sequential launch of experiment P74-PRIMARY-01, subcase P74.1.
# The order: an exclusive claim -> a Release build with a log -> one run ->
# saving the return codes. A second process is not launched, the script does not duplicate
# an occupied attempt.

$ErrorActionPreference = 'Stop'

$hostDir    = Split-Path -Parent $MyInvocation.MyCommand.Path
$resultsDir = Join-Path $hostDir 'results\attempt-0001'
$claimPath  = Join-Path $resultsDir 'claim.json'

New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null

# ── the exclusive claim BEFORE the first model call ──────────────────────────
if (Test-Path -LiteralPath $claimPath) {
    Write-Host "ЗАЯВКА УЖЕ СУЩЕСТВУЕТ: $claimPath"
    Write-Host 'Попытка занята или завершена. Сначала прочитать её показания; повторный запуск этим сценарием не выполняется.'
    Get-Content -LiteralPath $claimPath -Raw | Write-Host
    exit 3
}

$claimStream = $null
try {
    # CreateNew: if the file appeared between the check and the creation, the claim is not issued.
    $claimStream = [System.IO.File]::Open($claimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    $claim = [ordered]@{
        run_id        = 'P74-PRIMARY-01/P74.1/attempt-0001'
        host          = $hostDir
        results       = $resultsDir
        owner_pid     = $PID
        started_utc   = (Get-Date).ToUniversalTime().ToString('o')
        machine       = $env:COMPUTERNAME
        command       = 'pwsh -NoProfile -File Run-Experiment.ps1'
    } | ConvertTo-Json -Depth 5
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($claim)
    $claimStream.Write($bytes, 0, $bytes.Length)
}
finally {
    if ($null -ne $claimStream) { $claimStream.Dispose() }
}

Write-Host "ЗАЯВКА СОЗДАНА: $claimPath (процесс $PID)"

# ── the Release build ────────────────────────────────────────────────────────
$csproj    = Join-Path $hostDir 'Experiment.csproj'
$buildLog  = Join-Path $resultsDir 'build.log'
$buildCode = Join-Path $resultsDir 'build-exitcode.txt'

Write-Host 'СБОРКА: dotnet build -c Release'
& dotnet build $csproj -c Release --nologo *>&1 | Tee-Object -FilePath $buildLog
$buildExit = $LASTEXITCODE
Set-Content -LiteralPath $buildCode -Value $buildExit -Encoding utf8

if ($buildExit -ne 0) {
    Write-Host "СБОРКА НЕ УДАЛАСЬ, код $buildExit. Журнал: $buildLog"
    $status = [ordered]@{
        run_id           = 'P74-PRIMARY-01/P74.1/attempt-0001'
        execution_status = 'FAILED'
        stage            = 'build'
        build_exit_code  = $buildExit
        build_log        = $buildLog
        finished_utc     = (Get-Date).ToUniversalTime().ToString('o')
    } | ConvertTo-Json -Depth 5
    Set-Content -LiteralPath (Join-Path $resultsDir 'status.json') -Value $status -Encoding utf8
    exit $buildExit
}

# ── one sequential run ───────────────────────────────────────────────────────
$dll     = Join-Path $hostDir 'bin\Release\net9.0\P7401.dll'
$runLog  = Join-Path $resultsDir 'run.log'
$runCode = Join-Path $resultsDir 'run-exitcode.txt'

if (-not (Test-Path -LiteralPath $dll)) {
    Write-Host "СБОРКА НЕ ДАЛА ФАЙЛА: $dll"
    Set-Content -LiteralPath $runCode -Value 127 -Encoding utf8
    exit 127
}

Write-Host "ПРОГОН: dotnet $dll --out $resultsDir"
& dotnet $dll --out $resultsDir *>&1 | Tee-Object -FilePath $runLog
$runExit = $LASTEXITCODE
Set-Content -LiteralPath $runCode -Value $runExit -Encoding utf8

Write-Host "ПРОГОН ЗАВЕРШЁН, код возврата $runExit. Показания: $resultsDir"
exit $runExit
