# The only external entry of experiment 61: the same measurement in the REVERSE order.
# First the correction, then the original variant. If the gain is preserved even so,
# the order falls away as an explanation.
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
    if ($LASTEXITCODE -ne 0) { Say "BUILD_BLOCKED_$variant"; throw "FBQ02 build $variant failed; no run." }
}
Say 'build ok'

New-Item -ItemType Directory -Path $R | Out-Null

# The order is the reverse of experiment 60: this is the only difference of the setup.
foreach ($arm in @('B', 'A')) {
    Say "arm $arm"
    & dotnet "$p/bin/$arm/Release/net9.0/N62Runner.dll" --arm $arm "$R/$arm" *> "$R/$arm-process.log"
    if ($LASTEXITCODE -ne 0) { Say "ARM_${arm}_FAILED exit=$LASTEXITCODE"; throw "FBQ02 arm $arm failed; preserve evidence." }
    Say "arm $arm done"
}

Say 'compare'
& python "$p/compare.py" "$R/A/arm-result.json" "$R/B/arm-result.json" "$R/verdict.json" *> "$R/compare.log"
if ($LASTEXITCODE -ne 0) { Say "COMPARE_FAILED exit=$LASTEXITCODE"; throw 'FBQ02 compare failed; preserve evidence.' }
Say 'FBQ02_DONE'
