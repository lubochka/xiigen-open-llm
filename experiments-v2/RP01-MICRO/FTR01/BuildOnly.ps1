# Only the build of the node, without training and without creating a results directory.
# It is needed so that a compilation error does not spend an attempt of the experiment.
$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build "$p/Runner.csproj" -c Release -nologo `
    -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$p/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Write-Output 'BUILD_FAILED'; exit 1 }
Write-Output 'BUILD_OK'
