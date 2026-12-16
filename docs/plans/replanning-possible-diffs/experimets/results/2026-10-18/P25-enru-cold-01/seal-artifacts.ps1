$ErrorActionPreference='Stop'
$run=$PSScriptRoot
$before=Get-Content -LiteralPath "$run/protected-before.json" -Raw|ConvertFrom-Json
$protected=@(foreach($f in $before.files){$actual=(Get-FileHash -LiteralPath $f.path -Algorithm SHA256).Hash.ToLowerInvariant();[pscustomobject]@{path=$f.path;expectedSha256=$f.sha256;actualSha256=$actual;matches=($actual -eq $f.sha256)}})
$prior=Join-Path (Split-Path -Parent $run) 'P125-enru-memory-01'
$currentCount=@(Get-ChildItem -LiteralPath $prior -File -Recurse).Count
$protectedOk=(@($protected|Where-Object {-not $_.matches}).Count -eq 0 -and $currentCount -eq $before.files.Count)
@{utc=(Get-Date).ToUniversalTime().ToString('o');allUnchanged=$protectedOk;beforeFileCount=$before.files.Count;afterFileCount=$currentCount;files=$protected}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/protected-after.json" -Encoding utf8
if(-not $protectedOk){throw 'Protected P125 changed'}
$freeze=Get-Content -LiteralPath "$run/frozen-before-run.json" -Raw|ConvertFrom-Json
$checks=@(foreach($f in $freeze.files){$actual=(Get-FileHash -LiteralPath (Join-Path $run $f.path) -Algorithm SHA256).Hash.ToLowerInvariant();[pscustomobject]@{path=$f.path;expectedSha256=$f.sha256;actualSha256=$actual;matches=($actual -eq $f.sha256)}})
if(@($checks|Where-Object {-not $_.matches}).Count -ne 0){throw 'Frozen input/code modified'}
$provenance=Get-Content -LiteralPath "$run/native-provenance.json" -Raw|ConvertFrom-Json
$sources=@(foreach($s in $provenance.checks){$actual=(Get-FileHash -LiteralPath $s.source -Algorithm SHA256).Hash.ToLowerInvariant();[pscustomobject]@{source=$s.source;matches=($actual -eq $s.sourceSha256);sha256=$actual}})
if(@($sources|Where-Object {-not $_.matches}).Count -ne 0){throw 'Native source changed'}
$stateReceipts=Get-Content -LiteralPath "$run/state-receipts.json" -Raw|ConvertFrom-Json
$stateChecks=@(foreach($s in $stateReceipts){$actual=(Get-FileHash -LiteralPath (Join-Path $run $s.checkpointPath) -Algorithm SHA256).Hash.ToLowerInvariant();[pscustomobject]@{label=$s.label;matches=($actual -eq $s.checkpointSha256);sha256=$actual}})
if(@($stateChecks|Where-Object {-not $_.matches}).Count -ne 0){throw 'Saved state changed'}
$result=Get-Content -LiteralPath "$run/comparison-summary.json" -Raw|ConvertFrom-Json
$head=& git -C C:/Projects/llm_mvp_core rev-parse HEAD
$status=@(& git -C C:/Projects/llm_mvp_core status --short)
$buildLines=@(Get-Content -LiteralPath "$run/build.log"|Where-Object {$_ -match 'Warning|Error|Предупрежд|Ошиб|Build succeeded'})
@{utc=(Get-Date).ToUniversalTime().ToString('o');command='powershell invocation of ./seal-artifacts.ps1';scope='Readback/hashes only; no load/inference/training';head=$head;gitStatus=$status;protectedP125Files=$protected.Count;allProtectedUnchanged=$protectedOk;frozenChecks=$checks;sourceChecks=$sources;checkpointChecks=$stateChecks;comparisonStatus=$result.status;identicalCases=$result.identicalCases;buildSummary=$buildLines}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$run/readback-validation.json" -Encoding utf8
$files=@(Get-ChildItem -LiteralPath $run -File -Recurse|Where-Object {$_.FullName -notmatch '[\\/]harness[\\/](bin|obj)[\\/]' -and $_.Name -ne 'artifact-manifest.json'})
$files+=@(Get-ChildItem -LiteralPath "$run/harness/bin/Release/net9.0" -File|Where-Object Name -like 'P25Harness.*')
$manifest=@(foreach($f in $files|Sort-Object FullName){[pscustomobject]@{path=[IO.Path]::GetRelativePath($run,$f.FullName).Replace('\','/');bytes=$f.Length;sha256=(Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})
@{utc=(Get-Date).ToUniversalTime().ToString('o');scope='Authored/raw files and own compiled harness; dependency identities in environment/native-provenance';files=$manifest}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/artifact-manifest.json" -Encoding utf8
[pscustomobject]@{protectedUnchanged=$protected.Count;freezeMatches=$checks.Count;sourceMatches=$sources.Count;checkpointMatches=$stateChecks.Count;manifestFiles=$manifest.Count;result=$result.status;identicalCases=$result.identicalCases;head=$head;status=($status -join ' | ');build=($buildLines -join ' | ')}|Format-List
