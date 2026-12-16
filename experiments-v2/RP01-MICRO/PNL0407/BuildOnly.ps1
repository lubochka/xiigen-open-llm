# Only the build of the panel, without reading states and without creating a results directory.
# It is needed so that a compilation error does not spend an attempt number.
# Variant A is the unchanged one: the only place where the arms differed is the training
# step, and the panel does not call it at all.
$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build "$p/Runner.csproj" -c Release -nologo -p:Variant=A 2>&1 |
    Out-File -FilePath "$p/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Write-Output 'BUILD_FAILED'; exit 1 }
Write-Output 'BUILD_OK'
