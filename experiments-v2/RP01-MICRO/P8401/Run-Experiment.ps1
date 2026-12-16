# The only launch point of experiment 84 "the family of lambdas and the kept arity"
# (passport P84-PRIMARY-01, subcase P84.1, the check profile D02).
#
# The order of the stages is pinned by the contract of experiments
# (docs/plans/replanning-possible-diffs/experimets/34-P-experiment-execution-contract.md):
#
#   1. a check of an already existing final evidence of a run;
#   2. an exclusive claim on the run BEFORE the first call to the model;
#   3. bringing the experiment's own files to UTF-8 without a byte order mark and
#      line feeds without a carriage return;
#   4. a comparison of the fingerprints of the product sources with those read when
#      the experiment was prepared;
#   5. a build of the experiment owner in Release mode;
#   6. one run of the worker program with its output captured;
#   7. bringing all recorded files to line feeds without a carriage
#      return and parsing every data file again.
#
# Exit codes:
#   0  - the run passed, the self-checks are clean;
#   3  - the run passed, but the self-checks found mismatches (the code of the worker program);
#   4  - a final evidence of a run already exists, a repeat is forbidden;
#   5  - the fingerprint of a product source did not match the one read during the preparation;
#   6  - the build did not pass;
#   7  - the build passed, but the built program is not in its place;
#   8  - the run did not fit into the time given;
#   9  - the build did not fit into the time given;
#   10 - its own files could not be brought to the needed form;
#   11 - a carriage return stayed in the recorded files;
#   12 - a recorded data file cannot be parsed;
#   13 - the claim on the run is taken by another run;
#   1  - a breakdown of the worker program.

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# ── The paths ────────────────────────────────────────────────────────────────
$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8401'
$repository  = 'C:/Projects/llm_mvp_core'
# The attempt of the run. All attempts are kept, not one is rewritten.
#   attempt-0001 is the first attempt of this experiment.
$result_root = Join-Path $host_root 'results/attempt-0001'
$project     = Join-Path $host_root 'Experiment.csproj'
$assembly    = Join-Path $host_root 'bin/Release/net9.0/P8401Experiment.dll'
$claim_file  = Join-Path $result_root 'execution.claim'
$status_file = Join-Path $result_root 'status.json'
$build_log   = Join-Path $result_root 'build.log'
$stdout_log  = Join-Path $result_root 'stdout.log'
$stderr_log  = Join-Path $result_root 'stderr.log'

# The time given by the experiment card.
$build_deadline_seconds = 600
$run_deadline_seconds   = 1200

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# Writing text only with a line feed and without a byte order mark.
# The command Add-Content is not used here even once: it appends a carriage
# return on this system.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = $Text -replace "`r`n", "`n" -replace "`r", "`n"
    [System.IO.File]::WriteAllText($Path, $normalized, (New-Object System.Text.UTF8Encoding($false)))
}

Write-Host '== Опыт 84: семья лямбд и сохранённая арность =='

# ── Stage 1: an already existing final evidence ──────────────────────────────
if (Test-Path -LiteralPath $status_file) {
    $existing = Get-Content -LiteralPath $status_file -Raw | ConvertFrom-Json
    $terminal = @('COMPLETED', 'COMPLETED_WITH_SELF_CHECK_FAILURES', 'FAILED')
    if ($terminal -contains $existing.execution_status) {
        Write-Host ('Стадия 1: итоговое свидетельство прогона уже есть, исход ' + $existing.execution_status + '. Повтор запрещён договором опытов.')
        exit 4
    }
}
Write-Host 'Стадия 1: завершённого прогона нет, можно продолжать.'

# ── Stage 2: an exclusive claim on the run ───────────────────────────────────
# The claim is created in the mode "only if the file does not exist yet": two runs
# cannot get it at the same time.
$claim_stream = $null
try {
    $claim_stream = [System.IO.File]::Open($claim_file, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
} catch {
    Write-Host 'Стадия 2: заявка на прогон занята другим прогоном.'
    exit 13
}

try {
    $claim_text = "опыт 84, паспорт P84-PRIMARY-01`nначало " + (Get-Date).ToUniversalTime().ToString('o') + "`nпроцесс " + $PID + "`n"
    $claim_bytes = [System.Text.Encoding]::UTF8.GetBytes($claim_text)
    $claim_stream.Write($claim_bytes, 0, $claim_bytes.Length)
    $claim_stream.Flush()
    Write-Host 'Стадия 2: заявка на прогон получена.'

    # ── Stage 3: the experiment's own files to the needed form ───────────────
    $own_files = @(
        (Join-Path $host_root 'Experiment.csproj'),
        (Join-Path $host_root 'Program.cs'),
        (Join-Path $host_root 'src/E13LambdaFamilySeam.cs'),
        (Join-Path $host_root 'Run-Experiment.ps1')
    )
    foreach ($file in $own_files) {
        if (-not (Test-Path -LiteralPath $file)) {
            Write-Host ('Стадия 3: нет собственного файла опыта ' + $file)
            exit 10
        }
        $text = [System.IO.File]::ReadAllText($file)
        Write-LfText -Path $file -Text $text
        $bytes = [System.IO.File]::ReadAllBytes($file)
        $cr = ($bytes | Where-Object { $_ -eq 13 } | Measure-Object).Count
        if ($cr -ne 0) {
            Write-Host ('Стадия 3: в файле ' + $file + ' остался возврат каретки, число ' + $cr)
            exit 10
        }
    }
    Write-Host ('Стадия 3: собственные файлы опыта приведены к UTF-8 без метки и переводам строки, файлов ' + $own_files.Count + '.')

    # ── Stage 4: the fingerprints of the product sources ─────────────────────
    # The fingerprints were read when the experiment was prepared on 1 November 2026 and are recorded here.
    # If a product file has changed after the reading, the measurement is bound to
    # the wrong code, and the run stops. The fourth file is attached because
    # the proof of the names of the parse nodes relies on it.
    $first_read_pins = @{
        '12.SemanticCompiler/Prediction/MethodKnn.cs'     = 'e42454308aa5789d6860e8a3cb12143fdea7e85970a5242adbc21be247ebc9f6'
        '12.SemanticCompiler/SemanticCompilerFacade.cs'   = '54b8b6d8abe92b21df32cbf230e6d19ff46f43061af4af145d21db1075d4e184'
        '12.SemanticCompiler/SemanticCompilerOptions.cs'  = '4e79da4fc76542233cbdbcbe54ccd203a774a8954e80743a726bf32be93c198f'
        '12.SemanticCompiler/Prediction/FileActionKnn.cs' = 'e0a59cc09c17b2ca749784a18551ef4f1b2edf46c492f07435b4e28cff0a2f6a'
    }
    foreach ($relative in $first_read_pins.Keys) {
        $full = Join-Path $repository $relative
        if (-not (Test-Path -LiteralPath $full)) {
            Write-Host ('Стадия 4: продуктовый исходник не найден: ' + $relative)
            exit 5
        }
        $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actual -ne $first_read_pins[$relative]) {
            Write-Host ('Стадия 4: отпечаток изменился у ' + $relative)
            Write-Host ('  прочитан при подготовке: ' + $first_read_pins[$relative])
            Write-Host ('  сейчас на диске:         ' + $actual)
            exit 5
        }
        Write-Host ('Стадия 4: отпечаток совпал у ' + $relative)
    }

    # ── Stage 5: the build of the experiment owner ───────────────────────────
    Write-Host 'Стадия 5: сборка в режиме Release.'
    $build = Start-Process -FilePath 'dotnet' `
        -ArgumentList @('build', $project, '-c', 'Release', '-v', 'minimal', '--nologo') `
        -NoNewWindow -PassThru -RedirectStandardOutput $build_log -RedirectStandardError ($build_log + '.err')
    try {
        Wait-Process -Id $build.Id -Timeout $build_deadline_seconds -ErrorAction Stop
    } catch {
        if (-not $build.HasExited) { Stop-Process -Id $build.Id -Force }
        Write-Host ('Стадия 5: сборка не уложилась в ' + $build_deadline_seconds + ' секунд.')
        exit 9
    }
    if ($build.ExitCode -ne 0) {
        Write-Host ('Стадия 5: сборка не прошла, код ' + $build.ExitCode + '. Журнал: ' + $build_log)
        if (Test-Path -LiteralPath $build_log) { Get-Content -LiteralPath $build_log -Tail 40 | ForEach-Object { Write-Host ('  ' + $_) } }
        if (Test-Path -LiteralPath ($build_log + '.err')) { Get-Content -LiteralPath ($build_log + '.err') -Tail 40 | ForEach-Object { Write-Host ('  ' + $_) } }
        exit 6
    }
    Write-Host 'Стадия 5: сборка прошла.'

    if (-not (Test-Path -LiteralPath $assembly)) {
        Write-Host ('Стадия 5: собранной программы нет на месте: ' + $assembly)
        exit 7
    }

    # ── Stage 6: one run of the worker program ───────────────────────────────
    Write-Host 'Стадия 6: прогон рабочей программы.'
    $run = Start-Process -FilePath 'dotnet' `
        -ArgumentList @($assembly, $result_root, $repository) `
        -NoNewWindow -PassThru -RedirectStandardOutput $stdout_log -RedirectStandardError $stderr_log
    try {
        Wait-Process -Id $run.Id -Timeout $run_deadline_seconds -ErrorAction Stop
    } catch {
        if (-not $run.HasExited) { Stop-Process -Id $run.Id -Force }
        Write-Host ('Стадия 6: прогон не уложился в ' + $run_deadline_seconds + ' секунд.')
        exit 8
    }
    $worker_exit = $run.ExitCode
    Write-Host ('Стадия 6: прогон закончился, код ' + $worker_exit + '.')

    # ── Stage 7: writing the results and parsing them again ──────────────────
    # The claim file of the run is not part of this iteration: it is open right now
    # by this same script in the exclusive mode, and it cannot be read.
    $written = Get-ChildItem -LiteralPath $result_root -File | Where-Object { $_.Extension -in @('.json', '.log', '.md') }
    foreach ($file in $written) {
        $text = [System.IO.File]::ReadAllText($file.FullName)
        Write-LfText -Path $file.FullName -Text $text
        $bytes = [System.IO.File]::ReadAllBytes($file.FullName)
        $cr = ($bytes | Where-Object { $_ -eq 13 } | Measure-Object).Count
        if ($cr -ne 0) {
            Write-Host ('Стадия 7: в файле ' + $file.Name + ' остался возврат каретки, число ' + $cr)
            exit 11
        }
    }
    foreach ($file in ($written | Where-Object { $_.Extension -eq '.json' })) {
        try {
            Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json | Out-Null
        } catch {
            Write-Host ('Стадия 7: файл данных не разбирается: ' + $file.Name)
            exit 12
        }
    }
    Write-Host ('Стадия 7: записанных файлов ' + $written.Count + ', возвратов каретки нет, все файлы данных разбираются.')

    if (Test-Path -LiteralPath $stdout_log) {
        Write-Host '-- вывод рабочей программы --'
        Get-Content -LiteralPath $stdout_log | ForEach-Object { Write-Host ('  ' + $_) }
    }
    if ((Test-Path -LiteralPath $stderr_log) -and ((Get-Item -LiteralPath $stderr_log).Length -gt 0)) {
        Write-Host '-- сообщения об ошибках рабочей программы --'
        Get-Content -LiteralPath $stderr_log | ForEach-Object { Write-Host ('  ' + $_) }
    }

    if (Test-Path -LiteralPath $status_file) {
        $final = Get-Content -LiteralPath $status_file -Raw | ConvertFrom-Json
        Write-Host ('Исход прогона: ' + $final.execution_status)
        Write-Host ('Обучение: ' + $final.learning_validity)
        Write-Host ('Гипотеза: ' + $final.hypothesis_status)
    }

    exit $worker_exit
}
finally {
    if ($null -ne $claim_stream) { $claim_stream.Dispose() }
}
