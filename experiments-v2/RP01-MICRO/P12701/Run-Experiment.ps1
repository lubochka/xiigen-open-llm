# The launcher of the experiment of queue row 127 (requirement KNN-ORDER-PERMUTATION-01),
# the check profile D08: "does the trained memory keep the order of identical words".
#
# The order is strictly one and sequential:
#   1) bringing the owner's own files to UTF-8 without a byte order mark
#      and only LF, BEFORE the build;
#   2) recording the identity of the build and the fingerprints of the product sources;
#   3) a build of only this owner in Release mode: the configuration is named
#      directly and is not taken by default;
#   4) one run of the built assembly through "dotnet <path to the assembly>";
#      a long loop and launching the project through "dotnet run" are not used here;
#   5) recording the fingerprints of the built library and of the debug file;
#   6) bringing the logs to LF line feeds.
#
# The results folder: results/<AttemptId>. Past attempts are neither erased nor
# overwritten: an occupied attempt name stops the launcher.
#
# Writing to Git, the product tests and the common check cycle are not performed here.

param([string] $AttemptId = 'attempt-0001')

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12701'
$repository  = 'C:/Projects/llm_mvp_core'
$result_root = "$host_root/results/$AttemptId"
$project     = "$host_root/Experiment.csproj"
$assembly    = "$host_root/bin/Release/net9.0/P12701Experiment.dll"
$symbols     = "$host_root/bin/Release/net9.0/P12701Experiment.pdb"
$configuration = 'Release'

# The output encoding is set explicitly and BEFORE the child processes are launched.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

# One way of writing text: UTF-8 without a byte order mark, line feeds only LF,
# trailing spaces are removed at the source and not by a cosmetic edit afterwards.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# The fingerprint of the content of a file: it also serves as the identity of a source and of a build.
function Get-Sha256 {
    param([string] $Path)
    if (-not (Test-Path -LiteralPath $Path)) { return 'MISSING' }
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# ── 0. An occupied attempt name is not overwritten ────────────────────────────
if (Test-Path -LiteralPath "$result_root/status.json") {
    Write-Host "остановлено: попытка $AttemptId уже имеет приёмный документ; выберите свободное имя попытки"
    exit 2
}
New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# ── 1. Bringing the owner's own files to one form BEFORE the build ────────────
foreach ($own in @("$host_root/Program.cs", "$host_root/Experiment.csproj")) {
    $before = [System.IO.File]::ReadAllText($own)
    Write-LfText -Path $own -Text $before
    $after = [System.IO.File]::ReadAllText($own)
    if ($before -ne $after) { Write-Host "нормализован собственный файл: $own" }
}

# ── 2. The identity of the build and the fingerprints of the product sources ──
Push-Location $repository
$head = (git rev-parse HEAD).Trim()
$branch = (git rev-parse --abbrev-ref HEAD).Trim()
Pop-Location

$product_pins = [ordered]@{
    '21.AgentInfrastructure/Logical/KnnLogicalUnit.cs' = Get-Sha256 "$repository/21.AgentInfrastructure/Logical/KnnLogicalUnit.cs"
    '01.Tokenizer/RegexSplitter.cs'                    = Get-Sha256 "$repository/01.Tokenizer/RegexSplitter.cs"
    '01.Tokenizer/BpeTokenizer.cs'                     = Get-Sha256 "$repository/01.Tokenizer/BpeTokenizer.cs"
    '00.Core/LogicalContracts.cs'                      = Get-Sha256 "$repository/00.Core/LogicalContracts.cs"
}

# ── 3. A build of only this owner; the configuration is named directly ────────
$build_log = "$result_root/build.stdout"
Write-Host "сборка: dotnet build $project -c $configuration"
$build_output = & dotnet build $project -c $configuration --nologo 2>&1
$build_exit = $LASTEXITCODE
Write-LfText -Path $build_log -Text (($build_output | Out-String))
Write-Host "код выхода сборки: $build_exit"

if ($build_exit -ne 0) {
    # The build did not pass: the run does not begin, the reason is saved as it is.
    Write-LfText -Path "$result_root/status.json" -Text (@(
        '{',
        '  "terminal_status": "BUILD_FAILED",',
        "  `"exit_code`": $build_exit,",
        "  `"configuration`": `"$configuration`",",
        "  `"head`": `"$head`",",
        "  `"branch`": `"$branch`"",
        '}') -join "`n")
    exit $build_exit
}

# ── 4. One run of the built assembly ──────────────────────────────────────────
$run_log = "$result_root/run.stdout"
Write-Host "прогон: dotnet $assembly $AttemptId"
$run_output = & dotnet $assembly $AttemptId 2>&1
$run_exit = $LASTEXITCODE
Write-LfText -Path $run_log -Text (($run_output | Out-String))
Write-Host "код выхода прогона: $run_exit"

# ── 5. The identity of the built assembly is recorded after the run ───────────
$identity = [ordered]@{
    working_directory       = $repository
    configuration           = $configuration
    configuration_source    = 'назначена прямо ключом -c Release, значение по умолчанию не использовано'
    branch                  = $branch
    head_commit             = $head
    project                 = $project
    assembly_path           = $assembly
    assembly_sha256         = (Get-Sha256 $assembly)
    symbols_path            = $symbols
    symbols_sha256          = (Get-Sha256 $symbols)
    product_assembly_agentinfrastructure        = "$host_root/bin/Release/net9.0/AgentInfrastructure.dll"
    product_assembly_agentinfrastructure_sha256 = (Get-Sha256 "$host_root/bin/Release/net9.0/AgentInfrastructure.dll")
    product_assembly_tokenizer                  = "$host_root/bin/Release/net9.0/Tokenizer.dll"
    product_assembly_tokenizer_sha256           = (Get-Sha256 "$host_root/bin/Release/net9.0/Tokenizer.dll")
    product_source_pins     = $product_pins
    build_exit_code         = $build_exit
    run_exit_code           = $run_exit
    dotnet_version          = (& dotnet --version).Trim()
}
$identity_json = $identity | ConvertTo-Json -Depth 6
Write-LfText -Path "$result_root/build-identity.json" -Text $identity_json

# ── 6. The logs are already written with LF line feeds by the writing function ──
Write-Host "результаты: $result_root"
exit $run_exit
