# The only entry point of experiment P61-PRIMARY-01 (subcase 61.1, profile EN→RU).
# The claim of the execution is created before the first call to the trainable mechanism and protects
# from an accidental second launch. A Release build, one run, capturing the standard output,
# the errors and the return code.
$ErrorActionPreference = 'Stop'
$OutputEncoding = [Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)

$hostRoot   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P6101'
$resultRoot = Join-Path $hostRoot 'results/attempt-0001'
New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null

if (Test-Path -LiteralPath (Join-Path $resultRoot 'status.json')) {
    throw 'Попытка attempt-0001 уже имеет итоговый файл состояния: прочитать его и продолжать записанный этап явно, без автоматического повтора.'
}

$claimPath = Join-Path $resultRoot 'execution.claim'
$claim = [IO.File]::Open($claimPath, 'CreateNew', 'Write', 'None')
try {
    $binding = @{
        experiment               = 'P61-PRIMARY-01 / P61.1 / D04 EN→RU'
        provider                 = 'pwsh -NoProfile -File Run-Experiment.ps1'
        pid                      = $PID
        start_utc                = [DateTimeOffset]::UtcNow.ToString('O')
        host                     = $hostRoot
        result                   = $resultRoot
        build_deadline_seconds   = 600
        runtime_deadline_seconds = 900
        total_deadline_seconds   = 1800
    }
    $bytes = [Text.Encoding]::UTF8.GetBytes(($binding | ConvertTo-Json))
    $claim.Write($bytes, 0, $bytes.Length)
    $claim.Flush($true)

    & dotnet build (Join-Path $hostRoot 'Experiment.csproj') -c Release --nologo -v minimal 2>&1 |
        Tee-Object -FilePath (Join-Path $resultRoot 'build.log')
    if ($LASTEXITCODE -ne 0) {
        [IO.File]::WriteAllText((Join-Path $resultRoot 'entry-exit.json'),
            (@{ stage = 'build'; exit_code = $LASTEXITCODE; finished_utc = [DateTimeOffset]::UtcNow.ToString('O') } | ConvertTo-Json))
        exit $LASTEXITCODE
    }

    & dotnet (Join-Path $hostRoot 'bin/Release/net9.0/P6101Experiment.dll') 2>&1 |
        Tee-Object -FilePath (Join-Path $resultRoot 'run.log')
    $code = $LASTEXITCODE

    [IO.File]::WriteAllText((Join-Path $resultRoot 'entry-exit.json'),
        (@{ stage = 'run'; exit_code = $code; finished_utc = [DateTimeOffset]::UtcNow.ToString('O') } | ConvertTo-Json))
    exit $code
}
finally {
    $claim.Dispose()
}
