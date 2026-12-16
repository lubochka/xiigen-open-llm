# The only external entry of the experiment of accepting a trained parent.
# The order is strictly one: an early ownership claim, the preparation, one build,
# one launch of the program. A repeated attempt refuses and does not repair itself.
$ErrorActionPreference = 'Stop'
$host_root = Split-Path -Parent $MyInvocation.MyCommand.Path
$results_root = Join-Path $host_root 'results'
$claim_path = Join-Path $host_root 'execution.claim'
$log_root = Join-Path $host_root 'logs'

# Any former attempt found means that the right is already spent.
if ((Test-Path -LiteralPath $claim_path) -or (Test-Path -LiteralPath $results_root) -or
    (Test-Path -LiteralPath (Join-Path $host_root 'repos'))) {
    Write-Output 'ALREADY_ATTEMPTED'
    exit 1
}

New-Item -ItemType Directory -Path $log_root -Force | Out-Null
$bytes = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
$owner_nonce = ([System.BitConverter]::ToString($bytes) -replace '-', '').ToLower()
$process = Get-Process -Id $PID

# The claim is created in the mode "only a new file" before any preparation and build.
$claim_stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew,
    [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
$claim = [pscustomobject]@{
    ownerNonce = $owner_nonce
    processId = $PID
    processStartUtc = $process.StartTime.ToUniversalTime().ToString('o')
    hostRoot = ($host_root -replace '\\', '/')
    resultsRoot = ($results_root -replace '\\', '/')
    entry = (($host_root -replace '\\', '/') + '/Run-PA01.ps1')
    utc = (Get-Date).ToUniversalTime().ToString('o')
}
$claim_bytes = [System.Text.Encoding]::UTF8.GetBytes(($claim | ConvertTo-Json -Depth 4))
$claim_stream.Write($claim_bytes, 0, $claim_bytes.Length)
$claim_stream.Flush($true)
$claim_stream.Dispose()

# Only this shell creates the root of the results.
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
        Get-Content -LiteralPath $err -Tail 20 | ForEach-Object { Write-Output $_ }
        exit 1
    }
    Write-Output "STAGE_OK $Name"
}

Invoke-Stage -Name 'prepare' -File 'pwsh' -TimeoutSeconds 60 -Arguments @(
    '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
    (Join-Path $host_root 'Prepare-PA01.ps1'), '-OwnerNonce', $owner_nonce)

# The assignment of the experiment is written by the shell: the program only reads and compares it.
$study = [pscustomobject]@{
    experiment = 'PARENT-ADOPTION-01'
    ownerNonce = $owner_nonce
    hostRoot = ($host_root -replace '\\', '/')
    resultsRoot = ($results_root -replace '\\', '/')
    donorDirectory = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results'
    solutionSentinel = 'C:/Projects/llm_mvp_core/LlmFromScratch.sln'
    singleFactor = 'B принимает проверенного кандидата вторым комплектом, A оставляет его ожидающим'
    budget = [pscustomobject]@{ updates = 4; trainingForward = 4; backward = 4; scoringForward = 25 }
    utc = (Get-Date).ToUniversalTime().ToString('o')
}
$study_path = Join-Path $results_root 'study.json'
[System.IO.File]::WriteAllText($study_path, ($study | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding($false)))

Invoke-Stage -Name 'build' -File 'dotnet' -TimeoutSeconds 180 -Arguments @(
    'build', (Join-Path $host_root 'host/Runner.csproj'), '-c', 'Release', '--nologo')

Invoke-Stage -Name 'runner' -File 'dotnet' -TimeoutSeconds 180 -Arguments @(
    (Join-Path $host_root 'host/bin/PA01Runner/Release/net9.0/PA01Runner.dll'),
    '--study', $study_path, '--owner-nonce', $owner_nonce)

Get-Content -LiteralPath (Join-Path $log_root 'runner.out.log') | ForEach-Object { Write-Output $_ }
Write-Output 'PA01_RUN_COMPLETE'
