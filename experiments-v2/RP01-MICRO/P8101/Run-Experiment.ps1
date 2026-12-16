# The only entry of experiment P81-PRIMARY-01, subcase P81.1, the check profile D01.
#
# The order that the work order requires: first AN EXCLUSIVE CLAIM, then a check
# that there is no already saved terminal acceptance document, then recording
# the actual tip of the branch (by reading the files of the repository, WITHOUT version
# control commands), then a build of only its own isolated experiment
# owner in Release, writing the full output of the build, one run of the experiment and returning
# the exit code of the owner.
#
# The product code, the product tests and former results are not changed.
# There are no version control commands here at all, not even for reading:
# the parent publishes after a personal check.

$ErrorActionPreference = 'Stop'

# The root of the isolated experiment owner: all paths are counted from it.
$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8101'
# The attempt folder: the logs and all the raw evidence go here.
$result_root = Join-Path $host_root 'results/attempt-0001'
# The lock file of the exclusive claim: a second process must not build the same owner.
$claim_path  = Join-Path $host_root 'execution.claim'
# The build log: the full output of dotnet build.
$build_log   = Join-Path $result_root 'build.log'
# The project file of the experiment owner that this launcher builds.
$project     = Join-Path $host_root 'Experiment.csproj'
# The acceptance document of the attempt.
$status_path = Join-Path $result_root 'status.json'

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# Writes the collected lines as one file: UTF-8 without a byte order mark, LF line endings.
function Write-LogFile {
    param([string] $path, [string[]] $lines)
    $clean = @($lines | ForEach-Object { ($_ -as [string]) -replace "`r", '' })
    $text = [string]::Join("`n", $clean)
    if ($text.Length -gt 0) { $text = $text + "`n" }
    [System.IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

# Step 1. The exclusive claim is taken by creating a new file: if it already exists, another process is working.
try {
    $claim = [System.IO.File]::Open($claim_path, 'CreateNew', 'Write', 'None')
} catch {
    Write-Host "P8101: заявка занята ($claim_path). Второй процесс не запускается."
    exit 3
}

try {
    # Step 2. A check that there is no terminal receipt: a paid attempt is not reissued.
    if (Test-Path -LiteralPath $status_path) {
        $saved = Get-Content -LiteralPath $status_path -Raw | ConvertFrom-Json
        if ($saved.execution_status -eq 'COMPLETED') {
            Write-Host "P8101: терминальный результат уже сохранён, повторный прогон не нужен."
            exit 0
        }
        Write-Host "P8101: прежний статус '$($saved.execution_status)' не терминально успешный, попытка продолжается."
    } else {
        Write-Host "P8101: терминального приёмного документа по этому опыту нет, попытка первая."
    }

    # Step 3. The actual tip of the branch is read as ordinary files of the repository.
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
    $head_lines | ForEach-Object { Write-Host "P8101: $_" }

    # Step 4. A build of only its own isolated experiment owner.
    Write-Host "P8101: сборка изолированного хозяина опыта в Release"
    $build_watch = [System.Diagnostics.Stopwatch]::StartNew()
    $build_output = & dotnet build $project -c Release --nologo -v minimal 2>&1 | ForEach-Object { $_.ToString() }
    $build_code = $LASTEXITCODE
    $build_watch.Stop()
    $build_seconds = [math]::Round($build_watch.Elapsed.TotalSeconds, 3)

    $build_output += "секунд сборки: $build_seconds (предел 600)"
    Write-LogFile -path $build_log -lines $build_output
    $build_output | ForEach-Object { Write-Host $_ }

    if ($build_code -ne 0) {
        Write-Host "P8101: сборка не удалась, код $build_code; журнал: $build_log"
        exit $build_code
    }

    $exe = Join-Path $host_root 'bin/Release/net9.0/P8101Experiment.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        Write-Host "P8101: сборка прошла, но собранный хозяин опыта не найден: $exe"
        exit 4
    }

    Write-Host "P8101: сборка прошла успешно за $build_seconds с; журнал: $build_log"
    Write-Host "P8101: собранный хозяин опыта: $exe"

    # Step 5. One run of the experiment: one training, four readings before, six conditional scorings, six outputs.
    Write-Host "P8101: выполнение опыта; одно обучение, четыре чтения до обучения, шесть условных оценок и шесть обычных выдач."
    $run_log = Join-Path $result_root 'run.log'
    $run_watch = [System.Diagnostics.Stopwatch]::StartNew()
    $run_output = & $exe 2>&1 | ForEach-Object { $_.ToString() }
    $run_code = $LASTEXITCODE
    $run_watch.Stop()
    $run_seconds = [math]::Round($run_watch.Elapsed.TotalSeconds, 3)

    $run_output += "секунд прогона: $run_seconds (предел 1200)"
    $run_output += "секунд сборки и прогона вместе: " + [math]::Round($build_seconds + $run_seconds, 3) + " (предел 1800)"
    $run_output += "код выхода хозяина опыта: $run_code"
    Write-LogFile -path $run_log -lines $run_output
    $run_output | ForEach-Object { Write-Host $_ }
    Write-Host "P8101: прогон завершился с кодом $run_code за $run_seconds с; журнал: $run_log"
    exit $run_code
}
finally {
    # The claim is removed under any outcome, otherwise the next run would be blocked.
    $claim.Dispose()
    Remove-Item -LiteralPath $claim_path -Force -ErrorAction SilentlyContinue
}
