# The only entry point of the ninety-ninth experiment.
# Passport P99-PRIMARY-01, queue row Q099 of the single index (line 141).
#
# The order is strictly this:
#   1. an exclusive claim before the first call to the model;
#   2. a check of an already existing finished result: we do not reissue an attempt
#      that took place;
#   3. an inventory of the fingerprints of the files being measured BEFORE the first build, with a comparison with
#      the published tip;
#   4. a build in release mode, the build logs are saved;
#   5. one launch, its exit code is returned outside;
#   6. a repeated inventory of the fingerprints after the run.
#
# Git is only read: rev-parse, ls-tree, hash-object, merge-base, rev-list.
# There is not a single changing command here.

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$host_dir   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P9901'
$result_dir = "$host_dir/results/attempt-0001"
$repo       = 'C:/Projects/llm_mvp_core'
$published  = 'a93f3cc5619'

New-Item -ItemType Directory -Force -Path $result_dir | Out-Null
New-Item -ItemType Directory -Force -Path "$result_dir/state" | Out-Null

function Say([string]$text) { Write-Host $text }

# ── 1. The exclusive claim ──────────────────────────────────────────────────
$claim_path = "$result_dir/entry.claim"
if (Test-Path -LiteralPath $claim_path) {
    Say "Заявка уже существует: $claim_path"
    Say (Get-Content -LiteralPath $claim_path -Raw)
} else {
    $claim = [ordered]@{
        experiment   = 'P99-PRIMARY-01'
        queue_row    = 'Q099'
        host         = $host_dir
        result       = $result_dir
        started_utc  = (Get-Date).ToUniversalTime().ToString('o')
        pid          = $PID
        machine      = $env:COMPUTERNAME
    } | ConvertTo-Json -Depth 5
    $stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew)
    $bytes  = [System.Text.Encoding]::UTF8.GetBytes($claim)
    $stream.Write($bytes, 0, $bytes.Length)
    $stream.Close()
    Say "Заявка создана до первого обращения к модели: $claim_path"
}

# ── 2. An already finished result? ──────────────────────────────────────────
$status_path = "$result_dir/status.json"
if (Test-Path -LiteralPath $status_path) {
    $existing = Get-Content -LiteralPath $status_path -Raw | ConvertFrom-Json
    if ($existing.execution_status -eq 'COMPLETED') {
        Say "Завершённый результат уже есть; состоявшуюся попытку не переиздаю."
        exit 0
    }
    Say "Найден незавершённый результат ($($existing.execution_status)); продолжаю эту же попытку."
}

# ── 3. The inventory of the fingerprints BEFORE the first build ─────────────
$measured = @(
    '01.Tokenizer/BpeTokenizer.cs',
    '01.Tokenizer/RegexSplitter.cs',
    '01.Tokenizer/Tokenizer.csproj',
    '09.Inference/TextGenerator.cs',
    '09.Inference/Sampler.cs',
    '09.Inference/Inference.csproj',
    '03.TransformerModel/LlmModel.cs',
    '03.TransformerModel/Config/ModelConfig.cs',
    '03.TransformerModel/TransformerModel.csproj',
    'experiments-v2/RP01-MICRO/P9901/Program.cs',
    'experiments-v2/RP01-MICRO/P9901/src/StrictDecode.cs',
    'experiments-v2/RP01-MICRO/P9901/Experiment.csproj',
    'experiments-v2/RP01-MICRO/P9901/Run-Experiment.ps1',
    'experiments-v2/RP01-MICRO/P9901/results/attempt-0001/prediction.md'
)

function Get-Manifest([string]$label) {
    Push-Location $repo
    try {
        $local_head     = (& git rev-parse HEAD) 2>$null
        $published_head = (& git rev-parse $published) 2>$null
        $base           = (& git merge-base HEAD $published) 2>$null
        $only_published = (& git rev-list --count "HEAD..$published") 2>$null
        $only_local     = (& git rev-list --count "$published..HEAD") 2>$null

        $rows = @()
        foreach ($rel in $measured) {
            $full = Join-Path $repo $rel
            $worktree = if (Test-Path -LiteralPath $full) { (& git hash-object -- $full) 2>$null } else { 'ОТСУТСТВУЕТ' }
            $in_local = (& git rev-parse "HEAD:$rel") 2>$null
            if ($LASTEXITCODE -ne 0) { $in_local = 'НЕТ В ЛОКАЛЬНОЙ ВЕРШИНЕ' }
            $in_published = (& git rev-parse "${published}:$rel") 2>$null
            if ($LASTEXITCODE -ne 0) { $in_published = 'НЕТ В ОПУБЛИКОВАННОЙ ВЕРШИНЕ' }
            $rows += [ordered]@{
                path                      = $rel
                worktree_object            = $worktree
                local_head_object          = $in_local
                published_head_object      = $in_published
                worktree_equals_published  = ($worktree -eq $in_published)
                worktree_equals_local_head = ($worktree -eq $in_local)
            }
        }

        return [ordered]@{
            label                    = $label
            taken_utc                = (Get-Date).ToUniversalTime().ToString('o')
            local_head               = $local_head
            published_head_requested = $published
            published_head_resolved  = $published_head
            common_ancestor          = $base
            commits_only_in_published = $only_published
            commits_only_in_local     = $only_local
            files                     = $rows
        }
    } finally { Pop-Location }
}

$before_manifest = Get-Manifest 'до первой сборки'
$before_manifest | ConvertTo-Json -Depth 6 |
    Set-Content -LiteralPath "$result_dir/source-manifest.json" -Encoding utf8NoBOM
Say "Опись отпечатков до первой сборки записана."
foreach ($row in $before_manifest.files) {
    if (-not $row.worktree_equals_published) {
        Say "  РАСХОЖДЕНИЕ с опубликованной вершиной: $($row.path)"
    }
}

# ── 4. The build in release mode ────────────────────────────────────────────
$build_log = "$result_dir/build-1.stdout.log"
$build_err = "$result_dir/build-1.stderr.log"
# Waiting for a child process with redirected output is deliberately NOT used
# here. The build leaves reusable compiler processes and build nodes
# alive; they inherit the redirected stream and keep it open, because of which
# the wait does not return although the build passed long ago. Therefore the call is direct, and
# the reuse of processes is switched off explicitly.
$build_watch = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet build "$host_dir/Experiment.csproj" -c Release --nologo `
    -nodeReuse:false /p:UseSharedCompilation=false 1> $build_log 2> $build_err
$build_exit = $LASTEXITCODE
$build_watch.Stop()

[ordered]@{
    command          = "dotnet build $host_dir/Experiment.csproj -c Release -nodeReuse:false /p:UseSharedCompilation=false"
    exit_code        = $build_exit
    elapsed_seconds  = [math]::Round($build_watch.Elapsed.TotalSeconds, 3)
    deadline_seconds = 600
    stdout_log       = $build_log
    stderr_log       = $build_err
} | ConvertTo-Json -Depth 4 |
    Set-Content -LiteralPath "$result_dir/build-1.receipt.json" -Encoding utf8NoBOM

if ($build_exit -ne 0) {
    Say "Сборка не прошла, код $build_exit. Журналы сохранены; прогон не начинался."
    [ordered]@{
        experiment       = 'P99-PRIMARY-01'
        execution_status = 'FAILED'
        stage            = 'build'
        exit_code        = $build_exit
    } | ConvertTo-Json -Depth 4 |
        Set-Content -LiteralPath "$result_dir/exit.json" -Encoding utf8NoBOM
    exit $build_exit
}
Say "Сборка прошла за $([math]::Round($build_watch.Elapsed.TotalSeconds,2)) секунд."

# ── 5. One launch ───────────────────────────────────────────────────────────
$dll = "$host_dir/bin/Release/net9.0/P9901Experiment.dll"
if (-not (Test-Path -LiteralPath $dll)) { throw "Собранная сборка не найдена: $dll" }

$run_out = "$result_dir/runtime.stdout.log"
$run_err = "$result_dir/runtime.stderr.log"
$run_watch = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet $dll $result_dir 1> $run_out 2> $run_err
$run_exit = $LASTEXITCODE
$run_watch.Stop()

# The peak of the working set and the processor time are measured by the experiment program itself
# from inside its process: an external wait for the process is not used here.
[ordered]@{
    command          = "dotnet $dll $result_dir"
    exit_code        = $run_exit
    elapsed_seconds  = [math]::Round($run_watch.Elapsed.TotalSeconds, 3)
    deadline_seconds = 1200
    stdout_log       = $run_out
    stderr_log       = $run_err
    process_cost_measured_where = "внутри программы опыта, поле process_cost в metrics.json"
} | ConvertTo-Json -Depth 4 |
    Set-Content -LiteralPath "$result_dir/runtime-process.json" -Encoding utf8NoBOM

Say "Прогон завершён, код выхода $run_exit, $([math]::Round($run_watch.Elapsed.TotalSeconds,2)) секунд."
Get-Content -LiteralPath $run_out -Encoding utf8 | ForEach-Object { Say "  $_" }

# ── 6. A repeated inventory after the run ───────────────────────────────────
$after_manifest = Get-Manifest 'после прогона'
$after_manifest | ConvertTo-Json -Depth 6 |
    Set-Content -LiteralPath "$result_dir/source-manifest-after.json" -Encoding utf8NoBOM

$changed = @()
for ($i = 0; $i -lt $before_manifest.files.Count; $i++) {
    if ($before_manifest.files[$i].worktree_object -ne $after_manifest.files[$i].worktree_object) {
        $changed += $before_manifest.files[$i].path
    }
}
if ($changed.Count -eq 0) {
    Say "Повторная опись: ни один измеряемый файл не изменился за прогон."
} else {
    Say "Повторная опись: изменились файлы: $($changed -join ', ')"
}

[ordered]@{
    experiment             = 'P99-PRIMARY-01'
    execution_status       = if ($run_exit -eq 0) { 'COMPLETED' } else { 'FAILED' }
    build_exit_code        = $build_exit
    runtime_exit_code      = $run_exit
    build_seconds          = [math]::Round($build_watch.Elapsed.TotalSeconds, 3)
    runtime_seconds        = [math]::Round($run_watch.Elapsed.TotalSeconds, 3)
    measured_files_changed = $changed
    finished_utc           = (Get-Date).ToUniversalTime().ToString('o')
} | ConvertTo-Json -Depth 4 |
    Set-Content -LiteralPath "$result_dir/exit.json" -Encoding utf8NoBOM

exit $run_exit
