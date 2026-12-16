$ErrorActionPreference='Stop'
$run=$PSScriptRoot
$freeze=Get-Content -LiteralPath "$run/frozen-before-run.json" -Raw|ConvertFrom-Json
$checks=@(foreach($f in $freeze.files){$actual=(Get-FileHash -LiteralPath (Join-Path $run $f.path) -Algorithm SHA256).Hash.ToLowerInvariant();[pscustomobject]@{path=$f.path;expected=$f.sha256;actual=$actual;matches=($actual -eq $f.sha256)}})
if(@($checks|Where-Object {-not $_.matches}).Count -ne 0){throw 'Frozen input/harness changed after successful execution'}
$states=Get-Content -LiteralPath "$run/state-receipts.json" -Raw|ConvertFrom-Json
$stateChecks=@(foreach($s in $states){$actual=(Get-FileHash -LiteralPath (Join-Path $run $s.checkpointPath) -Algorithm SHA256).Hash.ToLowerInvariant();[pscustomobject]@{label=$s.label;matches=($actual -eq $s.checkpointSha256);sha256=$actual}})
if(@($stateChecks|Where-Object {-not $_.matches}).Count -ne 0){throw 'Checkpoint hash mismatch'}
$raw=Get-Content -LiteralPath "$run/raw-outputs.json" -Raw|ConvertFrom-Json
$training=Get-Content -LiteralPath "$run/training-receipts.json" -Raw|ConvertFrom-Json
$groups=@($raw|Group-Object arm,phase|Select-Object Name,Count)
if($raw.Count -ne 144 -or $groups.Count -ne 6 -or @($groups|Where-Object Count -ne 24).Count -ne 0 -or $training.Count -ne 2){throw 'Unexpected saved execution counts'}
$sourceProof=Get-Content -LiteralPath "$run/native-provenance.json" -Raw|ConvertFrom-Json
$sourceChecks=@(foreach($s in $sourceProof.checks){$actual=(Get-FileHash -LiteralPath $s.source -Algorithm SHA256).Hash.ToLowerInvariant();[pscustomobject]@{source=$s.source;matches=($actual -eq $s.sourceSha256)}})
if(@($sourceChecks|Where-Object {-not $_.matches}).Count -ne 0){throw 'Native source changed since guard'}
$head=& git -C C:/Projects/llm_mvp_core rev-parse HEAD
$status=@(& git -C C:/Projects/llm_mvp_core status --short)
@{utc=(Get-Date).ToUniversalTime().ToString('o');command='powershell invocation of ./seal-artifacts.ps1';scope='Artifact readback/hashes only; no rerun or training';head=$head;gitStatus=$status;freezeChecks=$checks;checkpointChecks=$stateChecks;sourceChecks=$sourceChecks;ordinaryGroups=$groups;trainingCalls=$training.Count;frozenNonExecutorHashCount=@($states.frozenNonExecutorSha256|Sort-Object -Unique).Count}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$run/readback-validation.json" -Encoding utf8
$files=@(Get-ChildItem -LiteralPath $run -File -Recurse|Where-Object {$_.FullName -notmatch '[\\/]harness[\\/](bin|obj)[\\/]' -and $_.Name -ne 'artifact-manifest.json'})
$files+=@(Get-ChildItem -LiteralPath "$run/harness/bin/Release/net9.0" -File|Where-Object Name -like 'P125Harness.*')
$manifest=@(foreach($f in $files|Sort-Object FullName){[pscustomobject]@{path=[IO.Path]::GetRelativePath($run,$f.FullName).Replace('\','/');bytes=$f.Length;sha256=(Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}})
@{utc=(Get-Date).ToUniversalTime().ToString('o');scope='All authored/raw files plus own compiled harness; dependency binaries are identified separately by native-provenance/environment';files=$manifest}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath "$run/artifact-manifest.json" -Encoding utf8
[pscustomobject]@{manifestFiles=$manifest.Count;freezeMatches=$checks.Count;checkpoints=$stateChecks.Count;sourceMatches=$sourceChecks.Count;ordinaryResponses=$raw.Count;trainingCalls=$training.Count;head=$head;status=($status -join ' | ')}|Format-List
