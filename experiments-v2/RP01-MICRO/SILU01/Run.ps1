# The only launch point of experiment SILU-SIGMOID-REUSE-01 (number 46).
#
# The script accepts no parameters. It checks that the common set and the root of the results
# do not contain old data, atomically creates the launch claim before the build and before any
# loading of the model, then performs exactly two sequential commands: a build
# of the assigned project and a launch of the built program without arguments.

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$Host_ = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/SILU01'
$RunId = 'SILU01-R1'
$Pin = 'fb9175cc752d41e1cb525e0609b7c96140940217'
$SharedRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-silu/v1'
$ResultRoot = "$Host_/results/$RunId"
$S0Root = "$Host_/s0/$RunId"
$ClaimPath = "$Host_/execution-$RunId.claim"
$LogRoot = "$Host_/logs"
$BuildTimeoutSeconds = 120
$RunTimeoutSeconds = 1800

Set-Location -LiteralPath $Host_
New-Item -ItemType Directory -Force -Path $LogRoot | Out-Null

function Stop-WithStatus([string]$status, [string]$detail) {
    Write-Host "$status`: $detail"
    exit 1
}

# ── The check before the claim: there must be no old results of this launch ───────
if (Test-Path -LiteralPath $ClaimPath) {
    Stop-WithStatus 'EXISTS_OR_UNKNOWN' "заявка запуска уже существует: $ClaimPath"
}
if (Test-Path -LiteralPath "$Host_/study-$RunId.claim") {
    Stop-WithStatus 'EXISTS_OR_UNKNOWN' "заявка нативного входа уже существует"
}
if ((Test-Path -LiteralPath $ResultRoot) -and (Get-ChildItem -LiteralPath $ResultRoot -Force)) {
    Stop-WithStatus 'EXISTS_OR_UNKNOWN' "корень результатов не пуст: $ResultRoot"
}
if ((Test-Path -LiteralPath $S0Root) -and (Get-ChildItem -LiteralPath $S0Root -Force)) {
    Stop-WithStatus 'EXISTS_OR_UNKNOWN' "корень сохранённого старта не пуст: $S0Root"
}
if ((Test-Path -LiteralPath $SharedRoot) -and (Get-ChildItem -LiteralPath $SharedRoot -Force) -and
    -not (Test-Path -LiteralPath "$SharedRoot/bundle.json")) {
    Stop-WithStatus 'EXISTS_OR_UNKNOWN' "общий набор частичный: есть файлы, но нет bundle.json в $SharedRoot"
}

# ── The launch claim: an atomic creation before the build and before any model ────
$nonce = [System.BitConverter]::ToString(
    [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)).Replace('-', '').ToLowerInvariant()
$launcher = Get-Process -Id $PID
$claim = [ordered]@{
    experimentId     = 'SILU-SIGMOID-REUSE-01'
    runId            = $RunId
    pin              = $Pin
    host             = $Host_
    sharedRoot       = $SharedRoot
    resultRoot       = $ResultRoot
    s0Root           = $S0Root
    ownerNonce       = $nonce
    launcherPid      = $PID
    launcherStartUtc = $launcher.StartTime.ToUniversalTime().ToString('o')
    createdUtc       = [System.DateTimeOffset]::UtcNow.ToString('o')
    noRetry          = $true
}
$claimBytes = [System.Text.UTF8Encoding]::new($false).GetBytes(($claim | ConvertTo-Json -Compress))
$claimStream = [System.IO.File]::Open(
    $ClaimPath, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
try {
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
    $claimStream.Flush($true)
}
finally {
    $claimStream.Dispose()
}
Write-Host "EXECUTION_CLAIM_CREATED $ClaimPath"

# ── Command 1 of 2: a build of the assigned project ──────────────────────────────
$build = Start-Process -FilePath 'dotnet' -WorkingDirectory $Host_ -NoNewWindow -PassThru `
    -ArgumentList @('build', "$Host_/Runner.csproj", '-c', 'Release', '--nologo') `
    -RedirectStandardOutput "$LogRoot/build.stdout" -RedirectStandardError "$LogRoot/build.stderr"
if (-not $build.WaitForExit($BuildTimeoutSeconds * 1000)) {
    $build.Kill($true)
    Stop-WithStatus 'BUILD_FAILED' "сборка не уложилась в $BuildTimeoutSeconds с"
}
if ($build.ExitCode -ne 0) {
    Stop-WithStatus 'BUILD_FAILED' "код выхода сборки $($build.ExitCode); журнал $LogRoot/build.stderr"
}
Write-Host 'BUILD_OK'

# ── Command 2 of 2: a launch of the built program without arguments ──────────────
$env:SILU01_OWNER_NONCE = $nonce
try {
    $run = Start-Process -FilePath 'dotnet' -WorkingDirectory $Host_ -NoNewWindow -PassThru `
        -ArgumentList @("$Host_/bin/Release/net9.0/SILU01.dll") `
        -RedirectStandardOutput "$LogRoot/run.stdout" -RedirectStandardError "$LogRoot/run.stderr"
    if (-not $run.WaitForExit($RunTimeoutSeconds * 1000)) {
        $run.Kill($true)
        Stop-WithStatus 'RUN_TIMEOUT' "запуск не уложился в $RunTimeoutSeconds с; заявки и частичные файлы сохранены"
    }
}
finally {
    Remove-Item Env:SILU01_OWNER_NONCE -ErrorAction SilentlyContinue
}

Get-Content -LiteralPath "$LogRoot/run.stdout" -ErrorAction SilentlyContinue | Write-Host
if ($run.ExitCode -ne 0) {
    Get-Content -LiteralPath "$LogRoot/run.stderr" -ErrorAction SilentlyContinue | Write-Host
    Stop-WithStatus 'RUN_FAILED' "код выхода программы $($run.ExitCode)"
}

Write-Host "SILU01_RUN_COMPLETE exit=0 results=$ResultRoot"
exit 0
