# The one-time producer of the shared trained start of the family h64-causal-scores/v1.
#
# Its budget, 400 real native updates, 404 forward passes and 400 backward ones,
# is paid once and separately from the consumer. A repeated launch is forbidden: with
# an existing set or a preparation receipt the script refuses without overwriting.

param([string]$ContractPath = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/reconciliation/shared-learned-starts-2026-10-21.json')

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$FamilyRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-causal-scores/v1'
$HostRoot   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/CS01'
$Project    = 'C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/CS01/Runner.csproj'
$BinRoot    = "$HostRoot/a001/bin"
$ObjRoot    = "$HostRoot/a001/obj"
$Dll        = "$BinRoot/ATTN-CAUSAL-SCORES-01.dll"
$BuildCap   = 180
$PrepareCap = 1800

function Stop-WithStatus([string]$status, [string]$detail) {
    Write-Host "$status`: $detail"
    exit 1
}

if (-not (Test-Path -LiteralPath $ContractPath)) {
    Stop-WithStatus 'CONTRACT_UNAVAILABLE' "нет файла договора общих стартов: $ContractPath"
}
$contractSha = (Get-FileHash -LiteralPath $ContractPath -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host "CONTRACT_READ $ContractPath sha256=$contractSha"

if (Test-Path -LiteralPath "$FamilyRoot/bundle.json") {
    Stop-WithStatus 'EXISTING_ATTEMPT' "общий старт уже готов: $FamilyRoot/bundle.json"
}
if (Test-Path -LiteralPath "$FamilyRoot/preparation.claim") {
    Stop-WithStatus 'EXISTING_ATTEMPT' "расписка подготовки уже существует: $FamilyRoot/preparation.claim"
}

New-Item -ItemType Directory -Force -Path $FamilyRoot | Out-Null

# ── Step 1 of 2: a build of the assigned project ────────────────────────────────
$build = Start-Process -FilePath 'dotnet' -WorkingDirectory $HostRoot -NoNewWindow -PassThru `
    -ArgumentList @(
        'build', $Project, '-c', 'Release', '--nologo', '--output', $BinRoot,
        '-p:ImportDirectoryBuildProps=false', '-p:ImportDirectoryBuildTargets=false',
        "-p:BaseIntermediateOutputPath=$ObjRoot/", "-p:MSBuildProjectExtensionsPath=$ObjRoot/"
    ) -RedirectStandardOutput "$FamilyRoot/build.log" -RedirectStandardError "$FamilyRoot/build.err"
if (-not $build.WaitForExit($BuildCap * 1000)) {
    $build.Kill($true)
    Stop-WithStatus 'BUILD_TIMEOUT' "сборка не уложилась в $BuildCap с"
}
if ($build.ExitCode -ne 0) {
    Get-Content -LiteralPath "$FamilyRoot/build.err" -ErrorAction SilentlyContinue | Select-Object -Last 40 | Write-Host
    Stop-WithStatus 'BUILD_FAILED' "код выхода сборки $($build.ExitCode)"
}
Write-Host 'BUILD_OK'

# ── Step 2 of 2: 400 real native updates and writing the set ────────────────────
$watch = [System.Diagnostics.Stopwatch]::StartNew()
$prepare = Start-Process -FilePath 'dotnet' -WorkingDirectory $HostRoot -NoNewWindow -PassThru `
    -ArgumentList @($Dll, 'prepare', $FamilyRoot, $HostRoot) `
    -RedirectStandardOutput "$FamilyRoot/prepare.log" -RedirectStandardError "$FamilyRoot/prepare.err"
if (-not $prepare.WaitForExit($PrepareCap * 1000)) {
    $prepare.Kill($true)
    Stop-WithStatus 'PREPARE_TIMEOUT' "подготовка не уложилась в $PrepareCap с; расписка и частичные файлы сохранены"
}
$watch.Stop()

Get-Content -LiteralPath "$FamilyRoot/prepare.log" -ErrorAction SilentlyContinue | Write-Host
if ($prepare.ExitCode -ne 0) {
    Get-Content -LiteralPath "$FamilyRoot/prepare.err" -ErrorAction SilentlyContinue | Select-Object -Last 40 | Write-Host
    Stop-WithStatus 'PREPARE_INCOMPLETE' "код выхода подготовки $($prepare.ExitCode); сохранённые состояния не удаляются"
}

Write-Host ("PREPARE_COMPLETE seconds={0:F1} root={1}" -f $watch.Elapsed.TotalSeconds, $FamilyRoot)
exit 0
