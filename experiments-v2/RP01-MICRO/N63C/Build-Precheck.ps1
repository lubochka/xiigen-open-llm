$ErrorActionPreference = 'Continue'
# A compilation check before the only external command of the experiment.
# It does not create a results directory and does not spend the execution claim.
$h = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build experiments-v2/RP01-MICRO/N63C/Runner.csproj -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$h/precheck-build.log" -Encoding utf8
"EXIT=$LASTEXITCODE" | Out-File -FilePath "$h/precheck-build.log" -Encoding utf8 -Append
