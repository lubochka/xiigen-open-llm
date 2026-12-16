# The only entry of the additional check R28-S1 for experiment P08-PRIMARY-01, subcase P08.3.
#
# The order: an exclusive claim -> choosing the next free receipt directory
# (an occupied name is NOT deleted) -> recording the actual branch tip (by reading the files
# of the repository, WITHOUT version control commands) -> a build of only its own
# isolated owner of the additional check in Release -> writing the full build output ->
# one run -> returning the exit code of the owner.
#
# The original experiment owner P0801 is neither built nor started: its protection from
# a repeated run is not touched. The product code, the product tests and former
# results are not changed. There are no version control commands here at all,
# not even for reading: the parent publishes after a personal check.

$ErrorActionPreference = 'Stop'

# The root of the isolated owner of the additional check: all paths are counted from it.
$host_root     = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/consumer-completion'
# The folder of the parent attempt: the receipt is put next to its evidence.
$parent_attempt = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0801/results/attempt-0001'
# The lock file of the exclusive claim: a second process must not build the same owner.
$claim_path    = Join-Path $host_root 'execution.claim'
# The project file of the owner of the additional check that this launcher builds.
$project       = Join-Path $host_root 'Experiment.csproj'

# Writes the collected lines as one file: UTF-8 without a byte order mark, LF line endings.
function Write-LogFile {
    param([string] $path, [string[]] $lines)
    $clean = @($lines | ForEach-Object { ($_ -as [string]) -replace "`r", '' })
    $text = [string]::Join("`n", $clean)
    if ($text.Length -gt 0) { $text = $text + "`n" }
    [System.IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

# The next free number of a receipt directory: an occupied name is neither deleted nor overwritten.
$receipt_root = $null
for ($number = 1; $number -le 9999; $number++) {
    $candidate = Join-Path $parent_attempt ('consumer-completion-{0:0000}' -f $number)
    if (-not (Test-Path -LiteralPath $candidate)) { $receipt_root = $candidate; break }
}
if ($null -eq $receipt_root) {
    Write-Host 'R28-S1: свободных имён каталога квитанции не осталось.'
    exit 7
}
New-Item -ItemType Directory -Force -Path $receipt_root | Out-Null
Write-Host "R28-S1: каталог квитанции допроверки: $receipt_root"

# The exclusive claim is taken by creating a new file: if it exists, another process is working.
try {
    $claim = [System.IO.File]::Open($claim_path, 'CreateNew', 'Write', 'None')
} catch {
    Write-Host "R28-S1: заявка занята ($claim_path). Второй процесс не запускается."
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
    Write-LogFile -path (Join-Path $receipt_root 'head.txt') -lines $head_lines
    $head_lines | ForEach-Object { Write-Host "R28-S1: $_" }

    Write-Host 'R28-S1: сборка изолированного хозяина допроверки в Release'
    $build_log = Join-Path $receipt_root 'build.log'
    $build_watch = [System.Diagnostics.Stopwatch]::StartNew()
    $build_output = & dotnet build $project -c Release --nologo -v minimal 2>&1 | ForEach-Object { $_.ToString() }
    $build_code = $LASTEXITCODE
    $build_watch.Stop()
    $build_seconds = [math]::Round($build_watch.Elapsed.TotalSeconds, 3)

    $build_output += "секунд сборки: $build_seconds (предел 600)"
    Write-LogFile -path $build_log -lines $build_output
    $build_output | ForEach-Object { Write-Host $_ }

    if ($build_code -ne 0) {
        Write-Host "R28-S1: сборка не удалась, код $build_code; журнал: $build_log"
        exit $build_code
    }

    $exe = Join-Path $host_root 'bin/Release/net9.0/P0801ConsumerCompletion.exe'
    if (-not (Test-Path -LiteralPath $exe)) {
        Write-Host "R28-S1: сборка прошла, но собранный хозяин допроверки не найден: $exe"
        exit 4
    }

    Write-Host "R28-S1: сборка прошла успешно за $build_seconds с; журнал: $build_log"
    Write-Host "R28-S1: собранный хозяин допроверки: $exe"

    Write-Host 'R28-S1: выполнение допроверки; восстановление состояния после обучения и восемь выдач через два настоящих генератора текста.'
    $run_log = Join-Path $receipt_root 'run.log'
    $run_watch = [System.Diagnostics.Stopwatch]::StartNew()
    $run_output = & $exe $receipt_root 2>&1 | ForEach-Object { $_.ToString() }
    $run_code = $LASTEXITCODE
    $run_watch.Stop()
    $run_seconds = [math]::Round($run_watch.Elapsed.TotalSeconds, 3)

    $run_output += "секунд прогона: $run_seconds (предел 120)"
    $run_output += "код выхода хозяина допроверки: $run_code"
    Write-LogFile -path $run_log -lines $run_output
    $run_output | ForEach-Object { Write-Host $_ }
    Write-Host "R28-S1: прогон завершился с кодом $run_code за $run_seconds с; журнал: $run_log"
    exit $run_code
}
finally {
    # The claim is removed under any outcome, otherwise the next run would be blocked.
    $claim.Dispose()
    Remove-Item -LiteralPath $claim_path -Force -ErrorAction SilentlyContinue
}
