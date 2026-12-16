# The entry point of the hundred and second experiment "Teacher forcing and own decoding".
# The order is strictly this: a check of an already ready result -> an inventory of fingerprints ->
# a build -> one run -> the exit code. We do not reissue an attempt already paid for.

$ErrorActionPreference = 'Stop'
$host_root = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10201'
$results   = "$host_root/results/attempt-0001"

# Protection from a repeated launch. Only a SUCCESSFUL run counts as terminal:
# an attempt that failed before the first model call spent nothing, while deleting
# files already written is forbidden. Therefore a receipt with a non-zero code does not lock
# the repeat and is kept as evidence.
if (Test-Path -LiteralPath "$results/exit.json") {
    $previous = Get-Content -LiteralPath "$results/exit.json" -Raw | ConvertFrom-Json
    if ($previous.exitCode -eq 0) {
        Write-Host 'Терминальный УСПЕШНЫЙ результат уже существует; повторный запуск не выполняется.'
        exit 0
    }
    Write-Host "Прежняя расписка с кодом $($previous.exitCode) сохранена как улика; попытка продолжается."
}

New-Item -ItemType Directory -Force -Path $results | Out-Null

# An inventory of the fingerprints of all the measured product files, BEFORE the first build.
# It is taken immediately before the build, to prove which exact bytes
# took part in the measurement.
$measured = @(
    '00.TensorCore','00.Core','01.Tokenizer','03.TransformerModel','04.TrainingLoop',
    '09.Inference','10.LoRA','11.DPO','18.CapabilityTraining','14.ContinuousLearning',
    '26.TrainableRouter','21.AgentInfrastructure','29.SemanticCompiler'
)
$manifest = @()
foreach ($project in $measured) {
    Get-ChildItem -LiteralPath "C:/Projects/llm_mvp_core/$project" -Recurse -Filter *.cs -File |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        ForEach-Object {
            $manifest += [ordered]@{
                path   = $_.FullName.Replace('\','/')
                sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLower()
                bytes  = $_.Length
            }
        }
}
# The inputs of the experiment: the trained start and its set.
Get-ChildItem -LiteralPath 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1' -File |
    ForEach-Object {
        $manifest += [ordered]@{
            path   = $_.FullName.Replace('\','/')
            sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLower()
            bytes  = $_.Length
        }
    }
# The experiment's own files.
Get-ChildItem -LiteralPath $host_root -Recurse -File |
    Where-Object { $_.FullName -notmatch '\\(bin|obj|results)\\' } |
    ForEach-Object {
        $manifest += [ordered]@{
            path   = $_.FullName.Replace('\','/')
            sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLower()
            bytes  = $_.Length
        }
    }

# A unique number of the build attempt: we overwrite nothing written earlier.
$attempt = 1
while (Test-Path -LiteralPath "$results/source-manifest-$attempt.json") { $attempt++ }

$manifest_json = ($manifest | ConvertTo-Json -Depth 4) -replace "`r`n", "`n"
[System.IO.File]::WriteAllText("$results/source-manifest-$attempt.json", $manifest_json, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Опись отпечатков снята: файлов $($manifest.Count); номер попытки $attempt"

# The build. The limit by the passport is 600 seconds. Only the standard output directories.
$build_log = "$results/build-$attempt.stdout.log"
$build = Start-Process -FilePath 'dotnet' -ArgumentList @(
    'build', "$host_root/Experiment.csproj", '-c', 'Release', '--nologo'
) -NoNewWindow -Wait -PassThru -RedirectStandardOutput $build_log -RedirectStandardError "$results/build-$attempt.stderr.log"

if ($build.ExitCode -ne 0) {
    # A failed build does NOT write a terminal receipt: otherwise a repeated launch after
    # the code is repaired would be locked by the protection from a repeat, while deleting files is forbidden.
    # Only the receipt of a run that took place counts as terminal.
    $fail_json = (@{ stage = 'build'; exitCode = $build.ExitCode; log = $build_log; terminal = $false } | ConvertTo-Json) -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText("$results/build-failed-last.json", $fail_json, (New-Object System.Text.UTF8Encoding($false)))
    Write-Error "Сборка не прошла, код $($build.ExitCode). Журнал: $build_log"
    exit $build.ExitCode
}
Write-Host 'Сборка прошла.'

# One run of the built owner by its own path.
$dll = "$host_root/bin/Release/net9.0/P10201Host.dll"
if (-not (Test-Path -LiteralPath $dll)) { Write-Error "Сборка не дала файла $dll"; exit 6 }

# The run logs are numbered: the former damaged log of 151 bytes is kept
# as evidence of the encoding defect and is not overwritten.
$run_log = "$results/runtime-$attempt.stdout.log"
$run = Start-Process -FilePath 'dotnet' -ArgumentList @($dll, $results) `
    -NoNewWindow -Wait -PassThru -RedirectStandardOutput $run_log -RedirectStandardError "$results/runtime-$attempt.stderr.log"

$exit_json = (@{
    stage    = 'run'
    attempt  = $attempt
    exitCode = $run.ExitCode
    log      = $run_log
    ownLog   = "$results/experiment-log-<N>.txt (UTF-8 без метки порядка байт, собственный поток записи)"
    finished = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json) -replace "`r`n", "`n"
# The attempt receipt is always written; the common exit.json is overwritten only by a success.
[System.IO.File]::WriteAllText("$results/exit-attempt-$attempt.json", $exit_json, (New-Object System.Text.UTF8Encoding($false)))
if ($run.ExitCode -eq 0) {
    [System.IO.File]::WriteAllText("$results/exit.json", $exit_json, (New-Object System.Text.UTF8Encoding($false)))
}

Write-Host "Прогон завершён, код выхода $($run.ExitCode). Журнал: $run_log"
exit $run.ExitCode
