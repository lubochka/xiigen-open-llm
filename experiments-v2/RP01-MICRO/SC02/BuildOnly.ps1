# Only the build of both arms, without a run and without creating a results directory.
# It is needed so that a compilation error does not spend an attempt number.
$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
foreach ($variant in @('A', 'B')) {
    & dotnet build "$p/Runner.csproj" -c Release -nologo -p:Variant=$variant *> "$p/build-$variant.log"
    if ($LASTEXITCODE -ne 0) { Write-Output "BUILD_FAILED_$variant"; exit 1 }
}
Write-Output 'BUILD_OK'
