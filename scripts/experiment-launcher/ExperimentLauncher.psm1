# Lifecycle for the six P108–P113 callers. This is not the generic run-binding
# source-closure/consumed-input attestation. QA substitutes commands, not guards.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Write-LauncherJson($Path, $Value) {
    $text = ($Value | ConvertTo-Json -Depth 40) -replace "`r`n", "`n"
    [IO.File]::WriteAllText($Path, $text.TrimEnd() + "`n", [Text.UTF8Encoding]::new($false))
}
function Read-LauncherFile($Path, [switch]$Json) {
    $bytes = [IO.File]::ReadAllBytes($Path)
    $identity = [ordered]@{ path = [IO.Path]::GetFullPath($Path); bytes = $bytes.Length
        sha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant() }
    $value = $null
    if ($Json) {
        # ISO-looking JSON strings are still strings in this schema. Automatic
        # DateTime conversion loses lexical identity and breaks strict re-entry.
        $value = [Text.UTF8Encoding]::new($false, $true).GetString($bytes) | ConvertFrom-Json -AsHashtable -DateKind String -ErrorAction Stop
        if ($value -isnot [Collections.IDictionary]) { throw 'JSON_OBJECT_REQUIRED' }
    }
    return @{ identity = $identity; value = $value }
}
function Assert-Field($Object, $Name, $Type) {
    if ($Object -isnot [Collections.IDictionary] -or -not $Object.Contains($Name)) { throw "MISSING_REQUIRED:$Name" }
    $v = $Object[$Name]
    $ok = switch ($Type) {
        'string' { $v -is [string] -and -not [string]::IsNullOrWhiteSpace($v) }
        'bool' { $v -is [bool] }
        'int' { $v -is [int] -or $v -is [long] }
        'number' { ($v -is [ValueType]) -and $v -isnot [bool] -and [double]::IsFinite([double]$v) }
        'object' { $v -is [Collections.IDictionary] }
        default { $false }
    }
    if (-not $ok) { throw "INVALID_TYPE:${Name}:$Type" }
    return $v
}
function Assert-OneOf($Value, $Allowed, $Name) {
    if ($Value -notin $Allowed) { throw "UNKNOWN_VALUE:$Name=$Value" }
}
function Write-SpawnRecord($Directory, $Role, [int]$ProcessId, $Parent) {
    # A child that the checker must kill cannot also be the witness that it existed: it would
    # have to win a race against its own death to write about itself. The parent is not racing
    # anything, so the parent records the spawn here, and this record is what counting uses.
    # The process number is the only field guaranteed at this moment, because it comes from the
    # object the spawn already returned, so the record is built from it alone and written
    # before anything else can fail.
    $record = [ordered]@{ schema = 'q03-spawn/v1'; role = $Role; pid = $ProcessId; parent = $Parent
        recorded_utc = [DateTime]::UtcNow.ToString('o'); start_time_utc = $null; start_time_read = 'NOT_READ' }
    # The start time is needed only to match this process during a tree walk, never to count
    # it, so it is attached when it can be read and explicitly marked when the process has
    # already left. Asking the operating system about an exited process fails, and that
    # failure must never decide whether the spawn was recorded.
    try {
        $record.start_time_utc = (Get-Process -Id $ProcessId -ErrorAction Stop).StartTime.ToUniversalTime().ToString('o')
        $record.start_time_read = 'READ'
    } catch { $record.start_time_read = 'NOT_READ:' + (($_.FullyQualifiedErrorId -split ',')[0]) }
    # A distinct suffix keeps two spawns from ever sharing a file name if the operating system
    # reuses a number inside one case directory, which would otherwise hide one of them.
    Write-LauncherJson (Join-Path $Directory ("spawn-$Role-$ProcessId-" + [Guid]::NewGuid().ToString('N').Substring(0,8) + '.json')) $record
    return $record
}
function Get-ShellHostPath {
    # Stage children are spawned as "<shell> -NoProfile -File <script>", so this must return
    # the engine that is actually running this code: not the image the operating system
    # reports for the current process, and not whatever stands first on the search path.
    # Link one: the installation directory of the running engine plus the file name that
    # belongs to its edition. It is first because it is the only signal that names the
    # running shell and is unaffected by a launcher executable standing in front of it. When
    # the shell is installed as a runtime tool the process image is the runtime host, while
    # this directory still points at the shell itself.
    $leaf = if ($PSVersionTable.PSEdition -eq 'Desktop') { 'powershell.exe' } else { 'pwsh.exe' }
    $fromHome = Join-Path $PSHOME $leaf
    if (Test-Path -LiteralPath $fromHome -PathType Leaf) { return [IO.Path]::GetFullPath($fromHome) }
    # Link two: the image of the current process, accepted only when its file name is a shell
    # name. On an ordinary installation this is the shell and agrees with link one; it is
    # second because under a runtime-tool installation it is the runtime host, and the name
    # test is exactly what rejects that value instead of passing it to every stage.
    $own = (Get-Process -Id $PID).Path
    if ($null -ne $own -and [IO.Path]::GetFileName($own) -in @('pwsh.exe','powershell.exe') -and (Test-Path -LiteralPath $own -PathType Leaf)) { return [IO.Path]::GetFullPath($own) }
    # Link three: a search-path lookup of the edition name. It is last because the path may
    # resolve a different installation than the one running, which would silently change the
    # engine of every child; it exists only for a relocated layout where link one has no file.
    $found = @(Get-Command $leaf -CommandType Application -ErrorAction SilentlyContinue)
    if ($found.Count -gt 0 -and (Test-Path -LiteralPath $found[0].Source -PathType Leaf)) { return [IO.Path]::GetFullPath($found[0].Source) }
    # Refusing is deliberate. A wrong value does not fail here, it fails separately in every
    # stage with a message about the stage, which is what made the original defect unreadable.
    throw "SHELL_HOST_NOT_RESOLVED: edition=$($PSVersionTable.PSEdition) home=$PSHOME own=$own"
}
function Get-ProcessIdentity([int]$ProcessId) {
    $p = Get-Process -Id $ProcessId -ErrorAction Stop
    return [ordered]@{ pid = $p.Id; start_time_utc = $p.StartTime.ToUniversalTime().ToString('o') }
}
function Test-ProcessIdentity($Identity) {
    try {
        $now = Get-ProcessIdentity $Identity.pid
        return $now.start_time_utc -eq $Identity.start_time_utc
    } catch {
        if (($_.FullyQualifiedErrorId -split ',')[0] -eq 'NoProcessFoundForGivenId') { return $false }
        throw "PROCESS_IDENTITY_NOT_OBSERVED:$($_.Exception.Message)"
    }
}
function Get-ProcessTree($RootIdentity) {
    $all = @(Get-CimInstance Win32_Process -ErrorAction Stop)
    $found = [Collections.Generic.List[object]]::new()
    $found.Add($RootIdentity)
    for ($i = 0; $i -lt $found.Count; $i++) {
        # Start time of the process whose candidate children we are about to judge.
        $parentStart = [DateTimeOffset]::Parse($found[$i].start_time_utc,[Globalization.CultureInfo]::InvariantCulture).UtcDateTime
        foreach ($p in $all | Where-Object ParentProcessId -eq $found[$i].pid) {
            # Already in the tree; adding it again would double-count one process.
            if ($p.ProcessId -in @($found | ForEach-Object pid)) { continue }
            # Windows leaves the parent number in place after the parent exits, so an
            # unrelated survivor can still point at a number later reused by our own
            # child. A real descendant can never have started before the process that
            # created it, so a provably earlier start identifies an alias. Such an
            # adopted stranger would otherwise make a fully stopped tree look unstopped
            # and would block technical recovery for as long as the stranger lives.
            $candidateStart = $p.CreationDate
            # This skip has two directions and only one of them is safe, so the unsafe one is
            # bounded here rather than left silent. Keeping a stranger makes the stop proof
            # stricter and is loud: a false unstopped verdict that blocks recovery visibly.
            # Dropping a real descendant would make the proof weaker and silent: a stopped
            # verdict while a child still lives. That direction is possible because the two
            # start times come from different subsystems, the parent's from the process object
            # and the candidate's from the instrumentation field, whose wire format carries
            # six fractional digits and therefore rounds at a quantum of one microsecond.
            # Measured on this machine over 151 live processes, the two sources disagreed by
            # at most 0.0009 ms, just under that quantum, while the smallest birth gap of an
            # actual descendant here was 973 ms. The margin is about a million to one, and it
            # is structural rather than lucky: a parent must finish its own start, import this
            # module and read its fixture before it can create anything, so a descendant born
            # within a microsecond of its parent does not exist on this path.
            # Only a proven alias is dropped: an unreadable start time stays in the tree,
            # because keeping it can only make the stop proof stricter, never weaker.
            if ($null -ne $candidateStart -and $candidateStart.ToUniversalTime() -lt $parentStart) { continue }
            # A disappeared child cannot become an observed successful kill.
            $found.Add((Get-ProcessIdentity ([int]$p.ProcessId)))
        }
    }
    return @($found.ToArray())
}
function Stop-LauncherTree($Process, $Observed, [bool]$RootOnly) {
    $errorText = $null
    try { $Process.Kill(-not $RootOnly); $null = $Process.WaitForExit(3000) } catch { $errorText = $_.Exception.Message }
    $checks = @()
    foreach ($identity in $Observed) {
        try { $alive = Test-ProcessIdentity $identity; $known = $true }
        catch { $alive = $null; $known = $false; $errorText = $_.Exception.Message }
        $checks += @{ identity = $identity; observed = $known; alive = $alive }
    }
    return @{ checks = $checks; error = $errorText
        stopped = ($checks.Count -gt 0 -and @($checks | Where-Object { -not $_.observed -or $_.alive }).Count -eq 0) }
}
function Write-StageJournal($Path, $Record, [switch]$Create) {
    $mode = if ($Create) { [IO.FileMode]::CreateNew } else { [IO.FileMode]::Append }
    $stream = [IO.File]::Open($Path,$mode,[IO.FileAccess]::Write,[IO.FileShare]::Read)
    try {
        $bytes = [Text.UTF8Encoding]::new($false).GetBytes(($Record | ConvertTo-Json -Depth 30 -Compress) + [char]10)
        $stream.Write($bytes,0,$bytes.Length); $stream.Flush($true)
    } finally { $stream.Dispose() }
}
function Get-StageFailureCode($Record) {
    if ($null -ne $Record.cleanup -and -not $Record.cleanup.stopped) { return 126 }
    if ($Record.outcome -eq 'IO_FAILURE') { return 11 }
    if ($Record.outcome -eq 'TIMEOUT_TOTAL') { return 125 }
    if ($Record.outcome -eq 'TIMEOUT_STAGE') { return 124 }
    if ($null -ne $Record.exit_code -and $Record.exit_code -ne 0) { return [int]$Record.exit_code }
    return 11
}
function Invoke-QaWriteFault($Context, $Name, $Path) {
    if ($null -eq $Context.qa_fixture -or -not $Context.qa_fixture.Contains('fault_write') -or $Context.qa_fixture.fault_write -ne $Name) { return }
    if ($Name -eq 'started') {
        $limit = [Diagnostics.Stopwatch]::StartNew()
        while (-not (Test-Path (Join-Path $Context.output 'grandchild-identity.json'))) {
            if ($limit.Elapsed.TotalSeconds -ge 8) { throw 'QA_DESCENDANT_HANDSHAKE_MISSING' }
            Start-Sleep -Milliseconds 25
        }
    }
    # An actual filesystem error; validators never receive an expected verdict.
    $null = [IO.Directory]::CreateDirectory($Path)
    Write-LauncherJson (Join-Path $Context.output 'fault-ready.json') @{ name=$Name; path=$Path; owner=$Context.owner }
    $limit = [Diagnostics.Stopwatch]::StartNew()
    while (-not (Test-Path (Join-Path $Context.output 'fault-release.txt'))) {
        if ($limit.Elapsed.TotalSeconds -ge 8) { throw 'QA_EXTERNAL_OBSERVER_TIMEOUT' }
        Start-Sleep -Milliseconds 25
    }
}
function Invoke-LauncherStage($Context, $Stage, $Command, [double]$Cap) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $remaining = if ($Context.total_cap -gt 0) { $Context.total_cap - $Context.clock.Elapsed.TotalSeconds } else { [double]::PositiveInfinity }
    $budget = [Math]::Min($Cap,$remaining)
    if ($budget -le 0) { return @{stage=$Stage;outcome='TIMEOUT_TOTAL';exit_code=$null;child=$null;seconds=0;cleanup=$null} }
    $out=Join-Path $Context.invocation "$Stage.stdout.log"; $err=Join-Path $Context.invocation "$Stage.stderr.log"
    $journal=Join-Path $Context.output ('stage-'+[Guid]::NewGuid().ToString('N')+'.guard')
    Write-StageJournal $journal @{kind='INTENT';stage=$Stage;owner=$Context.owner;experiment=$Context.experiment;attempt=$Context.attempt;command=$Command;invocation=$Context.invocation} -Create
    $guard=@{path=$journal;stage=$Stage;releasable=$false}; $Context.guards.Add($guard)
    $process=$null;$identity=$null;$tree=@();$treeComplete=$false;$managed=$false
    $record=[ordered]@{stage=$Stage;command=$Command;child=$null;effective_cap_seconds=$budget;stage_cap_seconds=$Cap;total_cap_seconds=$Context.total_cap;stdout=$out;stderr=$err;cleanup=$null;exit_code=$null;outcome='OUTCOME_UNKNOWN';diagnostic_errors=@();journal=$journal}
    try {
        $quoted=@($Command.arguments|ForEach-Object{'"'+([string]$_).Replace('"','\"')+'"'})
        $process=Start-Process -FilePath $Command.file -ArgumentList $quoted -WorkingDirectory $Context.host_dir -WindowStyle Hidden -PassThru -RedirectStandardOutput $out -RedirectStandardError $err
        # Recorded first, from the number the spawn returned, so that the identity read on the
        # next line can never decide whether this child was counted. That read stays exactly as
        # strict as before: if it fails, the stage still becomes a failure.
        $null=Write-SpawnRecord $Context.output $Stage $process.Id $Context.owner
        $identity=@{pid=$process.Id;start_time_utc=$process.StartTime.ToUniversalTime().ToString('o')};$record.child=$identity
        Write-StageJournal $journal @{kind='CHILD';identity=$identity}
        $started=Join-Path $Context.invocation "$Stage.started.json"
        Invoke-QaWriteFault $Context 'started' $started
        Write-LauncherJson $started $record
        $stageRemaining=$Cap-$watch.Elapsed.TotalSeconds
        $totalRemaining=if($Context.total_cap -gt 0){$Context.total_cap-$Context.clock.Elapsed.TotalSeconds}else{[double]::PositiveInfinity}
        $waitBudget=[Math]::Min($stageRemaining,$totalRemaining);$record.wait_budget_seconds=[Math]::Max([double]0,$waitBudget)
        if($waitBudget -le 0 -or -not $process.WaitForExit([int][Math]::Floor($waitBudget*1000))){
            $record.outcome=if($totalRemaining -le $stageRemaining){'TIMEOUT_TOTAL'}else{'TIMEOUT_STAGE'}
            $tree=@(Get-ProcessTree $identity);$treeComplete=$true;$record.observed_tree=$tree
            Write-StageJournal $journal @{kind='TREE';identities=$tree;complete=$true}
            $partial=Join-Path $Context.invocation "$Stage.partial.json"
            Invoke-QaWriteFault $Context 'partial' $partial
            Write-LauncherJson $partial $record
        }else{
            $process.WaitForExit();$record.exit_code=$process.ExitCode
            $record.outcome=if($process.ExitCode -eq 0){'CHILD_SUCCESS'}else{'CHILD_FAILURE'}
            $tree=@(Get-ProcessTree $identity);$treeComplete=$true;$record.observed_tree=$tree
            Write-StageJournal $journal @{kind='TREE';identities=$tree;complete=$true}
        }
    }catch{
        $record.original_outcome=$record.outcome;$record.original_error=$_.Exception.ToString();$record.outcome='IO_FAILURE'
    }finally{
        # No diagnostic IO can bypass management of the process we actually started.
        if($null -ne $process){
            if(-not $treeComplete){
                try{
                    if($null -eq $identity){$identity=@{pid=$process.Id;start_time_utc=$process.StartTime.ToUniversalTime().ToString('o')};$record.child=$identity}
                    $tree=@(Get-ProcessTree $identity);$treeComplete=$true;$record.observed_tree=$tree
                }catch{$record.tree_observation_error=$_.Exception.Message;if($null -ne $identity){$tree=@($identity)}}
            }
            try{$record.cleanup=Stop-LauncherTree $process $tree $Context.root_only}
            catch{$record.cleanup=@{stopped=$false;checks=@();error=$_.Exception.Message}}
            if(-not $treeComplete){$record.cleanup.stopped=$false}
            $managed=$true
        }
        $record.seconds=$watch.Elapsed.TotalSeconds
        try{Write-StageJournal $journal @{kind='CLOSURE';tree_complete=$treeComplete;identities=$tree;cleanup=$record.cleanup;outcome=$record.outcome;original_error=$(if($record.Contains('original_error')){$record.original_error}else{$null})}}
        catch{$record.diagnostic_errors+=@($_.Exception.Message);$record.outcome='IO_FAILURE'}
        try{Write-LauncherJson (Join-Path $Context.invocation "$Stage.receipt.json") $record}
        catch{$record.diagnostic_errors+=@($_.Exception.Message);$record.original_outcome=$record.outcome;$record.outcome='IO_FAILURE';$record.original_error=$_.Exception.ToString()}
        $guard.releasable=$managed -and $null -ne $record.cleanup -and $record.cleanup.stopped -and $record.outcome -in @('CHILD_SUCCESS','CHILD_FAILURE')
        if($null -ne $process){$process.Dispose()}
    }
    return $record
}
function Resolve-BuildGuard($Context,$Guards){
    if($Guards.Count -eq 0){throw 'NO_PENDING_STAGE'}
    $proof=@()
    foreach($file in $Guards){
        $rows=@([IO.File]::ReadAllLines($file.FullName)|ForEach-Object{$_|ConvertFrom-Json -AsHashtable -DateKind String -ErrorAction Stop})
        $intent=$rows[0];$last=$rows[-1]
        if($intent.kind -ne 'INTENT' -or $intent.experiment -ne $Context.experiment -or $intent.attempt -ne $Context.attempt){throw 'STAGE_JOURNAL_BINDING_INVALID'}
        if($intent.stage -ne 'build'){throw 'RUN_OUTCOME_UNKNOWN_REQUIRES_SEPARATE_SCIENTIFIC_DECISION'}
        if($last.kind -ne 'CLOSURE' -or $last.tree_complete -ne $true -or @($last.identities).Count -eq 0){throw 'STAGE_CLOSURE_NOT_OBSERVED_MANUAL_REVIEW_REQUIRED'}
        foreach($id in $last.identities){if(Test-ProcessIdentity $id){throw 'STAGE_PROCESS_STILL_ALIVE'}}
        $proof+=@{journal=(Read-LauncherFile $file.FullName).identity;identities=$last.identities;all_absent=$true}
    }
    Write-LauncherJson (Join-Path $Context.invocation 'build-recovery.json') @{scope='TECHNICAL_BUILD_ONLY_NO_CALLBACK';proof=$proof}
    foreach($file in $Guards){[IO.File]::Move($file.FullName,(Join-Path $Context.invocation ($file.Name+'.reconciled')))}
    return @{outcome='BUILD_RECOVERED_NO_CALLBACK';exit_code=0;reason='ONLY_A_LATER_EXPLICIT_BUILD_MAY_RETRY';proof=$proof}
}
function Assert-Terminal($Record, $Experiment, $Attempt, $Stage) {
    if ((Assert-Field $Record schema string) -ne 'experiment-terminal/v1') { throw 'TERMINAL_SCHEMA' }
    if ((Assert-Field $Record experiment string) -ne $Experiment) { throw 'FOREIGN_EXPERIMENT' }
    if ((Assert-Field $Record attempt string) -ne $Attempt) { throw 'FOREIGN_ATTEMPT' }
    if ((Assert-Field $Record stage string) -ne $Stage) { throw 'FOREIGN_STAGE' }
    if (-not (Assert-Field $Record terminal bool)) { throw 'NOT_TERMINAL' }
    $code = Assert-Field $Record exit_code int
    $outcome = Assert-Field $Record outcome string
    Assert-OneOf $outcome @('COMPLETED_SUCCESS','FAILED_TERMINAL','OUTCOME_UNKNOWN','TIMEOUT_STAGE','TIMEOUT_TOTAL','PROCESS_TREE_NOT_STOPPED') outcome
    $o = Assert-Field $Record outcomes object
    Assert-OneOf (Assert-Field $o process string) @('COMPLETED','FAILED','TIMEOUT','NOT_OBSERVED') process
    Assert-OneOf (Assert-Field $o measurement string) @('PASS','FAIL','NOT_OBSERVED') measurement
    Assert-OneOf (Assert-Field $o budget string) @('PASS','FAIL','NOT_OBSERVED') budget
    Assert-OneOf (Assert-Field $o learning string) @('VALID_FOR_NAMED_UNIT','UNKNOWN','NOT_OBSERVED','NOT_APPLICABLE') learning
    $null = Assert-Field $o scientific string
    $null = Assert-Field $Record reason string
    $null = Assert-Field $Record finished_utc string
    $owner = Assert-Field $Record owner object
    $null = Assert-Field $owner pid int
    $null = Assert-Field $owner start_time_utc string
    if (-not $Record.Contains('child_exit_code')) { throw 'MISSING_REQUIRED:child_exit_code' }
    if ($null -ne $Record.child_exit_code) { $null = Assert-Field $Record child_exit_code int }
    if ($code -eq 0 -and ($outcome -ne 'COMPLETED_SUCCESS' -or $Record.child_exit_code -ne 0 -or $o.process -ne 'COMPLETED' -or $o.measurement -ne 'PASS' -or $o.budget -ne 'PASS')) { throw 'CONTRADICTORY_SUCCESS' }
    if ($outcome -eq 'COMPLETED_SUCCESS' -and $code -ne 0) { throw 'CONTRADICTORY_FAILURE' }
    if ($code -lt 0 -or $code -gt 255) { throw 'EXIT_RANGE' }
    return $Record
}
function Get-StatusOutcomes($Status, $Experiment, $Attempt) {
    $o = [ordered]@{ process = 'NOT_OBSERVED'; measurement = 'NOT_OBSERVED'; budget = 'NOT_OBSERVED'; learning = 'NOT_OBSERVED'; scientific = 'NOT_OBSERVED' }
    $id = [int]$Experiment.Substring(1,3)
    if ($id -in @(108,109)) {
        if ((Assert-Field $Status 'опыт' string) -ne $Experiment) { throw 'STATUS_FOREIGN_EXPERIMENT' }
        $p = Assert-Field $Status execution_status string
    } elseif ($id -eq 111) {
        if ((Assert-Field $Status run_id string) -ne "$Experiment/$Attempt") { throw 'STATUS_FOREIGN_ATTEMPT' }
        $p = Assert-Field $Status process_status string
    } else {
        if ((Assert-Field $Status experiment string) -ne $Experiment) { throw 'STATUS_FOREIGN_EXPERIMENT' }
        $p = if ($id -eq 110) { Assert-Field $Status process_status string } else { Assert-Field $Status execution_status string }
    }
    Assert-OneOf $p @('COMPLETED','PARTIAL','FAILED') process
    $o.process = if ($p -eq 'COMPLETED') { 'COMPLETED' } else { 'FAILED' }
    if ($id -in @(108,110,111) -or ($id -eq 109 -and $Status.Contains('measurement_status') -and $Status.Contains('budget_status'))) {
        $m = Assert-Field $Status measurement_status string
        $b = Assert-Field $Status budget_status string
        # Prose in the old P108 receipt has no machine-verifiable enum semantics.
        $o.measurement = switch ($m) { { $_ -in @('PASS','VALID') } { 'PASS' } { $_ -in @('FAIL','FAILED','INVALID') } { 'FAIL' } default { 'NOT_OBSERVED' } }
        $o.budget = switch ($b) { { $_ -in @('PASS','WITHIN_ASSIGNMENT') } { 'PASS' } { $_ -in @('FAIL','FAILED','EXCEEDED') } { 'FAIL' } default { 'NOT_OBSERVED' } }
    } elseif ($id -in @(112,113)) {
        $o.measurement = if (Assert-Field $Status controls_accepted bool) { 'PASS' } else { 'FAIL' }
        $o.budget = if (Assert-Field $Status budget_exact bool) { 'PASS' } else { 'FAIL' }
        if ($id -eq 113 -and -not (Assert-Field $Status reducer_agrees_with_runtime bool)) { $o.measurement = 'FAIL' }
        $null = Assert-Field $Status exit_code int
    }
    if ($Status.Contains('learning_validity')) {
        $l = Assert-Field $Status learning_validity string
        Assert-OneOf $l @('VALID_FOR_NAMED_UNIT','UNKNOWN','NOT_OBSERVED','NOT_APPLICABLE') learning
        $o.learning = $l
    }
    if ($Status.Contains('hypothesis_result')) { $o.scientific = Assert-Field $Status hypothesis_result string }
    elseif ($Status.Contains('hypothesis_status')) { $o.scientific = Assert-Field $Status hypothesis_status string }
    return $o
}
function Get-FinalDecision($Outcomes, $ChildCode) {
    if ($ChildCode -ne 0) { return @{ outcome = 'FAILED_TERMINAL'; code = if ($ChildCode -gt 0 -and $ChildCode -le 255) { $ChildCode } else { 10 }; reason = 'CHILD_NONZERO' } }
    if ($Outcomes.measurement -eq 'FAIL') { return @{ outcome = 'FAILED_TERMINAL'; code = 21; reason = 'MEASUREMENT_FAILED' } }
    if ($Outcomes.budget -eq 'FAIL') { return @{ outcome = 'FAILED_TERMINAL'; code = 22; reason = 'BUDGET_FAILED' } }
    if ($Outcomes.process -ne 'COMPLETED' -or $Outcomes.measurement -ne 'PASS' -or $Outcomes.budget -ne 'PASS') { return @{ outcome = 'OUTCOME_UNKNOWN'; code = 11; reason = 'REQUIRED_OUTCOME_NOT_OBSERVED' } }
    return @{ outcome = 'COMPLETED_SUCCESS'; code = 0; reason = 'PROCESS_AND_REQUIRED_OUTCOMES_ACCEPTED' }
}
function Assert-ConsumedInputs($Declared, $Receipt) {
    if ((Assert-Field $Receipt schema string) -ne 'consumed-inputs/v1') { throw 'CONSUMER_SCHEMA' }
    if (-not $Receipt.Contains('inputs') -or $Receipt.inputs -isnot [array] -or $Receipt.inputs.Count -ne $Declared.Count) { throw 'CONSUMER_REQUIRED_SET' }
    $seen = @{}
    foreach ($inputIdentity in $Receipt.inputs) {
        $path = Assert-Field $inputIdentity path string
        if ($seen.ContainsKey($path)) { throw 'CONSUMER_DUPLICATE_INPUT' }
        $seen[$path] = $true
        $trusted = @($Declared | Where-Object path -eq $path)
        if ($trusted.Count -ne 1) { throw 'CONSUMER_FOREIGN_INPUT' }
        if (-not $inputIdentity.Contains('sha256')) { throw 'CONSUMER_DIGEST_MISSING' }
        $sha = Assert-Field $inputIdentity sha256 string
        $bytes = Assert-Field $inputIdentity bytes int
        if ($sha -cne $trusted[0].sha256 -or $bytes -ne $trusted[0].bytes) { throw 'CONSUMED_BYTES_CHANGED' }
    }
}

function Read-LegacyResult($Context) {
    $e = Read-LauncherFile (Join-Path $Context.output 'exit.json') -Json
    $r = Read-LauncherFile (Join-Path $Context.output 'run-1.receipt.json') -Json
    $s = Read-LauncherFile (Join-Path $Context.output 'status.json') -Json
    $receipt = $r.value; $exitRecord = $e.value
    if ((Assert-Field $receipt stage string) -ne 'прогон опыта') { throw 'LEGACY_STAGE' }
    $expectedCommand = "dotnet exec $($Context.host_dir)/bin/Release/net9.0/$($Context.host_name)Experiment.dll"
    if ((Assert-Field $receipt command string).Replace('\','/') -ne $expectedCommand.Replace('\','/')) { throw 'LEGACY_COMMAND_IDENTITY' }
    $rc = Assert-Field $receipt exit_code int
    $null = Assert-Field $receipt seconds number
    $id = [int]$Context.experiment.Substring(1,3)
    if ($id -in @(108,109)) {
        $ec = Assert-Field $exitRecord 'код_выхода' int
        $null = Assert-Field $exitRecord 'причина' string
        if ($id -eq 108) { $null = Assert-Field $exitRecord 'физическая_попытка_прогона' int }
        else { $null = Assert-Field $exitRecord 'стадия' string }
    } else {
        if ((Assert-Field $exitRecord experiment string) -ne $Context.experiment) { throw 'LEGACY_FOREIGN_EXPERIMENT' }
        $ec = Assert-Field $exitRecord exit_code int
        if ($id -eq 110) {
            if ((Assert-Field $receipt attempt string) -ne "$($Context.host_name)-attempt-0001") { throw 'LEGACY_RECEIPT_ATTEMPT' }
            $null = Assert-Field $exitRecord process_status string
            $null = Assert-Field $exitRecord stage_reached string
        } else {
            if ((Assert-Field $exitRecord subcase string) -ne "P$id.1") { throw 'LEGACY_SUBCASE' }
            $null = Assert-Field $exitRecord terminal_proof string
        }
    }
    if ($ec -ne $rc) { throw 'LEGACY_EXIT_RECEIPT_DISAGREE' }
    if ($s.value.Contains('exit_code') -and (Assert-Field $s.value exit_code int) -ne $ec) { throw 'LEGACY_STATUS_EXIT_DISAGREE' }
    # Old P111 embeds the original attempt ID. A copied legacy bundle retains it.
    $o = Get-StatusOutcomes $s.value $Context.experiment 'attempt-0001'
    $decision = Get-FinalDecision $o $ec
    return @{ outcome = $decision.outcome; exit_code = $decision.code; child_exit_code = $ec
        reason = $decision.reason; outcomes = $o; scope = 'LEGACY_RECORDED_OUTCOMES_NOT_FRESH_ACCEPTANCE'
        read_identities = @($e.identity,$r.identity,$s.identity); raw_status = $s.value }
}
function New-LauncherTerminal($Context, $Stage, $Decision, $Outcomes, $ChildCode, $Inputs) {
    $terminal = [ordered]@{ schema = 'experiment-terminal/v1'; experiment = $Context.experiment
        attempt = $Context.attempt; stage = $Stage; terminal = $true; outcome = $Decision.outcome
        exit_code = $Decision.code; child_exit_code = $ChildCode; reason = $Decision.reason
        outcomes = $Outcomes; owner = $Context.owner; finished_utc = [DateTime]::UtcNow.ToString('o')
        source_identities = $Context.sources; read_identities = @($Inputs); invocation = $Context.invocation }
    $null = Assert-Terminal $terminal $Context.experiment $Context.attempt $Stage
    Write-LauncherJson $Context.terminal $terminal
    return $terminal
}
function Invoke-ExperimentLauncher {
    [CmdletBinding()]
    param([string]$Experiment, [string]$HostDirectory, [string]$EntryPath, [string]$Mode,
        [double]$BuildDeadlineSeconds, [double]$RunDeadlineSeconds, [double]$TotalDeadlineSeconds = 0,
        [string]$QaStage = 'run', [string]$QaOutputRoot, [string]$QaAttemptId, [string]$QaFixture)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $qa = $Mode -eq 'qa'
    $root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
    $fixture = $null; $fixtureIdentity = $null
    try {
        Assert-OneOf $Mode @('all','build','run','verify-saved','selftest-launcher','qa','reconcile-build') mode
        if ($Mode -in @('verify-saved','selftest-launcher') -and $Experiment -ne 'P108-PRIMARY-01') { throw 'MODE_NOT_SUPPORTED_BY_OWNER' }
        if ($Mode -eq 'selftest-launcher') { throw 'SELFTEST_REQUIRES_EXPLICIT_QA_ENTRY: scripts/experiment-launcher/qa/Invoke-LauncherAcceptance.ps1 -OutputRoot <new directory>' }
        if ($qa) {
            Assert-OneOf $QaStage @('all','build','run','reconcile-build') qa_stage
            if ([string]::IsNullOrWhiteSpace($QaAttemptId) -or -not $QaAttemptId.StartsWith('Q03-')) { throw 'QA_ATTEMPT_REQUIRED' }
            $output = [IO.Path]::GetFullPath($QaOutputRoot)
            $allowed = [IO.Path]::GetFullPath((Join-Path $root 'qa-results/q03-execution')) + [IO.Path]::DirectorySeparatorChar
            if (-not $output.StartsWith($allowed,[StringComparison]::OrdinalIgnoreCase)) { throw 'QA_OUTPUT_OUTSIDE_ASSIGNED_ROOT' }
            $f = Read-LauncherFile $QaFixture -Json
            $fixture = $f.value; $fixtureIdentity = $f.identity
            if ((Assert-Field $fixture schema string) -ne 'q03-fixture/v1') { throw 'QA_FIXTURE_SCHEMA' }
            $effectiveMode = $QaStage; $attempt = $QaAttemptId
        } else {
            $output = Join-Path $HostDirectory $(if ($Mode -eq 'verify-saved') { 'results/m06-repair-0001' } else { 'results/attempt-0001' })
            $attempt = if ($Mode -eq 'verify-saved') { 'm06-repair-0001-verify-saved' } else { 'attempt-0001' }
            $effectiveMode = $Mode
        }
        foreach ($cap in @($BuildDeadlineSeconds,$RunDeadlineSeconds)) { if ($cap -le 0 -or -not [double]::IsFinite($cap)) { throw 'INVALID_DEADLINE' } }
        if ($TotalDeadlineSeconds -lt 0 -or -not [double]::IsFinite($TotalDeadlineSeconds)) { throw 'INVALID_TOTAL_DEADLINE' }
        $null = [IO.Directory]::CreateDirectory($output)
    } catch { Write-Host "OUTCOME_UNKNOWN: $($_.Exception.Message)"; return 11 }
    # Same lock and same terminal validator in ordinary and QA calls.
    try { $claim = [IO.File]::Open((Join-Path $output 'entry.claim'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None) }
    catch { Write-Host 'CONCURRENT_ENTRY_REFUSED'; return 12 }
    $result=$null; $context=$null; $invocation=$null; $exitCode=11
    try {
    $invocation = Join-Path $output ('invocations/' + [Guid]::NewGuid().ToString('N'))
    $null = [IO.Directory]::CreateDirectory($invocation)
    $stage = if ($Mode -eq 'verify-saved') { 'verify-saved' } else { 'run' }
    $terminalName = if ($stage -eq 'verify-saved') { 'terminal-verify-saved.json' } else { 'terminal.json' }
    $context = @{ experiment = $Experiment; attempt = $attempt; host_dir = [IO.Path]::GetFullPath($HostDirectory).Replace('\','/')
        host_name = Split-Path $HostDirectory -Leaf; output = $output; invocation = $invocation
        clock = $clock; total_cap = $TotalDeadlineSeconds; root_only = $false; owner = Get-ProcessIdentity $PID
        guards = [Collections.Generic.List[object]]::new(); qa_fixture=$fixture
        terminal = Join-Path $output $terminalName; declared_inputs = @(); sources = @((Read-LauncherFile $EntryPath).identity,(Read-LauncherFile $PSCommandPath).identity) }
    $exitCode = . {
    try {
        if ($qa) {
            $context.sources += $fixtureIdentity
            $context.declared_inputs = @($fixtureIdentity)
            $context.root_only = $fixture.Contains('root_only_stop') -and (Assert-Field $fixture root_only_stop bool)
        }
        $claimBytes = [Text.UTF8Encoding]::new($false).GetBytes(($context.owner | ConvertTo-Json -Compress))
        $claim.SetLength(0); $claim.Write($claimBytes,0,$claimBytes.Length); $claim.Flush($true)
        Write-LauncherJson (Join-Path $invocation 'claim-acquired.json') @{ owner = $context.owner; experiment = $Experiment; attempt = $attempt }
        if ($qa -and $fixture.Contains('hold_claim_ms')) { Start-Sleep -Milliseconds (Assert-Field $fixture hold_claim_ms int) }
        $pending=@(Get-ChildItem -LiteralPath $output -Filter 'stage-*.guard' -File)
        if($effectiveMode -eq 'reconcile-build'){$result=Resolve-BuildGuard $context $pending; return [int]$result.exit_code}
        if($pending.Count -gt 0){throw 'UNRESOLVED_STAGE_NO_CALLBACK: use reconcile-build only for confirmed build closure; run needs separate scientific decision'}
        if ($effectiveMode -ne 'build') {
            if (Test-Path -LiteralPath $context.terminal) {
                $previous = Read-LauncherFile $context.terminal -Json
                $t = Assert-Terminal $previous.value $Experiment $attempt $stage
                $result = @{ outcome = $t.outcome; exit_code = $t.exit_code; child_exit_code = $t.child_exit_code
                    reason = 'EXISTING_TERMINAL_NO_CALLBACK'; read_identities = @($previous.identity); outcomes = $t.outcomes }
                return [int]$result.exit_code
            }
            if ($stage -eq 'run' -and (Test-Path -LiteralPath (Join-Path $output 'exit.json'))) {
                $result = Read-LegacyResult $context
                return [int]$result.exit_code
            }
            $markers = if ($stage -eq 'run') { @('runtime.stdout.log','runtime.stdout.raw','run-1.receipt.json','run.started.json') } else { @('verify-saved.stdout.log','verify-saved.receipt.json','verify-saved.started.json') }
            foreach ($marker in $markers) { if (Test-Path -LiteralPath (Join-Path $output $marker)) { throw 'PRIOR_ACTIVITY_WITHOUT_VALID_TERMINAL' } }
        }
        # The real shell engine, not the image of this process: see Get-ShellHostPath.
        $shell = Get-ShellHostPath
        $dummy = Join-Path $PSScriptRoot 'qa/DummyProgram.ps1'
        $artifact = if ($qa) { Join-Path $output 'dummy-artifact.bin' } else { Join-Path $HostDirectory "bin/Release/net9.0/$($context.host_name)Experiment.dll" }
        if ($effectiveMode -in @('all','build','verify-saved')) {
            $inputs = @($context.sources)
            if ($qa) { $inputs += (Read-LauncherFile $dummy).identity }
            else {
                # Explicit own-source scope; binlog is the build's full input evidence.
                $own = @(Get-ChildItem $HostDirectory -File | Where-Object Extension -in @('.cs','.csproj'))
                if (Test-Path (Join-Path $HostDirectory 'src')) { $own += @(Get-ChildItem (Join-Path $HostDirectory 'src') -Recurse -File) }
                $inputs += @($own | ForEach-Object { (Read-LauncherFile $_.FullName).identity })
            }
            $command = if ($qa) { @{ file = $shell; arguments = @('-NoProfile','-File',$dummy,'-Stage','build','-Fixture',$QaFixture,'-OutputRoot',$output,'-Experiment',$Experiment,'-Attempt',$attempt) } }
                else { @{ file = 'dotnet'; arguments = @('build',(Join-Path $HostDirectory 'Experiment.csproj'),'-c','Release','--nologo','-v','minimal',"-bl:$invocation/build.binlog") } }
            $build = Invoke-LauncherStage $context 'build' $command $BuildDeadlineSeconds
            $built = $build.outcome -eq 'CHILD_SUCCESS' -and ($null -eq $build.cleanup -or $build.cleanup.stopped) -and (Test-Path -LiteralPath $artifact)
            $buildReceipt = @{ schema = 'experiment-build/v1'; experiment = $Experiment; attempt = $attempt; stage = 'build'
                outcome = if ($built) { 'BUILT_ONLY' } else { $build.outcome }; process = $build; inputs = $inputs
                input_scope = if ($qa) { 'EXACT_DUMMY_COMMAND' } else { 'OWN_SOURCE_PLUS_BUILD_BINLOG_NOT_GENERIC_CLOSURE' }
                artifact = if ($built) { (Read-LauncherFile $artifact).identity } else { $null } }
            Write-LauncherJson (Join-Path $invocation 'build-result.json') $buildReceipt
            if (-not $built) {
                $code = Get-StageFailureCode $build
                $result = @{ outcome = $buildReceipt.outcome; exit_code = $code; reason = 'BUILD_NOT_EXPERIMENT_TERMINAL' }
                return [int]$code
            }
            if ($effectiveMode -eq 'build') { $result = @{ outcome = 'BUILT_ONLY'; exit_code = 0; reason = 'NO_RUN_TERMINAL_WRITTEN' }; return 0 }
        }
        if (-not $qa -and -not (Test-Path -LiteralPath $artifact)) { throw 'ENTRY_ARTIFACT_MISSING' }
        $command = if ($qa) { @{ file = $shell; arguments = @('-NoProfile','-File',$dummy,'-Stage','run','-Fixture',$QaFixture,'-OutputRoot',$output,'-Experiment',$Experiment,'-Attempt',$attempt) } }
            elseif ($stage -eq 'verify-saved') { @{ file = 'dotnet'; arguments = @('exec',$artifact,'--verify-saved',(Join-Path $HostDirectory 'results/attempt-0001'),$output) } }
            else { @{ file = 'dotnet'; arguments = @('exec',$artifact) } }
        Write-LauncherJson (Join-Path $output "$stage.started.json") @{ invocation = $invocation; owner = $context.owner; command = $command }
        $run = Invoke-LauncherStage $context $stage $command $RunDeadlineSeconds
        $o = @{ process = 'NOT_OBSERVED'; measurement = 'NOT_OBSERVED'; budget = 'NOT_OBSERVED'; learning = 'NOT_OBSERVED'; scientific = 'NOT_OBSERVED' }
        $inputs = @()
        if($run.outcome -eq 'IO_FAILURE' -or ($null -ne $run.cleanup -and -not $run.cleanup.stopped)){
            $decision=@{outcome=$(if($null -ne $run.cleanup -and -not $run.cleanup.stopped){'PROCESS_TREE_NOT_STOPPED'}else{'OUTCOME_UNKNOWN'});code=(Get-StageFailureCode $run);reason=$(if($run.Contains('original_error')){$run.original_error}else{'DESCENDANT_ALIVE_OR_NOT_OBSERVED'})}
        } elseif ($run.outcome -in @('TIMEOUT_STAGE','TIMEOUT_TOTAL')) {
            $o.process = 'TIMEOUT'; $o.budget = 'FAIL'
            $decision = @{ outcome = $run.outcome; code = if ($run.outcome -eq 'TIMEOUT_STAGE') { 124 } else { 125 }; reason = 'DEADLINE_EXCEEDED' }
            if ($null -ne $run.cleanup -and -not $run.cleanup.stopped) { $decision = @{ outcome = 'PROCESS_TREE_NOT_STOPPED'; code = 126; reason = 'DESCENDANT_ALIVE_OR_NOT_OBSERVED' } }
        } else {
            try {
                if ($context.declared_inputs.Count -gt 0) {
                    $consumed = Read-LauncherFile (Join-Path $output 'consumed-inputs.json') -Json
                    $inputs += $consumed.identity
                    Assert-ConsumedInputs $context.declared_inputs $consumed.value
                }
                if ($stage -eq 'verify-saved') {
                    # Native verifier exit is process evidence only; it is not PRIMARY learning.
                    $o.process = if ($run.exit_code -eq 0) { 'COMPLETED' } else { 'FAILED' }
                    $o.measurement = if ($run.exit_code -eq 0) { 'PASS' } else { 'FAIL' }
                    $o.budget = 'PASS'; $o.learning = 'NOT_APPLICABLE'; $o.scientific = 'NOT_APPLICABLE_SAVED_VERIFIER'
                } else {
                    $status = Read-LauncherFile (Join-Path $output 'status.json') -Json
                    $inputs += $status.identity
                    $o = Get-StatusOutcomes $status.value $Experiment $attempt
                    if ($status.value.Contains('exit_code') -and (Assert-Field $status.value exit_code int) -ne $run.exit_code) { throw 'STATUS_CHILD_EXIT_DISAGREE' }
                }
                $decision = Get-FinalDecision $o $run.exit_code
            } catch {
                $o.process = if ($run.exit_code -eq 0) { 'COMPLETED' } else { 'FAILED' }
                $decision = if ($run.exit_code -ne 0) { Get-FinalDecision $o $run.exit_code } else { @{ outcome = 'OUTCOME_UNKNOWN'; code = 11; reason = $_.Exception.Message } }
            }
        }
        $result = New-LauncherTerminal $context $stage $decision $o $run.exit_code $inputs
        return [int]$result.exit_code
    } catch {
        $result = @{ outcome = 'OUTCOME_UNKNOWN'; exit_code = 11; reason = $_.Exception.Message }
        Write-Host "OUTCOME_UNKNOWN: $($_.Exception.Message)"
        return 11
    }
    }
    } catch { $result=@{outcome='OUTCOME_UNKNOWN';exit_code=11;reason=$_.Exception.ToString()};$exitCode=11 }
    finally {
        try {
            if($null -ne $result -and $null -ne $invocation){
                $entryPath=Join-Path $invocation 'entry-result.json'
                if($null -ne $context -and $context.guards.Count -gt 0){Invoke-QaWriteFault $context 'entry-result' $entryPath}
                Write-LauncherJson $entryPath $result
                if($null -ne $context){foreach($g in $context.guards){if($g.releasable){[IO.File]::Move($g.path,(Join-Path $invocation ([IO.Path]::GetFileName($g.path)+'.closed')))}}}
            }
        } catch {
            [Console]::Error.WriteLine('ENTRY_DIAGNOSTIC_WRITE_FAILED: '+$_.Exception.ToString())
            if($exitCode -ne 126){$exitCode=11}
        } finally { $claim.Dispose() }
    }
    return [int]$exitCode
}
Export-ModuleMember -Function Invoke-ExperimentLauncher, Read-LauncherFile, Write-LauncherJson, Assert-Terminal, Get-ProcessIdentity, Test-ProcessIdentity, Get-ShellHostPath, Write-SpawnRecord
