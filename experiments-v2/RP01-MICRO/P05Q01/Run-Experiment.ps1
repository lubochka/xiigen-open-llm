param([ValidateSet('Prepare', 'Run', 'R29')][string]$Mode = 'Prepare')
$ErrorActionPreference = 'Stop'
$hostPath = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P05Q01'
$utf8 = [System.Text.UTF8Encoding]::new($false)
. (Join-Path $hostPath 'BuildEvidence.ps1')

function Write-NewText([string]$Path, [string]$Text) {
    $stream = [System.IO.File]::Open($Path, 'CreateNew', 'Write', 'Read')
    try { $bytes = $utf8.GetBytes($Text); $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
}
function Invoke-Bounded([string]$File, [string[]]$Arguments, [int]$Seconds, [string]$OutputDirectory, $BuildBinding = $null) {
    $info = [System.Diagnostics.ProcessStartInfo]::new()
    $info.FileName = $File
    foreach ($arg in $Arguments) { $null = $info.ArgumentList.Add($arg) }
    $info.WorkingDirectory = $hostPath
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.StandardOutputEncoding = $utf8
    $info.StandardErrorEncoding = $utf8
    $info.Environment['DOTNET_CLI_TELEMETRY_OPTOUT'] = '1'
    $process = [System.Diagnostics.Process]::new(); $process.StartInfo = $info
    $start = [DateTimeOffset]::UtcNow
    $timer = [System.Diagnostics.Stopwatch]::StartNew()
    if (-not $process.Start()) { throw 'PROCESS_START_FAILED' }
    Write-NewText (Join-Path $OutputDirectory 'process-start.json') (([ordered]@{ pid=$process.Id; started_utc=$start; file=$File; arguments=$Arguments; timeout_seconds=$Seconds; build=$BuildBinding }) | ConvertTo-Json -Depth 8)
    $outTask = $process.StandardOutput.ReadToEndAsync(); $errTask = $process.StandardError.ReadToEndAsync()
    $timedOut = -not $process.WaitForExit($Seconds * 1000)
    if ($timedOut) { $process.Kill($true); $process.WaitForExit() }
    $stdout = $outTask.GetAwaiter().GetResult(); $stderr = $errTask.GetAwaiter().GetResult()
    $timer.Stop()
    Write-NewText (Join-Path $OutputDirectory 'stdout.log') $stdout
    Write-NewText (Join-Path $OutputDirectory 'stderr.log') $stderr
    $receipt = [ordered]@{ pid=$process.Id; started_utc=$start; ended_utc=[DateTimeOffset]::UtcNow; exit_code=$process.ExitCode; timed_out=$timedOut; wall_ms=$timer.Elapsed.TotalMilliseconds; timeout_seconds=$Seconds; build=$BuildBinding }
    Write-NewText (Join-Path $OutputDirectory 'process-receipt.json') ($receipt | ConvertTo-Json -Depth 8)
    Write-Host $stdout
    if ($stderr.Length -gt 0) { Write-Host $stderr }
    if ($timedOut) { throw "PROCESS_TIMEOUT_${Seconds}s; paid states must be recovered, not automatically retrained" }
    if ($process.ExitCode -ne 0) { throw "PROCESS_EXIT_$($process.ExitCode)" }
}

if ($Mode -eq 'Prepare') {
    $index = 1
    $spentMs = 0.0
    while (Test-Path -LiteralPath (Join-Path $hostPath ('preparation/build-{0:D3}' -f $index))) {
        $previous = Join-Path $hostPath ('preparation/build-{0:D3}/process-receipt.json' -f $index)
        if (-not (Test-Path -LiteralPath $previous)) { throw 'PREVIOUS_BUILD_NOT_TERMINAL' }
        $spentMs += (Get-Content -LiteralPath $previous -Raw | ConvertFrom-Json).wall_ms
        $index++
    }
    $remaining = [Math]::Floor(600 - $spentMs / 1000)
    if ($remaining -le 0) { throw 'BUILD_TOTAL_600_SECONDS_EXHAUSTED' }
    $output = Join-Path $hostPath ('preparation/build-{0:D3}' -f $index)
    $null = New-Item -ItemType Directory -Path $output
    Save-BuildSources $output 'captured-before-build; exact bytes checked again after successful compilation'
    Invoke-Bounded 'dotnet' @('build', (Join-Path $hostPath 'Experiment.csproj'), '-c', 'Release', '--nologo', '-v', 'minimal') $remaining $output
    Save-BuildBinding $output
    exit 0
}
$executable = Join-Path $hostPath 'bin/Release/net9.0/P05Q01Experiment.exe'
if (-not (Test-Path -LiteralPath $executable)) { throw 'REVIEWED_BUILD_REQUIRED' }
$buildBinding = Get-VerifiedBuild
if ($Mode -eq 'R29') {
    $output = Join-Path $hostPath 'preparation/r29'
    if (Test-Path -LiteralPath $output) { throw 'R29_PROCESS_RECEIPT_ALREADY_EXISTS' }
    $null = New-Item -ItemType Directory -Path $output
    Invoke-Bounded $executable @('audit-correction-r29') 60 $output $buildBinding
    exit 0
}
# Persistent create-new claim precedes every run log/status writer. No automatic retry of partial runs.
if (Test-Path -LiteralPath (Join-Path $hostPath 'results/attempt-0001')) { throw 'RESULT_ALREADY_EXISTS_RECOVER_PAID_STATES' }
$claim = [System.IO.File]::Open((Join-Path $hostPath 'execution.claim'), 'CreateNew', 'Write', 'Read')
try {
    $output = Join-Path $hostPath 'launch/attempt-0001'
    if (Test-Path -LiteralPath $output) { throw 'LAUNCH_RECEIPT_ALREADY_EXISTS' }
    $null = New-Item -ItemType Directory -Path $output
    $head = & git -C 'C:/Projects/llm_mvp_core' rev-parse HEAD
    if ($LASTEXITCODE -ne 0) { throw 'HEAD_READ_FAILED' }
    Write-NewText (Join-Path $output 'head.txt') "$head`n"
    Write-NewText (Join-Path $output 'Run-Experiment.executed.ps1') ([System.IO.File]::ReadAllText((Join-Path $hostPath 'Run-Experiment.ps1')))
    Write-NewText (Join-Path $output 'BuildEvidence.executed.ps1') ([System.IO.File]::ReadAllText((Join-Path $hostPath 'BuildEvidence.ps1')))
    Invoke-Bounded $executable @('--execute') 1800 $output $buildBinding
} finally { $claim.Dispose() }
