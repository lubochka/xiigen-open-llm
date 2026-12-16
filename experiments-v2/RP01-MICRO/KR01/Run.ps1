$ErrorActionPreference='Stop'
$krRoot='C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KR01'
$krOut='C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/KR01/results'
if(Test-Path -LiteralPath $krOut){throw 'Preserve existing result; no automatic rerun'}
$krClaim=[System.IO.File]::Open((Join-Path $krRoot 'execution.claim'),[System.IO.FileMode]::CreateNew,[System.IO.FileAccess]::Write,[System.IO.FileShare]::None)
$krClaim.Dispose() # retained after any outcome
New-Item -ItemType Directory -Path $krOut | Out-Null
foreach($krArm in @('A','B')){
    if((Test-Path -LiteralPath "$krRoot/$krArm/bin") -or (Test-Path -LiteralPath "$krRoot/$krArm/obj")){throw 'Preserve existing build'}
    & 'C:/Program Files/dotnet/dotnet.exe' build "$krRoot/$krArm/Runner.csproj" -c Release *> "$krOut/$krArm-build.log"
    if($LASTEXITCODE -ne 0){throw "Build failed: $krArm; no retry"}
    & 'C:/Program Files/dotnet/dotnet.exe' "$krRoot/$krArm/bin/Release/net9.0/KeyReader.dll" $krArm "$krOut/$krArm.json" *> "$krOut/$krArm-run.log"
    if($LASTEXITCODE -ne 0){throw "Run failed: $krArm; preserve partial result"}
}
