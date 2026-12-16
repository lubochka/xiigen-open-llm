param([ValidateSet('build','reader')][string]$Stage)
$ErrorActionPreference = 'Stop'
$reviewRoot = Split-Path $PSScriptRoot -Parent
$receiptPath = Join-Path $reviewRoot ($Stage + '-002-terminal.json')
if (Test-Path -LiteralPath $receiptPath) { throw 'Existing receipt: no automatic rerun' }
$dotnetPath = (Get-Command dotnet -ErrorAction Stop).Source
if ($Stage -eq 'build') {
    $limitSeconds = 580
    $arguments = @('build', (Join-Path $PSScriptRoot 'NativeReader.csproj'), '-c', 'Release', '--nologo', '-v:minimal', '--disable-build-servers', '-m:1', '-nr:false', '-p:UseSharedCompilation=false', '--artifacts-path', (Join-Path $reviewRoot 'build-artifacts-002'), ('-p:CustomAfterMicrosoftCommonTargets=' + (Join-Path $PSScriptRoot 'BuildEvidence.targets')), ('-p:Q007EvidenceRoot=' + (Join-Path $reviewRoot 'build-inputs-002')))
} else {
    $limitSeconds = 179
    $build = Get-Content -LiteralPath (Join-Path $reviewRoot 'build-002-terminal.json') -Raw | ConvertFrom-Json
    if ($build.exit_code -ne 0 -or $build.timed_out) { throw 'Build did not succeed' }
    $assembly = Join-Path $reviewRoot 'build-artifacts-002/bin/NativeReader/release/P0601NativeReader.dll'
    if (-not (Test-Path -LiteralPath $assembly)) { throw 'Bound assembly absent' }
    $arguments = @($assembly)
}
$startInfo = [System.Diagnostics.ProcessStartInfo]::new()
$startInfo.FileName = $dotnetPath
$startInfo.WorkingDirectory = $PSScriptRoot
$startInfo.UseShellExecute = $false
$startInfo.CreateNoWindow = $true
$startInfo.RedirectStandardOutput = $true
$startInfo.RedirectStandardError = $true
foreach ($item in $arguments) { $startInfo.ArgumentList.Add($item) }
$started = [DateTimeOffset]::UtcNow.ToString('o')
$timer = [System.Diagnostics.Stopwatch]::StartNew()
$process = [System.Diagnostics.Process]::new()
$process.StartInfo = $startInfo
[void]$process.Start()
$processId = $process.Id
$stdout = $process.StandardOutput.ReadToEndAsync()
$stderr = $process.StandardError.ReadToEndAsync()
$completed = $process.WaitForExit($limitSeconds * 1000)
if (-not $completed) { $process.Kill($true); $process.WaitForExit() }
$timer.Stop()
$utf8 = [System.Text.UTF8Encoding]::new($false)
$crlf = [string][char]13 + [char]10
$lf = [string][char]10
[System.IO.File]::WriteAllText((Join-Path $reviewRoot ($Stage + '-002-stdout.log')), $stdout.GetAwaiter().GetResult().Replace($crlf, $lf), $utf8)
[System.IO.File]::WriteAllText((Join-Path $reviewRoot ($Stage + '-002-stderr.log')), $stderr.GetAwaiter().GetResult().Replace($crlf, $lf), $utf8)
$receipt = [ordered]@{ schema='q007-bounded-command-v1'; actor='/root/experiment_q002'; stage=$Stage; executable=$dotnetPath; arguments=$arguments; cwd=$PSScriptRoot; process_id=$processId; started_utc=$started; ended_utc=[DateTimeOffset]::UtcNow.ToString('o'); wall_ms=$timer.Elapsed.TotalMilliseconds; timeout_seconds=$limitSeconds; timed_out=(-not $completed); exit_code=$process.ExitCode; cpu_scope='main dotnet process only; child build CPU not measured'; cpu_ms=$process.TotalProcessorTime.TotalMilliseconds; peak_working_set_bytes=$process.PeakWorkingSet64 }
[System.IO.File]::WriteAllText($receiptPath, (($receipt | ConvertTo-Json -Depth 8) + $lf).Replace($crlf, $lf), $utf8)
$receipt | ConvertTo-Json -Depth 8
exit $process.ExitCode
