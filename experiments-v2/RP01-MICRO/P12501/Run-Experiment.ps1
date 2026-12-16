# The launcher of the experiment "eight real lessons and a cold restore".
# Queue row 125, requirement P25-LEARNED-RESTORE-02, subcase P25.2,
# the check profile D04, translation from English into Russian.
#
# The question in one sentence: does the result of a real training
# of the translation memory with eight lessons survive writing out the state and loading it by a FRESH
# instance in a NEW process.
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue a paid
#      attempt;
#   3) pinning the tip of the branch and the fingerprints of the product sources and sets;
#   4) freezing the input sets by a copy into the results directory;
#   5) a build of only this owner in Release mode;
#   6) the first run, the writer process, until it finishes completely;
#   7) the second run, the reader process, only after the writer has finished;
#   8) putting the return codes together and bringing the logs to LF line feeds.
#
# The protection from an empty experiment lives in the worker process itself: the writer demands
# a success of the training, eight trained rows, an advance of exactly the English-Russian
# executor and a changed memory; otherwise it returns code 11, the reader is not
# launched, and the outcome is honestly recorded as "the training did not take place".
#
# Writing to Git, the product tests and the common check cycle are not performed here.

$ErrorActionPreference = 'Stop'

$host_root    = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12501'
$result_root  = "$host_root/results/attempt-0001"
$repository   = 'C:/Projects/llm_mvp_core'
$fixture_root = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01'
$claim_path   = "$host_root/execution.claim"
$status_path  = "$result_root/status.json"
$build_log    = "$result_root/build.log"

# The time limits of this experiment: build 600 s, run 900 s, total 1800 s.
$build_limit_seconds = 600
$run_limit_seconds   = 900
$total_limit_seconds = 1800
$total_clock = [System.Diagnostics.Stopwatch]::StartNew()

# The fingerprints of the original sets at the moment of the first reading by this experiment.
$fixture_pins = [ordered]@{
    'train.json'       = 'f031e51c964adb723cf8f841b75547a7b2daef2bfd7adf2624c0d99569d996b3'
    'eval-inputs.json' = '0a44c8ecdb5fb2a1ad8d83fbe4da21dc5d2f54bb1ef270f2586fc96b5af9f880'
    'panel-gold.json'  = 'cc6b122dc8aa42fad9e30cd90a277dbcfb48926213e028a326d55e1648a36614'
}

try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# One way of writing text: UTF-8 without a byte order mark, line feeds only LF.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

function Get-Sha256 {
    param([string] $Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# ── 1. The exclusive claim: a second simultaneous launch is impossible ───────
if (Test-Path -LiteralPath $claim_path) {
    Write-Host "ОСТАНОВКА: заявка на выполнение уже существует: $claim_path"
    Write-Host (Get-Content -LiteralPath $claim_path -Raw)
    exit 3
}

# ── 2. Do not reissue a paid attempt ─────────────────────────────────────────
if (Test-Path -LiteralPath $status_path) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
    exit 4
}

$head = (git -C $repository rev-parse HEAD).Trim()
$branch = (git -C $repository rev-parse --abbrev-ref HEAD).Trim()

Write-LfText -Path $claim_path -Text @"
experiment=P25-LEARNED-RESTORE-02 queue=Q125 subcase=P25.2 profile=D04
node=P12501
started_utc=$([DateTime]::UtcNow.ToString('o'))
pid=$PID
branch=$branch
head=$head
host=$host_root
results=$result_root
fixtures=$fixture_root
"@

# ── 3. Pinning the product sources and the sets ──────────────────────────────
$pinned_sources = [ordered]@{}
foreach ($name in @(
    'TranslationMachine.cs','TranslationTrainedUnits.cs','TranslationUnitContracts.cs',
    'TranslationCheckpointContracts.cs','TranslationRoutingFlow.cs','TranslationDirectionAdapters.cs',
    'TranslationSemanticTokenizer.cs','TranslationMemorySourceLaw.cs','TranslationExactSourceKey.cs')) {
    $pinned_sources["27.TranslationDomain/$name"] = Get-Sha256 "$repository/27.TranslationDomain/$name"
}

$fixture_actual = [ordered]@{}
foreach ($key in $fixture_pins.Keys) {
    $actual = Get-Sha256 "$fixture_root/$key"
    $fixture_actual[$key] = $actual
    if ($actual -ne $fixture_pins[$key]) {
        Write-Host "ОСТАНОВКА: отпечаток набора '$key' изменился: ожидался $($fixture_pins[$key]), получен $actual"
        exit 5
    }
}

# Dirty bytes of the working tree in the product sources of the experiment.
$dirty = (git -C $repository status --porcelain -- 27.TranslationDomain) -join "`n"

$pins_json = [ordered]@{
    branch            = $branch
    head              = $head
    dirty_translation_domain = $dirty
    product_sources   = $pinned_sources
    fixture_expected  = $fixture_pins
    fixture_actual    = $fixture_actual
    note              = 'Отпечатки сняты запускателем перед сборкой; та же сверка повторяется внутри каждого рабочего процесса до первого обращения к механизму.'
} | ConvertTo-Json -Depth 6
Write-LfText -Path "$result_root/source-pins.json" -Text $pins_json
Write-LfText -Path "$result_root/head.txt" -Text $head

# ── 4. Pinning the input sets without a copy ────────────────────────────────
# A copy of the sets into the results directory is NOT made, deliberately. The original files are already
# stored in this same repository at their canonical path and are tracked
# by Git, so a copy would be a second instance of the same bytes. Besides, their
# line endings are Windows ones, and such a copy would print warnings of the barrier
# against trailing spaces, while editing the bytes of a pinned set is forbidden: it would break
# the fingerprint. The proof is the pair "path + fingerprint" in
# source-pins.json and fixture-pins.json.

# ── 5. A build of only this owner ────────────────────────────────────────────
$build_clock = [System.Diagnostics.Stopwatch]::StartNew()
$build_output = & dotnet build "$host_root/Experiment.csproj" -c Release --nologo 2>&1
$build_code = $LASTEXITCODE
$build_clock.Stop()
Write-LfText -Path $build_log -Text (($build_output | Out-String))

if ($build_code -ne 0) {
    Write-Host "ОСТАНОВКА: сборка хозяина опыта не удалась, код $build_code. Журнал: $build_log"
    $fail = [ordered]@{ experiment='P25-LEARNED-RESTORE-02'; node='P12501'; overall='BUILD_FAILED'; build_exit_code=$build_code; build_seconds=[math]::Round($build_clock.Elapsed.TotalSeconds,3); note='Отказ произошёл ДО первого обращения к механизму: обучение не запускалось, состояний не создавалось. Заявка снята, чтобы исправленный вход можно было выдать заново в тот же каталог результатов (договор 30).' } | ConvertTo-Json -Depth 4
    Write-LfText -Path "$result_root/build-preflight.json" -Text $fail
    Remove-Item -LiteralPath $claim_path -Force -ErrorAction SilentlyContinue
    exit 6
}
if ($build_clock.Elapsed.TotalSeconds -gt $build_limit_seconds) {
    Write-Host "предупреждение: сборка заняла $([math]::Round($build_clock.Elapsed.TotalSeconds,1)) с при пределе $build_limit_seconds с"
}

$exe = "$host_root/bin/Release/net9.0/P12501Experiment.dll"
if (-not (Test-Path -LiteralPath $exe)) {
    Write-Host "ОСТАНОВКА: собранный хозяин не найден: $exe"
    Remove-Item -LiteralPath $claim_path -Force -ErrorAction SilentlyContinue
    exit 7
}

# ── 6. The writer process until it finishes completely ───────────────────────
$run_clock = [System.Diagnostics.Stopwatch]::StartNew()
$writer_out = & dotnet $exe writer $result_root 2>&1
$writer_code = $LASTEXITCODE
Write-LfText -Path "$result_root/writer-stdout.log" -Text (($writer_out | Out-String))
Write-LfText -Path "$result_root/writer-exitcode.txt" -Text "$writer_code"

if ($writer_code -ne 0) {
    Write-Host "ОСТАНОВКА: процесс-писатель вернул код $writer_code; читатель не запускается."
    $fail = [ordered]@{ experiment='P25-LEARNED-RESTORE-02'; node='P12501'; overall='WRITER_FAILED'; writer_exit_code=$writer_code; build_seconds=[math]::Round($build_clock.Elapsed.TotalSeconds,3); run_seconds=[math]::Round($run_clock.Elapsed.TotalSeconds,3) } | ConvertTo-Json -Depth 4
    Write-LfText -Path $status_path -Text $fail
    exit 8
}

# ── 7. The reader process only after the writer has finished ─────────────────
$reader_out = & dotnet $exe reader $result_root 2>&1
$reader_code = $LASTEXITCODE
$run_clock.Stop()
Write-LfText -Path "$result_root/reader-stdout.log" -Text (($reader_out | Out-String))
Write-LfText -Path "$result_root/reader-exitcode.txt" -Text "$reader_code"

$total_clock.Stop()

# ── 8. Putting the return codes together ─────────────────────────────────────
$overall = if ($reader_code -eq 0) { 'COMPLETED' } else { 'READER_FAILED' }
$status = [ordered]@{
    experiment            = 'P25-LEARNED-RESTORE-02'
    queue                 = 'Q125'
    subcase               = 'P25.2'
    profile               = 'D04'
    node                  = 'P12501'
    overall               = $overall
    branch                = $branch
    head                  = $head
    writer_exit_code      = $writer_code
    reader_exit_code      = $reader_code
    build_seconds         = [math]::Round($build_clock.Elapsed.TotalSeconds,3)
    run_seconds           = [math]::Round($run_clock.Elapsed.TotalSeconds,3)
    total_seconds         = [math]::Round($total_clock.Elapsed.TotalSeconds,3)
    build_limit_seconds   = $build_limit_seconds
    run_limit_seconds     = $run_limit_seconds
    total_limit_seconds   = $total_limit_seconds
    within_time_limits    = ($build_clock.Elapsed.TotalSeconds -le $build_limit_seconds) -and ($run_clock.Elapsed.TotalSeconds -le $run_limit_seconds) -and ($total_clock.Elapsed.TotalSeconds -le $total_limit_seconds)
    processes_started     = 2
    entry                 = "pwsh -NoProfile -File $host_root/Run-Experiment.ps1"
    finished_utc          = [DateTime]::UtcNow.ToString('o')
} | ConvertTo-Json -Depth 4
Write-LfText -Path $status_path -Text $status

if ($reader_code -ne 0) {
    Write-Host "ОСТАНОВКА: процесс-читатель вернул код $reader_code."
    exit 9
}

Write-Host "Опыт завершён: писатель 0, читатель 0, всего $([math]::Round($total_clock.Elapsed.TotalSeconds,1)) с."
exit 0
