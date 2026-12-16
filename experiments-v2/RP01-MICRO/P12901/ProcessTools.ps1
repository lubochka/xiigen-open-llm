# One owner of a child process, its deadline, raw stdout/stderr and exit.
# A launch without a visible window; a kill is admitted only for the tree of the created PID.
function Save-Json([string]$Path, $Value) {
    $json = ($Value | ConvertTo-Json -Depth 40) -replace "`r`n", "`n"
    [IO.File]::WriteAllText($Path, $json + "`n", [Text.UTF8Encoding]::new($false))
}
function Get-CombinedExit([int]$Producer, [int]$Child, [int]$Verifier = 0) {
    if ($Producer -eq 0 -and $Child -eq 0 -and $Verifier -eq 0) { return 0 }
    return 9
}
function Invoke-BoundedProcess([string]$Executable, [string[]]$Arguments, [string]$Name,
    [string]$OutputRoot, [int]$TimeoutSeconds, [string]$WorkingDirectory) {
    if ($TimeoutSeconds -le 0) { throw 'DEADLINE_EXHAUSTED' }
    $info = [Diagnostics.ProcessStartInfo]::new()
    $info.FileName = $Executable
    $info.WorkingDirectory = $WorkingDirectory
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    foreach ($argument in $Arguments) { $info.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $info
    $started = [DateTimeOffset]::UtcNow
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $timedOut = $false
    $process.Start() | Out-Null
    $ownedPid = $process.Id
    $stdout = $process.StandardOutput.ReadToEndAsync()
    $stderr = $process.StandardError.ReadToEndAsync()
    Save-Json "$OutputRoot/process-$Name.started.json" ([ordered]@{ pid=$ownedPid; started_utc=$started; executable=$Executable; arguments=$Arguments; timeout_seconds=$TimeoutSeconds })
    while (-not $process.WaitForExit(1000)) {
        if ($timer.Elapsed.TotalSeconds -ge $TimeoutSeconds) {
            $timedOut = $true
            $process.Kill($true)
            $process.WaitForExit()
            break
        }
    }
    $timer.Stop()
    $code = if ($timedOut) { 124 } else { $process.ExitCode }
    [IO.File]::WriteAllText("$OutputRoot/run-$Name.stdout.log", $stdout.GetAwaiter().GetResult(), [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText("$OutputRoot/run-$Name.stderr.log", $stderr.GetAwaiter().GetResult(), [Text.UTF8Encoding]::new($false))
    $receipt = [ordered]@{ name=$Name; pid=$ownedPid; parent_pid=$PID; exit_code=$code; timed_out=$timedOut;
        started_utc=$started; finished_utc=[DateTimeOffset]::UtcNow; elapsed_ms=$timer.Elapsed.TotalMilliseconds;
        cpu_ms=$process.TotalProcessorTime.TotalMilliseconds; peak_working_set_bytes=$process.PeakWorkingSet64;
        executable=$Executable; arguments=$Arguments; cwd=$WorkingDirectory; timeout_seconds=$TimeoutSeconds }
    Save-Json "$OutputRoot/process-$Name.json" $receipt
    $process.Dispose()
    return $receipt
}
