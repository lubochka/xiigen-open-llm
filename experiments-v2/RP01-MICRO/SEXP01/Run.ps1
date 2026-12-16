# The only external entry of the experiment about a repeated exponent.
# There is one order: the ownership claim, the preparation, two builds, two arms, the summary.
$ErrorActionPreference = 'Stop'
$host_root = Split-Path -Parent $MyInvocation.MyCommand.Path
$results_root = Join-Path $host_root 'results/attempt-0001'
$claim_path = Join-Path $host_root 'execution.claim'
$log_root = Join-Path $host_root 'logs'

# Any traces of a former attempt found mean that the right is already spent.
if ((Test-Path -LiteralPath $claim_path) -or (Test-Path -LiteralPath (Join-Path $host_root 'results'))) {
    Write-Output 'ALREADY_ATTEMPTED'
    exit 1
}

New-Item -ItemType Directory -Path $log_root -Force | Out-Null
$bytes = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
$owner_nonce = ([System.BitConverter]::ToString($bytes) -replace '-', '').ToLower()
$process = Get-Process -Id $PID

# The claim is created in the mode "only a new file" before the preparation, the build and the model.
$claim_stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew,
    [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
$claim = [pscustomobject]@{
    ownerNonce = $owner_nonce
    processId = $PID
    processStartUtc = $process.StartTime.ToUniversalTime().ToString('o')
    hostRoot = ($host_root -replace '\\', '/')
    resultsRoot = (($host_root -replace '\\', '/') + '/results/attempt-0001')
    entry = (($host_root -replace '\\', '/') + '/Run.ps1')
    utc = (Get-Date).ToUniversalTime().ToString('o')
}
$claim_bytes = [System.Text.Encoding]::UTF8.GetBytes(($claim | ConvertTo-Json -Depth 4))
$claim_stream.Write($claim_bytes, 0, $claim_bytes.Length)
$claim_stream.Flush($true)
$claim_stream.Dispose()

# Only this shell creates the root of the results and the assignment of the experiment.
New-Item -ItemType Directory -Path $results_root -Force | Out-Null

function Invoke-Stage {
    param([string]$Name, [string]$File, [string[]]$Arguments, [int]$TimeoutSeconds)
    $out = Join-Path $log_root "$Name.out.log"
    $err = Join-Path $log_root "$Name.err.log"
    $started = Start-Process -FilePath $File -ArgumentList $Arguments -WindowStyle Hidden `
        -RedirectStandardOutput $out -RedirectStandardError $err -PassThru
    if (-not $started.WaitForExit($TimeoutSeconds * 1000)) {
        # The expiry of the time limit stops only its own process tree.
        try { $started.Kill($true) } catch { }
        Write-Output "STAGE_TIMEOUT $Name"
        exit 1
    }
    if ($started.ExitCode -ne 0) {
        Write-Output "STAGE_FAILED $Name exit=$($started.ExitCode)"
        Get-Content -LiteralPath $err -Tail 25 -ErrorAction SilentlyContinue | ForEach-Object { Write-Output $_ }
        Get-Content -LiteralPath $out -Tail 25 -ErrorAction SilentlyContinue | ForEach-Object { Write-Output $_ }
        exit 1
    }
    Write-Output "STAGE_OK $Name"
}

Invoke-Stage -Name 'prepare' -File 'pwsh' -TimeoutSeconds 60 -Arguments @(
    '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
    (Join-Path $host_root 'Prepare.ps1'), '-OwnerNonce', $owner_nonce)

$study = [pscustomobject]@{
    experiment = 'SFT-EXP-REUSE-01'
    ownerNonce = $owner_nonce
    hostRoot = ($host_root -replace '\\', '/')
    resultsRoot = (($host_root -replace '\\', '/') + '/results/attempt-0001')
    parentRepository = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/repos/B'
    parentHandoff = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01/results/accepted-parent-handoff.json'
    singleFactor = 'плечо B считает показатель степени один раз и запоминает его, плечо A считает дважды'
    sourcePin = 'fb9175cc752d41e1cb525e0609b7c96140940217'
    budget = [pscustomobject]@{ updates = 8; trainingForward = 8; backward = 8; scoringForward = 20; totalForward = 28 }
    utc = (Get-Date).ToUniversalTime().ToString('o')
}
$study_path = Join-Path $results_root 'study.json'
[System.IO.File]::WriteAllText($study_path, ($study | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding($false)))

Invoke-Stage -Name 'build-A' -File 'dotnet' -TimeoutSeconds 240 -Arguments @(
    'build', (Join-Path $host_root 'projects/A/Runner.csproj'), '-c', 'Release', '--nologo', "-p:OwnerNonce=$owner_nonce")
Invoke-Stage -Name 'build-B' -File 'dotnet' -TimeoutSeconds 240 -Arguments @(
    'build', (Join-Path $host_root 'projects/B/Runner.csproj'), '-c', 'Release', '--nologo', "-p:OwnerNonce=$owner_nonce")

Invoke-Stage -Name 'arm-A' -File 'dotnet' -TimeoutSeconds 120 -Arguments @(
    (Join-Path $host_root 'projects/A/bin/SEXP01Runner/Release/net9.0/SEXP01Runner.dll'),
    '--arm', 'A', '--study', $study_path, '--owner-nonce', $owner_nonce)
Invoke-Stage -Name 'arm-B' -File 'dotnet' -TimeoutSeconds 120 -Arguments @(
    (Join-Path $host_root 'projects/B/bin/SEXP01Runner/Release/net9.0/SEXP01Runner.dll'),
    '--arm', 'B', '--study', $study_path, '--owner-nonce', $owner_nonce)

Invoke-Stage -Name 'summary' -File 'pwsh' -TimeoutSeconds 60 -Arguments @(
    '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
    (Join-Path $host_root 'Summarize.ps1'), '-OwnerNonce', $owner_nonce)

foreach ($name in @('arm-A', 'arm-B', 'summary')) {
    Get-Content -LiteralPath (Join-Path $log_root "$name.out.log") -ErrorAction SilentlyContinue |
        ForEach-Object { Write-Output $_ }
}
Write-Output 'SEXP01_RUN_COMPLETE'
