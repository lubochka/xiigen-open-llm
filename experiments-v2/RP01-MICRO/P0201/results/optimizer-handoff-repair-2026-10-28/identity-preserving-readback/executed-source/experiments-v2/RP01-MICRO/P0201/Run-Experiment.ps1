# The only entry of the corrected P02. The old attempt-0001 is not used for writing.
param([switch] $RunHost, [switch] $RecoverIdentity)
if ($RunHost -and $RecoverIdentity) { throw "P0201_SELECT_ONE_MODE" }
$ErrorActionPreference = 'Stop'
$taskRoot = 'C:/Projects/llm_mvp_core'
$taskHost = Join-Path $taskRoot 'experiments-v2/RP01-MICRO/P0201'
$taskTrainingResult = Join-Path $taskHost 'results/optimizer-handoff-repair-2026-10-28'
$taskResult = if ($RecoverIdentity) { Join-Path $taskTrainingResult 'identity-preserving-readback' } else { $taskTrainingResult }
$taskCommand = 'pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0201/Run-Experiment.ps1'
if ($RecoverIdentity) { $taskCommand += ' -RecoverIdentity' } elseif ($RunHost) { $taskCommand += ' -RunHost' }
$taskWatch = [Diagnostics.Stopwatch]::StartNew()
$taskUtf8 = [Text.UTF8Encoding]::new($false)

# A refusal before any writer: a repeat will not erase the receipt, the log or the sources of the run.
if ((Test-Path -LiteralPath "$taskResult/runtime.claim") -or (Test-Path -LiteralPath "$taskResult/status.json")) {
    Write-Error 'P0201_EXISTING_RESULT_REQUIRES_EXPLICIT_STAGE_CONTINUATION'
    exit 3
}
[IO.Directory]::CreateDirectory($taskResult) | Out-Null
try { $taskLease = [IO.File]::Open("$taskResult/runner.lock", 'OpenOrCreate', 'ReadWrite', 'None') }
catch { Write-Error "P0201_RUNNER_BUSY: $_"; exit 3 }

function Write-TaskJson([string] $taskPath, $taskValue) {
    [IO.File]::WriteAllText($taskPath, (($taskValue | ConvertTo-Json -Depth 12) + [Environment]::NewLine), $taskUtf8)
}

function Invoke-TaskProcess([string[]] $taskArguments, [string] $taskLogName, [int] $taskTimeout) {
    $taskInfo = [Diagnostics.ProcessStartInfo]::new('dotnet')
    $taskInfo.WorkingDirectory = $taskHost
    $taskInfo.UseShellExecute = $false
    $taskInfo.CreateNoWindow = $true
    $taskInfo.RedirectStandardOutput = $true
    $taskInfo.RedirectStandardError = $true
    $taskInfo.StandardOutputEncoding = $taskUtf8
    $taskInfo.StandardErrorEncoding = $taskUtf8
    foreach ($taskArgument in $taskArguments) { $taskInfo.ArgumentList.Add($taskArgument) }
    $taskProcess = [Diagnostics.Process]::new()
    $taskProcess.StartInfo = $taskInfo
    $taskStarted = [DateTimeOffset]::UtcNow
    if (-not $taskProcess.Start()) { throw 'P0201_PROCESS_NOT_STARTED' }
    $taskOut = $taskProcess.StandardOutput.ReadToEndAsync()
    $taskErr = $taskProcess.StandardError.ReadToEndAsync()
    Write-TaskJson "$taskResult/$taskLogName-process.json" @{ pid=$taskProcess.Id; started_utc=$taskStarted; arguments=$taskArguments; timeout_seconds=$taskTimeout }
    Write-Host "P0201 $taskLogName pid=$($taskProcess.Id), deadline=$($taskTimeout)s"
    $taskTimedOut = -not $taskProcess.WaitForExit($taskTimeout * 1000)
    if ($taskTimedOut) { $taskProcess.Kill($true); $taskProcess.WaitForExit() }
    $taskStdout = $taskOut.GetAwaiter().GetResult()
    $taskStderr = $taskErr.GetAwaiter().GetResult()
    [IO.File]::WriteAllText("$taskResult/$taskLogName.log", $taskStdout, $taskUtf8)
    [IO.File]::WriteAllText("$taskResult/$taskLogName.stderr.log", $taskStderr, $taskUtf8)
    $taskCode = if ($taskTimedOut) { 124 } else { $taskProcess.ExitCode }
    Write-TaskJson "$taskResult/$taskLogName-exit.json" @{ exit_code=$taskCode; timed_out=$taskTimedOut; started_utc=$taskStarted; finished_utc=[DateTimeOffset]::UtcNow }
    Write-Host $taskStdout
    if ($taskStderr) { Write-Host $taskStderr }
    Write-Host "P0201 $taskLogName exit=$taskCode"
    $taskProcess.Dispose()
    return $taskCode
}

try {
    # A failed compilation may be repaired before any model call; its log remains.
    $taskBuildNumber = 1
    while (Test-Path -LiteralPath "$taskResult/build-$taskBuildNumber-exit.json") { $taskBuildNumber++ }
    $taskSourceRoot = "$taskResult/executed-source"
    [IO.Directory]::CreateDirectory($taskSourceRoot) | Out-Null
    $taskFiles = @([IO.Directory]::GetFiles($taskHost, '*.cs', 'TopDirectoryOnly'))
    $taskFiles += [IO.Directory]::GetFiles("$taskHost/src", '*.cs', 'AllDirectories')
    $taskFiles += [IO.Directory]::GetFiles($taskHost, '*.props', 'TopDirectoryOnly')
    $taskFiles += [IO.Directory]::GetFiles($taskHost, '*.csproj', 'TopDirectoryOnly')
    $taskFiles += [IO.Directory]::GetFiles("$taskHost/Libs", '*.csproj', 'AllDirectories')
    $taskFiles += "$taskHost/Run-Experiment.ps1"
    $taskFiles += "$taskHost/src/byte-identity-tokenizer.json"
    $taskFiles += @('11.DPO/DpoTrainer.cs','11.DPO/DpoStepVectorTiming.cs','04.TrainingLoop/Trainer.cs',
        '04.TrainingLoop/Optimizers/AdamW.cs','04.TrainingLoop/Optimizers/AdamWPortableState.cs','03.TransformerModel/LlmModel.cs',
        '14.ContinuousLearning/Training/RepositoryOwnedDpoRandomStateFile.cs','10.LoRA/LoraAdapterRandomSeeds.cs') |
        ForEach-Object { Join-Path $taskRoot $_ }
    $taskFiles += @('generation.json','data.source.jsonl','S0.rng.json','bundle.json') |
        ForEach-Object { Join-Path "$taskRoot/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1" $_ }
    $taskSourceRecords = @()
    foreach ($taskFile in ($taskFiles | Sort-Object -Unique)) {
        $taskFull = [IO.Path]::GetFullPath($taskFile)
        $taskRelative = [IO.Path]::GetRelativePath($taskRoot, $taskFull)
        $taskCopy = Join-Path $taskSourceRoot $taskRelative
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($taskCopy)) | Out-Null
        [IO.File]::Copy($taskFull, $taskCopy, $true)
        $taskSourceRecords += @{ path=$taskFull; snapshot=$taskCopy; sha256=(Get-FileHash -LiteralPath $taskFull -Algorithm SHA256).Hash.ToLowerInvariant() }
    }
    Write-TaskJson "$taskResult/source-manifest.json" @{ files=$taskSourceRecords; command=$taskCommand; source_scope='host plus directly exercised native algorithms; compiled DLL identities recorded separately' }
    $taskBuildCode = Invoke-TaskProcess @('build', "$taskHost/Experiment.csproj", '-c', 'Release', '--nologo', '-v', 'minimal') "build-$taskBuildNumber" 600
    if ($taskBuildCode -ne 0) { exit $taskBuildCode }
    if (-not ($RunHost -or $RecoverIdentity)) { Write-Host 'Build only: no model calls.'; exit 0 }
    $taskDll = "$taskHost/bin/Release/net9.0/P0201Experiment.dll"
    $taskAssemblies = @([IO.Directory]::GetFiles([IO.Path]::GetDirectoryName($taskDll), '*.dll')) |
        ForEach-Object { @{ path=$_; sha256=(Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash.ToLowerInvariant() } }
    Write-TaskJson "$taskResult/assembly-manifest.json" @{ files=$taskAssemblies; utc=[DateTimeOffset]::UtcNow }
    $taskRuntimeLimit = if ($RecoverIdentity) { 120 } else { [Math]::Min(1200, [Math]::Floor(1800 - $taskWatch.Elapsed.TotalSeconds)) }
    if ($taskRuntimeLimit -le 0) { throw 'P0201_TOTAL_DEADLINE_BEFORE_RUNTIME' }
    $taskRuntimeArguments = @($taskDll)
    $taskRunName = 'run'
    if ($RecoverIdentity) { $taskRuntimeArguments += '--identity-readback'; $taskRunName = 'recovery' }
    $taskRunCode = Invoke-TaskProcess $taskRuntimeArguments $taskRunName $taskRuntimeLimit
    Write-TaskJson "$taskResult/entry-exit.json" @{ exit_code=$taskRunCode; build_exit=$taskBuildCode; total_elapsed_ms=$taskWatch.Elapsed.TotalMilliseconds; utc=[DateTimeOffset]::UtcNow }
    exit $taskRunCode
}
finally { $taskLease.Dispose() }
