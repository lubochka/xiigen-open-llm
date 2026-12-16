# Single consumer entry of card E-SFT-RESPONSE-MASK. The shared learned start of family
# h512-dt-joint is read from its published bundle: this consumer performs zero common updates and
# zero extra common readouts. The former separate commands are internal steps of this one wrapper,
# not a second chain of runs. The producer is never called from here.
$ErrorActionPreference = 'Stop'
$msHost = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/MS01'
$msStudy = "$msHost/results/attempt-0001"
$msDotnet = 'C:/Program Files/dotnet/dotnet.exe'
$msBundle = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-dt-joint/v1/bundle.json'

if (-not (Test-Path -LiteralPath $msBundle)) { throw 'SHARED_START_UNAVAILABLE: the family bundle is missing; no local preparation is allowed' }

& $msDotnet build "$msHost/Runner.csproj" -c Release --nologo -p:Variant=A *> "$msHost/consumer-build-A.log"
if ($LASTEXITCODE -ne 0) { throw 'A build failed; no run' }
& $msDotnet build "$msHost/Runner.csproj" -c Release --nologo -p:Variant=B *> "$msHost/consumer-build-B.log"
if ($LASTEXITCODE -ne 0) { throw 'B build failed; no run' }

if (-not (Test-Path -LiteralPath $msStudy)) { [IO.Directory]::CreateDirectory($msStudy) | Out-Null }

& $msDotnet "$msHost/bin/A/Release/net9.0/MS01Runner.dll" --prepare $msStudy *> "$msHost/consumer-prepare.log"
if ($LASTEXITCODE -ne 0) { throw 'Preparation failed; preserve evidence' }

& $msDotnet "$msHost/bin/A/Release/net9.0/MS01Runner.dll" --arm A "$msStudy/A" *> "$msHost/consumer-arm-A.log"
if ($LASTEXITCODE -ne 0) { throw 'A failed; no B or retry' }

& $msDotnet "$msHost/bin/B/Release/net9.0/MS01Runner.dll" --arm B "$msStudy/B" *> "$msHost/consumer-arm-B.log"
if ($LASTEXITCODE -ne 0) { throw 'B failed; no retry' }

& $msDotnet "$msHost/bin/A/Release/net9.0/MS01Runner.dll" --summarize $msStudy *> "$msHost/consumer-summarize.log"
if ($LASTEXITCODE -ne 0) { throw 'Summary failed; the arm receipts are preserved' }
Write-Output 'CONSUMER_DONE'
