$ErrorActionPreference = 'Stop'
$run = $PSScriptRoot
$repo = 'C:/Projects/llm_mvp_core'
$before = Get-Date
$processes = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(dotnet|python|XIIGen|llm_mvp|Llm)' } | Select-Object ProcessId, Name, CommandLine)
@{ utc = $before.ToUniversalTime().ToString('o'); matchingProcesses = $processes; rule = 'No process is stopped. This probe never invokes training or a model.' } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath "$run/process-preflight.json" -Encoding utf8
$frozen = @('preregistration.md','inputs.json','harness/Program.cs','harness/P86Harness.csproj','run.ps1') | ForEach-Object { $p = Join-Path $run $_; @{ path = $_; sha256 = (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant() } }
@{ utc = (Get-Date).ToUniversalTime().ToString('o'); files = $frozen; head = (& git -C $repo rev-parse HEAD); branch = (& git -C $repo branch --show-current); sdk = (& dotnet --version); commands = @('dotnet build harness/P86Harness.csproj -c Release --nologo','dotnet harness/bin/Release/net9.0/P86Harness.dll <absolute-run-folder>') } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath "$run/frozen-before-run.json" -Encoding utf8
$receipts = [System.Collections.Generic.List[object]]::new()
$timer = [System.Diagnostics.Stopwatch]::StartNew()
& dotnet build "$run/harness/P86Harness.csproj" -c Release --nologo *> "$run/build.log"
$buildExit = $LASTEXITCODE
$timer.Stop()
$receipts.Add(@{ command = "dotnet build `"$run/harness/P86Harness.csproj`" -c Release --nologo"; exitCode = $buildExit; elapsedMs = $timer.Elapsed.TotalMilliseconds; output = 'build.log'; utcEnd = (Get-Date).ToUniversalTime().ToString('o') })
if ($buildExit -eq 0) {
    $timer.Restart()
    & dotnet "$run/harness/bin/Release/net9.0/P86Harness.dll" "$run" *> "$run/run.log"
    $runExit = $LASTEXITCODE
    $timer.Stop()
    $receipts.Add(@{ command = "dotnet `"$run/harness/bin/Release/net9.0/P86Harness.dll`" `"$run`""; exitCode = $runExit; elapsedMs = $timer.Elapsed.TotalMilliseconds; output = 'run.log'; utcEnd = (Get-Date).ToUniversalTime().ToString('o') })
}
$receipts | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath "$run/command-receipts.json" -Encoding utf8
$receipts | Select-Object exitCode, elapsedMs, output | Format-Table -AutoSize
if ($buildExit -ne 0) { exit $buildExit }
exit $runExit
