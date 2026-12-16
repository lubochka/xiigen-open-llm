# Fixed expectations are defined here before execution, never learned from output.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$OutputRoot)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot '../ExperimentLauncher.psm1') -Force
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$OutputRoot = [IO.Path]::GetFullPath($OutputRoot)
$runRoot = Join-Path $OutputRoot ('execution-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
if (Test-Path -LiteralPath $runRoot) { throw 'OUTPUT_ALREADY_EXISTS' }
$null = [IO.Directory]::CreateDirectory($runRoot)
$shell = Get-ShellHostPath
$watch = [Diagnostics.Stopwatch]::StartNew()
$script:entries = 0
$script:cases = [Collections.Generic.List[object]]::new()
$script:processes = [Collections.Generic.List[object]]::new()
$self = Get-ProcessIdentity $PID
$requiredCaseRead = Read-LauncherFile (Join-Path $OutputRoot 'expected-cases.json') -Json
$requiredIds = @($requiredCaseRead.value.ids)
if ($requiredIds.Count -ne 74 -or @($requiredIds | Sort-Object -Unique).Count -ne 74) { throw 'INDEPENDENT_REQUIRED_CASE_SET_INVALID' }
Write-LauncherJson (Join-Path $runRoot 'harness-start.json') @{ owner = $self; source = (Read-LauncherFile $PSCommandPath).identity; cap_seconds = 600 }

function New-Case($Name, [int]$Owner = 108, $Fixture = @{}) {
    $directory = Join-Path $runRoot $Name
    $null = [IO.Directory]::CreateDirectory($directory)
    $fixture.schema = 'q03-fixture/v1'
    $fixturePath = Join-Path $directory 'fixture.json'
    Write-LauncherJson $fixturePath $Fixture
    return @{ name = $Name; owner = $Owner; output = $directory; fixture = $fixturePath; attempt = "Q03-$Name" }
}
function Start-Entry($Case, $Stage = 'run', $Caps = @(30,30,0)) {
    if ($watch.Elapsed.TotalSeconds -ge 600) { throw 'HARNESS_TOTAL_DEADLINE' }
    $script:entries++
    $prefix = Join-Path $Case.output ("outer-{0:D3}" -f $script:entries)
    $entry = Join-Path $repo "experiments-v2/RP01-MICRO/P$($Case.owner)01/Run-Experiment.ps1"
    $arguments = @('-NoProfile','-File',$entry,'-Mode','qa','-QaStage',$Stage,'-QaOutputRoot',$Case.output,'-QaAttemptId',$Case.attempt,'-QaFixture',$Case.fixture,
        '-BuildDeadlineSeconds',[string]$Caps[0],'-RunDeadlineSeconds',[string]$Caps[1],'-TotalDeadlineSeconds',[string]$Caps[2])
    $p = Start-Process $shell -ArgumentList @($arguments | ForEach-Object { '"' + $_ + '"' }) -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput "$prefix.stdout.log" -RedirectStandardError "$prefix.stderr.log"
    # This harness is itself a parent, so it records its own spawn the same way and for the
    # same reason: the identity read on the next line asks the operating system about a process
    # that may already have exited, and that read must not decide whether the spawn was counted.
    $null = Write-SpawnRecord $Case.output 'entry' $p.Id $self
    $record = @{ kind = 'entrypoint'; owner = Get-ProcessIdentity $p.Id; command = @{ file = $shell; arguments = $arguments }
        source = (Read-LauncherFile $entry).identity; fixture = (Read-LauncherFile $Case.fixture).identity
        started_utc = [DateTime]::UtcNow.ToString('o'); stdout = "$prefix.stdout.log"; stderr = "$prefix.stderr.log" }
    Write-LauncherJson "$prefix.started.json" $record
    return @{ process = $p; record = $record; prefix = $prefix; watch = [Diagnostics.Stopwatch]::StartNew() }
}
function Finish-Entry($Handle) {
    $remaining = [Math]::Min([double]30,600 - $watch.Elapsed.TotalSeconds)
    if ($remaining -le 0 -or -not $Handle.process.WaitForExit([int]($remaining * 1000))) {
        $Handle.process.Kill($true); $Handle.process.WaitForExit()
        $Handle.record.outer_timeout = $true
    }
    $Handle.process.WaitForExit()
    $Handle.record.exit_code = $Handle.process.ExitCode
    $Handle.record.elapsed_seconds = $Handle.watch.Elapsed.TotalSeconds
    $Handle.record.finished_utc = [DateTime]::UtcNow.ToString('o')
    Write-LauncherJson "$($Handle.prefix).receipt.json" $Handle.record
    $script:processes.Add($Handle.record)
    return $Handle.record
}
function Invoke-Entry($Case, $Stage = 'run', $Caps = @(30,30,0)) { return Finish-Entry (Start-Entry $Case $Stage $Caps) }
function Get-Callbacks($Case, $Stage = 'run') {
    $path = Join-Path $Case.output 'callbacks.ndjson'
    if (-not (Test-Path -LiteralPath $path)) { return 0 }
    return @([IO.File]::ReadAllLines($path) | Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json } | Where-Object stage -eq $Stage).Count
}
function Add-Case($Case, $Expected, $Actual, [bool]$Passed) {
    $r = @{ id = $Case.name; expected = $Expected; actual = $Actual; passed = $Passed; directory = $Case.output }
    $script:cases.Add($r)
    Write-LauncherJson (Join-Path $Case.output 'case-result.json') $r
    Write-Host "$($Case.name): $Passed"
}
function New-TerminalFixture($Case) {
    return @{ schema = 'experiment-terminal/v1'; experiment = "P$($Case.owner)-PRIMARY-01"; attempt = $Case.attempt
        stage = 'run'; terminal = $true; outcome = 'COMPLETED_SUCCESS'; exit_code = 0; child_exit_code = 0
        outcomes = @{ process = 'COMPLETED'; measurement = 'PASS'; budget = 'PASS'; learning = 'NOT_APPLICABLE'; scientific = 'NO_OBSERVED_GAIN' }
        reason = 'FROZEN_SYNTHETIC_TERMINAL'; owner = $self; finished_utc = '2026-11-04T00:00:00Z' }
}
function Write-Material($Directory, $Mutation) {
    $m = @{ schema = 'q03-material/v1'; arms = @(
        @{ id = 'A'; qualified = $true; completed = $true; checkpoint = 'A.checkpoint.txt'; reader_completed = $true },
        @{ id = 'B'; qualified = $true; completed = $true; checkpoint = 'B.checkpoint.txt'; reader_completed = $true }) }
    foreach ($id in @('A','B')) { [IO.File]::WriteAllText((Join-Path $Directory "$id.checkpoint.txt"),"Q03-checkpoint-$id`n",[Text.UTF8Encoding]::new($false)) }
    switch ($Mutation) {
        'qualification' { $m.arms[0].qualified = $false }
        'arm' { $m.arms[0].completed = $false }
        'checkpoint' { $m.arms[0].checkpoint = $null }
        'reader' { $m.arms[0].reader_completed = $false }
        'missing' { $m.arms = @($m.arms[0]) }
    }
    $p = Join-Path $Directory 'material.json'; Write-LauncherJson $p $m; return $p
}
function Wait-Claim($Case, $Handle) {
    $limit = [Diagnostics.Stopwatch]::StartNew()
    while ($limit.Elapsed.TotalSeconds -lt 8 -and -not $Handle.process.HasExited) {
        $claims = @(Get-ChildItem (Join-Path $Case.output 'invocations') -Filter 'claim-acquired.json' -Recurse -ErrorAction SilentlyContinue)
        if ($claims.Count -gt 0) { return $true }
        Start-Sleep -Milliseconds 50
    }
    return $false
}

try {
    foreach ($owner in 108..113) {
        $c = New-Case "P$owner-build-run-repeat" $owner
        $a = Invoke-Entry $c 'build'
        $noTerminal = -not (Test-Path (Join-Path $c.output 'terminal.json'))
        $br = @(Get-ChildItem $c.output -Recurse -Filter 'build-result.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
        $b = Invoke-Entry $c; $before = Get-Callbacks $c
        $d = Invoke-Entry $c; $after = Get-Callbacks $c
        Add-Case $c @{ exits = @(0,0,0); callbacks = 1; build = 'BUILT_ONLY'; terminal_after_build = $false } `
            @{ exits = @($a.exit_code,$b.exit_code,$d.exit_code); callbacks = $after; build = $br; no_terminal_after_build = $noTerminal } `
            ($a.exit_code -eq 0 -and $b.exit_code -eq 0 -and $d.exit_code -eq 0 -and $before -eq 1 -and $after -eq 1 -and $noTerminal -and $br.Count -eq 1 -and $br[0].outcome -eq 'BUILT_ONLY')
        $c = New-Case "P$owner-failure-build-repeat" $owner @{ child_exit = 7 }
        $a = Invoke-Entry $c
        $terminalPath = Join-Path $c.output 'terminal.json'
        $hashBefore = if (Test-Path $terminalPath) { (Read-LauncherFile $terminalPath).identity.sha256 } else { 'ABSENT' }
        $b = Invoke-Entry $c 'build'; $d = Invoke-Entry $c
        $hashAfter = if (Test-Path $terminalPath) { (Read-LauncherFile $terminalPath).identity.sha256 } else { 'ABSENT' }
        $count = Get-Callbacks $c
        Add-Case $c @{ exits = @(7,0,7); callbacks = 1; terminal_unchanged = $true } `
            @{ exits = @($a.exit_code,$b.exit_code,$d.exit_code); callbacks = $count; before = $hashBefore; after = $hashAfter } `
            ($a.exit_code -eq 7 -and $b.exit_code -eq 0 -and $d.exit_code -eq 7 -and $count -eq 1 -and $hashBefore -ne 'ABSENT' -and $hashBefore -eq $hashAfter)
    }
    foreach ($kind in @('malformed','foreign','missing','null','array','string','false-string','build-stage')) {
        $c = New-Case "terminal-$kind"; $t = New-TerminalFixture $c
        switch ($kind) {
            'foreign' { $t.attempt = 'Q03-foreign' }
            'missing' { $t.outcomes.Remove('measurement') }
            'false-string' { $t.terminal = 'false' }
            'build-stage' { $t.stage = 'build' }
        }
        $path = Join-Path $c.output 'terminal.json'
        switch ($kind) {
            'malformed' { [IO.File]::WriteAllText($path,'{') }
            'null' { [IO.File]::WriteAllText($path,'null') }
            'array' { [IO.File]::WriteAllText($path,'[]') }
            'string' { [IO.File]::WriteAllText($path,'"terminal"') }
            default { Write-LauncherJson $path $t }
        }
        $r = Invoke-Entry $c; $n = Get-Callbacks $c
        Add-Case $c @{ exit = 11; callbacks = 0 } @{ exit = $r.exit_code; callbacks = $n } ($r.exit_code -eq 11 -and $n -eq 0)
    }
    $c = New-Case 'stdout-without-terminal'; [IO.File]::WriteAllText((Join-Path $c.output 'runtime.stdout.log'),'existing paid activity')
    $r = Invoke-Entry $c; $n = Get-Callbacks $c
    Add-Case $c @{ exit = 11; callbacks = 0 } @{ exit = $r.exit_code; callbacks = $n } ($r.exit_code -eq 11 -and $n -eq 0)

    foreach ($caseSpec in @(@('scientific-zero',0),@('measurement-failure',21),@('budget-failure',22),@('missing-status',11))) {
        $f = @{}
        switch ($caseSpec[0]) { 'scientific-zero' { $f.scientific = 'NO_OBSERVED_GAIN' } 'measurement-failure' { $f.measurement = 'FAIL' } 'budget-failure' { $f.budget = 'FAIL' } 'missing-status' { $f.omit_status = $true } }
        $c = New-Case $caseSpec[0] 108 $f
        if ($caseSpec[0] -eq 'scientific-zero') { $f.verifier_input = Write-Material $c.output ''; Write-LauncherJson $c.fixture $f }
        $r = Invoke-Entry $c; $n = Get-Callbacks $c
        $chain = $true
        if ($caseSpec[0] -eq 'scientific-zero') {
            $v = (Read-LauncherFile (Join-Path $c.output 'verifier-result.json') -Json).value
            $p = (Read-LauncherFile (Join-Path $c.output 'program-result.json') -Json).value
            $chain = $v.exit_code -eq 0 -and $p.exit_code -eq 0 -and $v.owner.pid -ne $p.owner.pid
        }
        Add-Case $c @{ exit = $caseSpec[1]; callbacks = 1 } @{ exit = $r.exit_code; callbacks = $n; verifier_chain = $chain } ($r.exit_code -eq $caseSpec[1] -and $n -eq 1 -and $chain)
    }
    $reasons = @{ qualification = 'QUALIFICATION_REFUSED'; arm = 'ARM_RESULT_REFUSED'; checkpoint = 'CHECKPOINT_REQUIRED'; reader = 'READER_REFUSED'; missing = 'REQUIRED_ARM_SET' }
    foreach ($kind in @('qualification','arm','checkpoint','reader','missing')) {
        $c = New-Case "verifier-$kind"
        Write-LauncherJson $c.fixture @{ schema = 'q03-fixture/v1'; verifier_input = Write-Material $c.output $kind }
        $r = Invoke-Entry $c
        $v = (Read-LauncherFile (Join-Path $c.output 'verifier-result.json') -Json).value
        $p = (Read-LauncherFile (Join-Path $c.output 'program-result.json') -Json).value
        Add-Case $c @{ exits = @(9,9,9); reason = $reasons[$kind] } @{ exits = @($v.exit_code,$p.exit_code,$r.exit_code); reason = $v.reason } `
            ($v.exit_code -eq 9 -and $p.exit_code -eq 9 -and $r.exit_code -eq 9 -and $v.reason -eq $reasons[$kind] -and $v.owner.pid -ne $p.owner.pid)
    }
    foreach ($owner in 108..113) {
        foreach ($kind in @('honest','failure7','missing-code','string-code','disagreement')) {
            $c = New-Case "legacy-P$owner-$kind" $owner
            $historical = Join-Path $repo "experiments-v2/RP01-MICRO/P${owner}01/results/attempt-0001"
            foreach ($file in @('exit.json','run-1.receipt.json','status.json')) { [IO.File]::Copy((Join-Path $historical $file),(Join-Path $c.output $file)) }
            $e = (Read-LauncherFile (Join-Path $c.output 'exit.json') -Json).value
            $rr = (Read-LauncherFile (Join-Path $c.output 'run-1.receipt.json') -Json).value
            $s = (Read-LauncherFile (Join-Path $c.output 'status.json') -Json).value
            $field = if ($owner -lt 110) { 'код_выхода' } else { 'exit_code' }
            switch ($kind) {
                'failure7' { $e[$field] = 7; $rr.exit_code = 7; if ($s.Contains('exit_code')) { $s.exit_code = 7 } }
                'missing-code' { $e.Remove($field) }
                'string-code' { $e[$field] = '0' }
                'disagreement' { $e[$field] = 7 }
            }
            if ($kind -ne 'honest') { Write-LauncherJson (Join-Path $c.output 'exit.json') $e; Write-LauncherJson (Join-Path $c.output 'run-1.receipt.json') $rr; Write-LauncherJson (Join-Path $c.output 'status.json') $s }
            $expected = if ($kind -eq 'honest') { if ($owner -lt 110) { 11 } else { 0 } } elseif ($kind -eq 'failure7') { 7 } else { 11 }
            $r = Invoke-Entry $c; $n = Get-Callbacks $c
            Add-Case $c @{ exit = $expected; callbacks = 0; fresh_science = $false } @{ exit = $r.exit_code; callbacks = $n } ($r.exit_code -eq $expected -and $n -eq 0)
        }
    }
    foreach ($kind in @('stage','total','tree','tree-negative')) {
        $f = @{ run_delay_ms = 20000 }
        if ($kind -eq 'total') { $f.build_delay_ms = 300 }
        if ($kind -in @('tree','tree-negative')) { $f.spawn_grandchild = $true }
        if ($kind -eq 'tree-negative') { $f.root_only_stop = $true }
        $c = New-Case "deadline-$kind" $(if ($kind -eq 'total') { 110 } else { 108 }) $f
        # The total budget for the two-stage case is sized from measured latency on this
        # machine, not guessed. The worst observed successful build stage took 3.145 s and the
        # entry adds about 0.35 s before it, so the run stage can start as late as 3.5 s in;
        # the worst observed time from a child starting to its first write was 2.947 s. A 4
        # second total left the run child only 1.224 s and it was killed mid-startup, which
        # made one diagnostic file appear or not appear by luck. Twelve seconds leaves about
        # 8.5 s, roughly three times the worst first write, while staying far below the 30
        # second stage cap so the expiry is still classified as total rather than stage, and
        # far below the child's 20 second sleep so the total deadline still fires.
        # The tree cases are sized like the two-stage case above and for the same measured
        # reason: a grandchild records itself only if it is born and started before the stage
        # cap kills the tree. Measured worst grandchild birth offset 4.003 s plus worst
        # start-to-first-write 2.947 s requires about 6.95 s; five seconds left one of them
        # 1.0 s and it was killed mid-startup. Twelve seconds is about 1.7 times the
        # requirement and stays below the child's 20 s sleep, so the stage still times out.
        # The single-stage case keeps four seconds because it spawns no grandchild.
        $caps = if ($kind -eq 'total') { @(30,30,12) } elseif ($kind -in @('tree','tree-negative')) { @(30,12,0) } else { @(30,4,0) }
        $r = Invoke-Entry $c $(if ($kind -eq 'total') { 'all' } else { 'run' }) $caps
        $expected = switch ($kind) { 'total' { 125 } 'tree-negative' { 126 } default { 124 } }
        $treeGood = $true; $cleanup = $null
        if ($kind -in @('tree','tree-negative')) {
            $gi = (Read-LauncherFile (Join-Path $c.output 'grandchild-identity.json') -Json).value
            $live = Test-ProcessIdentity $gi
            $partial = @(Get-ChildItem $c.output -Recurse -Filter 'run.receipt.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })[0]
            $bound = @($partial.observed_tree | Where-Object { $_.pid -eq $gi.pid -and $_.start_time_utc -eq $gi.start_time_utc }).Count -eq 1
            $treeGood = $bound -and $(if ($kind -eq 'tree-negative') { $live -and -not $partial.cleanup.stopped } else { -not $live -and $partial.cleanup.stopped })
            # First freeze the failed observation. Emergency cleanup never repairs it.
            Write-LauncherJson (Join-Path $c.output 'tree-observation-before-emergency-cleanup.json') @{ identity = $gi; alive = $live; bound = $bound; original_stop_passed = $partial.cleanup.stopped }
            if ($live) { $p = Get-Process -Id $gi.pid; if (Test-ProcessIdentity $gi) { $p.Kill($true); $null = $p.WaitForExit(3000) } }
            $cleanup = @{ identity = $gi; separate_cleanup_needed = $live; absent_after_cleanup = -not (Test-ProcessIdentity $gi) }
            Write-LauncherJson (Join-Path $c.output 'emergency-cleanup.json') $cleanup
            $treeGood = $treeGood -and $cleanup.absent_after_cleanup
        }
        Add-Case $c @{ exit = $expected; original_negative_must_fail = $kind -eq 'tree-negative' } @{ exit = $r.exit_code; tree_contract = $treeGood; cleanup = $cleanup } ($r.exit_code -eq $expected -and $treeGood)
    }
    foreach ($kind in @('changed-after-claim','missing-consumer-digest')) {
        $f = if ($kind -eq 'changed-after-claim') { @{ hold_claim_ms = 3000; payload = 'A' } } else { @{ omit_consumer_digest = $true } }
        $c = New-Case "consumed-$kind" 108 $f
        $declared = (Read-LauncherFile $c.fixture).identity
        if ($kind -eq 'changed-after-claim') {
            $h = Start-Entry $c
            $claimObserved = Wait-Claim $c $h
            $f.payload = 'B'; Write-LauncherJson $c.fixture $f
            $r = Finish-Entry $h
        } else { $claimObserved = $true; $r = Invoke-Entry $c }
        $terminal = (Read-LauncherFile (Join-Path $c.output 'terminal.json') -Json).value
        $reason = if ($kind -eq 'changed-after-claim') { 'CONSUMED_BYTES_CHANGED' } else { 'CONSUMER_DIGEST_MISSING' }
        Add-Case $c @{ exit = 11; reason = $reason } @{ exit = $r.exit_code; reason = $terminal.reason; declared = $declared; claim_observed = $claimObserved } `
            ($claimObserved -and $r.exit_code -eq 11 -and $terminal.reason -eq $reason)
    }
    foreach ($existing in @($false,$true)) {
        $c = New-Case $(if ($existing) { 'concurrent-existing-success' } else { 'concurrent-live-run' }) 108 @{ hold_claim_ms = 3000 }
        if ($existing) { Write-LauncherJson (Join-Path $c.output 'terminal.json') (New-TerminalFixture $c) }
        $first = Start-Entry $c
        $observed = Wait-Claim $c $first
        $second = Invoke-Entry $c
        $done = Finish-Entry $first; $n = Get-Callbacks $c
        $expectedCount = if ($existing) { 0 } else { 1 }
        Add-Case $c @{ exits = @(0,12); callbacks = $expectedCount } @{ exits = @($done.exit_code,$second.exit_code); callbacks = $n; claim_observed = $observed } `
            ($observed -and $done.exit_code -eq 0 -and $second.exit_code -eq 12 -and $n -eq $expectedCount)
    }

    # Post-audit cases: same common pipeline; filesystem faults are not verdict flags.
    foreach($point in @('started','partial','entry-result')){
        $c=New-Case "io-$point" 108 @{fault_write=$point;spawn_grandchild=$true;run_delay_ms=20000}
        $first=Start-Entry $c 'run' @(3,3,0)
        $wait=[Diagnostics.Stopwatch]::StartNew()
        while(-not (Test-Path (Join-Path $c.output 'fault-ready.json'))){if($wait.Elapsed.TotalSeconds -gt 10){throw 'FAULT_HANDSHAKE_NOT_OBSERVED'};Start-Sleep -Milliseconds 25}
        $childFiles=@(Get-ChildItem $c.output -Filter 'run-process-*.json')
        if($childFiles.Count -ne 1){throw 'EXPECTED_ONE_ACTUAL_CHILD'}
        $child=(Read-LauncherFile $childFiles[0].FullName -Json).value.owner
        $desc=(Read-LauncherFile (Join-Path $c.output 'grandchild-identity.json') -Json).value
        $before=@($child,$desc)|ForEach-Object{@{identity=$_;alive=(Test-ProcessIdentity $_)}}
        Write-LauncherJson (Join-Path $c.output 'external-before.json') @{owner=$self;observations=@($before);fault=(Read-LauncherFile (Join-Path $c.output 'fault-ready.json') -Json).value}
        $parallel=Invoke-Entry $c
        [IO.File]::WriteAllText((Join-Path $c.output 'fault-release.txt'),'release')
        $done=Finish-Entry $first
        $after=@($child,$desc)|ForEach-Object{@{identity=$_;alive=(Test-ProcessIdentity $_)}}
        Write-LauncherJson (Join-Path $c.output 'external-after.json') @{owner=$self;observations=@($after)}
        $repeat=Invoke-Entry $c
        $recover=Invoke-Entry $c 'reconcile-build'
        $n=Get-Callbacks $c
        $guards=@(Get-ChildItem $c.output -Filter 'stage-*.guard' -File)
        $fault=(Read-LauncherFile (Join-Path $c.output 'fault-ready.json') -Json).value
        $stageReceipt=@(Get-ChildItem (Join-Path $c.output 'invocations') -Recurse -File -Filter 'run.receipt.json'|ForEach-Object{(Read-LauncherFile $_.FullName -Json).value})
        $ok=$done.exit_code -eq 11 -and $parallel.exit_code -eq 12 -and $repeat.exit_code -eq 11 -and $recover.exit_code -eq 11 -and $n -eq 1 -and $guards.Count -eq 1 -and (Test-Path -LiteralPath $fault.path -PathType Container) -and @($after|Where-Object alive).Count -eq 0 -and $stageReceipt.Count -eq 1 -and $stageReceipt[0].cleanup.stopped
        if($point -ne 'entry-result'){$ok=$ok -and @($before|Where-Object {-not $_.alive}).Count -eq 0 -and $stageReceipt[0].outcome -eq 'IO_FAILURE' -and $stageReceipt[0].Contains('original_error')}
        else{$ok=$ok -and $stageReceipt[0].outcome -eq 'TIMEOUT_STAGE' -and ([IO.File]::ReadAllText($done.stderr).Contains('ENTRY_DIAGNOSTIC_WRITE_FAILED'))}
        Add-Case $c @{exits=@(11,12,11,11);callbacks=1;all_absent=$true;guard_retained=$true;allowed_missing_file=$point} @{exits=@($done.exit_code,$parallel.exit_code,$repeat.exit_code,$recover.exit_code);callbacks=$n;before=@($before);after=@($after);fault=$fault;stage=$stageReceipt} $ok
    }
    foreach($survivor in @($false,$true)){
        $name=if($survivor){'build-timeout-descendant'}else{'build-timeout-confirmed'}
        $c=New-Case $name 108 @{spawn_grandchild=$true;build_delay_ms=20000;root_only_stop=$survivor}
        # Build cap sized by the same measurement as the tree cases: the grandchild here is
        # born about 2.3 s after the stage child starts, so a three second cap left it under
        # 0.8 s to record itself and one of the two runs lost that race. The child still
        # sleeps 20 s, so twelve seconds still ends this stage as a stage timeout.
        $first=Invoke-Entry $c 'build' @(12,3,0)
        $desc=(Read-LauncherFile (Join-Path $c.output 'grandchild-identity.json') -Json).value
        $alive=Test-ProcessIdentity $desc
        $repeat=Invoke-Entry $c 'build'
        $beforeRecovery=$null;$afterCleanupRepeat=$null
        if($survivor){
            $beforeRecovery=Invoke-Entry $c 'reconcile-build'
            Write-LauncherJson (Join-Path $c.output 'negative-before-emergency-cleanup.json') @{identity=$desc;alive=$alive;original_exit=$first.exit_code;repeat_exit=$repeat.exit_code;recovery_exit=$beforeRecovery.exit_code}
            if(Test-ProcessIdentity $desc){$p=Get-Process -Id $desc.pid;$p.Kill($true);$null=$p.WaitForExit(3000)}
            Write-LauncherJson (Join-Path $c.output 'separate-emergency-cleanup.json') @{identity=$desc;absent=(-not (Test-ProcessIdentity $desc));original_exit_unchanged=$first.exit_code}
            $afterCleanupRepeat=Invoke-Entry $c 'build'
        }
        $recovery=Invoke-Entry $c 'reconcile-build'
        # Explicit new build request after technical recovery; no run request is issued.
        Write-LauncherJson $c.fixture @{schema='q03-fixture/v1';build_delay_ms=0;spawn_grandchild=$false}
        $rebuilt=Invoke-Entry $c 'build'
        $receipts=@(Get-ChildItem (Join-Path $c.output 'invocations') -Recurse -File -Filter 'build.receipt.json'|ForEach-Object{(Read-LauncherFile $_.FullName -Json).value})
        $timed=@($receipts|Where-Object outcome -eq 'TIMEOUT_STAGE')
        $expected=if($survivor){126}else{124}
        $ok=$first.exit_code -eq $expected -and $repeat.exit_code -eq 11 -and $recovery.exit_code -eq 0 -and $rebuilt.exit_code -eq 0 -and (Get-Callbacks $c 'build') -eq 2 -and (Get-Callbacks $c) -eq 0 -and -not (Test-Path (Join-Path $c.output 'terminal.json')) -and $timed.Count -eq 1 -and $timed[0].cleanup.stopped -eq (-not $survivor)
        if($survivor){$ok=$ok -and $alive -and $beforeRecovery.exit_code -eq 11 -and $afterCleanupRepeat.exit_code -eq 11 -and -not(Test-ProcessIdentity $desc)}else{$ok=$ok -and -not $alive}
        Add-Case $c @{first_exit=$expected;repeat_exit=11;technical_recovery=0;explicit_build=0;callbacks_build=2;callbacks_run=0} @{first=$first;repeat=$repeat;before_cleanup_recovery=$beforeRecovery;after_cleanup_repeat=$afterCleanupRepeat;recovery=$recovery;rebuilt=$rebuilt;timed=$timed} $ok
    }
    $c=New-Case 'guard-unreadable' 108
    [IO.File]::WriteAllText((Join-Path $c.output 'stage-unknown.guard'),'{partial durable intent')
    $refused=Invoke-Entry $c 'build';$recovery=Invoke-Entry $c 'reconcile-build'
    Add-Case $c @{exits=@(11,11);callbacks=0} @{exits=@($refused.exit_code,$recovery.exit_code);callbacks=(Get-Callbacks $c 'build')} ($refused.exit_code -eq 11 -and $recovery.exit_code -eq 11 -and (Get-Callbacks $c 'build') -eq 0 -and (Test-Path (Join-Path $c.output 'stage-unknown.guard')))

} catch {
    Write-LauncherJson (Join-Path $runRoot 'harness-failure.json') @{ error = $_.Exception.Message; stack = $_.ScriptStackTrace; elapsed_seconds = $watch.Elapsed.TotalSeconds }
    Write-Host "HARNESS_FAILURE: $($_.Exception.Message)"
} finally {
    # The 74 below is derived from the Add-Case call sites: 2 per owner iteration (12) + 8
    # terminal kinds + 1 stdout-without-terminal + 4 status cases + 5 verifier kinds + 30
    # legacy combinations + 4 deadline kinds + 2 consumed kinds + 2 concurrent iterations + 3
    # io points + 2 survivor iterations + 1 guard-unreadable = 74. Unlike a bare count, this
    # one is additionally pinned by identity: the frozen passport read before execution lists
    # the 74 case names, and missing, extra and duplicate are compared against those names.
    $actualIds = @($script:cases | ForEach-Object id)
    $missing = @($requiredIds | Where-Object { $_ -notin $actualIds })
    $extra = @($actualIds | Where-Object { $_ -notin $requiredIds })
    $duplicates = @($actualIds | Group-Object | Where-Object Count -gt 1)
    $passed = $script:cases.Count -eq 74 -and $missing.Count -eq 0 -and $extra.Count -eq 0 -and $duplicates.Count -eq 0 -and @($script:cases | Where-Object { -not $_.passed }).Count -eq 0
    $observedChildren = @(Get-ChildItem $runRoot -Recurse -Filter '*-process-*.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
    $verifiers = @(Get-ChildItem $runRoot -Recurse -Filter 'verifier-process.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
    $stageReceipts = @(Get-ChildItem $runRoot -Recurse -Filter '*.receipt.json' | Where-Object Name -in @('build.receipt.json','run.receipt.json') | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
    # The counting basis is the parent's spawn record, written from the number the spawn
    # returned at the moment it succeeded. A child that this checker must kill cannot also be
    # the witness that it existed, because it would have to win a race against its own death;
    # that race is what made one counter depend on startup speed instead of on how many
    # processes were created.
    $spawnRecords = @(Get-ChildItem $runRoot -Recurse -Filter 'spawn-*.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
    $counts = @{ harness = 1; entrypoints = @($spawnRecords | Where-Object role -eq 'entry').Count
        build = @($spawnRecords | Where-Object role -eq 'build').Count
        run = @($spawnRecords | Where-Object role -eq 'run').Count
        verifier = @($spawnRecords | Where-Object role -eq 'verifier').Count
        grandchild = @($spawnRecords | Where-Object role -eq 'grandchild').Count }
    # What each child wrote about itself stays, but only as diagnostics and as the second,
    # independent side of the mutual check below. It is no longer the basis of any count.
    $selfReports = @{ build = @($observedChildren | Where-Object stage -eq 'build').Count
        run = @($observedChildren | Where-Object stage -eq 'run').Count
        grandchild = @($observedChildren | Where-Object stage -eq 'grandchild').Count
        verifier = $verifiers.Count; entries_counted_in_memory = $script:entries }
    $counts.total = $counts.harness + $counts.entrypoints + $counts.build + $counts.run + $counts.verifier + $counts.grandchild
    # Every counter below is derived from the call sites in this file, never learned from a run.
    # entrypoints = spawn records of role entry, one per Start-Entry call that actually started
    #   a process, which must equal the Start-Entry calls times loop multiplier: 6 owners x 6 entries in the
    #   build-run-repeat plus failure-build-repeat pair (36) + 8 terminal kinds + 1
    #   stdout-without-terminal + 4 status cases + 5 verifier kinds + 6 owners x 5 legacy kinds
    #   (30) + 4 deadline kinds + 2 consumed kinds + 2 concurrent iterations x 2 (4) + 3 io
    #   points x 4 (12) + survivor false 4 and survivor true 6 (10) + 2 guard-unreadable = 118.
    # build = children that actually reach the build stage: 2 per owner iteration (12) + the
    #   deadline-total case, whose 'all' stage builds before running (1) + 2 per survivor
    #   iteration, the timed-out first build and the explicit rebuild (4) = 17. The 18 case
    #   cannot occur, in either survivor branch, because a third build child per survivor
    #   iteration would have to come from the repeat or after-cleanup-repeat entry, and both
    #   are refused before the build stage: the first build sleeps 20000 ms under a 3 second
    #   cap, so its stage outcome is always TIMEOUT_STAGE, never CHILD_SUCCESS or
    #   CHILD_FAILURE, which is the only condition that makes its durable stage journal
    #   releasable; while that journal is pending, every entry except reconcile-build throws
    #   UNRESOLVED_STAGE_NO_CALLBACK, and reconcile-build itself refuses while any observed
    #   tree process is still alive and moves the journal only after that check passes. So the
    #   surviving descendant changes how many entries are refused, never how many builds run.
    # run = children that actually reach the run stage: 2 per owner iteration (12) + 4 status
    #   cases + 5 verifier kinds + 4 deadline kinds + 2 consumed kinds + 1 concurrent-live-run
    #   + 3 io points = 31. Entries refused with exit 11 or 12 spawn no child at all. The
    #   doomed child of the two-stage deadline case counts here unconditionally now, because
    #   its parent recorded the spawn; it no longer has to survive long enough to record
    #   itself, so this number no longer depends on any cap being generous.
    # verifier = run children whose fixture carries verifier_input: scientific-zero (1) + 5
    #   verifier kinds = 6. grandchild = fixtures with spawn_grandchild that reach a child:
    #   deadline tree and tree-negative (2) + 3 io points + 2 survivor first builds = 7. The
    #   arithmetic is unchanged by the move to parent records, because the number of spawns is
    #   the same; what changed is that each of the seven is now counted by the parent that
    #   created it rather than by a file the grandchild had to live long enough to write. Under
    #   the previous basis this same seven read as five whenever two grandchildren were killed
    #   during startup, which is how a verdict came to depend on startup speed.
    # total = harness 1 + entrypoints 118 + build 17 + run 31 + verifier 6 + grandchild 7 = 180.
    $expectedCounts = @{ harness = 1; entrypoints = 118; build = 17; run = 31; verifier = 6; grandchild = 7; total = 180 }
    $countMismatch = @($expectedCounts.Keys | Where-Object { $counts[$_] -ne $expectedCounts[$_] })
    $outerTimeouts = @($script:processes | Where-Object { $_.ContainsKey('outer_timeout') -and $_.outer_timeout })
    # A real descendant can never predate the process that created it, so an identity in an
    # observed tree that is older than that stage's own child proves the walk swept in a
    # stranger through a parent number left behind by a dead parent and later reused. This is
    # the deterministic guard for that class: on the repaired walk it is always zero, and on
    # the previous walk it is nonzero exactly for the stage whose number was aliased, which is
    # the case that silently turned a fully stopped tree into a refused one and then blocked
    # technical recovery for as long as the stranger lived.
    $aliasedTreeIdentities = @($stageReceipts | Where-Object { $null -ne $_.child -and $_.Contains('observed_tree') } | ForEach-Object {
        $childStart = [DateTimeOffset]::Parse($_.child.start_time_utc,[Globalization.CultureInfo]::InvariantCulture).UtcDateTime
        @($_.observed_tree | Where-Object { [DateTimeOffset]::Parse($_.start_time_utc,[Globalization.CultureInfo]::InvariantCulture).UtcDateTime -lt $childStart })
    })
    $unboundChildren = @($observedChildren | Where-Object stage -ne 'grandchild' | Where-Object {
        $childIdentity = $_.owner
        @($stageReceipts | Where-Object { $_.child.pid -eq $childIdentity.pid -and $_.child.start_time_utc -eq $childIdentity.start_time_utc -and $_.Contains('exit_code') }).Count -ne 1
    })
    # The 48 below is derived the same way as the counters above, not authored. The shared
    # lifecycle writes exactly one build.receipt.json or run.receipt.json per stage invocation
    # that gets past its budget check, so the expected number equals the derived build and run
    # child counts: 17 + 31 = 48. No invocation in this case set returns before writing its
    # receipt, because the only case with a total deadline is deadline-total, whose build stage
    # starts with the full 4 second total budget and whose run stage still has a positive
    # remainder after a 300 ms build. Copied historical run-1.receipt.json files in the legacy
    # cases carry a different name and are excluded by the name filter above.
    # Every spawn in this run must be performed by a real shell executable. If shell
    # resolution regresses to the image of the current process, then on a machine where the
    # shell is installed as a runtime tool the runtime host lands here instead, children are
    # started as the runtime with shell arguments, and every stage dies separately with a
    # message about the stage while the real cause stays hidden. This collects the value
    # actually used for each spawn at all three layers, so a regression is named once and
    # deterministically: the entry spawns performed by this harness, the stage spawns
    # performed by the shared module, and the shell each child resolved for its own
    # descendants. It is a value-in-use check, not a check of the resolver in isolation.
    # Mutual check, by process number and not by identity: an unreadable start time is a
    # legitimate outcome for a process that already left, so comparing identities would invent
    # a disagreement where none exists. It applies only to children this checker does not kill,
    # because a doomed child may honestly die before writing about itself and is therefore
    # counted by its parent alone. A stage child the stage reaped with an exit code, and the
    # verifier, both run to completion, so for them the two independent sides must agree
    # exactly: a parent record missing on one side or a self report missing on the other both
    # surface here instead of drifting quietly.
    # Scoped to one case directory at a time. Collected across the whole run, a process number
    # reused between cases could let one case's present self report cover another case's missing
    # one, and this check would then stay silent: a false agreement, which is the mirror of the
    # false disagreement that comparing identities would have produced. Number reuse is real on
    # this platform, as the tree-walk finding showed with eleven identities in a two-process
    # tree, seven of them older than their own parent. The records already live per case, so
    # narrowing the scope costs nothing and changes no expected number: the count of spawns is
    # the same, only the area of comparison is smaller.
    # The child guard below is load-bearing, though not for the reason it appears: under strict
    # mode both an absent key and a dereference of a null value throw, so the read of the
    # number must be reached only for a receipt that actually carries a child. Measured on this
    # platform: a missing key on a hashtable from the shared reader throws, and so does reading
    # a field of a present-but-null child.
    $mutualGaps = @()
    foreach ($caseDir in @(Get-ChildItem -LiteralPath $runRoot -Directory)) {
        $caseReceipts = @(Get-ChildItem -LiteralPath $caseDir.FullName -Recurse -File -Filter '*.receipt.json' | Where-Object Name -in @('build.receipt.json','run.receipt.json') | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
        $caseReaped = @($caseReceipts | Where-Object { $_.outcome -in @('CHILD_SUCCESS','CHILD_FAILURE') -and $_.Contains('child') -and $null -ne $_.child } | ForEach-Object { [int]$_.child.pid })
        $caseSelfStage = @(Get-ChildItem -LiteralPath $caseDir.FullName -File -Filter '*-process-*.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value } | Where-Object { $_.stage -in @('build','run') } | ForEach-Object { [int]$_.owner.pid })
        $caseSpawn = @(Get-ChildItem -LiteralPath $caseDir.FullName -File -Filter 'spawn-*.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
        $caseParentStage = @($caseSpawn | Where-Object { $_.role -in @('build','run') } | ForEach-Object { [int]$_.pid })
        $caseSelfVerifier = @(Get-ChildItem -LiteralPath $caseDir.FullName -File -Filter 'verifier-process.json' | ForEach-Object { [int](Read-LauncherFile $_.FullName -Json).value.owner.pid })
        $caseParentVerifier = @($caseSpawn | Where-Object role -eq 'verifier' | ForEach-Object { [int]$_.pid })
        $mutualGaps += @($caseReaped | Where-Object { $_ -notin $caseSelfStage } | ForEach-Object { @{ case = $caseDir.Name; layer = 'stage'; missing = 'self_report'; pid = $_ } })
        $mutualGaps += @($caseSelfStage | Where-Object { $_ -notin $caseParentStage } | ForEach-Object { @{ case = $caseDir.Name; layer = 'stage'; missing = 'parent_record'; pid = $_ } })
        $mutualGaps += @($caseSelfVerifier | Where-Object { $_ -notin $caseParentVerifier } | ForEach-Object { @{ case = $caseDir.Name; layer = 'verifier'; missing = 'parent_record'; pid = $_ } })
        $mutualGaps += @($caseParentVerifier | Where-Object { $_ -notin $caseSelfVerifier } | ForEach-Object { @{ case = $caseDir.Name; layer = 'verifier'; missing = 'self_report'; pid = $_ } })
    }
    $mutualGaps = @($mutualGaps)
    # Coverage is recorded rather than assumed, so nobody has to take the check's reach on
    # trust: how many stage receipts are genuinely compared by both independent sides, and how
    # many are excluded because the stage never reaped the child and it is counted by its
    # parent alone.
    $mutualCoverage = @{ stage_receipts = $stageReceipts.Count
        compared_by_both_sides = @($stageReceipts | Where-Object { $_.outcome -in @('CHILD_SUCCESS','CHILD_FAILURE') -and $_.Contains('child') -and $null -ne $_.child }).Count }
    $mutualCoverage.not_reaped_counted_by_parent_only = $mutualCoverage.stage_receipts - $mutualCoverage.compared_by_both_sides
    # The distinguishing power of the new basis of counting is computed here, from the data of this same
    # run, and is not taken from an observation by hand: the same run is counted from the records
    # of the parent and separately from the self-records of the children, and it is counted separately how many spawns
    # the former count would have lost in exactly the conditions for which the basis was changed:
    # when a child doomed to be stopped does not have time to write about itself.
    $basisRows = @()
    # A parse error must not silently turn the evidence into an empty file, so its
    # text is kept inside the evidence file and is not lost.
    $basisError = $null
    try {
        foreach ($caseDir in @(Get-ChildItem -LiteralPath $runRoot -Directory)) {
            # The stage receipts of this case: they show whom the stage reaped by exit
            # code and whom it only found by walking the tree and stopped.
            $basisReceipts = @(Get-ChildItem -LiteralPath $caseDir.FullName -Recurse -File -Filter '*.receipt.json' | Where-Object Name -in @('build.receipt.json','run.receipt.json') | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })
            # The numbers of the processes reaped by exit code: only such children are not doomed by design.
            $basisReaped = @($basisReceipts | Where-Object { $_.outcome -in @('CHILD_SUCCESS','CHILD_FAILURE') -and $_.Contains('child') -and $null -ne $_.child } | ForEach-Object { [int]$_.child.pid })
            # A stage's own child that the stage did not reap by exit code is also
            # doomed: the deadline stop closes it. Without this line only the grandchildren would be counted
            # as doomed, and the number would diverge from the scope of the reconciliation in the same
            # result, where such children are already counted as visible only to the parent.
            $basisNotReapedOwn = @($basisReceipts | Where-Object { $_.outcome -notin @('CHILD_SUCCESS','CHILD_FAILURE') -and $_.Contains('child') -and $null -ne $_.child } | ForEach-Object { [int]$_.child.pid })
            # The numbers of the descendants found by walking the tree: they are closed by the stop, not by an exit.
            $basisStopped = @()
            foreach ($basisReceipt in @($basisReceipts | Where-Object { $_.Contains('observed_tree') })) {
                # The stage's own child is excluded, otherwise it would look like its own descendant.
                $basisOwnPid = if ($basisReceipt.Contains('child') -and $null -ne $basisReceipt.child) { [int]$basisReceipt.child.pid } else { -1 }
                # The other identities of the tree are descendants that the stage must stop.
                $basisStopped += @(@($basisReceipt.observed_tree) | ForEach-Object { [int]$_.pid } | Where-Object { $_ -ne $basisOwnPid })
            }
            # The numbers that had to be finished off by a separate emergency cleanup of this check:
            # they too exist only in order to be stopped.
            $basisEmergency = @(Get-ChildItem -LiteralPath $caseDir.FullName -File -Filter '*emergency-cleanup.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value } | Where-Object { $_.Contains('identity') -and $null -ne $_.identity } | ForEach-Object { [int]$_.identity.pid })
            # The self-records of this case by process number: first the stages, then the checker.
            $basisSelf = @(Get-ChildItem -LiteralPath $caseDir.FullName -File -Filter '*-process-*.json' | ForEach-Object { [int](Read-LauncherFile $_.FullName -Json).value.owner.pid })
            $basisSelf += @(Get-ChildItem -LiteralPath $caseDir.FullName -File -Filter 'verifier-process.json' | ForEach-Object { [int](Read-LauncherFile $_.FullName -Json).value.owner.pid })
            # Each record of the parent gives one line: who was spawned, whether it has a self-record
            # and whether this child is doomed to be stopped.
            foreach ($basisSpawn in @(Get-ChildItem -LiteralPath $caseDir.FullName -File -Filter 'spawn-*.json' | ForEach-Object { (Read-LauncherFile $_.FullName -Json).value })) {
                # The process number is the only key on which both sides meet.
                $basisPid = [int]$basisSpawn.pid
                $basisRows += @{ case = $caseDir.Name; role = [string]$basisSpawn.role; pid = $basisPid
                    self_report_present = ($basisPid -in $basisSelf)
                    stopped_not_reaped = (($basisPid -notin $basisReaped) -and (($basisPid -in $basisNotReapedOwn) -or ($basisPid -in $basisStopped) -or ($basisPid -in $basisEmergency))) }
            }
        }
    } catch { $basisError = $_.Exception.ToString() }
    # Summary by role: the new basis, the former basis, and the former basis in the conditions
    # of a lost race. Three numbers instead of one are exactly the distinguishing power.
    $basisByRole = [ordered]@{}
    foreach ($basisRole in @('entry','build','run','verifier','grandchild')) {
        # The lines of one role; all the numbers below are computed only from them.
        $basisRoleRows = @($basisRows | Where-Object { $_.role -eq $basisRole })
        # The former count survives only where there is a self-record and the child is not doomed.
        $basisSurvives = @($basisRoleRows | Where-Object { $_.self_report_present -and -not $_.stopped_not_reaped }).Count
        # For the inputs the former count was this check's own memory, not the self-record
        # of a child, so for them the opposite number is taken from memory and nothing is lost.
        $basisOldCount = if ($basisRole -eq 'entry') { $script:entries } else { $basisSurvives }
        $basisByRole[$basisRole] = @{ parent_records = $basisRoleRows.Count
            self_reports_matched_by_number = @($basisRoleRows | Where-Object { $_.self_report_present }).Count
            stopped_not_reaped = @($basisRoleRows | Where-Object { $_.stopped_not_reaped }).Count
            old_basis_source = if ($basisRole -eq 'entry') { 'harness_memory_counter_not_child_self_report' } else { 'child_self_report_file' }
            old_basis_if_no_stopped_child_won_its_race = $basisOldCount
            lost_by_old_basis_in_that_case = $basisRoleRows.Count - $basisOldCount }
    }
    $spawnFiles = @()
    $spawnFiles += @($script:processes | ForEach-Object { @{ layer = 'entry'; file = [string]$_.command.file } })
    $spawnFiles += @($stageReceipts | Where-Object { $null -ne $_.command } | ForEach-Object { @{ layer = "stage-$($_.stage)"; file = [string]$_.command.file } })
    $spawnFiles += @($observedChildren | Where-Object { $_.Contains('shell') } | ForEach-Object { @{ layer = "child-$($_.stage)"; file = [string]$_.shell } })
    $nonShellSpawns = @($spawnFiles | Where-Object { [IO.Path]::GetFileName($_.file) -notin @('pwsh.exe','powershell.exe') })
    $receiptComplete = $script:processes.Count -eq $script:entries -and $stageReceipts.Count -eq 48 -and $unboundChildren.Count -eq 0 -and
        @($verifiers | Where-Object { -not $_.Contains('exit_code') -or -not $_.owner.Contains('start_time_utc') }).Count -eq 0
    $budgetAccepted = $countMismatch.Count -eq 0 -and $outerTimeouts.Count -eq 0 -and $watch.Elapsed.TotalSeconds -le 600 -and $receiptComplete -and $aliasedTreeIdentities.Count -eq 0 -and $nonShellSpawns.Count -eq 0 -and $mutualGaps.Count -eq 0 -and $counts.entrypoints -eq $script:entries
    $passed = $passed -and $budgetAccepted
    $result = @{ schema = 'q03-acceptance/v1'; cases = @($script:cases.ToArray()); required_count = 74; observed_count = $script:cases.Count
        passed = $passed; required_case_identity = $requiredCaseRead.identity; missing = $missing; extra = $extra; duplicates = $duplicates
        entry_process_count = $script:entries; entries = @($script:processes.ToArray()); child_processes = $observedChildren; verifier_processes = $verifiers
        actual_counts = $counts; expected_counts = $expectedCounts; count_mismatch = $countMismatch; outer_timeouts = $outerTimeouts
        terminal_receipts_complete = $receiptComplete; unbound_children = $unboundChildren; budget_accepted = $budgetAccepted
        aliased_tree_identities = $aliasedTreeIdentities
        spawn_shell_checked = $spawnFiles.Count; non_shell_spawns = $nonShellSpawns; resolved_shell_host = $shell
        spawn_records = $spawnRecords; self_reports = $selfReports; mutual_gaps = $mutualGaps
        mutual_coverage = $mutualCoverage; mutual_scope = 'per_case_directory_by_process_number'
        start_time_not_read = @($spawnRecords | Where-Object { $_.start_time_read -ne 'READ' })
        physical_process_total = $counts.total; self_reported_process_total = 1 + $script:entries + $observedChildren.Count + $verifiers.Count
        elapsed_seconds = $watch.Elapsed.TotalSeconds
        owner = $self; model_calls = 'NONE_BY_EXECUTED_ENTRY_SOURCE'; native_scientific_acceptance = 'UNRUN' }
    Write-LauncherJson (Join-Path $runRoot 'qa-result.json') $result
    # A separate durable reconciliation record so a refusal can name the wrong category itself
    # instead of leaving a reader to diff two counter maps by hand inside the big result file.
    Write-LauncherJson (Join-Path $runRoot 'count-reconciliation.json') @{ schema = 'q03-count-reconciliation/v1'
        expected = $expectedCounts; actual = $counts
        diverged = @($countMismatch | Sort-Object | ForEach-Object { @{ key = $_; expected = $expectedCounts[$_]; actual = $counts[$_] } })
        stage_receipts = @{ expected = 48; actual = $stageReceipts.Count }
        aliased_tree_identities = $aliasedTreeIdentities.Count
        spawn_shell = @{ checked = $spawnFiles.Count; non_shell = $nonShellSpawns.Count; resolved = $shell }
        counting_basis = 'parent_spawn_record_by_process_number'
        self_reports = $selfReports; mutual_gaps = $mutualGaps.Count
        mutual_coverage = $mutualCoverage; mutual_scope = 'per_case_directory_by_process_number'
        start_time_not_read = @($spawnRecords | Where-Object { $_.start_time_read -ne 'READ' }).Count
        cases = @{ required = 74; observed = $script:cases.Count }
        entries = @{ started = $script:entries; receipted = $script:processes.Count } }
    # The proof of the distinguishing power of the new count lies in a separate file in the root
    # of the run, because inside the large shared result it is easy to miss, and it is
    # exactly what answers the question why the basis was changed.
    Write-LauncherJson (Join-Path $runRoot 'counting-basis-discrimination.json') @{ schema = 'q03-counting-basis-discrimination/v1'
        question = 'сколько порождений теряет прежний счёт по самозаписи там, где новый счёт по записи родителя их сохраняет'
        new_basis = 'parent_spawn_record_by_process_number'; old_basis = 'child_self_report_file'
        classification_rule = 'обречённым считается номер, который стадия не пожала кодом выхода: это её собственный ребёнок с исходом по сроку, либо потомок, найденный обходом дерева, либо процесс, добитый отдельной аварийной уборкой этой проверки'
        cross_check = 'число обречённых должно сходиться с охватом сверки в том же результате: обречённых детей стадий столько же, сколько расписок, считаемых только родителем, и к ним добавляются все внуки'
        by_role = $basisByRole; rows = @($basisRows)
        mutual_scope = 'per_case_directory_by_process_number'
        mutual_excludes = 'обречённые дети: такой ребёнок может честно умереть раньше, чем напишет о себе, поэтому его считает только родитель'
        residual_risk = 'ключ по номеру процесса впускает обратную ошибку: переиспользованный системой номер дал бы ложное совпадение, когда присутствующая самозапись одного случая прикрывает пропавшую самозапись другого; поэтому сравнение сужено до одного каталога случая'
        start_time_not_read = @($spawnRecords | Where-Object { $_.start_time_read -ne 'READ' }).Count
        verdict_influence = 'это доказательство, а не условие вердикта: пропавшие записи родителя уже краснеют через счётчики категорий и через сверку двух сторон'
        computation_error = $basisError }
    # The refusal reasons are assembled from the same values the gate itself used, so the
    # printed explanation can never disagree with the verdict it explains.
    $failedCases = @($script:cases | Where-Object { -not $_.passed } | ForEach-Object id)
    $reasons = @()
    if ($script:cases.Count -ne 74) { $reasons += "case count $($script:cases.Count) of 74" }
    if ($missing.Count -gt 0) { $reasons += "missing cases: $($missing -join ',')" }
    if ($extra.Count -gt 0) { $reasons += "extra cases: $($extra -join ',')" }
    if ($duplicates.Count -gt 0) { $reasons += "duplicate cases: $(@($duplicates | ForEach-Object Name) -join ',')" }
    if ($failedCases.Count -gt 0) { $reasons += "failed cases: $($failedCases -join ',')" }
    if ($countMismatch.Count -gt 0) { $reasons += 'process counters: ' + (@($countMismatch | Sort-Object | ForEach-Object { "$_ expected $($expectedCounts[$_]) observed $($counts[$_])" }) -join '; ') }
    if ($outerTimeouts.Count -gt 0) { $reasons += "outer timeouts: $($outerTimeouts.Count)" }
    if ($aliasedTreeIdentities.Count -gt 0) { $reasons += "observed tree identities older than their own stage child: $($aliasedTreeIdentities.Count)" }
    if ($nonShellSpawns.Count -gt 0) { $reasons += 'spawns not performed by a shell: ' + (@($nonShellSpawns | Group-Object { "$($_.layer)=$([IO.Path]::GetFileName($_.file))" } | ForEach-Object { "$($_.Name) x$($_.Count)" }) -join '; ') }
    if ($mutualGaps.Count -gt 0) { $reasons += 'parent record and self report disagree for non-doomed children: ' + (@($mutualGaps | Group-Object { "$($_.layer) missing $($_.missing)" } | ForEach-Object { "$($_.Name) x$($_.Count)" }) -join '; ') }
    if ($counts.entrypoints -ne $script:entries) { $reasons += "entry spawn records $($counts.entrypoints) against $($script:entries) counted in memory" }
    if (-not $receiptComplete) { $reasons += "receipts incomplete: entries $($script:processes.Count) of $($script:entries), stage receipts $($stageReceipts.Count) of 48, unbound children $($unboundChildren.Count)" }
    if ($watch.Elapsed.TotalSeconds -gt 600) { $reasons += "elapsed $([int]$watch.Elapsed.TotalSeconds) over the 600 second cap" }
    # The verdict and the exit code are printed first; the numbers only explain them.
    Write-Host "Q03 verdict=$(if ($passed) { 'PASS' } else { 'REFUSED' }) exit=$(if ($passed) { 0 } else { 1 }) reason=$(if ($reasons.Count -gt 0) { $reasons -join ' | ' } else { 'none' })"
    Write-Host "Q03 cases=$($script:cases.Count)/74 passed=$passed processes=$($result.physical_process_total)"
    # Observed-over-expected for every counter category, so a divergence is visible without the files.
    Write-Host ('Q03 counters observed/expected ' + (@($counts.Keys | Sort-Object | ForEach-Object { "${_}=$($counts[$_])/$($expectedCounts[$_])" }) -join ' '))
    Write-Host "Q03 diverged keys=$(if ($countMismatch.Count -gt 0) { @($countMismatch | Sort-Object) -join ',' } else { 'none' })"
    # The resolved shell and the spawn check are printed so a wrong host is visible at once.
    Write-Host "Q03 shell=$shell spawns_checked=$($spawnFiles.Count) non_shell_spawns=$($nonShellSpawns.Count) aliased_tree=$($aliasedTreeIdentities.Count)"
    # The counting basis, the second independent side, and their agreement, all visible at once.
    # The difference between the two bases for each role is printed at once: the new basis on the left, the former
    # one in the conditions of a lost race on the right. The difference is visible without opening any files.
    Write-Host ('Q03 discrimination new/old_if_race_lost ' + (@($basisByRole.Keys | ForEach-Object { "${_}=$($basisByRole[$_].parent_records)/$($basisByRole[$_].old_basis_if_no_stopped_child_won_its_race)" }) -join ' ') + " stopped_not_reaped=$(@($basisRows | Where-Object { $_.stopped_not_reaped }).Count) proof=counting-basis-discrimination.json error=$(if ($null -ne $basisError) { 'yes' } else { 'none' })")
    Write-Host "Q03 basis=parent_spawn_record scope=per_case mutual_gaps=$($mutualGaps.Count) compared_both_sides=$($mutualCoverage.compared_by_both_sides)/$($mutualCoverage.stage_receipts) parent_only=$($mutualCoverage.not_reaped_counted_by_parent_only) start_time_not_read=$(@($spawnRecords | Where-Object { $_.start_time_read -ne 'READ' }).Count) self_reports build=$($selfReports.build) run=$($selfReports.run) grandchild=$($selfReports.grandchild) verifier=$($selfReports.verifier)"
}
if ($passed) { exit 0 } else { exit 1 }
