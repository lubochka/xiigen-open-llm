# The only external entry of the corrected setup of experiment 43.
# There is one order: choose a free results directory, build both arms,
# execute arm A, execute arm B. The directory is always new.
$ErrorActionPreference = 'Stop'
$p = Split-Path -Parent $MyInvocation.MyCommand.Path
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$p/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
'start' | Out-File -FilePath $log -Encoding utf8

$R = $null
for ($i = 1; $i -le 99; $i++) {
    $candidate = "$p/results-{0:D2}" -f $i
    if (-not (Test-Path -LiteralPath $candidate)) { $R = $candidate; break }
}
if ($null -eq $R) { Say 'NO_FREE_RESULT_ROOT'; throw 'NO_FREE_RESULT_ROOT' }
Say "result root = $R"

Say 'build both arms'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
foreach ($variant in @('A', 'B')) {
    & dotnet build "$p/Runner.csproj" -c Release -nologo -p:Variant=$variant *> "$p/build-$variant.log"
    if ($LASTEXITCODE -ne 0) { Say "BUILD_BLOCKED_$variant"; throw "SC02 build $variant failed; no run." }
}
Say 'build ok'

# The directory of the arm and its claim are created before the launch, as in the original node:
# the bridge requires them in advance and creates nothing itself.
$owner = [guid]::NewGuid().ToString('N')
foreach ($arm in @('A', 'B')) {
    Say "arm $arm"
    $armRoot = "$R/compare/$arm"
    New-Item -ItemType Directory -Path $armRoot -Force | Out-Null
    $claim = @{
        experiment = 'SC02'; phase = 'compare'; arm = $arm
        owner = $owner; processId = $PID
        utc = [DateTimeOffset]::UtcNow.ToString('o')
    } | ConvertTo-Json
    [IO.File]::WriteAllText("$armRoot/training.claim", $claim.Replace("`r`n", "`n"))
    & dotnet "$p/bin/$arm/Release/net9.0/SC02Runner.dll" --arm $arm --root $R *> "$p/run-$arm.log"
    if ($LASTEXITCODE -ne 0) { Say "ARM_${arm}_FAILED exit=$LASTEXITCODE"; throw "SC02 arm $arm failed; preserve evidence." }
    Say "arm $arm done"
}
Say 'SC02_DONE'
