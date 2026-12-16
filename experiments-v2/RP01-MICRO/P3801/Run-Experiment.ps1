# The launcher of experiment P38-PRIMARY-01, subcase P38.1, the check profile D07
# "can the theme of a piece of text be assigned by a trained route classifier, and
# does its answer come from the trained memory and not from the number of the piece".
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) a comparison of the executed product files immediately before the run:
#      the fingerprint of every file, the tip of the branch and the match with the design snapshot
#      of the passport. The same comparison is repeated once more already inside the worker process,
#      before the first lesson;
#   4) a build of only this owner in Release mode;
#   5) one run of the built assembly with its exit code returned; the ordinary output,
#      the error output and the return code are saved alongside and AT ONCE brought to
#      an encoding without carriage return characters.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P3801'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$design_pin  = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"

# The tip of the branch at the moment of the first reading of the product sources by the executor.
$first_read_head = 'c936cadfc446804a607b458cbab54a2db4c1aa6b'

# The fingerprints of the product files at the moment of the FIRST reading, before the experiment owner
# was written. The state right before the build is compared with them.
$first_read_pins = [ordered]@{
    '29.SemanticCompiler/Routing/RouteClassifier.cs'              = 'c89562f8ed2fb4c4fdc7230d8962ffab5e53edcfa86da0fffebc2acf763ebc15'
    '23.SemanticCompilerAdapter/AttributedSegmentRouter.cs'       = '34e731ff2ed6607ed65bcacf4c1a5d3c227bf908a45cb1738d93f846e1492a0f'
    '23.SemanticCompilerAdapter/DomainClassifierUnit.cs'          = '278c243f8fc3337f6d40a55e5744ec7f57a1a93d1c19d8f41ea9ae2d60e78208'
    '29.SemanticCompiler/Development/DevelopmentPromptCompiler.cs' = '3fd8cfb45c9e66d2f2e7e9a16fe8dcf7c50d5e162a444becb73493be4e71fab4'
    '35.ExperimentsV2/Experiments/E24AttributedRouter.cs'         = 'b9a2a434fc073c64a73f3963818fd716844273ed25306c3cc36f0b407e6820c3'
    '12.SemanticCompiler/Routing/RouteClassifier.cs'              = 'efa76e88adf32c51f896f5128ace7910a1f910a282d103e33689da22495e0e7e'
}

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
$claim_writer.WriteLine("experiment=P38-PRIMARY-01 subcase=P38.1 profile=D07")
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

# ── 3. Comparing the product sources immediately before the run ───────────────
$all_pins_match = $true
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$result_root/head.txt" -Text $head

    $rows = @()
    foreach ($relative in $first_read_pins.Keys) {
        $expected = $first_read_pins[$relative]
        $full = Join-Path $repository $relative
        $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
        $blob = (& git hash-object -- $relative).Trim()

        $snapshot_blob = (& git rev-parse "${design_pin}:${relative}" 2>$null)
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($snapshot_blob)) {
            $snapshot_blob = 'ОТСУТСТВУЕТ В СНИМКЕ'
        } else {
            $snapshot_blob = $snapshot_blob.Trim()
        }

        $committed_blob = (& git rev-parse "HEAD:${relative}" 2>$null)
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($committed_blob)) {
            $committed_blob = 'ОТСУТСТВУЕТ В ВЕРШИНЕ ВЕТКИ'
        } else {
            $committed_blob = $committed_blob.Trim()
        }

        $same = ($actual -eq $expected)
        if (-not $same) { $all_pins_match = $false }

        $rows += [ordered]@{
            path                       = $relative
            sha256_now                 = $actual
            sha256_at_first_read       = $expected
            content_same_as_first_read = $same
            git_blob_now               = $blob
            git_blob_at_head           = $committed_blob
            uncommitted_change_present = ($committed_blob -ne $blob)
            design_snapshot_git_blob   = $snapshot_blob
            same_as_design_snapshot    = ($snapshot_blob -eq $blob)
        }
    }

    $reconciliation = [ordered]@{
        taken_at                      = 'непосредственно перед сборкой и прогоном, до первого урока'
        why                           = 'результат про код, которого уже нет, непригоден; в репозитории параллельно работает второй исполнитель'
        head_at_run                   = $head
        head_at_first_read            = $first_read_head
        head_changed_since_first_read = ($head -ne $first_read_head)
        design_snapshot               = $design_pin
        all_files_same_as_first_read  = $all_pins_match
        files                         = $rows
        executed_from_product         = @(
            '29.SemanticCompiler/Routing/RouteClassifier.cs — обучаемый классификатор маршрута, плечо B',
            '23.SemanticCompilerAdapter/AttributedSegmentRouter.cs — размечающий маршрутизатор, плечо A',
            '23.SemanticCompilerAdapter/DomainClassifierUnit.cs — собственный классификатор плеча A',
            '29.SemanticCompiler/Development/DevelopmentPromptCompiler.cs — компилятор подсказок, подготовка плеча A',
            '12.SemanticCompiler/Routing/RouteClassifier.cs — другой одноимённый классификатор, к которому обращается плечо A'
        )
        copied_into_experiment        = @(
            'узкая копия участка: src/P3801E24SegmentInputBridge.cs — сопоставление полей из закрытого метода BuildSegmentInputs (35.ExperimentsV2/Experiments/E24AttributedRouter.cs, строки 192-203); заголовок копии называет источник, дату, отпечаток, построчно скопированное и не перенесённое'
        )
    }
    Write-LfText -Path "$result_root/product-source-reconciliation.json" -Text ($reconciliation | ConvertTo-Json -Depth 8)
    Write-Host "сверка перед прогоном: вершина ветки $head"
    Write-Host "сверка перед прогоном: все продуктовые файлы совпали с первым чтением — $all_pins_match"

    if (-not $all_pins_match) {
        Write-Host 'ОСТАНОВКА: продуктовый исходник изменился за время подготовки'
        $released = [ordered]@{
            released_utc      = [DateTime]::UtcNow.ToString('o')
            reason            = 'сверка перед сборкой показала другое содержимое продуктового файла; ни одного урока и ни одного обращения к механизму не выполнено'
            lessons_presented = 0
            calls             = 0
            pid               = $PID
        }
        Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
        Remove-Item -LiteralPath $claim_path -Force
        exit 8
    }

    # An extract of those lines of the originals on which the analysis of the experiment relies.
    # The line numbers are NOT hard-wired: they are searched by text so that someone else's edit does not throw them off.
    $pin_specs = @(
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = 'private readonly List<(int[] Predicates, Domain Domain)> _train'; why = 'обучаемая память единицы — закрытый список пар «признаки, тема»' },
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = 'public RouteClassifier(ICompilerStorage storage'; why = 'конструктор: заданное число соседей; паспорт назначает 1 и значение передаётся явно (по умолчанию 5)' },
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = 'public Domain Classify(string[] tokens)'; why = 'ОБЫЧНАЯ перегрузка: тридцать третий опыт доказал, что обученную память она не читает вовсе. В этом опыте не вызывается ни разу' },
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = 'public void Train('; why = 'писатель памяти Train — настоящее обучение этой единицы' },
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = '_train.Clear()'; why = 'память очищается целиком, поэтому шесть уроков — это ОДНА подгонка, а не шесть добавлений' },
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = 'public OperationResult<Domain> Classify(int[] predicates)'; why = 'ПРОВЕРЯЕМАЯ ПЕРЕГРУЗКА: именно она читает обученную память и именно её вызывает плечо B' },
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = 'if (_train.Count == 0)'; why = 'ветка пустой памяти: отказ NOT_TRAINED. Это настоящий ответ продуктового объекта на холодной панели' },
        @{ file = '29.SemanticCompiler/Routing/RouteClassifier.cs'; needle = '.OrderBy(t => JaccardDist'; why = 'поиск ближайших соседей мерой Жаккара по числовым признакам' },
        @{ file = '23.SemanticCompilerAdapter/AttributedSegmentRouter.cs'; needle = 'public AttributedSegmentDocument[] Route('; why = 'читатель плеча A: именно этот метод вызывает исходный путь разметки E24' },
        @{ file = '23.SemanticCompilerAdapter/AttributedSegmentRouter.cs'; needle = 'var domain = segment.ExistingDomain is { } existing'; why = 'КЛЮЧЕВАЯ СТРОКА ПЛЕЧА A: заранее известная тема куска имеет приоритет над собственным классификатором маршрутизатора' },
        @{ file = '23.SemanticCompilerAdapter/AttributedSegmentRouter.cs'; needle = 'private readonly DomainClassifierUnit _classifier'; why = 'плечо A обращается к СВОЕМУ классификатору, а не к обучаемому классификатору проекта 29' },
        @{ file = '23.SemanticCompilerAdapter/DomainClassifierUnit.cs'; needle = 'private readonly SemanticCompiler.RouteClassifier _classifier'; why = 'подтверждение того, что собственный классификатор плеча A — это ДРУГОЙ одноимённый класс из проекта 12, а не обучаемый класс проекта 29' },
        @{ file = '35.ExperimentsV2/Experiments/E24AttributedRouter.cs'; needle = 'var routing = attributedRouter.Route(BuildSegmentInputs'; why = 'исходный путь разметки E24: компиляция подсказки, затем размечающий маршрутизатор. Плечо A повторяет именно эту последовательность' },
        @{ file = '35.ExperimentsV2/Experiments/E24AttributedRouter.cs'; needle = 'if (files.Count < 4)'; why = 'почему публичный метод Run здесь неприменим: он требует не меньше четырёх файлов и работает по своим жёстко зашитым примерам' }
    )

    $pin_rows = @()
    foreach ($spec in $pin_specs) {
        $file_lines = Get-Content -LiteralPath (Join-Path $repository $spec.file)
        $found = $null
        for ($i = 0; $i -lt $file_lines.Count; $i++) {
            if ($file_lines[$i].Contains($spec.needle)) { $found = $i; break }
        }
        if ($null -eq $found) {
            $pin_rows += [ordered]@{ file = $spec.file; line = -1; text = 'НЕ НАЙДЕНО В ТЕКУЩЕМ ИСХОДНИКЕ'; needle = $spec.needle; why = $spec.why }
        } else {
            $pin_rows += [ordered]@{ file = $spec.file; line = $found + 1; text = $file_lines[$found].Trim(); needle = $spec.needle; why = $spec.why }
        }
    }
    Write-LfText -Path "$result_root/product-source-pins.json" -Text (([ordered]@{
        established_by = 'чтение исполняемых исходников непосредственно перед прогоном, до первого урока'
        note           = 'номера строк найдены поиском по тексту, а не зашиты: параллельная правка чужого исполнителя их сдвинуть не может'
        pinned_lines   = $pin_rows
    }) | ConvertTo-Json -Depth 8)
    Write-Host "выписаны опорные строки исходного кода: $($pin_rows.Count)"

    # The fingerprints of the files of the experiment owner itself.
    $own_files = @(
        'experiments-v2/RP01-MICRO/P3801/Experiment.csproj',
        'experiments-v2/RP01-MICRO/P3801/Program.cs',
        'experiments-v2/RP01-MICRO/P3801/src/P3801Fixtures.cs',
        'experiments-v2/RP01-MICRO/P3801/src/P3801IsolatedCompilerContracts.cs',
        'experiments-v2/RP01-MICRO/P3801/src/P3801E24SegmentInputBridge.cs',
        'experiments-v2/RP01-MICRO/P3801/Run-Experiment.ps1'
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
        copied_product_lines  = 4
        copied_product_source = 'узкая копия сопоставления полей в src/P3801E24SegmentInputBridge.cs; заголовок копии перечисляет скопированное построчно и то, что не перенесено'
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
        calls             = 0
        pid               = $PID
    }
    Write-LfText -Path "$result_root/claim-released-before-any-training.json" -Text ($released | ConvertTo-Json -Depth 3)
    Remove-Item -LiteralPath $claim_path -Force
    Write-Host 'ОСТАНОВКА: сборка не прошла; прогон не выполняется, заявка освобождена до любого обучения'
    exit 7
}

# ── 5. One run of the built assembly ──────────────────────────────────────────
# The ordinary output and the error output are saved SEPARATELY, next to the return code, and
# are at once brought to the common rule of the repository: UTF-8 without a byte order
# mark and only LF. The redirected streams come with Windows line
# endings, so the normalisation is performed in the same run and not after the event.
Write-Host 'прогон опыта'
$run_started = Get-Date
$stdout_path = "$result_root/run-stdout.log"
$stderr_path = "$result_root/run-stderr.log"
$process = Start-Process -FilePath 'dotnet' `
    -ArgumentList @("$host_root/bin/Release/net9.0/P3801Experiment.dll") `
    -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $stdout_path `
    -RedirectStandardError $stderr_path
$run_code = $process.ExitCode
$run_seconds = ((Get-Date) - $run_started).TotalSeconds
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
