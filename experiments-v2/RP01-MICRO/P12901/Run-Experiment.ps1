# The only PRIMARY of Q129. The number does not increase automatically: a repeated
# call after a model effect cannot silently pay for a new Train.
param([switch]$ResumePreModel)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/ProcessTools.ps1"
$node = $PSScriptRoot
$repo = 'C:/Projects/llm_mvp_core'
$root = "$node/results-01"
$claim = "$node/primary.claim.json"
$overall = 9
$stage = 'PRE_MODEL'
$total = [Diagnostics.Stopwatch]::StartNew()
$producer = $null
$child = $null
$verify = $null
if (-not $ResumePreModel) {
    if (Test-Path -LiteralPath $root) { throw 'PRIMARY_RESULT_ALREADY_EXISTS; inspect saved stage, do not retrain' }
    $stream = [IO.File]::Open($claim,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    $payload = [Text.Encoding]::UTF8.GetBytes((@{ owner='/root/experiment_129'; pid=$PID; utc=[DateTimeOffset]::UtcNow;
        attempt='results-01'; phase='EXPERIMENT_EXECUTION_SEQUENTIAL'; requested_model='gpt-6-astra'; requested_reasoning_effort='xhigh' } | ConvertTo-Json))
    $stream.Write($payload); $stream.Dispose()
    [IO.Directory]::CreateDirectory($root) | Out-Null
} else {
    # Only the repair of a compiler failure in THIS attempt before the model is launched is permitted.
    $prior = Get-Content -LiteralPath "$root/terminal-shell.json" -Raw | ConvertFrom-Json
    if ($prior.stage -ne 'BUILD_FAILED' -or (Test-Path -LiteralPath "$root/process-producer.started.json") -or
        (Test-Path -LiteralPath "$root/events.ndjson")) { throw 'RESUME_PRE_MODEL_NOT_PROVEN' }
}
function Stage([string]$Value) {
    $script:stage = $Value
    Save-Json "$root/stage.json" ([ordered]@{ stage=$Value; utc=[DateTimeOffset]::UtcNow; pid=$PID; owner='/root/experiment_129' })
    Write-Output $Value
}
try {
    Stage 'BUILD_ISSUED'
    $buildNumber = @(Get-ChildItem -LiteralPath $root -Filter 'process-build-*.json' | Where-Object Name -NotLike '*.started.json').Count + 1
    $build = Invoke-BoundedProcess (Get-Command dotnet).Source @('build',"$node/P12901.csproj",'-c','Release','-nologo',
        '-p:ImportDirectoryBuildProps=false','-p:ImportDirectoryBuildTargets=false') "build-$buildNumber" $root 600 $repo
    if ($build.exit_code -ne 0) { Stage 'BUILD_FAILED'; throw "BUILD_FAILED:$($build.exit_code)" }
    $dll = "$node/bin/Release/net9.0/P12901Experiment.dll"
    $domain = "$node/bin/Release/net9.0/27.TranslationDomain.dll"
    $sources = @('Program.cs','RuntimeEvidence.cs','SavedEvidence.cs','ExperimentalHeldOutAdmission.cs','P12901.csproj','fixtures.json','oracle.json','prediction.md','Run-Experiment.ps1','ProcessTools.ps1') | ForEach-Object {
        $path = "$node/$_"; [ordered]@{ path=$path; sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
    }
    $nativeSources = @('TranslationMachine.cs','TranslationTrainedUnits.cs','TranslationUnitContracts.cs','TranslationCheckpointContracts.cs','TranslationDirectionAdapters.cs','TranslationRoutingFlow.cs','27.TranslationDomain.csproj') | ForEach-Object {
        $path = "$repo/27.TranslationDomain/$_"; [ordered]@{ path=$path; sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
    }
    Save-Json "$root/build-identity.json" ([ordered]@{ source_head=(& git -C $repo rev-parse HEAD).Trim(); branch=(& git -C $repo rev-parse --abbrev-ref HEAD).Trim();
        passport_pin='f8784df037b59cf878889eef4d0956f5d0c985e7'; configuration='Release'; sdk=(& dotnet --version).Trim(); pwsh=$PSVersionTable.PSVersion.ToString();
        dll=$dll; dll_sha256=(Get-FileHash -LiteralPath $dll).Hash.ToLowerInvariant(); domain=$domain; domain_sha256=(Get-FileHash -LiteralPath $domain).Hash.ToLowerInvariant();
        sources=$sources; native_sources=$nativeSources; build_receipt="process-build-$buildNumber.json" })
    Stage 'RIG_CHECKS'
    $rig = Invoke-BoundedProcess (Get-Command dotnet).Source @($dll,'rigcheck',$root,$node) 'rigcheck' $root 30 $repo
    if ($rig.exit_code -ne 0) { throw 'RIG_CHECK_FAILED' }
    Stage 'PRODUCER_ISSUED'
    $model = [Diagnostics.Stopwatch]::StartNew()
    $producer = Invoke-BoundedProcess (Get-Command dotnet).Source @($dll,'producer',$root,$node) 'producer' $root 180 $repo
    # The final saves are read even when the producer is non-zero: its result
    # is not erased, while the external exit stays non-zero anyway.
    if (Test-Path -LiteralPath "$root/bundle.json") {
        Stage 'CHILD_ISSUED'
        $remaining = [Math]::Floor([Math]::Min(180 - $model.Elapsed.TotalSeconds,900 - $total.Elapsed.TotalSeconds))
        $child = Invoke-BoundedProcess (Get-Command dotnet).Source @($dll,'child',$root,$node) 'child' $root $remaining $repo
    } else {
        $child = @{ exit_code=9; reason='BUNDLE_MISSING'; not_started=$true }
        Save-Json "$root/process-child.json" $child
    }
    Stage 'SAVED_EVIDENCE_VERIFICATION'
    $verify = Invoke-BoundedProcess (Get-Command dotnet).Source @($dll,'verify',$root,$node) 'verify' $root 60 $repo
    $overall = Get-CombinedExit $producer.exit_code $child.exit_code $verify.exit_code
    Stage 'TERMINAL'
} catch {
    [IO.File]::AppendAllText("$root/shell-errors.log", $_.ToString() + "`n", [Text.UTF8Encoding]::new($false))
    Write-Error $_ -ErrorAction Continue
} finally {
    Save-Json "$root/terminal-shell.json" ([ordered]@{ stage=$stage; exit_code=$overall; pid=$PID; utc=[DateTimeOffset]::UtcNow;
        producer_exit=if($producer){$producer.exit_code}else{$null}; child_exit=if($child){$child.exit_code}else{$null};
        verifier_exit=if($verify){$verify.exit_code}else{$null}; elapsed_ms=$total.Elapsed.TotalMilliseconds;
        build_limit_seconds=600; model_program_limit_seconds=180; total_limit_seconds=900; additional_train=0 })
}
exit $overall
