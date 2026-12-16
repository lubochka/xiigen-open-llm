# The only entry point of experiment 85 (subcase P85.1).
#
# The order of the stages, as the card requires:
#   1. an exclusive claim (protection from a second launch over the first one);
#   2. a check of an existing final receipt;
#   3. pinning the fingerprints of the sources BEFORE the build;
#   4. a build of its own Release host;
#   5. one run of the assigned program of arms and controls;
#   6. the final exit code returned.
#
# Exit codes:
#   0  - the program passed, the self-checks are clean
#   3  - the program passed, but a self-check found a divergence
#   4  - the sources have changed relative to the pinned fingerprints
#   5  - the claim already exists (someone else's or a former live launch)
#   6  - the build did not pass
#   7  - a final receipt already exists, a repeat is not needed
#   8  - the built assembly is missing
#   9  - an expected source file is missing

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$host_root    = $PSScriptRoot
$repo_root    = (Resolve-Path (Join-Path $host_root '..\..\..')).Path
$result_root  = Join-Path $host_root 'results\attempt-0001'
$claim_path   = Join-Path $result_root 'execution.claim'
$receipt_path = Join-Path $result_root 'status.json'

function Write-LfText([string]$path, [string]$text) {
    $normalized = $text -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText($path, $normalized, (New-Object System.Text.UTF8Encoding($false)))
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# ── Stage 2: is there already a final receipt? ───────────────────────────────
if (Test-Path -LiteralPath $receipt_path) {
    Write-Host 'Итоговый чек уже существует; повторный запуск не нужен.'
    exit 7
}

# ── Stage 1: the exclusive claim ─────────────────────────────────────────────
try {
    $claim_stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
    $claim_bytes  = [System.Text.Encoding]::UTF8.GetBytes(
        "pid=$PID`nstartedUtc=$((Get-Date).ToUniversalTime().ToString('o'))`nhost=P8501`n")
    $claim_stream.Write($claim_bytes, 0, $claim_bytes.Length)
    $claim_stream.Flush()
    $claim_stream.Dispose()
}
catch [System.IO.IOException] {
    Write-Host "Заявка уже существует: $claim_path"
    exit 5
}

# ── Stage 3: pinning the fingerprints of the sources BEFORE the build ────────
$pinned = @{
    '12.SemanticCompiler\Prediction\MethodKnn.cs'       = 'e42454308aa5789d6860e8a3cb12143fdea7e85970a5242adbc21be247ebc9f6'
    '12.SemanticCompiler\SemanticCompilerFacade.cs'     = '54b8b6d8abe92b21df32cbf230e6d19ff46f43061af4af145d21db1075d4e184'
    '12.SemanticCompiler\SemanticCompilerOptions.cs'    = '4e79da4fc76542233cbdbcbe54ccd203a774a8954e80743a726bf32be93c198f'
    '12.SemanticCompiler\Core\Core.cs'                  = '7b77018cc66d46e3a480fd639c247c966f548ef87a5daa4577615455bf7de82d'
}

$pin_rows = @()
foreach ($relative in $pinned.Keys) {
    $full = Join-Path $repo_root $relative
    if (-not (Test-Path -LiteralPath $full)) {
        Write-Host "Отсутствует исходный файл: $full"
        exit 9
    }
    $actual = (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant()
    $pin_rows += [ordered]@{ file = $relative; expected = $pinned[$relative]; actual = $actual; match = ($actual -eq $pinned[$relative]) }
}

Write-LfText (Join-Path $result_root 'source-pins.json') (($pin_rows | ConvertTo-Json -Depth 5))

$mismatch = @($pin_rows | Where-Object { -not $_.match })
if ($mismatch.Count -gt 0) {
    Write-Host 'Исходники изменились относительно закреплённых отпечатков:'
    $mismatch | ForEach-Object { Write-Host ("  " + $_.file) }
    exit 4
}

# ── Stage 4: a build of its own Release host ─────────────────────────────────
$build_log = Join-Path $result_root 'build.log'
& dotnet build (Join-Path $host_root 'Experiment.csproj') -c Release --nologo 2>&1 |
    Tee-Object -FilePath $build_log
$build_exit = $LASTEXITCODE
if ($build_exit -ne 0) {
    Write-Host "Сборка не прошла, код $build_exit; журнал: $build_log"
    exit 6
}

$dll = Join-Path $host_root 'bin\Release\net9.0\P8501Experiment.dll'
if (-not (Test-Path -LiteralPath $dll)) {
    Write-Host "Отсутствует собранная сборка: $dll"
    exit 8
}

# ── Stage 5: one run ─────────────────────────────────────────────────────────
$env:P8501_RESULT_ROOT = $result_root
$run_log = Join-Path $result_root 'run.log'
& dotnet $dll 2>&1 | Tee-Object -FilePath $run_log
$run_exit = $LASTEXITCODE

Write-Host "Прогон завершён, код выхода $run_exit; результаты: $result_root"
exit $run_exit
