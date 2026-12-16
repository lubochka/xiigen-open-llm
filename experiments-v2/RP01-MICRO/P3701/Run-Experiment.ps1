# The launcher of experiment P37-PRIMARY-01, subcase P37.1, the check profile D07
# "does the router of data sets give someone else's label for a query without a single
# feature, and does this answer depend on the order in which the lessons were put into the memory".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) A COMPARISON OF THE EXECUTED PRODUCT SOURCE IMMEDIATELY BEFORE
#      THE RUN: the fingerprint of the file, the tip of the branch and which version of the divisor
#      of the vote threshold lies in it. Another executor was editing this file in parallel,
#      so the comparison is mandatory and is repeated once more already
#      inside the worker process;
#   4) a build of only this owner in Release mode;
#   5) one run of the built assembly with its exit code returned, with the
#      ordinary output, the error output and the return code saved separately.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3701'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$design_pin  = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The fingerprint of the product file at the moment of the FIRST reading by the executor, before
# the experiment owner was written. The state right before the run is compared with it.
$first_read_sha256   = '7c425fac42bdffbf6164e6f28a28a198fc2b32d91cb4776c46ade31c7802f17e'
$first_read_git_blob = '6dff162dc711636df7a9b6247e69dd8110bb714e'
$first_read_head     = '6aec654a9e692753b1eebb2b15e2a6af9a613bf8'

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# One way of writing text: UTF-8 without a byte order mark, line feeds only
# LF, without trailing spaces, from the first write and not after the event.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# ── 1. The exclusive claim: a second simultaneous launch is impossible ───────
if (Test-Path -LiteralPath $claim_path) {
    Write-Host "ОСТАНОВКА: заявка на выполнение уже существует: $claim_path"
    Write-Host (Get-Content -LiteralPath $claim_path -Raw)
    exit 3
}
$claim_stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
$claim_writer = New-Object System.IO.StreamWriter($claim_stream, (New-Object System.Text.UTF8Encoding($false)))
$claim_writer.NewLine = "`n"
$claim_writer.WriteLine("experiment=P37-PRIMARY-01 subcase=P37.1 profile=D07")
$claim_writer.WriteLine("started_utc=$([DateTime]::UtcNow.ToString('o'))")
$claim_writer.WriteLine("pid=$PID")
$claim_writer.WriteLine("host=$host_root")
$claim_writer.WriteLine("results=$result_root")
$claim_writer.Flush()
$claim_writer.Dispose()
$claim_stream.Dispose()
Write-Host "заявка на выполнение создана: $claim_path"

# ── 2. Do not reissue an attempt already paid for ─────────────────────────────
if (Test-Path -LiteralPath $status_path) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
    exit 4
}

# ── 3. Comparing the product source immediately before the run ────────────────
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$result_root/head.txt" -Text $head

    $product_relative = '22.AgentAlgorithms/Context/PredicateDatasetRouter.cs'
    $product_full = Join-Path $repository $product_relative

    $product_sha = (Get-FileHash -LiteralPath $product_full -Algorithm SHA256).Hash.ToLowerInvariant()
    $product_blob = (& git hash-object -- $product_relative).Trim()
    $snapshot_blob = (& git rev-parse "${design_pin}:${product_relative}" 2>$null)
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($snapshot_blob)) {
        $snapshot_blob = 'ОТСУТСТВУЕТ В СНИМКЕ'
    } else {
        $snapshot_blob = $snapshot_blob.Trim()
    }

    # Whether this file is committed right now, or the edit still lies in the working tree.
    $committed_blob = (& git rev-parse "HEAD:${product_relative}" 2>$null)
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($committed_blob)) {
        $committed_blob = 'ОТСУТСТВУЕТ В ВЕРШИНЕ ВЕТКИ'
    } else {
        $committed_blob = $committed_blob.Trim()
    }

    # Which version of the divisor of the vote threshold lies in the file right now.
    $product_text = [System.IO.File]::ReadAllText($product_full)
    $divisor_new = $product_text.Contains('votes > actualNeighbourCount / 2')
    $divisor_old = $product_text.Contains('votes > _k / 2')
    if ($divisor_new -and -not $divisor_old) {
        $divisor_human = 'НОВЫЙ: сравнение с половиной фактически найденного числа соседей (votes > actualNeighbourCount / 2)'
    } elseif ($divisor_old -and -not $divisor_new) {
        $divisor_human = 'СТАРЫЙ: сравнение с половиной заданного числа соседей (votes > _k / 2)'
    } elseif ($divisor_old -and $divisor_new) {
        $divisor_human = 'НЕОДНОЗНАЧНО: в файле найдены оба сравнения'
    } else {
        $divisor_human = 'НЕ РАСПОЗНАН: ни одного из двух известных сравнений в файле нет'
    }

    $reconciliation = [ordered]@{
        taken_at                     = 'непосредственно перед сборкой и прогоном, до первого урока'
        why                          = 'этот же продуктовый файл параллельно правил другой исполнитель: результат про код, которого уже нет, непригоден'
        path                         = $product_relative
        head_at_run                  = $head
        head_at_first_read           = $first_read_head
        head_changed_since_first_read = ($head -ne $first_read_head)
        current_sha256               = $product_sha
        first_read_sha256            = $first_read_sha256
        content_same_as_first_read   = ($product_sha -eq $first_read_sha256)
        current_git_blob             = $product_blob
        first_read_git_blob          = $first_read_git_blob
        committed_git_blob_at_head   = $committed_blob
        change_is_still_uncommitted  = ($committed_blob -ne $product_blob)
        design_snapshot              = $design_pin
        design_snapshot_git_blob     = $snapshot_blob
        same_as_design_snapshot      = ($snapshot_blob -eq $product_blob)
        divisor_version_measured     = $divisor_human
        divisor_new_actual_neighbours = $divisor_new
        divisor_old_assigned_k       = $divisor_old
        copy_in_experiment_snapped_from = 'НОВЫЙ делитель (votes > actualNeighbourCount / 2)'
        copy_still_line_for_line     = ($divisor_new -and -not $divisor_old)
        executed_in_this_run         = @($product_relative)
        copied_into_experiment       = @('узкая копия участка чтения: src/P3701EmptyQueryReader.cs — заголовок копии называет источник, дату, отпечаток, скопированные строки и то, что не перенесено')
    }
    Write-LfText -Path "$result_root/product-source-reconciliation.json" -Text ($reconciliation | ConvertTo-Json -Depth 6)
    Write-Host "сверка перед прогоном: отпечаток $product_sha"
    Write-Host "сверка перед прогоном: вершина ветки $head"
    Write-Host "сверка перед прогоном: делитель — $divisor_human"
    Write-Host "сверка перед прогоном: содержимое совпало с первым чтением — $($product_sha -eq $first_read_sha256)"

    if (-not ($divisor_new -and -not $divisor_old)) {
        # The copy of the reader was taken from the state with the new divisor. If the product has become
        # different, the copy has stopped being line by line: there is nothing to measure.
        Write-Host 'ОСТАНОВКА: продуктовый исходник не совпал с состоянием, с которого снята узкая копия читателя'
        $released = [ordered]@{
            released_utc      = [DateTime]::UtcNow.ToString('o')
            reason            = 'сверка перед сборкой показала другую версию делителя; ни одного урока и ни одного предсказания не выполнено'
            lessons_presented = 0
            predictions       = 0
            pid               = $PID
        }
        Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
        Remove-Item -LiteralPath $claim_path -Force
        exit 8
    }

    # An extract of those lines of the original on which the analysis of the experiment relies.
    # The line numbers are NOT hard-wired: they are searched by text so that someone else's edit does not throw them off.
    $file_lines = Get-Content -LiteralPath $product_full
    $pin_specs = @(
        @{ needle = 'public static readonly string[] DatasetNames'; why = 'открытый перечень корзин: ИМЕННО отсюда взята позиция каждой метки, а не из головы исполнителя' },
        @{ needle = '["Generic", "CSharp"'; why = 'сами имена корзин: Generic, CSharp, TypeScript, BugFix, Orchestration, Tests' },
        @{ needle = 'private readonly List<(int[] Predicates, bool[] Datasets)> _train'; why = 'обучаемая память единицы — закрытый список пар «признаки, метки»' },
        @{ needle = 'public PredicateDatasetRouter(int k = 3'; why = 'конструктор: заданное число соседей; паспорт назначает 1 и значение передаётся явно (по умолчанию 3)' },
        @{ needle = 'public void Train('; why = 'писатель памяти Train — настоящее обучение этой единицы' },
        @{ needle = '_train.AddRange(examples)'; why = 'в память кладутся ровно те строки и ровно в том порядке, который передал вызывающий код: отсюда и берётся разница двух настроек' },
        @{ needle = 'public bool[] Predict('; why = 'читатель Predict — он и есть читатель A' },
        @{ needle = 'if (_train.Count == 0)'; why = 'ветка пустой памяти: «все шесть наборов истинны». Она даёт настоящий ответ холодной панели' },
        @{ needle = '.OrderBy(row => JaccardDistance'; why = 'ПРОВЕРЯЕМАЯ СТРОКА: устойчивая сортировка по расстоянию. При равных расстояниях порядок остаётся порядком укладки — это и есть проверяемая зависимость от порядка' },
        @{ needle = '.Take(_k)'; why = 'при k = 1 берётся ровно один ближайший сосед, поэтому ответ равен метке этого соседа' },
        @{ needle = 'result[index] = votes >'; why = 'ПРОВЕРЯЕМАЯ СТРОКА: порог голосования и его делитель — именно его параллельно менял другой исполнитель' },
        @{ needle = 'private static double JaccardDistance'; why = 'мера Жаккара между наборами признаков; закрыта, поэтому в узкой копии повторена дословно' },
        @{ needle = 'return union == 0 ? 0.0'; why = 'при пустом запросе пересечение равно нулю, а объединение равно числу признаков урока: расстояние до КАЖДОГО урока одинаково' }
    )

    $pin_rows = @()
    foreach ($spec in $pin_specs) {
        $found = $null
        for ($i = 0; $i -lt $file_lines.Count; $i++) {
            if ($file_lines[$i].Contains($spec.needle)) { $found = $i; break }
        }
        if ($null -eq $found) {
            $pin_rows += [ordered]@{ line = -1; text = 'НЕ НАЙДЕНО В ТЕКУЩЕМ ИСХОДНИКЕ'; needle = $spec.needle; why = $spec.why }
        } else {
            $pin_rows += [ordered]@{ line = $found + 1; text = $file_lines[$found].Trim(); needle = $spec.needle; why = $spec.why }
        }
    }
    $pin_doc = [ordered]@{
        established_by = 'чтение исполняемого исходника непосредственно перед прогоном, до первого урока'
        note           = 'номера строк найдены поиском по тексту, а не зашиты: параллельная правка другого исполнителя их сдвинуть не может'
        file           = $product_relative
        total_lines    = $file_lines.Count
        pinned_lines   = $pin_rows
    }
    Write-LfText -Path "$result_root/product-source-pins.json" -Text ($pin_doc | ConvertTo-Json -Depth 8)
    Write-Host "выписаны опорные строки исходного кода: $($pin_rows.Count)"

    # The fingerprints of the files of the experiment owner itself.
    $own_files = @(
        'experiments-v2/RP01-MICRO/P3701/Experiment.csproj',
        'experiments-v2/RP01-MICRO/P3701/Program.cs',
        'experiments-v2/RP01-MICRO/P3701/src/P3701EmptyQueryReader.cs',
        'experiments-v2/RP01-MICRO/P3701/Run-Experiment.ps1'
    )
    $own_rows = @()
    foreach ($relative in $own_files) {
        $own_rows += [ordered]@{
            path   = $relative
            sha256 = (Get-FileHash -LiteralPath (Join-Path $repository $relative) -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    Write-LfText -Path "$result_root/source-hashes.json" -Text (([ordered]@{
        host_files            = $own_rows
        head                  = $head
        taken_before          = 'сборки и первого урока'
        copied_product_lines  = 18
        copied_product_source = 'узкая копия участка чтения в src/P3701EmptyQueryReader.cs; заголовок копии перечисляет скопированные строки и то, что не перенесено'
        product_source_sha256 = $product_sha
    }) | ConvertTo-Json -Depth 5)
}
finally {
    Pop-Location
}

# ── 4. A build of only this experiment owner ──────────────────────────────────
Write-Host 'сборка хозяина опыта в режиме Release'
$build_started = Get-Date
$build_output = & dotnet build "$host_root/Experiment.csproj" -c Release --nologo 2>&1
$build_code = $LASTEXITCODE
$build_output | ForEach-Object { Write-Host $_ }
Write-LfText -Path $build_log -Text (($build_output | ForEach-Object { "$_" }) -join "`n")
$build_seconds = ((Get-Date) - $build_started).TotalSeconds
Write-Host "сборка завершена за $([math]::Round($build_seconds, 1)) с, код выхода $build_code"
if ($build_code -ne 0) {
    # Up to this line only the claim, the check of the acceptance document and
    # the comparison of the sources were performed: not a single lesson and not a single call to the mechanism.
    # Therefore a failed build is NOT a spent attempt of the experiment, and
    # the claim created by this same call is released.
    $released = [ordered]@{
        released_utc      = [DateTime]::UtcNow.ToString('o')
        reason            = 'сборка не прошла до любого урока и любого обращения к механизму'
        build_exit_code   = $build_code
        lessons_presented = 0
        predictions       = 0
        pid               = $PID
    }
    Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
    Remove-Item -LiteralPath $claim_path -Force
    Write-Host 'ОСТАНОВКА: сборка не прошла; прогон не выполняется, заявка освобождена до любого обучения'
    exit 7
}

# ── 5. One run of the built assembly ──────────────────────────────────────────
# The ordinary output and the error output are saved SEPARATELY, next to the return code.
Write-Host 'прогон опыта'
$run_started = Get-Date
$stdout_path = "$result_root/run-stdout.log"
$stderr_path = "$result_root/run-stderr.log"
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @("$host_root/bin/Release/net9.0/P3701Experiment.dll") `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdout_path `
    -RedirectStandardError $stderr_path
$run_code = $process.ExitCode
$run_seconds = ((Get-Date) - $run_started).TotalSeconds
# The redirected streams come with Windows line endings (CRLF). The text in
# them does not change, but it is stored by the common rule of the repository: UTF-8 without
# a byte order mark and only LF. We normalise both streams right after the run.
foreach ($stream_path in @($stdout_path, $stderr_path)) {
    if (Test-Path -LiteralPath $stream_path) {
        $stream_text = [System.IO.File]::ReadAllText($stream_path)
        Write-LfText -Path $stream_path -Text $stream_text
    }
}
Write-LfText -Path "$result_root/run-exitcode.txt" -Text "$run_code"
Write-Host "прогон завершён за $([math]::Round($run_seconds, 1)) с, код выхода $run_code"
if (Test-Path -LiteralPath $stdout_path) {
    Get-Content -LiteralPath $stdout_path -Encoding UTF8 | ForEach-Object { Write-Host $_ }
}

$timing = [ordered]@{
    build_seconds      = $build_seconds
    run_seconds        = $run_seconds
    total_seconds      = $build_seconds + $run_seconds
    build_deadline_sec = 600
    run_deadline_sec   = 900
    total_deadline_sec = 1800
    build_exit_code    = $build_code
    run_exit_code      = $run_code
}
Write-LfText -Path "$result_root/timing.json" -Text ($timing | ConvertTo-Json -Depth 4)

exit $run_code
