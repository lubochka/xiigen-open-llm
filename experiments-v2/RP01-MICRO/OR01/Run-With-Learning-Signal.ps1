# Single consumer entry of card E-DPO-SFT-ORDER. It builds both arms, freezes the study,
# runs arm A (preference update first) and arm B (supervised lessons first) on the published
# shared learned start, and writes the pair summary. The common preparation is not part of
# this chain: it belongs to the family producer.

$ErrorActionPreference = 'Stop'
$hostRoot = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OR01'
$study = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/OR01/results/attempt-0001'
$entry = Join-Path $hostRoot 'entry.log'

function Say($text) {
    $line = "[{0}] {1}" -f (Get-Date -Format 'HH:mm:ss'), $text
    Write-Host $line
    Add-Content -LiteralPath $entry -Value $line -Encoding utf8
}

function Step($name, $script) {
    Say "$name start"
    & $script
    if ($LASTEXITCODE -ne 0) { Say "$name failed with exit code $LASTEXITCODE"; exit $LASTEXITCODE }
    Say "$name ok"
}

Say 'consumer entry start'

Step 'build A' { dotnet build (Join-Path $hostRoot 'Runner.csproj') -c Release -p:Variant=A *>&1 |
    Tee-Object -FilePath (Join-Path $hostRoot 'consumer-build-A.log') | Out-Null }
Step 'build B' { dotnet build (Join-Path $hostRoot 'Runner.csproj') -c Release -p:Variant=B *>&1 |
    Tee-Object -FilePath (Join-Path $hostRoot 'consumer-build-B.log') | Out-Null }

$runnerA = Join-Path $hostRoot 'bin/A/Release/net9.0/OR01Runner.dll'
$runnerB = Join-Path $hostRoot 'bin/B/Release/net9.0/OR01Runner.dll'

Step 'prepare' { dotnet $runnerA --prepare $study *>&1 |
    Tee-Object -FilePath (Join-Path $hostRoot 'consumer-prepare.log') }
Step 'arm A' { dotnet $runnerA --arm A "$study/A" *>&1 |
    Tee-Object -FilePath (Join-Path $hostRoot 'consumer-arm-A.log') }
Step 'arm B' { dotnet $runnerB --arm B "$study/B" *>&1 |
    Tee-Object -FilePath (Join-Path $hostRoot 'consumer-arm-B.log') }
Step 'summarize' { dotnet $runnerA --summarize $study *>&1 |
    Tee-Object -FilePath (Join-Path $hostRoot 'consumer-summarize.log') }

Say 'CONSUMER_DONE'
exit 0
