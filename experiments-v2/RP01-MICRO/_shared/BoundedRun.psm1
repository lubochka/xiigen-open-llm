# The common helper of the harness of experiments RP01-MICRO: launching a child process with a real time limit.
#
# Why it is needed. The launchers of the experiments waited for a child without a time bound. Three
# real diagnostic defects followed from this:
#   1) a hung experiment kept the session forever and nobody learned the reason;
#   2) a successful answer of the child was passed off as a success of the whole run, even when the external
#      launcher had already gone beyond its time limit;
#   3) the lock of the directory was removed before the tree of child processes was stopped,
#      and the next run started over the live old one.
#
# The helper closes exactly this: an explicit time limit in seconds, capturing both output streams
# into files, stopping its OWN whole tree of children, waiting for their actual disappearance
# and keeping the exit code of the child and the code of the external launcher separately.
#
# This module never touches other people's processes and other people's locks: only
# processes from the descendants of its own child, confirmed by the start time mark, are stopped.

# The code of the external launcher when the child could not start at all.
$script:ExitStartFailed = 125
# The code of the external launcher when the time limit fired (the generally accepted value for a timeout).
$script:ExitTimeout = 124
# The code of the external launcher when a live descendant stayed after the tree was stopped.
$script:ExitTreeNotStopped = 126
# The table of taken locks: the path of a lock -> the open file stream that holds it.
$script:ClaimStreams = @{}
# The list of unfinished bounded launches: while it is not empty, the lock must not be removed.
$script:OutstandingRuns = [System.Collections.Generic.List[string]]::new()

function Get-BoundedExitCodeMap {
    # Gives the values of the external launcher's codes outside, so that a check does not guess the numbers.
    return [ordered]@{
        start_failed     = $script:ExitStartFailed
        timeout          = $script:ExitTimeout
        tree_not_stopped = $script:ExitTreeNotStopped
    }
}

function Write-CleanTextFile {
    # Writes a text file at once in a form fit for a commit: UTF-8 without a byte order
    # mark, LF line feeds, without spaces at line ends.
    param([Parameter(Mandatory)][string] $Path, [string[]] $Lines)
    # Every line is converted to text, the carriage return and the trailing spaces are removed from it.
    $clean = @($Lines | ForEach-Object { (($_ -as [string]) -replace "`r", '') -replace '[ \t]+$', '' })
    # The lines are joined exactly by an LF line feed.
    $text = [string]::Join("`n", $clean)
    # ALL line feeds already present at the end of the text are removed. Without this step
    # the captured output of a child that itself ends with a line feed
    # got a second one, and an empty line appeared at the end of the file. The pre-commit gate
    # prints the warning "new blank line at EOF" for it, and this forbids a commit.
    $text = $text.TrimEnd("`n")
    # A non-empty file ends with exactly one line feed and without a single empty line.
    if ($text.Length -gt 0) { $text = $text + "`n" }
    # The directory of the file is created in advance, otherwise the write will fail.
    $directory = Split-Path -Parent $Path
    if ($directory -and -not (Test-Path -LiteralPath $directory)) {
        [void](New-Item -ItemType Directory -Force -Path $directory)
    }
    # The write goes directly through .NET, to be sure not to get a byte order mark.
    [System.IO.File]::WriteAllText($Path, $text, (New-Object System.Text.UTF8Encoding($false)))
}

function Write-CleanJsonFile {
    # Writes an object as JSON in the same form fit for a commit and checks the parsing at once.
    param([Parameter(Mandatory)][string] $Path, [Parameter(Mandatory)] $Value, [int] $Depth = 10)
    # The object is turned into JSON text with a sufficient depth of nesting.
    $json = $Value | ConvertTo-Json -Depth $Depth
    # The text is cut into lines to apply the common formatting rule.
    Write-CleanTextFile -Path $Path -Lines ($json -split "`n")
    # The written file must be parseable back: otherwise the evidence is unfit.
    $null = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    # The path is returned so that the caller can refer to the ready file.
    return $Path
}

function Resolve-BoundedOuterExitCode {
    # A pure decision function: which code the EXTERNAL launcher must return.
    # It is separated on purpose, so that the rule "a success of the child does not hide exceeding
    # the time limit" can be checked without a live race of processes.
    param(
        [bool] $Started,
        [bool] $TimedOut,
        [bool] $TreeStopConfirmed,
        [System.Nullable[int]] $ChildExitCode
    )
    # The child did not start: there is nothing to say about its code.
    if (-not $Started) { return $script:ExitStartFailed }
    # A live descendant after the tree was stopped is the most dangerous outcome, it is more important than the time limit.
    if (-not $TreeStopConfirmed) { return $script:ExitTreeNotStopped }
    # The time limit fired: the outside code is non-zero, even if the child had time to answer with zero.
    if ($TimedOut) { return $script:ExitTimeout }
    # There is no code of the child, although it started and kept within the time limit: the outcome is unknown.
    if ($null -eq $ChildExitCode) { return $script:ExitStartFailed }
    # The ordinary case: the child's own code goes outside without a substitution.
    return [int] $ChildExitCode
}

function Get-OwnedDescendantSnapshot {
    # Gathers THE DESCENDANTS of its own child with the start time mark of every process.
    # The mark is needed because a process number in Windows is reused: without it
    # the absence of exactly the process that we observed cannot be proved.
    param([Parameter(Mandatory)][int] $RootProcessId)
    # A snapshot of all processes is taken once and with a limit on the waiting time.
    $all = @(Get-CimInstance -ClassName Win32_Process -OperationTimeoutSec 5 -ErrorAction Stop)
    # The descendants found are gathered here.
    $found = [System.Collections.Generic.List[object]]::new()
    # The queue of the walk begins with the child itself.
    $frontier = [System.Collections.Generic.List[int]]::new()
    [void]$frontier.Add($RootProcessId)
    # The walk goes by levels while new children are found.
    while ($frontier.Count -gt 0) {
        # The current level of numbers is taken, and the queue is freed for the next one.
        $current = @($frontier.ToArray())
        $frontier.Clear()
        foreach ($parentId in $current) {
            # The children of this process are searched by the parent field in the snapshot.
            foreach ($candidate in @($all | Where-Object { $_.ParentProcessId -eq $parentId })) {
                # The root itself does not get into the list of descendants.
                if ($candidate.ProcessId -eq $RootProcessId) { continue }
                # A process already found is not added a second time.
                if (@($found | Where-Object { $_.pid -eq $candidate.ProcessId }).Count -gt 0) { continue }
                # The start mark is brought to a strict form of time in the UTC time zone.
                $startUtc = $null
                if ($null -ne $candidate.CreationDate) {
                    $startUtc = ([datetime]$candidate.CreationDate).ToUniversalTime().ToString('o')
                }
                # The record of a descendant: the number, the name and the start mark; this is its identification.
                [void]$found.Add([ordered]@{
                    pid        = [int] $candidate.ProcessId
                    name       = [string] $candidate.Name
                    start_utc  = $startUtc
                    parent_pid = [int] $candidate.ParentProcessId
                })
                # Its own children must be walked too.
                [void]$frontier.Add([int] $candidate.ProcessId)
            }
        }
    }
    # A flat list of all the descendants goes outside.
    return @($found.ToArray())
}

function Test-ObservedProcessAlive {
    # Checks whether EXACTLY the process observed earlier is alive: the number AND the start mark.
    param([Parameter(Mandatory)][int] $ProcessId, [string] $StartUtc)
    try {
        # A process with this number is searched in the system by a direct query.
        $live = @(Get-CimInstance -ClassName Win32_Process -Filter "ProcessId = $ProcessId" -OperationTimeoutSec 5 -ErrorAction Stop)
        # There is no such number: the observed process is definitely gone.
        if ($live.Count -eq 0) { return $false }
        # The start mark was not known: we consider it alive by the match of the number alone.
        if ([string]::IsNullOrEmpty($StartUtc)) { return $true }
        # The start mark of the new owner of the number is compared with the observed one.
        $liveStart = $null
        if ($null -ne $live[0].CreationDate) {
            $liveStart = ([datetime]$live[0].CreationDate).ToUniversalTime().ToString('o')
        }
        # Only a full match of the identification counts as alive, otherwise the number was reused.
        return ($liveStart -eq $StartUtc)
    } catch {
        # The query did not succeed: it is more honest to say "absence is not proved", that is, to consider it alive.
        return $true
    }
}

function Stop-ObservedProcess {
    # Stops one observed process after first comparing its identification.
    param([Parameter(Mandatory)][int] $ProcessId, [string] $StartUtc)
    # A process with a foreign start mark is not ours: we do not touch such a one in any case.
    if (-not (Test-ObservedProcessAlive -ProcessId $ProcessId -StartUtc $StartUtc)) { return 'ALREADY_GONE' }
    try {
        # The stop goes by the ordinary means of the platform by the exact process number.
        $target = [System.Diagnostics.Process]::GetProcessById($ProcessId)
        $target.Kill()
        return 'KILL_REQUESTED'
    } catch {
        # The reason for a failure is kept as text: it must not be passed over in silence.
        return "KILL_FAILED: $($_.Exception.Message)"
    }
}

function Invoke-DeadlineBoundedProcess {
    # Launches a child process with an explicit time limit and returns a detailed receipt.
    param(
        # What to launch.
        [Parameter(Mandatory)][string] $FilePath,
        # With which arguments to launch.
        [string[]] $ArgumentList = @(),
        # The time limit in seconds: a real bound of the wait.
        [Parameter(Mandatory)][int] $TimeoutSeconds,
        # Where to put the ordinary output stream.
        [Parameter(Mandatory)][string] $StdoutPath,
        # Where to put the error stream.
        [Parameter(Mandatory)][string] $StderrPath,
        # The working directory of the child.
        [string] $WorkingDirectory = $null,
        # How many seconds to wait for the actual disappearance of the tree after the stop.
        [int] $ReapTimeoutSeconds = 10,
        # ONLY for the negative case of the check: deliberately do NOT stop the tree.
        # The real launchers of the experiments never pass this key.
        [switch] $NegativeControlSkipTreeStop
    )
    # The stopwatch of the external launcher: it measures exactly our wait and not the time of the child.
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    # The time limit is converted into an absolute moment, so that it cannot be "prolonged" by accident.
    $deadline = [datetimeoffset]::UtcNow.AddSeconds($TimeoutSeconds)
    # The fields of the receipt are set up in advance with the values "we observed nothing".
    $started = $false
    $childPid = $null
    $childStartUtc = $null
    $childExitCode = $null
    $timedOut = $false
    $timedOutAfterChildExit = $false
    $errorText = $null
    $descendants = @()
    $aliveAfterStop = @()
    $treeStopAttempted = $false
    $stopResults = @()
    $stdoutComplete = $false
    $stderrComplete = $false
    $runKey = [guid]::NewGuid().ToString('n')
    # The description of the launch is prepared in advance: the child is born with both streams captured.
    $info = [System.Diagnostics.ProcessStartInfo]::new()
    $info.FileName = $FilePath
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.CreateNoWindow = $true
    # Both streams are read as UTF-8. The limit, honestly: this sets only THE PARSING of the bytes
    # on our side. If the child itself cannot give its output in the inherited
    # code page of the console (for example, CP437 does not know Cyrillic), it will replace the characters
    # with "?" already inside itself, and no parsing outside will correct this any more. Such
    # a child must set UTF-8 on its output itself.
    $info.StandardOutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $info.StandardErrorEncoding = New-Object System.Text.UTF8Encoding($false)
    # The working directory is set only if it is named and exists.
    if ($WorkingDirectory -and (Test-Path -LiteralPath $WorkingDirectory)) { $info.WorkingDirectory = $WorkingDirectory }
    # The arguments are passed one at a time, without gluing them into a string: in this way spaces in paths do not break.
    foreach ($argument in $ArgumentList) { [void]$info.ArgumentList.Add([string] $argument) }
    # The process object itself is created separately from the description of the launch.
    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo = $info
    # The texts of the streams are kept here: they will be needed even on a break by the time limit.
    $stdoutTask = $null
    $stderrTask = $null
    try {
        # Launching the child; from this moment the launch counts as unfinished and holds the lock.
        [void]$process.Start()
        $started = $true
        [void]$script:OutstandingRuns.Add($runKey)
        # The identification of the child: the process number and its own start mark.
        $childPid = [int] $process.Id
        try { $childStartUtc = $process.StartTime.ToUniversalTime().ToString('o') } catch { $childStartUtc = $null }
        # Reading the streams begins at once and does not block waiting for the time limit.
        $stdoutTask = $process.StandardOutput.ReadToEndAsync()
        $stderrTask = $process.StandardError.ReadToEndAsync()
        # The wait goes in short steps, so that the time limit is checked often and honestly.
        while (-not $process.WaitForExit(200)) {
            # The time limit has come while the child is still working: waiting further is forbidden.
            if ([datetimeoffset]::UtcNow -ge $deadline) { $timedOut = $true; break }
        }
        if (-not $timedOut) {
            # The child exited by itself: its own exit code is kept SEPARATELY.
            $childExitCode = [int] $process.ExitCode
            # But if by this moment the external time limit has already passed, it is still an exceeding of the time limit.
            if ([datetimeoffset]::UtcNow -ge $deadline) { $timedOut = $true; $timedOutAfterChildExit = $true }
        }
    } catch {
        # Any failure of the observation is kept as text and does not cancel the clean-up below.
        $errorText = $_.ToString()
    }
    # The descendants are observed WHILE the child is still alive: later the identifications can no longer be obtained.
    # A snapshot by an exited child is forbidden: its process number in Windows could have been
    # reused, and then we would take FOREIGN children for our descendants.
    if ($started -and -not $process.HasExited) {
        try {
            # The raw descendants are taken by walking the tree from our own child.
            $rawDescendants = @(Get-OwnedDescendantSnapshot -RootProcessId $childPid)
            # A descendant cannot start earlier than its ancestor: such a record is not ours.
            $descendants = @($rawDescendants | Where-Object {
                [string]::IsNullOrEmpty($_.start_utc) -or [string]::IsNullOrEmpty($childStartUtc) -or
                ([datetimeoffset]::Parse($_.start_utc) -ge [datetimeoffset]::Parse($childStartUtc))
            })
        } catch { $errorText = "$errorText; снимок потомства не удался: $($_.Exception.Message)" }
    }
    # Stopping the tree is needed when the time limit fired or the observation broke off.
    if ($started -and ($timedOut -or $null -ne $errorText) -and -not $process.HasExited) {
        $treeStopAttempted = $true
        if ($NegativeControlSkipTreeStop) {
            # The negative case of the check: we stop ONLY the child and leave the descendant alive.
            try { $process.Kill($false); $stopResults += 'NEGATIVE_CONTROL_CHILD_ONLY' } catch { $stopResults += "NEGATIVE_CONTROL_KILL_FAILED: $($_.Exception.Message)" }
        } else {
            # The ordinary way: the whole tree is stopped entirely while its parts are still connected.
            try { $process.Kill($true); $stopResults += 'TREE_KILL_REQUESTED' } catch { $stopResults += "TREE_KILL_FAILED: $($_.Exception.Message)" }
            # Then every observed descendant is finished off by its exact identification.
            foreach ($descendant in $descendants) {
                $stopResults += ("{0}:{1}" -f $descendant.pid, (Stop-ObservedProcess -ProcessId $descendant.pid -StartUtc $descendant.start_utc))
            }
        }
    }
    # The streams are read to the end already after the stop: in this way the partial output gets into the log.
    if ($started) {
        try { $stdoutComplete = [bool] $stdoutTask.Wait(3000) } catch { $stdoutComplete = $false }
        try { $stderrComplete = [bool] $stderrTask.Wait(3000) } catch { $stderrComplete = $false }
    }
    # Both logs are always written: the evidence is needed on a break by the time limit too.
    $stdoutText = ''
    if ($stdoutComplete -and $null -ne $stdoutTask) { $stdoutText = [string] $stdoutTask.Result }
    $stderrText = ''
    if ($stderrComplete -and $null -ne $stderrTask) { $stderrText = [string] $stderrTask.Result }
    Write-CleanTextFile -Path $StdoutPath -Lines ($stdoutText -split "`n")
    Write-CleanTextFile -Path $StderrPath -Lines ($stderrText -split "`n")
    # Waiting for the ACTUAL disappearance: it is not enough to ask for a stop, the result must be seen.
    $reapDeadline = [datetimeoffset]::UtcNow.AddSeconds($ReapTimeoutSeconds)
    if ($started) {
        while ([datetimeoffset]::UtcNow -lt $reapDeadline) {
            # Every observed descendant with a matching identification counts as alive.
            $aliveAfterStop = @($descendants | Where-Object { Test-ObservedProcessAlive -ProcessId $_.pid -StartUtc $_.start_utc })
            # The exit condition: the child itself has exited and not a single live descendant is left.
            if ($process.HasExited -and $aliveAfterStop.Count -eq 0) { break }
            # A short pause is made between the polls so as not to burn the processor.
            Start-Sleep -Milliseconds 150
        }
        # The last word about live descendants is taken after the wait ends.
        $aliveAfterStop = @($descendants | Where-Object { Test-ObservedProcessAlive -ProcessId $_.pid -StartUtc $_.start_utc })
    }
    # The tree counts as stopped only when the child has exited and there are no live descendants.
    $treeStopConfirmed = $false
    if (-not $started) { $treeStopConfirmed = $true }
    elseif ($process.HasExited -and $aliveAfterStop.Count -eq 0) { $treeStopConfirmed = $true }
    # A confirmed tree releases the launch, and only then may the lock be removed.
    if ($treeStopConfirmed) { [void]$script:OutstandingRuns.Remove($runKey) }
    $watch.Stop()
    # The code of the external launcher is computed by a separate pure function by single rules.
    $outerExit = Resolve-BoundedOuterExitCode -Started $started -TimedOut $timedOut -TreeStopConfirmed $treeStopConfirmed -ChildExitCode $childExitCode
    # The full receipt of the launch: both the outcome and every observation are visible from it.
    return [ordered]@{
        file_path                   = $FilePath
        argument_list               = @($ArgumentList)
        limit_seconds               = $TimeoutSeconds
        elapsed_seconds             = [math]::Round($watch.Elapsed.TotalSeconds, 3)
        started                     = $started
        child_pid                   = $childPid
        child_start_utc             = $childStartUtc
        child_exit_code             = $childExitCode
        outer_exit_code             = $outerExit
        timed_out                   = $timedOut
        timed_out_after_child_exit  = $timedOutAfterChildExit
        descendants_observed        = @($descendants)
        descendants_alive_after_stop = @($aliveAfterStop)
        tree_stop_attempted         = $treeStopAttempted
        tree_stop_results           = @($stopResults)
        tree_stop_confirmed         = $treeStopConfirmed
        negative_control_skip_tree_stop = [bool] $NegativeControlSkipTreeStop
        stdout_path                 = $StdoutPath
        stderr_path                 = $StderrPath
        stdout_complete             = $stdoutComplete
        stderr_complete             = $stderrComplete
        outstanding_runs            = $script:OutstandingRuns.Count
        error                       = $errorText
    }
}

function Test-SavedTerminalResult {
    # Reads an already saved acceptance document of an attempt and says whether it is terminal.
    param([Parameter(Mandatory)][string] $StatusPath)
    # There is no document: the attempt has not finished yet, it may be launched.
    if (-not (Test-Path -LiteralPath $StatusPath)) {
        return [ordered]@{ status_file_present = $false; execution_status = $null; is_terminal_success = $false; parse_error = $null }
    }
    try {
        # The document is read entirely and parsed as JSON by an explicit schema.
        $saved = Get-Content -LiteralPath $StatusPath -Raw | ConvertFrom-Json
        # Exactly the saved state COMPLETED counts as a terminal success.
        $isTerminal = ($saved.execution_status -eq 'COMPLETED')
        return [ordered]@{ status_file_present = $true; execution_status = [string] $saved.execution_status; is_terminal_success = $isTerminal; parse_error = $null }
    } catch {
        # A damaged document is not passed off as a success: the outcome is unknown, the caller decides.
        return [ordered]@{ status_file_present = $true; execution_status = $null; is_terminal_success = $false; parse_error = $_.Exception.Message }
    }
}

function Enter-ExperimentClaim {
    # Takes an exclusive claim on the experiment directory by creating a new lock file.
    param([Parameter(Mandatory)][string] $ClaimPath, [string] $Note = '')
    try {
        # The mode CreateNew does not admit a second owner: if the file exists, another process is working.
        $stream = [System.IO.File]::Open($ClaimPath, 'CreateNew', 'Write', 'None')
        # The identification of the owner is written inside the lock: the process number, the time and an explanation.
        $bytes = [System.Text.Encoding]::UTF8.GetBytes("pid=$PID`nstarted_utc=$([datetimeoffset]::UtcNow.ToString('o'))`nnote=$Note`n")
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Flush()
        # The stream stays open: it is exactly what holds the claim for the whole time of the work.
        $script:ClaimStreams[$ClaimPath] = $stream
        return [ordered]@{ acquired = $true; claim_path = $ClaimPath; holder_pid = $PID; reason = $null }
    } catch {
        # An occupied claim is not an error of the harness but a regular refusal of a repeated entry.
        return [ordered]@{ acquired = $false; claim_path = $ClaimPath; holder_pid = $null; reason = 'BUSY' }
    }
}

function Exit-ExperimentClaim {
    # Removes the claim, but ONLY when its own tree of children is provably stopped.
    param([Parameter(Mandatory)][string] $ClaimPath, [switch] $Force)
    # An unfinished bounded launch forbids removing the lock: otherwise the next run
    # would start over the live old one; this is the third of the defects being closed.
    if ($script:OutstandingRuns.Count -gt 0 -and -not $Force) {
        return [ordered]@{ released = $false; forced = $false; reason = 'CHILD_TREE_NOT_STOPPED'; outstanding_runs = $script:OutstandingRuns.Count }
    }
    # The holding stream is closed if we have one.
    if ($script:ClaimStreams.ContainsKey($ClaimPath)) {
        try { $script:ClaimStreams[$ClaimPath].Dispose() } catch { }
        [void]$script:ClaimStreams.Remove($ClaimPath)
    }
    # The lock file is deleted: without this the next legitimate run will not start.
    Remove-Item -LiteralPath $ClaimPath -Force -ErrorAction SilentlyContinue
    # An emergency removal is marked separately and does NOT turn a former failure into a success.
    return [ordered]@{ released = $true; forced = [bool] $Force; reason = $null; outstanding_runs = $script:OutstandingRuns.Count }
}

function Reset-BoundedRunState {
    # Resets the accounting of unfinished launches. It is needed only by the negative case of the check,
    # which deliberately leaves the tree unstopped and then removes it by hand.
    param()
    # The list of unfinished launches is cleared explicitly and under its own name.
    $script:OutstandingRuns.Clear()
    # The new state of the accounting is returned so that it can be written into the evidence.
    return [ordered]@{ outstanding_runs = $script:OutstandingRuns.Count }
}

# Only the named functions are given outside: the internal variables stay closed.
Export-ModuleMember -Function Invoke-DeadlineBoundedProcess, Resolve-BoundedOuterExitCode,
    Get-OwnedDescendantSnapshot, Test-ObservedProcessAlive, Stop-ObservedProcess,
    Test-SavedTerminalResult, Enter-ExperimentClaim, Exit-ExperimentClaim,
    Reset-BoundedRunState, Write-CleanTextFile, Write-CleanJsonFile, Get-BoundedExitCodeMap
