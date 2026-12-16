# The only entry of experiment P11-PRIMARY-01, subcase P11.1.
#
# The order: an exclusive claim -> a check of an already saved terminal
# result -> recording the actual branch tip (by reading the repository files,
# WITHOUT version control commands) -> a build of only its own
# isolated experiment owner in Release -> writing the full build output ->
# one run of the experiment -> returning the exit code of the owner.
#
# The experiment owner itself, inside one run: checks the identities of the inputs of the shared
# start, records the fingerprints of the sources BEFORE the first model call,
# restores the assigned state with two separate policies,
# sets the only difference between the arms (the link "output of the embedding layer ->
# parent table"), reads the panel before training, performs exactly
# four lessons per arm, reads the panel after, checks the independent oracle
# of addition and the independent finite difference, runs the guards and saves
# all the raw data and fingerprints.
#
# The product code, the product tests and former results are not changed.
# There are no version control commands here at all, not even for reading:
# the parent publishes after a personal check.

$ErrorActionPreference = 'Stop'

# The root of the isolated experiment owner: all paths are counted from it.
$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1101'
# The attempt folder: the logs and all the raw evidence go here.
$result_root = Join-Path $host_root 'results/attempt-0001'
# The lock file of the exclusive claim: a second process must not build the same owner.
$claim_path  = Join-Path $host_root 'execution.claim'
# The build log: the full output of dotnet build.
$build_log   = Join-Path $result_root 'build.log'
# The project file of the experiment owner that this launcher builds.
$project     = Join-Path $host_root 'Experiment.csproj'

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# Writes the collected lines as one file: UTF-8 without a byte order mark, LF line endings.
function Write-LogFile {
    param([string] $path, [string[]] $lines)
    $clean = @($lines | ForEach-Object { ($_ -as [string]) -replace "`r", '' })
    $text = [string]::Join("`n", $clean)
    if ($text.Length -gt 0) { $text = $text + "`n" }
    [System.IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

# The acceptance document of the attempt: if it is already terminally successful, a repeated run is forbidden.
$status_path = Join-Path $result_root 'status.json'
if (Test-Path -LiteralPath $status_path) {
    $saved = Get-Content -LiteralPath $status_path -Raw | ConvertFrom-Json
    if ($saved.execution_status -eq 'COMPLETED') {
        Write-Host "P1101: терминальный результат уже сохранён, повторный прогон не нужен."
        exit 0
    }
    Write-Host "P1101: прежний статус '$($saved.execution_status)' не терминально успешный, попытка продолжается."
}

# The exclusive claim is taken by creating a new file: if it exists, another process is working.
try {
    $claim = [System.IO.File]::Open($claim_path, 'CreateNew', 'Write', 'None')
} catch {
    Write-Host "P1101: заявка занята ($claim_path). Второй процесс не запускается."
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
    $head_lines | ForEach-Object { Write-Host "P1101: $_" }

    Write-Host "P1101: сборка изолированного хозяина опыта в Release"
    $build_watch = [System.Diagnostics.Stopwatch]::StartNew()
    $build_output = & dotnet build $project -c Release --nologo -v minimal 2>&1 | ForEach-Object { $_.ToString() }
    $build_code = $LASTEXITCODE
    $build_watch.Stop()
    $build_seconds = [math]::Round($build_watch.Elapsed.TotalSeconds, 3)

    $build_output += "секунд сборки: $build_seconds (предел 600)"
    Write-LogFile -path $build_log -lines $build_output
    $build_output | ForEach-Object { Write-Host $_ }

    if ($build_code -ne 0) {
        Write-Host "P1101: сборка не удалась, код $build_code; журнал: $build_log"
        exit $build_code
    }

    $exe = Join-Path $host_root 'bin/Release/net9.0/P1101Experiment.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        Write-Host "P1101: сборка прошла, но собранный хозяин опыта не найден: $exe"
        exit 4
    }

    Write-Host "P1101: сборка прошла успешно за $build_seconds с; журнал: $build_log"
    Write-Host "P1101: собранный хозяин опыта: $exe"

    Write-Host "P1101: выполнение опыта; по четыре чтения панели до и после на каждое плечо, по четыре урока на плечо, независимый оракул сложения, независимая конечная разность и сторожа."
    $run_log = Join-Path $result_root 'run.log'
    $run_watch = [System.Diagnostics.Stopwatch]::StartNew()
    $run_output = & $exe 2>&1 | ForEach-Object { $_.ToString() }
    $run_code = $LASTEXITCODE
    $run_watch.Stop()
    $run_seconds = [math]::Round($run_watch.Elapsed.TotalSeconds, 3)

    $run_output += "секунд прогона: $run_seconds (предел 1200)"
    $run_output += "код выхода хозяина опыта: $run_code"
    Write-LogFile -path $run_log -lines $run_output
    $run_output | ForEach-Object { Write-Host $_ }
    Write-Host "P1101: прогон завершился с кодом $run_code за $run_seconds с; журнал: $run_log"
    exit $run_code
}
finally {
    # The claim is removed under any outcome, otherwise the next run would be blocked.
    $claim.Dispose()
    Remove-Item -LiteralPath $claim_path -Force -ErrorAction SilentlyContinue
}
