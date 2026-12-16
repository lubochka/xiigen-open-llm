$ErrorActionPreference = 'Stop'
$probe = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LEARN-SANITY-PROBE'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
& dotnet build (Join-Path $probe 'Runner.csproj') -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath (Join-Path $probe 'build.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "BUILD_FAILED: $LASTEXITCODE" }
& (Join-Path $probe 'bin/Release/net9.0/LEARN-SANITY-PROBE.exe') (Join-Path $probe 'probe-result.json') 2>&1 |
    Out-File -FilePath (Join-Path $probe 'run.log') -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw "PROBE_FAILED: $LASTEXITCODE" }
Write-Output 'PROBE_OK'
