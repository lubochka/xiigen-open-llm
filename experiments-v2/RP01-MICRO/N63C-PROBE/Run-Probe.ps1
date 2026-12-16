$ErrorActionPreference = 'Stop'
# Launch of the diagnostic instrument for experiment N63-CORRECTION-COLLISION.
# The steps: update the compilation list of the copied ContinuousLearning (the instrument file
# is added to it) -> build -> one run, which itself goes through acquiring
# the legitimate authority, then arms A and B.
# The instrument writes its progress into "<результат>/progress.log" ("результат" = results directory) right after every step,
# so the advance is visible without waiting for the end of the process.
$p = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C-PROBE'
$n = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/N63C'
$copy = 'C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63C/Common/ContinuousLearning'
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
$log = "$p/cycle.log"
function Say([string]$m) { "$(Get-Date -Format HH:mm:ss) $m" | Out-File -FilePath $log -Encoding utf8 -Append }
'start' | Out-File -FilePath $log -Encoding utf8

# The results directory is always new: an occupied one is neither overwritten nor reused.
$R = $null
for ($i = 2; $i -le 99; $i++) {
    $candidate = "$p/results-{0:D2}" -f $i
    if (-not (Test-Path -LiteralPath $candidate)) { $R = $candidate; break }
}
if ($null -eq $R) { Say 'NO_FREE_RESULT_ROOT'; throw 'NO_FREE_RESULT_ROOT' }
Say "result root = $R"

Say 'refresh compile list'
$final = Get-ChildItem -LiteralPath $copy -Recurse -File -Filter *.cs |
    ForEach-Object { $_.FullName.Replace('\', '/') } | Sort-Object
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('<Project>')
$lines.Add('  <ItemGroup>')
foreach ($path in $final) { $lines.Add("    <Compile Include=""$path"" />") }
$lines.Add('  </ItemGroup>')
$lines.Add('</Project>')
Set-Content -LiteralPath "$n/Sources.ContinuousLearning.props" -Value $lines -Encoding utf8
Say "compile list = $($final.Count) files"

Say 'build'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
dotnet build experiments-v2/RP01-MICRO/N63C-PROBE/Probe.csproj -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$p/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'BUILD_BLOCKED'; throw 'N63C probe build failed; no run.' }
Say 'build ok'

Say "run acquisition then arms A and B; progress in $R/progress.log"
& dotnet experiments-v2/RP01-MICRO/N63C-PROBE/bin/Release/net9.0/N63CProbe.dll $R *> "$p/run.log"
$code = $LASTEXITCODE
if ($code -ne 0) { Say "RUN_FAILED exit=$code"; throw 'N63C probe run failed; preserve evidence.' }
Say 'PROBE_DONE'
