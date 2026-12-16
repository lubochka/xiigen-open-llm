$ErrorActionPreference='Stop'
$run=$PSScriptRoot
if(Test-Path -LiteralPath "$run/command-receipts.json"){throw 'Existing receipt; use a new attempt folder, never overwrite.'}
$launchTimer=[System.Diagnostics.Stopwatch]::StartNew()
$pre=@(Get-CimInstance Win32_Process|Where-Object{$_.Name -match '^(dotnet|python|XIIGen|llm_mvp|Llm)'}|Select-Object ProcessId,ParentProcessId,Name,CommandLine)
@{utc=(Get-Date).ToUniversalTime().ToString('o');matchingProcesses=$pre;action='Only isolated memory experiment; no process stopped.'}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/process-preflight.json" -Encoding utf8
$freeze=@('preregistration.md','train.json','eval-inputs.json','panel-gold.json','prepare-inputs.ps1','harness/Program.cs','harness/P125Harness.csproj','score.cjs','run.ps1')|ForEach-Object{@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $run $_) -Algorithm SHA256).Hash.ToLowerInvariant()}}
@{utc=(Get-Date).ToUniversalTime().ToString('o');head=(& git -C C:/Projects/llm_mvp_core rev-parse HEAD);sdk=(& dotnet --version);node=(& node --version);files=$freeze}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/frozen-before-run.json" -Encoding utf8
$receipts=[System.Collections.Generic.List[object]]::new()
$timer=[System.Diagnostics.Stopwatch]::StartNew()
& dotnet build "$run/harness/P125Harness.csproj" -c Release --nologo *> "$run/build.log"
$buildExit=$LASTEXITCODE;$timer.Stop()
$receipts.Add(@{command="dotnet build `"$run/harness/P125Harness.csproj`" -c Release --nologo";exitCode=$buildExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='build.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})
$runExit=$null
if($buildExit -eq 0){
 $dll="$run/harness/bin/Release/net9.0/P125Harness.dll"
 $timer.Restart()
 $child=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @("`"$dll`"","`"$run`"") -WindowStyle Hidden -PassThru -RedirectStandardOutput "$run/run.log" -RedirectStandardError "$run/stderr.log"
 $samples=[System.Collections.Generic.List[object]]::new();$observed=[System.Collections.Generic.HashSet[int]]::new();[void]$observed.Add($child.Id)
 do{
  $all=@(Get-CimInstance Win32_Process|Select-Object ProcessId,ParentProcessId,Name)
  $changed=$true
  while($changed){$changed=$false;foreach($p in $all){if($observed.Contains([int]$p.ParentProcessId)-and -not $observed.Contains([int]$p.ProcessId)){[void]$observed.Add([int]$p.ProcessId);$changed=$true}}}
  $measurements=@(foreach($pidValue in $observed){$p=Get-Process -Id $pidValue -ErrorAction SilentlyContinue;if($null -ne $p){@{pid=$pidValue;name=$p.ProcessName;workingSetBytes=$p.WorkingSet64;peakWorkingSetBytes=$p.PeakWorkingSet64}}})
  $samples.Add(@{utc=(Get-Date).ToUniversalTime().ToString('o');processes=$measurements;workingSetSumBytes=($measurements|Measure-Object -Property workingSetBytes -Sum).Sum})
  $child.Refresh()
  if(-not $child.HasExited){Start-Sleep -Milliseconds 50}
 }while(-not $child.HasExited)
 $child.WaitForExit();$runExit=$child.ExitCode;$timer.Stop()
 @{rootPid=$child.Id;observedProcessIds=@($observed);samples=$samples;scope='Harness and descendants observed through parent-PID sampling; short-lived children between samples can be missed. Sampler/build/whole-PC memory not included.'}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$run/process-group-memory.json" -Encoding utf8
 $receipts.Add(@{command="dotnet `"$dll`" `"$run`"";exitCode=$runExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='run.log';stderr='stderr.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})
}
if($runExit -eq 0){
 $timer.Restart();& node "$run/score.cjs" *> "$run/scoring.log";$scoreExit=$LASTEXITCODE;$timer.Stop()
 $receipts.Add(@{command="node `"$run/score.cjs`"";exitCode=$scoreExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='scoring.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})
}
$launchTimer.Stop()
$receipts|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/command-receipts.json" -Encoding utf8
@{totalLauncherMs=$launchTimer.Elapsed.TotalMilliseconds;scope='Preflight, freeze, focused build, native process launch/wait/sampling, separate scorer. Author preparation and machine-wide cost not measured.'}|ConvertTo-Json|Set-Content -LiteralPath "$run/launcher-cost.json" -Encoding utf8
$receipts|Select-Object exitCode,elapsedMs,output|Format-Table -AutoSize
if($buildExit -ne 0){exit $buildExit}
if($runExit -ne 0){exit $runExit}
exit $scoreExit
