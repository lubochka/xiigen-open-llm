# The only entry of experiment P10-PRIMARY-01, subcase P10.1.
#
# The order: an exclusive claim -> a check of an already saved terminal
# result -> recording the actual branch tip (by reading the repository files,
# WITHOUT version control commands) -> a build of only its own
# isolated experiment owner in Release -> writing the full build output ->
# one run of the experiment -> returning the exit code of the owner.
#
# The experiment owner itself, inside one run: restores the assigned
# state of the shared start, reads the panel before the step, goes through the regular admission
# chain, performs exactly one real step of preference training on row
# T1, takes the analytical derivative from it, reads the panel after the step,
# computes an independent central finite difference on separate copies
# of the start, runs the guards and saves all the raw data and fingerprints.
#
# The product code, the product tests and former results are not changed.
# There are no version control commands here at all, not even for reading:
# the parent publishes after a personal check.

$ErrorActionPreference = 'Stop'

# The shared helper of a launch bounded in time: it gives a real time limit,
# captures both streams, stops the whole tree of children and waits for them to disappear.
# Its separate check is experiments-v2/RP01-MICRO/_checks/Check-BoundedRun.ps1.
Import-Module 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared/BoundedRun.psm1' -Force

# The root of the isolated experiment owner: all paths are counted from it.
$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1001'
# The attempt folder: the logs and all the raw evidence go here.
$result_root = Join-Path $host_root 'results/attempt-0001'
# The lock file of the exclusive claim: a second process must not build the same owner.
$claim_path  = Join-Path $host_root 'execution.claim'
# The build log: the full output of dotnet build.
$build_log   = Join-Path $result_root 'build.log'
# The project file of the experiment owner that this launcher builds.
$project     = Join-Path $host_root 'Experiment.csproj'

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# Writes the collected lines as one file. All the work is delegated to the shared helper,
# so that the formatting rule (UTF-8 without a byte order mark, LF, without trailing spaces)
# is one in the project and not a separate one in every launcher.
function Write-LogFile {
    param([string] $path, [string[]] $lines)
    Write-CleanTextFile -Path $path -Lines $lines
}

# The acceptance document of the attempt: if it is already terminally successful, a repeated run is forbidden.
$status_path = Join-Path $result_root 'status.json'
# The document is parsed by the shared helper: the separate check uses the same verification.
$saved_terminal = Test-SavedTerminalResult -StatusPath $status_path
if ($saved_terminal.is_terminal_success) {
    Write-Host "P1001: терминальный результат уже сохранён, повторный прогон не нужен."
    exit 0
}
# A damaged document is not passed off as a success: it is reported, and the attempt continues.
if ($saved_terminal.parse_error) {
    Write-Host "P1001: приёмный документ не разобран ($($saved_terminal.parse_error)); исход неизвестен, попытка продолжается."
} elseif ($saved_terminal.status_file_present) {
    Write-Host "P1001: прежний статус '$($saved_terminal.execution_status)' не терминально успешный, попытка продолжается."
}

# The exclusive claim is taken by creating a new file: if it exists, another process is working.
$claim = Enter-ExperimentClaim -ClaimPath $claim_path -Note 'P10-PRIMARY-01 / P10.1'
if (-not $claim.acquired) {
    Write-Host "P1001: заявка занята ($claim_path). Второй процесс не запускается."
    exit 3
}

try {
    # The actual branch tip is read as ordinary files of the repository.
    # A version control command is forbidden by the assignment, so there is none here.
    $head_lines = @()
    $git_dir = 'C:/Projects/llm_mvp_core/.git'
    $head_file = Join-Path $git_dir 'HEAD'
    if (Test-Path -LiteralPath $head_file) {
        $head_text = (Get-Content -LiteralPath $head_file -Raw).Trim()
        $head_lines += "источник: файл $head_file (прочитан как текст, команды контроля версий не запускались)"
        $head_lines += "HEAD: $head_text"
        if ($head_text -like 'ref: *') {
            $ref = $head_text.Substring(5).Trim()
            $head_lines += "ветка: $ref"
            $ref_file = Join-Path $git_dir $ref
            if (Test-Path -LiteralPath $ref_file) {
                $head_lines += "вершина: " + (Get-Content -LiteralPath $ref_file -Raw).Trim()
            } else {
                $packed = Join-Path $git_dir 'packed-refs'
                $found = $null
                if (Test-Path -LiteralPath $packed) {
                    $found = (Get-Content -LiteralPath $packed |
                        Where-Object { $_ -match [regex]::Escape($ref) + '$' } |
                        Select-Object -First 1)
                }
                if ($found) { $head_lines += "вершина (из packed-refs): " + $found.Split(' ')[0] }
                else { $head_lines += "вершина: НЕ ПРОЧИТАНА — файл ссылки отсутствует" }
            }
        }
    } else {
        $head_lines += "вершина: НЕ ПРОЧИТАНА — файл $head_file отсутствует"
    }
    Write-LogFile -path (Join-Path $result_root 'head.txt') -lines $head_lines
    $head_lines | ForEach-Object { Write-Host "P1001: $_" }

    Write-Host "P1001: сборка изолированного хозяина опыта в Release, предел 600 секунд"
    # The build is started with the real time limit from the execution contract: 600 seconds.
    # Both streams are captured into files, the tree of child processes is stopped.
    $build_receipt = Invoke-DeadlineBoundedProcess -FilePath 'dotnet' `
        -ArgumentList @('build', $project, '-c', 'Release', '--nologo', '-v', 'minimal') `
        -TimeoutSeconds 600 -WorkingDirectory $host_root `
        -StdoutPath $build_log -StderrPath (Join-Path $result_root 'build.stderr.log')
    # The code of the external launcher is kept separately from the build's own code.
    $build_code = $build_receipt.outer_exit_code
    $build_seconds = $build_receipt.elapsed_seconds

    # The measured time, the applied limit and both codes are added to the build log.
    $build_output = @(Get-Content -LiteralPath $build_log -ErrorAction SilentlyContinue)
    $build_output += "секунд сборки: $build_seconds (предел 600)"
    $build_output += "код сборки: $($build_receipt.child_exit_code); код внешнего запускателя: $($build_receipt.outer_exit_code)"
    # Exceeding the time limit is recorded explicitly together with the applied limit and the actual time.
    if ($build_receipt.timed_out) {
        $build_output += "ПРЕВЫШЕН СРОК СБОРКИ: применённый предел 600 с, фактически $build_seconds с; дерево детей остановлено: $($build_receipt.tree_stop_confirmed)"
    }
    Write-LogFile -path $build_log -lines $build_output
    $build_output | ForEach-Object { Write-Host $_ }

    if ($build_code -ne 0) {
        # The message distinguishes an ordinary build failure from exceeding the time limit.
        if ($build_receipt.timed_out) {
            Write-Host "P1001: сборка превысила срок 600 с, внешний код $build_code; журнал: $build_log"
        } else {
            Write-Host "P1001: сборка не удалась, код $build_code; журнал: $build_log"
        }
        exit $build_code
    }

    $exe = Join-Path $host_root 'bin/Release/net9.0/P1001Experiment.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        Write-Host "P1001: сборка прошла, но собранный хозяин опыта не найден: $exe"
        exit 4
    }

    Write-Host "P1001: сборка прошла успешно за $build_seconds с; журнал: $build_log"
    Write-Host "P1001: собранный хозяин опыта: $exe"

    Write-Host "P1001: выполнение опыта; четыре чтения до, один настоящий шаг предпочтения, четыре чтения после, двенадцать вычислений конечной разности и сторожа."
    $run_log = Join-Path $result_root 'run.log'
    # The experiment run is started with the real time limit from the execution contract: 1200 seconds.
    $run_receipt = Invoke-DeadlineBoundedProcess -FilePath $exe `
        -TimeoutSeconds 1200 -WorkingDirectory $host_root `
        -StdoutPath $run_log -StderrPath (Join-Path $result_root 'run.stderr.log')
    # The code of the external launcher goes outside: the success of a child does not hide exceeding the time limit.
    $run_code = $run_receipt.outer_exit_code
    $run_seconds = $run_receipt.elapsed_seconds

    # The time, the limit and BOTH codes separately are added to the run log.
    $run_output = @(Get-Content -LiteralPath $run_log -ErrorAction SilentlyContinue)
    $run_output += "секунд прогона: $run_seconds (предел 1200)"
    $run_output += "код выхода хозяина опыта: $($run_receipt.child_exit_code)"
    $run_output += "код внешнего запускателя: $($run_receipt.outer_exit_code)"
    # Exceeding the time limit of the run is recorded as FAILED/TIMED_OUT with full details.
    if ($run_receipt.timed_out) {
        $run_output += "ПРЕВЫШЕН СРОК ПРОГОНА: FAILED/TIMED_OUT, применённый предел 1200 с, фактически $run_seconds с"
        $run_output += "номер процесса хозяина опыта: $($run_receipt.child_pid); дерево детей остановлено: $($run_receipt.tree_stop_confirmed)"
    }
    Write-LogFile -path $run_log -lines $run_output
    $run_output | ForEach-Object { Write-Host $_ }

    # A separate machine receipt of the time limit: the process numbers, both codes, the outcome of stopping the tree.
    # The acceptance document status.json is not rewritten by this launcher: it stays
    # with its owner (the separation of the build/run stages by section 3 of plan 135).
    [void](Write-CleanJsonFile -Path (Join-Path $result_root 'deadline-receipt.json') -Value ([ordered]@{
        experiment = 'P10-PRIMARY-01 / P10.1'
        build = $build_receipt
        run = $run_receipt
    }))

    # The human ending distinguishes an ordinary outcome from exceeding the time limit.
    if ($run_receipt.timed_out) {
        Write-Host "P1001: прогон ПРЕВЫСИЛ срок 1200 с (фактически $run_seconds с); внешний код $run_code; журнал: $run_log"
    } else {
        Write-Host "P1001: прогон завершился с кодом $run_code за $run_seconds с; журнал: $run_log"
    }
    exit $run_code
}
finally {
    # The claim is removed only after it is proved that ITS OWN tree of children has stopped: otherwise
    # the next run would start on top of a live old one. The helper itself watches over this.
    $claim_release = Exit-ExperimentClaim -ClaimPath $claim_path
    if (-not $claim_release.released) {
        # A claim that was not removed is a deliberate protection, and it must be reported loudly.
        Write-Host "P1001: ЗАЯВКА НЕ СНЯТА ($($claim_release.reason)): не доказана остановка дерева детей, незавершённых запусков $($claim_release.outstanding_runs). Заявка $claim_path оставлена намеренно."
    }
}
