param([ValidateSet('before','after')][string]$Arm,[string]$TensorDll)
$ErrorActionPreference='Stop'
$run=$PSScriptRoot
if(Test-Path -LiteralPath "$run/$Arm/started.json"){throw 'Existing arm; refuse duplicate training'}
New-Item -ItemType Directory -Path "$run/$Arm" -Force | Out-Null
$dll=if($Arm -eq "before"){"$run/harness/bin/Release/net9.0/EmbeddingSftHarness.dll"}else{"$run/after-runtime/EmbeddingSftHarness.dll"}
$timer=[Diagnostics.Stopwatch]::StartNew()
$child=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @("`"$dll`"","`"$run`"",$Arm,"`"$TensorDll`"") -WindowStyle Hidden -PassThru -RedirectStandardOutput "$run/$Arm/run.log" -RedirectStandardError "$run/$Arm/stderr.log"
$samples=[Collections.Generic.List[object]]::new();$observed=[Collections.Generic.HashSet[int]]::new();[void]$observed.Add($child.Id)
do{
 $all=@(Get-CimInstance Win32_Process|Select-Object ProcessId,ParentProcessId,Name);$changed=$true
 while($changed){$changed=$false;foreach($p in $all){if($observed.Contains([int]$p.ParentProcessId)-and -not $observed.Contains([int]$p.ProcessId)){[void]$observed.Add([int]$p.ProcessId);$changed=$true}}}
 $measurements=@(foreach($pidValue in $observed){$p=Get-Process -Id $pidValue -ErrorAction SilentlyContinue;if($null -ne $p){@{pid=$pidValue;name=$p.ProcessName;workingSetBytes=$p.WorkingSet64;peakWorkingSetBytes=$p.PeakWorkingSet64}}})
 $samples.Add(@{utc=[DateTime]::UtcNow.ToString('O');processes=$measurements;workingSetSumBytes=($measurements|Measure-Object -Property workingSetBytes -Sum).Sum});$child.Refresh();if(-not $child.HasExited){Start-Sleep -Milliseconds 50}
}while(-not $child.HasExited)
$child.WaitForExit();$code=$child.ExitCode;$timer.Stop()
@{rootPid=$child.Id;observedProcessIds=@($observed);samples=$samples;scope='Harness and observed descendants; short-lived children may be missed. Sampler/build/whole-PC excluded.'}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$run/$Arm/process-group-memory.json" -Encoding utf8
@{command="dotnet `"$dll`" `"$run`" $Arm `"$TensorDll`"";exitCode=$code;elapsedMs=$timer.Elapsed.TotalMilliseconds;utcEnd=[DateTime]::UtcNow.ToString('O');stdout='run.log';stderr='stderr.log'}|ConvertTo-Json|Set-Content -LiteralPath "$run/$Arm/command-receipt.json" -Encoding utf8
Get-Content -LiteralPath "$run/$Arm/run.log"
if($code -ne 0){Get-Content -LiteralPath "$run/$Arm/stderr.log"}
exit $code
