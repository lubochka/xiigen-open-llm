$ErrorActionPreference = 'Stop'
$tcRoot = 'C:/Projects/llm_mvp_core'
$tcHost = "$tcRoot/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01"
$tcResults = "$tcHost/results"
$tcManifest = Get-Content -LiteralPath "$tcHost/source-manifest.json" -Raw | ConvertFrom-Json
foreach ($tcFile in $tcManifest.files) {
    if ((Get-FileHash -LiteralPath $tcFile.path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $tcFile.sha256) {
        throw "Changed prepared input: $($tcFile.path)"
    }
}
if (Test-Path -LiteralPath $tcResults) { throw 'Preserve existing run; do not replay this script' }
[IO.Directory]::CreateDirectory($tcResults) | Out-Null
'BUILD_ISSUED' | Set-Content -LiteralPath "$tcResults/stages.txt"
& dotnet build "$tcHost/Runner.csproj" -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false *> "$tcResults/build.log"
$tcBuildExit = $LASTEXITCODE
"BUILD_EXIT=$tcBuildExit" | Add-Content -LiteralPath "$tcResults/stages.txt"
if ($tcBuildExit -ne 0) { throw "Build failed: $tcBuildExit" }
$tcDll = "$tcHost/bin/Release/net9.0/TTrainContextRunner.dll"
foreach ($tcArm in @('A','B')) {
    "ARM_${tcArm}_ISSUED" | Add-Content -LiteralPath "$tcResults/stages.txt"
    & dotnet $tcDll --arm $tcArm "$tcResults/$tcArm" *> "$tcResults/console-$tcArm.log"
    $tcExit = $LASTEXITCODE
    "ARM_${tcArm}_EXIT=$tcExit" | Add-Content -LiteralPath "$tcResults/stages.txt"
    if ($tcExit -ne 0) { throw "Arm $tcArm failed: $tcExit" }
}
