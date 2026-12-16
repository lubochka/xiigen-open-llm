$ErrorActionPreference = 'Stop'
$Root = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/NG01'
$Result = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/NG01/r/attempt-0001'
if (Test-Path -LiteralPath $Result) {
    throw 'Attempt already exists; preserve all partial results and do not retry.'
}
$Claim = [System.IO.File]::Open((Join-Path $Root 'execution.claim'), [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
$Claim.Dispose()
# Claim is retained on every outcome; never remove it to retry.
[System.IO.Directory]::CreateDirectory($Result) | Out-Null
$Utf8 = [System.Text.UTF8Encoding]::new($false)
function Log-Stage([string]$Stage, [string]$State, [int]$Code) {
    $Event = @{ stage = $Stage; state = $State; exitCode = $Code; utc = [DateTime]::UtcNow.ToString('O') } | ConvertTo-Json -Compress
    [System.IO.File]::AppendAllText((Join-Path $Result 'events.jsonl'), $Event + [Environment]::NewLine, $Utf8)
}
function Finish([string]$Stage, [int]$Code) {
    $Value = @{ experiment = 'NG01'; stage = $Stage; exitCode = $Code } | ConvertTo-Json
    [System.IO.File]::WriteAllText((Join-Path $Result 'status.json'), $Value, $Utf8)
}
Log-Stage 'prepare' 'issued' -1
# PowerShell 7 (pwsh) is not installed on this machine; Windows PowerShell runs the same literal Prepare.ps1.
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'Prepare.ps1') 1> (Join-Path $Result 'prepare.stdout') 2> (Join-Path $Result 'prepare.stderr')
$Code = $LASTEXITCODE
Log-Stage 'prepare' 'completed' $Code
if ($Code -ne 0) { Finish 'prepare-failed' $Code; exit $Code }
Log-Stage 'build' 'issued' -1
& dotnet build (Join-Path $Root 'Runner.csproj') -c Release -v minimal -m:1 -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 1> (Join-Path $Result 'build.stdout') 2> (Join-Path $Result 'build.stderr')
$Code = $LASTEXITCODE
Log-Stage 'build' 'completed' $Code
if ($Code -ne 0) { Finish 'build-failed' $Code; exit $Code }
$Dll = Join-Path $Root 'bin/Release/net9.0/Ng01Runner.dll'
Log-Stage 'A' 'issued' -1
& dotnet $Dll A $Result 1> (Join-Path $Result 'A.stdout') 2> (Join-Path $Result 'A.stderr')
$Code = $LASTEXITCODE
Log-Stage 'A' 'completed' $Code
if ($Code -ne 0) { Finish 'A-failed' $Code; exit $Code }
Log-Stage 'B' 'issued' -1
& dotnet $Dll B $Result 1> (Join-Path $Result 'B.stdout') 2> (Join-Path $Result 'B.stderr')
$Code = $LASTEXITCODE
Log-Stage 'B' 'completed' $Code
if ($Code -ne 0) { Finish 'B-failed' $Code; exit $Code }
Finish 'A-and-B-completed' 0
