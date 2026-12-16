# The only external entry of experiment 62: what share of the time the integrity check itself takes.
# The order is assigned to be unfavourable for the expected gain: first the arm WITHOUT the check,
# then the arm WITH the check. From experiment 61 it is known that the second process gets a warmed-up
# cache; let this gift go to the side that must be slower.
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
    if ($LASTEXITCODE -ne 0) { Say "BUILD_BLOCKED_$variant"; throw "FBQ03 build $variant failed; no run." }
}
Say 'build ok'

New-Item -ItemType Directory -Path $R | Out-Null

# B, without the check, goes first: the order is unfavourable for the gain and gives a lower estimate.
foreach ($arm in @('B', 'A')) {
    Say "arm $arm"
    & dotnet "$p/bin/$arm/Release/net9.0/N62Runner.dll" --arm $arm "$R/$arm" *> "$R/$arm-process.log"
    if ($LASTEXITCODE -ne 0) { Say "ARM_${arm}_FAILED exit=$LASTEXITCODE"; throw "FBQ03 arm $arm failed; preserve evidence." }
    Say "arm $arm done"
}

Say 'compare'
& python "$p/compare.py" "$R/A/arm-result.json" "$R/B/arm-result.json" "$R/verdict.json" *> "$R/compare.log"
if ($LASTEXITCODE -ne 0) { Say "COMPARE_FAILED exit=$LASTEXITCODE"; throw 'FBQ03 compare failed; preserve evidence.' }
Say 'FBQ03_DONE'
