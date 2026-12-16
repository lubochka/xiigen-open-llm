[CmdletBinding()]
param(
    [ValidateSet('Primary', 'VerifyOnly')][string]$Mode = 'Primary',
    [string]$AttemptId = 'attempt-0001',
    [string]$InputRoot,
    [string]$VerificationOutputRoot,
    [string]$BudgetDeadlineUtc
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$hostRoot = $PSScriptRoot
$repoRoot = [IO.Path]::GetFullPath((Join-Path $hostRoot '../../..'))
$dll = Join-Path $hostRoot 'bin/Release/net9.0/ScopedExpressionExperiment.dll'
$utf8 = [Text.UTF8Encoding]::new($false)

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
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        Write-NewJson (Join-Path $LogRoot 'started.json') ([ordered]@{
            Name = $Name; Pid = $processId; ParentPid = $PID; StartedUtc = $started.ToString('O')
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
    # This is also the real outer entry point used by the negative control. It never builds or trains.
    try {
        if (-not $InputRoot -or -not $VerificationOutputRoot) { throw 'VerifyOnly requires separate InputRoot and VerificationOutputRoot.' }
        $inputFull = [IO.Path]::GetFullPath($InputRoot).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
        $outputFull = [IO.Path]::GetFullPath($VerificationOutputRoot).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
        if ($inputFull.StartsWith($outputFull, [StringComparison]::OrdinalIgnoreCase) -or $outputFull.StartsWith($inputFull, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'InputRoot and VerificationOutputRoot overlap.'
        }
        if (Test-Path -LiteralPath $VerificationOutputRoot) { throw "Verification output already exists: $VerificationOutputRoot" }
        if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "Final built host is unavailable: $dll. VerifyOnly does not build." }
        $dotnet = (Get-Command dotnet -CommandType Application).Source
        $deadline = if ($BudgetDeadlineUtc) { [DateTimeOffset]::Parse($BudgetDeadlineUtc) } else { [DateTimeOffset]::UtcNow.AddSeconds(120) }
        $processLogs = $VerificationOutputRoot.TrimEnd('\', '/') + '.process'
        $receipt = Invoke-Bounded 'saved-verifier' $dotnet @($dll, 'verify', '--input-root', $InputRoot, '--output-root', $VerificationOutputRoot) $processLogs $deadline
        if (-not $receipt.TerminalConfirmed -or $receipt.TimedOut -or $null -ne $receipt.OriginalError -or -not $receipt.StreamsComplete) { exit 9 }
        # No helper-result coercion: the actual verifier exit becomes this pwsh process exit.
        exit ([int]$receipt.ExitCode)
    } catch { [Console]::Error.WriteLine($_.ToString()); exit 9 }
}

if ($AttemptId -ne 'attempt-0001') { [Console]::Error.WriteLine('Only the assigned attempt-0001 is allowed.'); exit 64 }
$attemptRoot = Join-Path $hostRoot "results/$AttemptId"
if (Test-Path -LiteralPath $attemptRoot) {
    [Console]::Error.WriteLine("Existing attempt preserved: $attemptRoot. Read its original claim/process handles; no retry or renumbering.")
    exit 73
}
$wholeWatch = [Diagnostics.Stopwatch]::StartNew()
$totalDeadline = [DateTimeOffset]::UtcNow.AddSeconds(600)
$runtimeDeadline = $null
$stage = 'PREPARATION'
$claimed = $false
$receipts = [Collections.Generic.List[object]]::new()
try {
    New-OutputDirectory $attemptRoot
    $claimed = $true
    Write-NewJson (Join-Path $attemptRoot 'claim.json') ([ordered]@{
        ExperimentId = 'METHOD-KNN-SCOPED-EXPRESSION-TARGET-01'; AttemptId = $AttemptId
        Pid = $PID; ProcessStartUtc = [Diagnostics.Process]::GetCurrentProcess().StartTime.ToUniversalTime().ToString('O')
        StartedUtc = [DateTimeOffset]::UtcNow.ToString('O'); TotalDeadlineUtc = $totalDeadline.ToString('O')
        BuildRestoreLimitSeconds = 300; RuntimeLimitSeconds = 120; TotalLimitSeconds = 600
        TrainBudget = 4; PairPresentationBudget = 32; PredictBudget = 32; AutomaticRetry = $false
    })
    $dotnet = (Get-Command dotnet -CommandType Application).Source
    $pwsh = Join-Path $PSHOME 'pwsh.exe'
    $head = (& git -C $repoRoot rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0) { throw 'Cannot read source revision.' }
    $dirty = @(& git -C $repoRoot status --short)
    if ($LASTEXITCODE -ne 0) { throw 'Cannot read git status.' }
    Write-NewJson (Join-Path $attemptRoot 'environment.json') ([ordered]@{
        ActualHead = $head; DirtyPaths = $dirty; PowerShell = $PSVersionTable.PSVersion.ToString()
        DotnetExecutable = $dotnet; HostRoot = $hostRoot; Os = [Environment]::OSVersion.ToString()
        RunnerSha256 = Get-Sha $PSCommandPath; ProjectSha256 = Get-Sha (Join-Path $hostRoot 'Experiment.csproj')
        SdkSelectionSha256 = Get-Sha (Join-Path $hostRoot 'global.json')
    })
    $buildInputs = Join-Path $attemptRoot 'build-inputs'
    New-OutputDirectory $buildInputs
    $buildDeadline = [DateTimeOffset]::UtcNow.AddSeconds(300)
    if ($buildDeadline -gt $totalDeadline) { $buildDeadline = $totalDeadline }
    $stage = 'BUILD'
    $receipt = Invoke-Bounded 'build' $dotnet @('build', (Join-Path $hostRoot 'Experiment.csproj'), '-c', 'Release', '-t:Rebuild', '--nologo', '-v:minimal',
        '--disable-build-servers', '-m:1', '-nr:false', '-p:UseSharedCompilation=false',
        "-p:CustomAfterMicrosoftCommonTargets=$(Join-Path $hostRoot 'BuildEvidence.targets')", "-p:Q130EvidenceRoot=$buildInputs") (Join-Path $attemptRoot 'process/build') $buildDeadline
    $receipts.Add($receipt)
    Require-Exit $receipt
    if (@(Get-ChildItem -LiteralPath $buildInputs -Filter '*.inputs.txt').Count -lt 3) { throw 'Compile-input evidence missing for host or native project closure.' }
    $runtimeDeadline = [DateTimeOffset]::UtcNow.AddSeconds(120)
    if ($runtimeDeadline -gt $totalDeadline) { $runtimeDeadline = $totalDeadline }
    $stage = 'DISCOVERY'
    $receipt = Invoke-Bounded 'discovery' $dotnet @($dll, 'discover') (Join-Path $attemptRoot 'process/discovery') $runtimeDeadline
    $receipts.Add($receipt)
    Require-Exit $receipt
    $discovery = Get-Content -LiteralPath (Join-Path $receipt.LogRoot 'stdout.txt') -Raw | ConvertFrom-Json
    $expectedChecks = @('SOURCE_BINDING', 'COPY_A_NATIVE_FIDELITY', 'SCOPE_TARGET', 'SCOPE_CONTROL', 'CURRENT_QUERY_UNCHANGED', 'ACTUAL_NATIVE_PAIRS', 'ANSWER_COMPLETENESS', 'LEARNED_BLOCK_CONTROLS', 'DOSE', 'MEASUREMENTS')
    if ($discovery.Experiment -ne 'METHOD-KNN-SCOPED-EXPRESSION-TARGET-01' -or $discovery.Required.Count -ne 10 -or
        @(Compare-Object $expectedChecks $discovery.Required).Count -ne 0) { throw 'Discovery does not match the assigned required checks.' }
    $rawRoot = Join-Path $attemptRoot 'raw'
    $stage = 'PRIMARY'
    $receipt = Invoke-Bounded 'primary' $dotnet @($dll, 'primary', '--root', $rawRoot, '--repo', $repoRoot, '--build-inputs', $buildInputs) (Join-Path $attemptRoot 'process/primary') $runtimeDeadline
    $receipts.Add($receipt)
    Require-Exit $receipt
    $raw = Get-Content -LiteralPath (Join-Path $rawRoot 'metrics.json') -Raw | ConvertFrom-Json
    if ($raw.ExecutedAssemblySha256 -ne (Get-Sha $dll) -or $raw.NativeAssemblySha256 -ne (Get-Sha (Join-Path (Split-Path $dll) 'SemanticCompiler.dll'))) {
        throw 'Executed assembly receipt differs from the final built assemblies.'
    }
    $stage = 'SAVED_VERIFICATION'
    $honestBefore = Join-Path $attemptRoot 'verification/honest-before'
    $receipt = Invoke-Bounded 'honest-before-outer' $pwsh @('-NoProfile', '-File', $PSCommandPath, '-Mode', 'VerifyOnly', '-InputRoot', $rawRoot,
        '-VerificationOutputRoot', $honestBefore, '-BudgetDeadlineUtc', $runtimeDeadline.ToString('O')) (Join-Path $attemptRoot 'process/honest-before') $runtimeDeadline
    $receipts.Add($receipt)
    Require-Exit $receipt
    $corruptRoot = Join-Path $attemptRoot 'qa/corrupt-input'
    $receipt = Invoke-Bounded 'single-corruption-copy' $dotnet @($dll, 'corrupt-copy', '--input-root', $rawRoot, '--output-root', $corruptRoot) (Join-Path $attemptRoot 'process/corrupt-copy') $runtimeDeadline
    $receipts.Add($receipt)
    Require-Exit $receipt
    $corruptOutput = Join-Path $attemptRoot 'qa/corrupt-verification'
    $receipt = Invoke-Bounded 'corrupt-verifier-outer' $pwsh @('-NoProfile', '-File', $PSCommandPath, '-Mode', 'VerifyOnly', '-InputRoot', $corruptRoot,
        '-VerificationOutputRoot', $corruptOutput, '-BudgetDeadlineUtc', $runtimeDeadline.ToString('O')) (Join-Path $attemptRoot 'process/corrupt-verifier') $runtimeDeadline
    $receipts.Add($receipt)
    Require-Exit $receipt 9
    $negative = Get-Content -LiteralPath (Join-Path $corruptOutput 'validation.json') -Raw | ConvertFrom-Json
    $scope = @($negative.verdict.Checks | Where-Object Id -eq 'SCOPE_TARGET')
    $source = @($negative.verdict.Checks | Where-Object Id -eq 'SOURCE_BINDING')
    $scopeFindings = @($scope[0].Findings)
    if ($negative.ExitCode -ne 9 -or $negative.InputUnchanged -ne $true -or $source.Count -ne 1 -or $source[0].Passed -ne $true -or
        $scope.Count -ne 1 -or $scope[0].Passed -ne $false -or $scopeFindings.Count -ne 1 -or
        $scopeFindings[0].Stage -ne 'SCOPE' -or $scopeFindings[0].Reason -ne 'TARGET_KIND_MISMATCH' -or $scopeFindings[0].Field -ne 'T1/0/1/TargetBag') {
        throw 'Negative verifier did not reach the intended target predicate after valid source/IDs/counts.'
    }
    $honestAfter = Join-Path $attemptRoot 'verification/honest-after'
    $receipt = Invoke-Bounded 'honest-after-outer' $pwsh @('-NoProfile', '-File', $PSCommandPath, '-Mode', 'VerifyOnly', '-InputRoot', $rawRoot,
        '-VerificationOutputRoot', $honestAfter, '-BudgetDeadlineUtc', $runtimeDeadline.ToString('O')) (Join-Path $attemptRoot 'process/honest-after') $runtimeDeadline
    $receipts.Add($receipt)
    Require-Exit $receipt
    Write-NewJson (Join-Path $attemptRoot 'qa/real-exit-control.json') ([ordered]@{
        HonestBeforeExit = 0; CorruptVerifierOuterExit = 9; HonestAfterExit = $receipt.ExitCode
        ReachedStage = $scopeFindings[0].Stage; ReachedReason = $scopeFindings[0].Reason
        SourceBindingPassedOnCorruptInput = $source[0].Passed; InputUnchanged = $negative.InputUnchanged
        AdditionalTrainCalls = 0; AdditionalPredictCalls = 0; Receipts = @($receipts | Where-Object Name -Match 'honest|corrupt')
        Interpretation = 'Expected rejection is a control result. The VerifyOnly pwsh process itself exited 9; the experiment harness checks that exit and exact reached predicate.'
    })
    [IO.File]::Copy((Join-Path $honestAfter 'report.md'), (Join-Path $attemptRoot 'report.md'), $false)
    if ([DateTimeOffset]::UtcNow -ge $runtimeDeadline -or [DateTimeOffset]::UtcNow -ge $totalDeadline) { throw 'Finalization exceeded the runtime/total deadline.' }
    $stage = 'TERMINAL'
    Write-NewJson (Join-Path $attemptRoot 'status.json') ([ordered]@{
        State = 'PROCEDURE_VALID'; ExitCode = 0; ScientificResult = 'See measured per-ID answers and report; no mandatory B=4/4 threshold.'
        TransferAcceptance = 'HOLD_FOR_REVIEW'; Stage = $stage; TotalWallSeconds = $wholeWatch.Elapsed.TotalSeconds
        FinishedUtc = [DateTimeOffset]::UtcNow.ToString('O'); Receipts = $receipts.ToArray()
    })
    Write-Output "Q130 terminal: PROCEDURE_VALID; scientific result recorded separately; $attemptRoot"
    exit 0
} catch {
    if ($claimed) {
        $failure = [ordered]@{ State = $(if ($stage -in @('PREPARATION', 'BUILD', 'DISCOVERY')) { 'PREPARATION_BLOCKED' } else { 'PROCEDURE_INVALID_OR_INTERRUPTED' })
            ExitCode = 9; Stage = $stage; Error = $_.ToString(); TotalWallSeconds = $wholeWatch.Elapsed.TotalSeconds
            FinishedUtc = [DateTimeOffset]::UtcNow.ToString('O'); Receipts = $receipts.ToArray(); AutomaticRetry = $false }
        Write-NewJson (Join-Path $attemptRoot 'status.json') $failure
        if (-not (Test-Path -LiteralPath (Join-Path $attemptRoot 'report.md'))) {
            [IO.File]::WriteAllText((Join-Path $attemptRoot 'report.md'), "Опыт не принят. Стадия: $stage. Ошибка: $($_.ToString())`nИсходные процессы и частичные данные сохранены. Повтор не выполнялся. Научный успех не заявляется.", $utf8)
        }
    }
    [Console]::Error.WriteLine($_.ToString())
    exit 9
}
