# The only external entry of experiment 63: ten runs, five per setting,
# with an alternating order. The order is assigned by the card in advance and is chosen so
# that neither setting is systematically first.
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

Say 'build both settings'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
foreach ($variant in @('A', 'B')) {
    & dotnet build "$p/Runner.csproj" -c Release -nologo -p:Variant=$variant *> "$p/build-$variant.log"
    if ($LASTEXITCODE -ne 0) { Say "BUILD_BLOCKED_$variant"; throw "FBQ04 build $variant failed; no run." }
}
Say 'build ok'

New-Item -ItemType Directory -Path $R | Out-Null

# The order from the card: the sums of positions are 27 against 28, the gift of a warmed-up cache is evened out.
$sequence = @('A', 'B', 'B', 'A', 'B', 'A', 'A', 'B', 'A', 'B')
for ($i = 0; $i -lt $sequence.Count; $i++) {
    $arm = $sequence[$i]
    $name = 'run-{0:D2}-{1}' -f ($i + 1), $arm
    Say "$name start"
    & dotnet "$p/bin/$arm/Release/net9.0/N62Runner.dll" --arm $arm "$R/$name" *> "$R/$name.log"
    if ($LASTEXITCODE -ne 0) { Say "${name}_FAILED exit=$LASTEXITCODE"; throw "FBQ04 $name failed; preserve evidence." }
    Say "$name done"
}

Say 'aggregate'
& python "$p/aggregate.py" $R "$R/verdict.json" *> "$R/aggregate.log"
if ($LASTEXITCODE -ne 0) { Say "AGGREGATE_FAILED exit=$LASTEXITCODE"; throw 'FBQ04 aggregate failed; preserve evidence.' }
Say 'FBQ04_DONE'
