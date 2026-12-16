# Only the build, without a run and without creating a results directory.
# It is needed so that a compilation error does not spend an attempt number.
$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
& dotnet restore "$p/host/WikiMarginBalanced.csproj" --configfile "$p/host/NuGet.Config" *> "$p/restore.log"
if ($LASTEXITCODE -ne 0) { Write-Output 'RESTORE_FAILED'; exit 1 }
& dotnet build "$p/host/WikiMarginBalanced.csproj" -c Release --no-restore -nologo *> "$p/build.log"
if ($LASTEXITCODE -ne 0) { Write-Output 'BUILD_FAILED'; exit 1 }
Write-Output 'BUILD_OK'
