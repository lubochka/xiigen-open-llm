# Publication metadata only; never executes a model/build/trainer.
$ErrorActionPreference='Stop'
$repo='C:/Projects/llm_mvp_core'
$run=$PSScriptRoot
$day=Split-Path $run -Parent
$shared=@('docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/README.md','docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/execution-log.md','docs/projects/00-tensor-core.md')
$changes=@()
foreach($packet in @('embedding-sft8-01','linear-bias-sft8-01')) {
 $manifest=Join-Path $day "$packet/artifact-hashes.json"
 $records=@(Get-Content -Raw -LiteralPath $manifest|ConvertFrom-Json)
 foreach($record in $records){if($shared -contains $record.file){$old=$record.sha256;$target=Join-Path $repo $record.file;$record.sha256=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant();$record.bytes=(Get-Item -LiteralPath $target).Length;$changes+=@{packet=$packet;file=$record.file;oldSha256=$old;newSha256=$record.sha256;scope='Publication hash of live shared document only'}}}
 $records|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $manifest -Encoding utf8
}
$changes|ConvertTo-Json -Depth 5|Set-Content -LiteralPath "$run/publication-hash-refresh.json" -Encoding utf8
$allowed=@('.md','.json','.jsonl','.cjs','.cs','.csproj','.ps1','.props','.log','.txt')
$paths=@(Get-ChildItem -LiteralPath $run -File -Recurse|Where-Object {$rel=$_.FullName.Substring($run.Length+1).Replace('\','/');$rel -notmatch '(^|/)(bin|obj|native-runtime|baseline-binaries|after-runtime|dpo-build|dpo-obj|checkpoints)/' -and ($allowed -contains $_.Extension -or $_.Name -eq '.gitignore') -and $_.Name -notin @('commit-files.txt','artifact-hashes.json')}|ForEach-Object{$_.FullName.Substring($repo.Length+1).Replace('\','/')})
$prefix=$run.Substring($repo.Length+1).Replace('\','/')
$paths+=@('11.DPO/DpoTrainer.cs','docs/projects/11-dpo.md',$shared[0],$shared[1],"$prefix/commit-files.txt","$prefix/artifact-hashes.json",'docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/embedding-sft8-01/artifact-hashes.json','docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/linear-bias-sft8-01/artifact-hashes.json')
$paths=@($paths|Sort-Object -Unique)
[IO.File]::WriteAllText("$run/commit-files.txt",($paths -join "`n")+"`n",[Text.UTF8Encoding]::new($false))
$paths|Where-Object{$_ -ne "$prefix/artifact-hashes.json"}|ForEach-Object{$p=Join-Path $repo $_;@{file=$_;bytes=(Get-Item -LiteralPath $p).Length;sha256=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath "$run/artifact-hashes.json" -Encoding utf8
Write-Output "Text commit candidates: $($paths.Count); publication shared hashes refreshed: $($changes.Count)"
