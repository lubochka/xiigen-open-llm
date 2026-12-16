[CmdletBinding()]
param(
    [ValidateSet('Primary','ResumePreparation','VerifyOnly')][string]$Mode = 'Primary',
    [string]$InputRoot,
    [string]$VerificationOutputRoot,
    [string]$BudgetDeadlineUtc
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$hostRoot = $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $hostRoot '../../..'))
$dll = Join-Path $hostRoot 'bin/Release/net9.0/NegationExperiment.dll'
$utf8 = [Text.UTF8Encoding]::new($false)
# Process ownership/cleanup pattern follows read-only ST01; budget/experiment are Q131 only.
function Write-NewJson([string]$Path, $Value) {
    $stream = [IO.FileStream]::new($Path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
    try {
        $bytes = $utf8.GetBytes(($Value | ConvertTo-Json -Depth 100))
        $stream.Write($bytes, 0, $bytes.Length)
    } finally { $stream.Dispose() }
}
function New-OutputDirectory([string]$Path) {
    # New-Item without Force fails on an existing directory; an old attempt is never reused.
    [void](New-Item -ItemType Directory -Path $Path -ErrorAction Stop)
}
function Get-Sha([string]$Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }
function Resolve-Executable([string]$Name) {
    $resolved = (Get-Command $Name -CommandType Application | Select-Object -First 1).Source
    if ([string]::IsNullOrWhiteSpace($resolved) -or -not (Test-Path -LiteralPath $resolved -PathType Leaf)) { throw "Executable unavailable: $Name" }
    return [string]$resolved
}
function Require-Exit($Receipt, [int]$Expected = 0) {
    if ($Receipt.TimedOut -or $null -ne $Receipt.OriginalError -or -not $Receipt.TerminalConfirmed -or -not $Receipt.StreamsComplete -or $Receipt.ExitCode -ne $Expected) {
        throw "Process '$($Receipt.Name)' failed: expected=$Expected actual=$($Receipt.ExitCode) timeout=$($Receipt.TimedOut) terminal=$($Receipt.TerminalConfirmed). See $($Receipt.LogRoot)"
    }
}
function Invoke-Bounded([string]$Name, [string]$File, [string[]]$Arguments, [string]$LogRoot, [DateTimeOffset]$Deadline) {
    if ([DateTimeOffset]::UtcNow -ge $Deadline) { throw "Deadline reached before $Name; no replacement process started." }
    New-OutputDirectory $LogRoot
    $info = [Diagnostics.ProcessStartInfo]::new()
    $info.FileName = $File
    $info.WorkingDirectory = $hostRoot
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.CreateNoWindow = $true
    $info.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
    foreach ($argument in $Arguments) { $info.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $info
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $started = [DateTimeOffset]::UtcNow
    $didStart = $false
    $processId = $null
    $stdout = $null
    $stderr = $null
    $timedOut = $false
    $originalError = $null
    $cleanupErrors = [Collections.Generic.List[string]]::new()
    $ownedDescendants = @()
    $stillOwned = @()
    $treeObservedBeforeKill = $false
    $cleanupAttempted = $false
    $stdoutComplete = $false
    $stderrComplete = $false
    $terminal = $false
    $exitCode = $null
    try {
        [void]$process.Start()
        $didStart = $true
        $processId = $process.Id
        $originalHandle = $process.Handle # Retained original handle; never reacquire by PID.
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        Write-NewJson (Join-Path $LogRoot 'started.json') ([ordered]@{
            OriginalHandle = $originalHandle.ToInt64(); Name = $Name; Pid = $processId; ParentPid = $PID; StartedUtc = $started.ToString('O')
            ProcessStartUtc = $process.StartTime.ToUniversalTime().ToString('O'); DeadlineUtc = $Deadline.ToString('O')
            File = $File; Arguments = $Arguments; WorkingDirectory = $hostRoot
        })
        while (-not $process.WaitForExit(250)) {
            if ([DateTimeOffset]::UtcNow -ge $Deadline) { $timedOut = $true; break }
        }
        if ([DateTimeOffset]::UtcNow -ge $Deadline) { $timedOut = $true }
        if (-not $timedOut) {
            $stdoutComplete = $stdout.Wait(1000)
            $stderrComplete = $stderr.Wait(1000)
            if (-not $stdoutComplete -or -not $stderrComplete) { throw 'A descendant may still own a redirected stream; terminal tree is unproven.' }
            $terminal = $process.HasExited -and $stdoutComplete -and $stderrComplete
        }
    } catch {
        $originalError = $_.ToString()
    } finally {
        # Observation failures cannot skip cleanup. Every operation is bounded and
        # best-effort; its own failure never replaces the initial exception.
        if ($didStart -and ($timedOut -or $null -ne $originalError)) {
            $cleanupAttempted = $true
            try {
                $snapshot = @(Get-CimInstance Win32_Process -OperationTimeoutSec 2)
                $rootStillPresent = @($snapshot | Where-Object ProcessId -eq $processId).Count -eq 1
                $ownedIds = [Collections.Generic.HashSet[int]]::new()
                [void]$ownedIds.Add($processId)
                do {
                    $changed = $false
                    foreach ($item in $snapshot) {
                        if ($ownedIds.Contains([int]$item.ParentProcessId) -and $ownedIds.Add([int]$item.ProcessId)) {
                            $ownedDescendants += [pscustomobject]@{ Pid = [int]$item.ProcessId; CreationDate = $item.CreationDate; Name = $item.Name }
                            $changed = $true
                        }
                    }
                } while ($changed)
                # If the root already vanished, an uncaptured detached descendant is possible.
                $treeObservedBeforeKill = $rootStillPresent -and -not $process.HasExited
            } catch { $cleanupErrors.Add('Process-tree observation: ' + $_.ToString()) }
            try { if (-not $process.HasExited) { $process.Kill($true) } }
            catch { $cleanupErrors.Add('Kill original process tree: ' + $_.ToString()) }
            try { [void]$process.WaitForExit(5000) }
            catch { $cleanupErrors.Add('Wait original process: ' + $_.ToString()) }
            # Root exit alone is insufficient after an error/timeout. Query exact
            # captured PID+creation identities; do not stop a reused PID.
            try {
                $after = @(Get-CimInstance Win32_Process -OperationTimeoutSec 2)
                $stillOwned = @($ownedDescendants | Where-Object {
                    $descendant = $_
                    @($after | Where-Object { $_.ProcessId -eq $descendant.Pid -and $_.CreationDate -eq $descendant.CreationDate }).Count -gt 0
                })
                $terminal = $treeObservedBeforeKill -and $process.HasExited -and $stillOwned.Count -eq 0
            } catch { $terminal = $false; $cleanupErrors.Add('Terminal tree observation: ' + $_.ToString()) }
            try { if ($null -ne $stdout) { $stdoutComplete = $stdout.Wait(1000) } }
            catch { $cleanupErrors.Add('Read stdout: ' + $_.ToString()) }
            try { if ($null -ne $stderr) { $stderrComplete = $stderr.Wait(1000) } }
            catch { $cleanupErrors.Add('Read stderr: ' + $_.ToString()) }
        }
        if ($didStart) {
            try { if ($process.HasExited) { $exitCode = $process.ExitCode } }
            catch { $terminal = $false; $cleanupErrors.Add('Read original exit: ' + $_.ToString()) }
        }
        $process.Dispose()
    }
    $receipt = [pscustomobject][ordered]@{
        Name = $Name; Pid = $processId; StartedUtc = $started.ToString('O'); FinishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
        ExitCode = $exitCode; TimedOut = $timedOut; OriginalError = $originalError
        TerminalConfirmed = $terminal; TerminalState = $(if ($terminal) { 'CONFIRMED' } else { 'UNKNOWN' })
        StreamsComplete = ($stdoutComplete -and $stderrComplete); WallMs = $watch.Elapsed.TotalMilliseconds; LogRoot = $LogRoot
        CleanupAttempted = $cleanupAttempted; TreeObservedBeforeKill = $treeObservedBeforeKill
        OwnedDescendantsAtTimeoutOrError = $ownedDescendants; StillOwned = $stillOwned; CleanupErrors = $cleanupErrors.ToArray()
    }
    # Even a receipt-write exception now occurs only after the cleanup above.
    Write-NewJson (Join-Path $LogRoot 'finished.json') $receipt
    [IO.File]::WriteAllText((Join-Path $LogRoot 'stdout.txt'), $(if ($stdoutComplete) { $stdout.Result } else { 'UNKNOWN: stdout did not reach terminal; see process receipt.' }), $utf8)
    [IO.File]::WriteAllText((Join-Path $LogRoot 'stderr.txt'), $(if ($stderrComplete) { $stderr.Result } else { 'UNKNOWN: stderr did not reach terminal; see process receipt.' }), $utf8)
    return $receipt
}

if ($Mode -eq 'VerifyOnly') {
    # Actual outer consumer: its OS exit is the saved verifier's exit, not a helper boolean.
    try {
        if (-not $InputRoot -or -not $VerificationOutputRoot) { throw 'VerifyOnly requires InputRoot and a new VerificationOutputRoot.' }
        $inputFull = [IO.Path]::GetFullPath($InputRoot).TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
        $outputFull = [IO.Path]::GetFullPath($VerificationOutputRoot).TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
        if ($inputFull.StartsWith($outputFull, [StringComparison]::OrdinalIgnoreCase) -or $outputFull.StartsWith($inputFull, [StringComparison]::OrdinalIgnoreCase)) { throw 'Input/output roots overlap.' }
        if (Test-Path -LiteralPath $VerificationOutputRoot) { throw 'Verification output already exists.' }
        if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw 'Fresh built host is missing; VerifyOnly never builds.' }
        $deadline = if ($BudgetDeadlineUtc) { [DateTimeOffset]::Parse($BudgetDeadlineUtc) } else { [DateTimeOffset]::UtcNow.AddMinutes(2) }
        $dotnet = Resolve-Executable 'dotnet'
        $receipt = Invoke-Bounded 'saved-verifier' $dotnet @($dll, 'verify', $InputRoot, $hostRoot, $repoRoot, $deadline.ToString('O'), $VerificationOutputRoot) ($VerificationOutputRoot.TrimEnd('\','/') + '.process') $deadline
        if (-not $receipt.TerminalConfirmed -or $receipt.TimedOut -or $null -ne $receipt.OriginalError -or -not $receipt.StreamsComplete -or $null -eq $receipt.ExitCode) { exit 9 }
        exit ([int]$receipt.ExitCode)
    } catch { [Console]::Error.WriteLine($_.ToString()); exit 9 }
}

$startedUtc = [DateTimeOffset]::UtcNow
$totalDeadline = $startedUtc.AddMinutes(35)
$buildDeadline = $startedUtc.AddMinutes(20)
$runtimeDeadline = $null
$wholeWatch = [Diagnostics.Stopwatch]::StartNew()
$stage = 'CLAIM'
$attemptRoot = $null
$claimed = $false
$initialFailureRoot = $null
$receipts = [Collections.Generic.List[object]]::new()
$requiredTests = @(
    'GoldIndependentOfActual', 'RequiredIdsExact', 'RefusalIsNotCorrectTranslation', 'NegationPolarityWholeToken',
    'ConfidenceMustBeFinite', 'StateAndAssemblyIdentityRequired', 'MissingReaderReceiptFailsTerminal',
    'SuccessfulBuildDoesNotMeanSuccessfulRun', 'FullCheckpointHonestFixtureAccepted', 'TopicOnlyMutationRejected',
    'KnnPayloadWithRehashedIdentityRejected', 'ProvenanceMultiplicityMutationRejected', 'MissingExpectedCheckpointRejected',
    'ControlFailureReachesTerminal'
)
try {
    if ($Mode -eq 'ResumePreparation') {
        # Explicit parent-authorized continuation of the same claim after setup failure.
        # Existing failure/status/exit are never moved, rewritten or deleted.
        $claimPath = Join-Path $hostRoot 'PRIMARY.claim'
        $originalClaim = [IO.File]::ReadAllText($claimPath) | ConvertFrom-Json
        $initialFailureRoot = Join-Path $hostRoot "results/$($originalClaim.AttemptId)"
        $initialStatus = [IO.File]::ReadAllText((Join-Path $initialFailureRoot 'status.json')) | ConvertFrom-Json
        if ($initialStatus.Status -ne 'PREPARATION_BLOCKED') { throw 'ResumePreparation requires a saved preparation failure.' }
        if (@(Get-ChildItem -LiteralPath $initialFailureRoot -Directory -Recurse | Where-Object Name -eq 'calls').Count -gt 0) { throw 'Native operations already started: preparation resume forbidden.' }
        $priorProcess = Get-Process -Id ([int]$originalClaim.Pid) -ErrorAction SilentlyContinue
        if ($null -ne $priorProcess -and $priorProcess.StartTime.ToUniversalTime().ToString('O') -eq $originalClaim.ProcessStartUtc) { throw 'Original PRIMARY is still active; use its original handle.' }
        $startedUtc = [DateTimeOffset]::Parse($originalClaim.StartedUtc)
        $totalDeadline = [DateTimeOffset]::Parse($originalClaim.TotalDeadlineUtc)
        $buildDeadline = [DateTimeOffset]::Parse($originalClaim.BuildAndChecksDeadlineUtc)
        if ([DateTimeOffset]::UtcNow -ge $buildDeadline) { throw 'Original build/check deadline expired; no replacement budget.' }
        $number = 1
        do { $continuationId = 'continuation-{0:D4}' -f $number; $candidate = Join-Path $initialFailureRoot $continuationId; $number++ } while (Test-Path -LiteralPath $candidate)
        New-OutputDirectory $candidate
        $attemptRoot = $candidate
        $claimed = $true
        Write-NewJson (Join-Path $attemptRoot 'claim.json') ([ordered]@{
            Mode = 'ResumePreparation'; OriginalClaim = $claimPath; OriginalClaimSha256 = Get-Sha $claimPath
            InitialFailureRoot = $initialFailureRoot; InitialStatusSha256 = Get-Sha (Join-Path $initialFailureRoot 'status.json')
            Pid = $PID; StartedUtc = [DateTimeOffset]::UtcNow.ToString('O'); BuildDeadlineUtc = $buildDeadline.ToString('O'); TotalDeadlineUtc = $totalDeadline.ToString('O')
            Authorization = 'Parent explicit same-attempt preparation repair; no second PRIMARY; native calls before continuation = 0'
        })
    } else {
    # Permanent exclusive claim prevents a duplicate PRIMARY after a crash or lost terminal response.
    $claimPath = Join-Path $hostRoot 'PRIMARY.claim'
    $claimStream = [IO.FileStream]::new($claimPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read)
    try {
        $claimed = $true
        $index = 1
        do { $attemptId = 'attempt-{0:D4}' -f $index; $candidate = Join-Path $hostRoot "results/$attemptId"; $index++ } while (Test-Path -LiteralPath $candidate)
        New-OutputDirectory $candidate
        $attemptRoot = $candidate
        $claim = [ordered]@{
            Experiment = 'P131-NEGATION-LEARNING-01'; AttemptId = $attemptId; Pid = $PID
            ProcessStartUtc = [Diagnostics.Process]::GetCurrentProcess().StartTime.ToUniversalTime().ToString('O')
            StartedUtc = $startedUtc.ToString('O'); TotalDeadlineUtc = $totalDeadline.ToString('O')
            BuildAndChecksDeadlineUtc = $buildDeadline.ToString('O'); RuntimeLimitMinutes = 15
            RequestedModel = 'gpt-6-astra'; ReasoningEffort = 'xhigh'; Worker = '/root/experiment_131'
            ModelEvidence = 'Explicit current work order; runtime identity unavailable'; AutomaticRetry = $false
        }
        $claimBytes = $utf8.GetBytes(($claim | ConvertTo-Json -Depth 20))
        $claimStream.Write($claimBytes, 0, $claimBytes.Length)
        $claimStream.Flush($true)
        Write-NewJson (Join-Path $attemptRoot 'claim.json') $claim
    } finally { $claimStream.Dispose() }
    }

    $dotnet = Resolve-Executable 'dotnet'
    $git = Resolve-Executable 'git'
    $pwsh = Join-Path $PSHOME 'pwsh.exe'
    if (-not (Test-Path -LiteralPath $pwsh -PathType Leaf)) { throw 'PowerShell 7 (pwsh.exe) is required for ArgumentList and Kill(entireProcessTree).' }
    $stage = 'PREPARATION'
    foreach ($item in @(
        @{ Name = 'git-head'; File = $git; Arguments = @('-C', $repoRoot, 'rev-parse', 'HEAD') },
        @{ Name = 'git-status'; File = $git; Arguments = @('-C', $repoRoot, 'status', '--short', '--untracked-files=all') },
        @{ Name = 'dotnet-info'; File = $dotnet; Arguments = @('--info') }
    )) {
        $receipt = Invoke-Bounded $item.Name $item.File $item.Arguments (Join-Path $attemptRoot "process/$($item.Name)") $buildDeadline
        $receipts.Add($receipt); Require-Exit $receipt
    }
    $head = [IO.File]::ReadAllText((Join-Path $attemptRoot 'process/git-head/stdout.txt')).Trim()
    if ($head -ne 'ca2deeedea88fe909935694ff50dec49ab3de04b') { throw "Source HEAD changed: $head" }
    Write-NewJson (Join-Path $attemptRoot 'environment.json') ([ordered]@{
        Head = $head; PowerShell = $PSVersionTable.PSVersion.ToString(); Dotnet = $dotnet
        HostRoot = $hostRoot; RepoRoot = $repoRoot; RunnerSha256 = Get-Sha $PSCommandPath
        SourcePin = 'HEAD plus frozen actual compiler inputs and local host/data delta; no old Debug DLL'; InitialFailureRoot = $initialFailureRoot
    })

    $stage = 'CHECKS_BUILD'
    $checkInputs = Join-Path $attemptRoot 'checks-build-inputs'
    New-OutputDirectory $checkInputs
    $receipt = Invoke-Bounded 'checks-build' $dotnet @('build', (Join-Path $hostRoot 'Checks/Checks.csproj'), '-c', 'Release', '-t:Rebuild', '--nologo', '-v:minimal',
        '--disable-build-servers', '-m:1', '-nr:false', '-p:UseSharedCompilation=false',
        "-p:CustomAfterMicrosoftCommonTargets=$(Join-Path $hostRoot 'BuildEvidence.targets')", "-p:P131EvidenceRoot=$checkInputs") (Join-Path $attemptRoot 'process/checks-build') $buildDeadline
    $receipts.Add($receipt); Require-Exit $receipt
    $stage = 'DISCOVERY'
    $receipt = Invoke-Bounded 'discovery' $dotnet @('test', (Join-Path $hostRoot 'Checks/Checks.csproj'), '-c', 'Release', '--no-build', '--no-restore', '--list-tests') (Join-Path $attemptRoot 'process/discovery') $buildDeadline
    $receipts.Add($receipt); Require-Exit $receipt
    $discoveryText = [IO.File]::ReadAllText((Join-Path $receipt.LogRoot 'stdout.txt'))
    $discovered = @([regex]::Matches($discoveryText, '(?m)^\s*P131Checks\.MeasurementChecks\.(\w+)\s*$') | ForEach-Object { $_.Groups[1].Value })
    if ($discovered.Count -ne 14 -or @($discovered | Select-Object -Unique).Count -ne 14 -or @(Compare-Object $requiredTests $discovered).Count -ne 0) { throw 'Actual discovery differs from the fourteen assigned test methods.' }
    Write-NewJson (Join-Path $attemptRoot 'discovery.json') ([ordered]@{ Required = $requiredTests; Actual = $discovered; Count = $discovered.Count; Source = 'dotnet test --list-tests stdout' })
    $stage = 'CHECKS'
    $env:P131_CHECK_OUTPUT_ROOT = Join-Path $attemptRoot 'checks-artifacts'
    $env:P131_DEADLINE_UTC = $buildDeadline.ToString('O')
    $receipt = Invoke-Bounded 'checks' $dotnet @('test', (Join-Path $hostRoot 'Checks/Checks.csproj'), '-c', 'Release', '--no-build', '--no-restore',
        '--logger', 'trx;LogFileName=test.trx', '--results-directory', $attemptRoot) (Join-Path $attemptRoot 'process/checks') $buildDeadline
    $receipts.Add($receipt); Require-Exit $receipt
    [xml]$trx = [IO.File]::ReadAllText((Join-Path $attemptRoot 'test.trx'))
    $testResults = @($trx.SelectNodes("//*[local-name()='UnitTestResult']"))
    $actualTests = @($testResults | ForEach-Object { [string]$_.testName -replace '^P131Checks\.MeasurementChecks\.', '' })
    if ($testResults.Count -ne 14 -or @($testResults | Where-Object outcome -ne 'Passed').Count -ne 0 -or @(Compare-Object $requiredTests $actualTests).Count -ne 0) { throw 'TRX does not prove all fourteen checks passed.' }
    $testCounters = $trx.SelectSingleNode("//*[local-name()='Counters']")
    $testTimes = $trx.SelectSingleNode("//*[local-name()='Times']")
    Write-NewJson (Join-Path $attemptRoot 'checks-receipt.json') ([ordered]@{
        Count = $testResults.Count; Tests = $actualTests; Passed = $true; TrxSha256 = Get-Sha (Join-Path $attemptRoot 'test.trx')
        TestRunId = [string]$trx.DocumentElement.id; Times = $testTimes.OuterXml; Counters = $testCounters.OuterXml
        AssemblySha256 = Get-Sha (Join-Path $hostRoot 'Checks/bin/Release/net9.0/Checks.dll')
        PdbSha256 = Get-Sha (Join-Path $hostRoot 'Checks/bin/Release/net9.0/Checks.pdb')
        ProbeSha256 = Get-Sha (Join-Path $hostRoot 'Checks/Probe/bin/Release/net9.0/FinalizerProbe.dll')
        CompileInputs = @(Get-ChildItem -LiteralPath $checkInputs -File | ForEach-Object { [ordered]@{ Path = $_.FullName; Sha256 = Get-Sha $_.FullName } })
    })

    $stage = 'HOST_BUILD'
    $buildInputs = Join-Path $attemptRoot 'build-inputs'
    New-OutputDirectory $buildInputs
    $receipt = Invoke-Bounded 'build' $dotnet @('build', (Join-Path $hostRoot 'Experiment.csproj'), '-c', 'Release', '-t:Rebuild', '--nologo', '-v:minimal',
        '--disable-build-servers', '-m:1', '-nr:false', '-p:UseSharedCompilation=false',
        "-p:CustomAfterMicrosoftCommonTargets=$(Join-Path $hostRoot 'BuildEvidence.targets')", "-p:P131EvidenceRoot=$buildInputs") (Join-Path $attemptRoot 'process/build') $buildDeadline
    $receipts.Add($receipt); Require-Exit $receipt
    [IO.File]::Copy((Join-Path $receipt.LogRoot 'stdout.txt'), (Join-Path $attemptRoot 'build.log'), $false)
    $runtimeDeadline = [DateTimeOffset]::UtcNow.AddMinutes(15)
    if ($runtimeDeadline -gt $totalDeadline) { $runtimeDeadline = $totalDeadline }
    $env:P131_DEADLINE_UTC = $runtimeDeadline.ToString('O')
    Write-NewJson (Join-Path $attemptRoot 'runtime-deadline.json') ([ordered]@{ StartedUtc = [DateTimeOffset]::UtcNow.ToString('O'); DeadlineUtc = $runtimeDeadline.ToString('O'); IncludesWriterReaderScoringControlsFinalization = $true })
    $evidenceRoot = Join-Path $attemptRoot 'evidence'
    foreach ($role in @('writer', 'reader')) {
        $stage = $role.ToUpperInvariant()
        $receipt = Invoke-Bounded $role $dotnet @($dll, $role, $evidenceRoot, $hostRoot, $repoRoot, $runtimeDeadline.ToString('O')) (Join-Path $attemptRoot "process/$role") $runtimeDeadline
        $receipts.Add($receipt); Require-Exit $receipt
    }
    $stage = 'SAVED_VERIFICATION'
    $honestBefore = Join-Path $attemptRoot 'verification/honest-before'
    $receipt = Invoke-Bounded 'honest-before-outer' $pwsh @('-NoProfile', '-File', $PSCommandPath, '-Mode', 'VerifyOnly', '-InputRoot', $evidenceRoot,
        '-VerificationOutputRoot', $honestBefore, '-BudgetDeadlineUtc', $runtimeDeadline.ToString('O')) (Join-Path $attemptRoot 'process/honest-before') $runtimeDeadline
    $receipts.Add($receipt); Require-Exit $receipt
    $corruptRoot = Join-Path $attemptRoot 'qa/corrupt-input'
    $receipt = Invoke-Bounded 'single-corrupt-copy' $dotnet @($dll, 'corrupt-copy', $evidenceRoot, $hostRoot, $repoRoot, $runtimeDeadline.ToString('O'), $corruptRoot) (Join-Path $attemptRoot 'process/corrupt-copy') $runtimeDeadline
    $receipts.Add($receipt); Require-Exit $receipt
    $corruptOutput = Join-Path $attemptRoot 'qa/corrupt-verification'
    $receipt = Invoke-Bounded 'corrupt-verifier-outer' $pwsh @('-NoProfile', '-File', $PSCommandPath, '-Mode', 'VerifyOnly', '-InputRoot', $corruptRoot,
        '-VerificationOutputRoot', $corruptOutput, '-BudgetDeadlineUtc', $runtimeDeadline.ToString('O')) (Join-Path $attemptRoot 'process/corrupt-verifier') $runtimeDeadline
    $receipts.Add($receipt); Require-Exit $receipt 9
    $negative = [IO.File]::ReadAllText((Join-Path $corruptOutput 'validation.json')) | ConvertFrom-Json
    $stateCheck = @($negative.checks | Where-Object id -eq 'STATE_EXPECTATION')
    $negativeStatus = [IO.File]::ReadAllText((Join-Path $corruptOutput 'status.json')) | ConvertFrom-Json
    $negativeExit = [IO.File]::ReadAllText((Join-Path $corruptOutput 'exit.json')) | ConvertFrom-Json
    if ($negative.exitCode -ne 9 -or $negative.inputUnchanged -ne $true -or $stateCheck.Count -ne 1 -or $stateCheck[0].passed -ne $false -or
        $stateCheck[0].reason -notmatch 'EXPECTED_LIVE/knn_store' -or $negativeStatus.status -ne 'INVALID_MEASUREMENT' -or $negativeStatus.exitCode -ne 9 -or $negativeExit.exitCode -ne 9) {
        throw 'Real negative verifier failed to reach independent expected KNN payload comparison with coherent nonzero terminal receipts.'
    }
    $honestAfter = Join-Path $attemptRoot 'verification/honest-after'
    $receipt = Invoke-Bounded 'honest-after-outer' $pwsh @('-NoProfile', '-File', $PSCommandPath, '-Mode', 'VerifyOnly', '-InputRoot', $evidenceRoot,
        '-VerificationOutputRoot', $honestAfter, '-BudgetDeadlineUtc', $runtimeDeadline.ToString('O')) (Join-Path $attemptRoot 'process/honest-after') $runtimeDeadline
    $receipts.Add($receipt); Require-Exit $receipt
    Write-NewJson (Join-Path $attemptRoot 'qa/real-exit-control.json') ([ordered]@{
        HonestBeforeOuterExit = @($receipts | Where-Object Name -eq 'honest-before-outer')[0].ExitCode
        CorruptOuterExit = @($receipts | Where-Object Name -eq 'corrupt-verifier-outer')[0].ExitCode
        HonestAfterOuterExit = $receipt.ExitCode; ReachedCheck = 'STATE_EXPECTATION'; Reason = $stateCheck[0].reason
        InputUnchanged = $negative.inputUnchanged; AdditionalTrain = 0; AdditionalFlow = 0; AdditionalLoad = 0
        Interpretation = 'Actual OS exits of three VerifyOnly pwsh processes; expected rejection is a control result, never a PRIMARY rerun.'
    })
    $stage = 'FINALIZATION'
    foreach ($file in @('report.md','raw.json','metrics.json','ledger.json','state-receipts.json','comparator-controls.json')) {
        [IO.File]::Copy((Join-Path $honestAfter $file), (Join-Path $attemptRoot $file), $false)
    }
    if ($null -ne $initialFailureRoot) {
        [IO.File]::AppendAllText((Join-Path $attemptRoot 'report.md'), "`n`nПродолжение единственного PRIMARY после отказа подготовки до создания git PID. Исходные failure/status/exit сохранены без изменений: $initialFailureRoot. Общие deadlines исходного claim не продлевались.`n", $utf8)
    }
    [IO.File]::Copy((Join-Path $evidenceRoot 'training-receipts.json'), (Join-Path $attemptRoot 'training-receipts.json'), $false)
    $manifestFiles = @(Get-ChildItem -LiteralPath $attemptRoot -File -Recurse | Sort-Object FullName | ForEach-Object {
        [ordered]@{ Path = [IO.Path]::GetRelativePath($attemptRoot, $_.FullName); Sha256 = Get-Sha $_.FullName; Bytes = $_.Length }
    })
    Write-NewJson (Join-Path $attemptRoot 'manifest.json') ([ordered]@{ Experiment = 'P131-NEGATION-LEARNING-01'; Files = $manifestFiles; InitialFailureRoot = $initialFailureRoot; ExcludesSelfAndTerminal = $true })
    if ([DateTimeOffset]::UtcNow -ge $runtimeDeadline -or [DateTimeOffset]::UtcNow -ge $totalDeadline) { throw 'Finalization exceeded runtime/overall deadline.' }
    Write-NewJson (Join-Path $attemptRoot 'status.json') ([ordered]@{ Status = 'VALID'; ExitCode = 0; Stage = 'TERMINAL'; ScientificResult = 'Read measured P/N/H/X; no required improvement threshold.'; WallSeconds = $wholeWatch.Elapsed.TotalSeconds; Receipts = $receipts.ToArray() })
    Write-NewJson (Join-Path $attemptRoot 'exit.json') ([ordered]@{ ExitCode = 0; Status = 'VALID' })
    Write-Output "Q131 completed measurement: $attemptRoot"
    exit 0
} catch {
    $originalError = $_.ToString()
    if ($claimed -and $null -ne $attemptRoot) {
        $modelCallsStarted = Test-Path -LiteralPath (Join-Path $attemptRoot 'evidence/calls')
        $status = if ($stage -in @('CLAIM','PREPARATION','CHECKS_BUILD','DISCOVERY','CHECKS','HOST_BUILD') -or ($stage -eq 'WRITER' -and -not $modelCallsStarted)) { 'PREPARATION_BLOCKED' } else { 'INVALID_MEASUREMENT' }
        try {
            if (-not (Test-Path -LiteralPath (Join-Path $attemptRoot 'status.json'))) {
                Write-NewJson (Join-Path $attemptRoot 'status.json') ([ordered]@{ Status = $status; ExitCode = 9; Stage = $stage; Error = $originalError; WallSeconds = $wholeWatch.Elapsed.TotalSeconds; Receipts = $receipts.ToArray(); AutomaticRetry = $false })
            }
            if (-not (Test-Path -LiteralPath (Join-Path $attemptRoot 'exit.json'))) { Write-NewJson (Join-Path $attemptRoot 'exit.json') ([ordered]@{ ExitCode = 9; Status = $status }) }
            if (-not (Test-Path -LiteralPath (Join-Path $attemptRoot 'report.md'))) {
                [IO.File]::WriteAllText((Join-Path $attemptRoot 'report.md'), "Измерение не принято. Стадия: $stage. Причина: $originalError`nНи успех, ни отсутствие научного выигрыша этим отказом не установлены. Все частичные данные и исходные процессы сохранены. Повтор не запускался.", $utf8)
            }
        } catch { [Console]::Error.WriteLine('Finalizer write error after original failure: ' + $_.ToString()) }
    }
    [Console]::Error.WriteLine($originalError)
    exit 9
}
