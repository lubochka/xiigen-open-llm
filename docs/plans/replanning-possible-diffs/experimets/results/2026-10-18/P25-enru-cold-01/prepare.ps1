$ErrorActionPreference='Stop'
$run=$PSScriptRoot
$prior=Join-Path (Split-Path -Parent $run) 'P125-enru-memory-01'
if(Test-Path -LiteralPath "$run/protected-before.json"){throw 'Preparation already performed'}
$protected=@(Get-ChildItem -LiteralPath $prior -File -Recurse|Sort-Object FullName|ForEach-Object{@{path=$_.FullName;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})
@{utc=(Get-Date).ToUniversalTime().ToString('o');scope='All existing P125 files including independent review; read-only';files=$protected}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/protected-before.json" -Encoding utf8
foreach($pair in @(@('states/B_trained.json','input-checkpoint.json'),@('eval-inputs.json','eval-inputs.json'),@('panel-gold.json','panel-gold.json'),@('score.cjs','p125-score-original.cjs'),@('raw-outputs.json','retained-p125-raw.json'),@('state-receipts.json','retained-p125-state-receipts.json'))){Copy-Item -LiteralPath (Join-Path $prior $pair[0]) -Destination (Join-Path $run $pair[1])}
New-Item -ItemType Directory -Path "$run/states" | Out-Null
@{sourceRoot=$prior;sourceCheckpoint="$prior/states/B_trained.json";retainedObservation='P125 B_after, original process has ended';checkpointSha256=(Get-FileHash -LiteralPath "$run/input-checkpoint.json" -Algorithm SHA256).Hash.ToLowerInvariant();sourceBytes=(Get-Item -LiteralPath "$run/input-checkpoint.json").Length;protectedFileCount=$protected.Count}|ConvertTo-Json|Set-Content -LiteralPath "$run/input-provenance.json" -Encoding utf8
"Prepared byte-identical checkpoint/panel/gold/scorer and protected $($protected.Count) original files."
