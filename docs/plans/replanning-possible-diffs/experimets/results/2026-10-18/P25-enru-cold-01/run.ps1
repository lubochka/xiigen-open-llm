$ErrorActionPreference='Stop'
$run=$PSScriptRoot
if((Test-Path -LiteralPath "$run/command-receipts.json")-or(Test-Path -LiteralPath "$run/load-started.json")){throw 'Existing attempt; no automatic cold rerun'}
$total=[Diagnostics.Stopwatch]::StartNew()
$pre=@(Get-CimInstance Win32_Process|Where-Object{$_.Name -match '^(dotnet|python|XIIGen|llm_mvp|Llm)'}|Select-Object ProcessId,ParentProcessId,Name,CommandLine)
@{utc=(Get-Date).ToUniversalTime().ToString('o');matchingProcesses=$pre;scope='Read-only name-filter snapshot; no process stopped'}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/process-preflight.json" -Encoding utf8
$files=@('preregistration.md','input-checkpoint.json','eval-inputs.json','panel-gold.json','p125-score-original.cjs','retained-p125-raw.json','retained-p125-state-receipts.json','prepare.ps1','run.ps1','compare.cjs','harness/Program.cs','harness/P25Harness.csproj')|ForEach-Object{@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $run $_) -Algorithm SHA256).Hash.ToLowerInvariant()}}
@{utc=(Get-Date).ToUniversalTime().ToString('o');head=(& git -C C:/Projects/llm_mvp_core rev-parse HEAD);sdk=(& dotnet --version);node=(& node --version);files=$files}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/frozen-before-run.json" -Encoding utf8
$receipts=[Collections.Generic.List[object]]::new();$timer=[Diagnostics.Stopwatch]::StartNew()
& dotnet build "$run/harness/P25Harness.csproj" -c Release --nologo *> "$run/build.log"
$buildExit=$LASTEXITCODE;$timer.Stop();$receipts.Add(@{command="dotnet build `"$run/harness/P25Harness.csproj`" -c Release --nologo";exitCode=$buildExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='build.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})
$runExit=$null;$scoreExit=$null
if($buildExit -eq 0){
 $dll="$run/harness/bin/Release/net9.0/P25Harness.dll";$timer.Restart()
 $child=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @("`"$dll`"","`"$run`"") -WindowStyle Hidden -PassThru -RedirectStandardOutput "$run/run.log" -RedirectStandardError "$run/stderr.log"
 $samples=[Collections.Generic.List[object]]::new();$observed=[Collections.Generic.HashSet[int]]::new();[void]$observed.Add($child.Id)
 do{
  $all=@(Get-CimInstance Win32_Process|Select-Object ProcessId,ParentProcessId,Name);$changed=$true
  while($changed){$changed=$false;foreach($p in $all){if($observed.Contains([int]$p.ParentProcessId)-and -not $observed.Contains([int]$p.ProcessId)){[void]$observed.Add([int]$p.ProcessId);$changed=$true}}}
  $measurements=@(foreach($pidValue in $observed){$p=Get-Process -Id $pidValue -ErrorAction SilentlyContinue;if($null -ne $p){@{pid=$pidValue;name=$p.ProcessName;workingSetBytes=$p.WorkingSet64;peakWorkingSetBytes=$p.PeakWorkingSet64}}})
  $samples.Add(@{utc=(Get-Date).ToUniversalTime().ToString('o');processes=$measurements;workingSetSumBytes=($measurements|Measure-Object -Property workingSetBytes -Sum).Sum});$child.Refresh();if(-not $child.HasExited){Start-Sleep -Milliseconds 50}
 }while(-not $child.HasExited)
 $child.WaitForExit();$runExit=$child.ExitCode;$timer.Stop()
 @{rootPid=$child.Id;observedProcessIds=@($observed);samples=$samples;scope='Cold harness and descendants observed by parent-PID sampling; short-lived children can be missed. Build/sampler/whole-PC memory excluded.'}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$run/process-group-memory.json" -Encoding utf8
 $receipts.Add(@{command="dotnet `"$dll`" `"$run`"";exitCode=$runExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='run.log';stderr='stderr.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})
}
if($runExit -eq 0){$timer.Restart();& node "$run/compare.cjs" *> "$run/comparison.log";$scoreExit=$LASTEXITCODE;$timer.Stop();$receipts.Add(@{command="node `"$run/compare.cjs`"";exitCode=$scoreExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='comparison.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})}
$total.Stop();$receipts|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/command-receipts.json" -Encoding utf8
@{totalLauncherMs=$total.Elapsed.TotalMilliseconds;scope='Preflight/freeze/focused build/native cold process/wait/sampling/comparator; excludes preparation/authoring/model cost'}|ConvertTo-Json|Set-Content -LiteralPath "$run/launcher-cost.json" -Encoding utf8
$receipts|Select-Object exitCode,elapsedMs,output|Format-Table -AutoSize
if($buildExit -ne 0){exit $buildExit};if($runExit -ne 0){exit $runExit};exit $scoreExit
