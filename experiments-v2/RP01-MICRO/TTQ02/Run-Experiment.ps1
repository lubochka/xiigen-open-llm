# The only entry of experiment TTQ02.
#
# The order: an exclusive claim -> a check of an already saved terminal
# result -> a build of only its own host in Release -> one launch ->
# waiting for the terminal end -> its exit code returned.
#
# The training here is real: the host repeats the 60 native SFT updates of the original.
# The product code, the product tests and former results are not changed.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/TTQ02'
$result_root = Join-Path $host_root 'results/attempt-0001'
$claim_path  = Join-Path $host_root 'execution.claim'
$build_log   = Join-Path $host_root 'build.log'
$run_log     = Join-Path $host_root 'run.log'

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# An already saved terminal result is not reissued.
$status_path = Join-Path $result_root 'status.json'
if (Test-Path -LiteralPath $status_path) {
    $saved = Get-Content -LiteralPath $status_path -Raw | ConvertFrom-Json
    if ($saved.execution_status -eq 'TERMINAL_OK') {
        Write-Host "TTQ02: терминальный результат уже сохранён, повторный запуск не нужен."
        exit 0
    }
    Write-Host "TTQ02: прежний статус '$($saved.execution_status)' не терминально успешный, попытка продолжается."
}

# The exclusive claim before the first call to the model.
try {
    $claim = [System.IO.File]::Open($claim_path, 'CreateNew', 'Write', 'None')
} catch {
    Write-Host "TTQ02: заявка занята ($claim_path). Второй процесс не запускается."
    exit 3
}

try {
    Write-Host "TTQ02: сборка host в Release"
    & dotnet build (Join-Path $host_root 'Experiment.csproj') -c Release --nologo -v minimal 2>&1 |
        Tee-Object -FilePath $build_log
    if ($LASTEXITCODE -ne 0) {
        Write-Host "TTQ02: сборка не удалась, код $LASTEXITCODE"
        exit $LASTEXITCODE
    }

    $exe = Join-Path $host_root 'bin/Release/net9.0/Ttq02Reader.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        Write-Host "TTQ02: собранный host не найден: $exe"
        exit 4
    }

    Write-Host "TTQ02: запуск host один раз"
    & $exe 2>&1 | Tee-Object -FilePath $run_log
    $code = $LASTEXITCODE
    Write-Host "TTQ02: host завершился с кодом $code"
    exit $code
}
finally {
    $claim.Dispose()
    Remove-Item -LiteralPath $claim_path -Force -ErrorAction SilentlyContinue
}
