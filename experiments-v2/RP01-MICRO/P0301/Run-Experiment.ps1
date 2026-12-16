# The only entry of experiment P03-PRIMARY-01.
#
# The order: an exclusive claim -> a check of an already saved terminal
# result -> a build of only its own isolated host in Release ->
# writing the full build output -> with the switch -RunHost one run of both arms
# of the experiment -> returning the exit code of the host.
#
# The product code, the product tests and former results are not changed.

# An optional switch: after a green build, start the built host and show its output.
# Without the switch only the build is performed; the experiment itself is not started.
param([switch] $RunHost)

$ErrorActionPreference = 'Stop'

# The root of the isolated experiment host: all paths are counted from it.
$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0301'
# The attempt folder: both the acceptance document and the build log go here.
$result_root = Join-Path $host_root 'results/attempt-0001'
# The lock file of the exclusive claim: a second process must not build the same host.
$claim_path  = Join-Path $host_root 'execution.claim'
# The build log: the full output of dotnet build in UTF-8 without a byte order mark.
$build_log   = Join-Path $result_root 'build.log'
# The project file of the host that this launcher builds.
$project     = Join-Path $host_root 'Experiment.csproj'

# The attempt folder is created in advance, otherwise there would be nowhere to write the build log.
New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# Writes the collected output lines as one file: UTF-8 without a byte order mark, LF line endings.
function Write-LogFile {
    param([string] $path, [string[]] $lines)
    # Carriage returns are removed, so that only LF line feeds remain in the file.
    $clean = @($lines | ForEach-Object { ($_ -as [string]) -replace "`r", '' })
    # The lines are joined with LF; an empty output gives an empty file.
    $text = [string]::Join("`n", $clean)
    if ($text.Length -gt 0) { $text = $text + "`n" }
    # The encoding is created with the byte order mark switched off.
    [System.IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

# The acceptance document of the attempt: if it is already terminally successful, a repeated run is forbidden.
$status_path = Join-Path $result_root 'status.json'
if (Test-Path -LiteralPath $status_path) {
    $saved = Get-Content -LiteralPath $status_path -Raw | ConvertFrom-Json
    if ($saved.execution_status -eq 'TERMINAL_OK') {
        Write-Host "P0301: терминальный результат уже сохранён, повторный прогон не нужен."
        exit 0
    }
    Write-Host "P0301: прежний статус '$($saved.execution_status)' не терминально успешный, попытка продолжается."
}

# The exclusive claim is taken by creating a new file: if it exists, another process is working.
try {
    $claim = [System.IO.File]::Open($claim_path, 'CreateNew', 'Write', 'None')
} catch {
    Write-Host "P0301: заявка занята ($claim_path). Второй процесс не запускается."
    exit 3
}

try {
    Write-Host "P0301: сборка изолированного host в Release"
    # The whole build output, including the error stream, is collected in memory as one list of lines.
    $build_output = & dotnet build $project -c Release --nologo -v minimal 2>&1 | ForEach-Object { $_.ToString() }
    # The exit code of the build is remembered at once: the following commands would overwrite it.
    $build_code = $LASTEXITCODE

    # The full build output is saved into the attempt log.
    Write-LogFile -path $build_log -lines $build_output
    # The same output is shown on the screen, so that errors are visible at once.
    $build_output | ForEach-Object { Write-Host $_ }

    if ($build_code -ne 0) {
        Write-Host "P0301: сборка не удалась, код $build_code; журнал: $build_log"
        exit $build_code
    }

    # The built executable of the host is checked for existence: without it a run is impossible.
    $exe = Join-Path $host_root 'bin/Release/net9.0/P0301Experiment.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        Write-Host "P0301: сборка прошла, но собранный host не найден: $exe"
        exit 4
    }

    # The build passed: the log and the path to the built host are always named.
    Write-Host "P0301: сборка прошла успешно; журнал: $build_log"
    Write-Host "P0301: собранный host: $exe"

    # Without the switch only the build is performed: the experiment itself is not started.
    if (-not $RunHost) {
        Write-Host "P0301: запуск опыта не выполнен, потому что не задан ключ -RunHost."
        Write-Host "P0301: чтобы выполнить оба плеча опыта, добавьте ключ -RunHost."
        exit 0
    }

    # With the switch -RunHost both arms of the experiment are executed: the built host is started once.
    Write-Host "P0301: выполнение опыта (ключ -RunHost); запускается собранный host с логикой двух плеч."
    # The run log is put next to the build log, into the same attempt folder.
    $run_log = Join-Path $result_root 'run.log'
    # The whole host output, including the error stream, is collected in memory as one list of lines.
    $run_output = & $exe 2>&1 | ForEach-Object { $_.ToString() }
    # The exit code of the host is remembered at once: the following commands would overwrite it.
    $run_code = $LASTEXITCODE
    # The full run output is saved into a separate log.
    Write-LogFile -path $run_log -lines $run_output
    # The same output is shown on the screen, so that a refusal is visible at once.
    $run_output | ForEach-Object { Write-Host $_ }
    # The exit code of the host and the path to its log are named explicitly.
    Write-Host "P0301: прогон опыта завершился с кодом $run_code; журнал: $run_log"
    # The exit code of the host becomes the exit code of the launcher: a refusal does not hide behind a zero.
    exit $run_code
}
finally {
    # The claim is removed under any outcome, including an error, otherwise the next run would be blocked.
    $claim.Dispose()
    Remove-Item -LiteralPath $claim_path -Force -ErrorAction SilentlyContinue
}
