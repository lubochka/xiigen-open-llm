$ErrorActionPreference = 'Stop'
# Only the build of the E-OPT-STEP arms. The run is kept separate, so that a long process
# is not broken off between the build and the training, as happened in N62-R2.
$TaskHostRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/E-OPT-STEP'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH

dotnet build "$TaskHostRoot/Runner.csproj" -c Release -p:Variant=A 2>&1 |
    Out-File -FilePath "$TaskHostRoot/build-A.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { 'A_BUILD_FAILED' | Out-File "$TaskHostRoot/build.status" -Encoding utf8; throw "A build failed; no run." }

dotnet build "$TaskHostRoot/Runner.csproj" -c Release -p:Variant=B 2>&1 |
    Out-File -FilePath "$TaskHostRoot/build-B.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { 'B_BUILD_FAILED' | Out-File "$TaskHostRoot/build.status" -Encoding utf8; throw "B build failed; no run." }

'BOTH_BUILDS_OK' | Out-File -FilePath "$TaskHostRoot/build.status" -Encoding utf8
