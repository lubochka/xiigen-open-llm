$ErrorActionPreference='Stop'
$run=$PSScriptRoot
if(Test-Path -LiteralPath "$run/command-receipts.json"){throw 'Existing receipt: use a new run folder, do not overwrite.'}
$processes=@(Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(dotnet|python|XIIGen|llm_mvp|Llm)' } | Select-Object ProcessId,Name,CommandLine)
@{utc=(Get-Date).ToUniversalTime().ToString('o');matchingProcesses=$processes;action='No other process stopped; component-only harness, no training.'}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/process-preflight.json" -Encoding utf8
$files=@('preregistration.md','inputs.json','harness/Program.cs','harness/P11Harness.csproj','run.ps1')|ForEach-Object{@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $run $_) -Algorithm SHA256).Hash.ToLowerInvariant()}}
@{utc=(Get-Date).ToUniversalTime().ToString('o');head=(& git -C C:/Projects/llm_mvp_core rev-parse HEAD);sdk=(& dotnet --version);files=$files}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/frozen-before-run.json" -Encoding utf8
$receipts=[System.Collections.Generic.List[object]]::new()
$timer=[System.Diagnostics.Stopwatch]::StartNew()
& dotnet build "$run/harness/P11Harness.csproj" -c Release --nologo *> "$run/build.log"
$buildExit=$LASTEXITCODE
$timer.Stop()
$receipts.Add(@{command="dotnet build `"$run/harness/P11Harness.csproj`" -c Release --nologo";exitCode=$buildExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='build.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})
$runExit=$null
if($buildExit -eq 0){
  $timer.Restart()
  & dotnet "$run/harness/bin/Release/net9.0/P11Harness.dll" "$run" *> "$run/run.log"
  $runExit=$LASTEXITCODE
  $timer.Stop()
  $receipts.Add(@{command="dotnet `"$run/harness/bin/Release/net9.0/P11Harness.dll`" `"$run`"";exitCode=$runExit;elapsedMs=$timer.Elapsed.TotalMilliseconds;output='run.log';utcEnd=(Get-Date).ToUniversalTime().ToString('o')})
}
$receipts|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/command-receipts.json" -Encoding utf8
$receipts|Select-Object exitCode,elapsedMs,output|Format-Table -AutoSize
if($buildExit -ne 0){exit $buildExit}
exit $runExit
