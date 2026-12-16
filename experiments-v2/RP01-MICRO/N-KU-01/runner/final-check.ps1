# N-KU-01 final read-only check: product code untouched, nothing deleted or staged, and fingerprints of the experiment files.
# Only reads Git and files; writes its findings once to final-check.txt in the results folder (refuses to overwrite).
param(
    [string]$Repo = 'C:\Projects\llm_mvp_core',
    [string]$Out = 'C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-20\N-KU-01'
)

$ErrorActionPreference = 'Continue'
Set-Location -LiteralPath $Repo
$report = Join-Path $Out 'final-check.txt'
if (Test-Path -LiteralPath $report) { Write-Host "STOP: $report already exists; nothing is overwritten"; exit 1 }

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('checkedUtc=' + (Get-Date).ToUniversalTime().ToString('o'))
$lines.Add('head=' + (& git rev-parse HEAD))
$lines.Add('branch=' + (& git rev-parse --abbrev-ref HEAD))

# Product files: working-tree blob must equal the committed blob, and SHA256 must equal the freeze.
foreach ($path in '12.SemanticCompiler/Prediction/FileActionKnn.cs', '12.SemanticCompiler/SemanticCompilerFacade.cs') {
    $work = (& git hash-object $path)
    $committed = (& git rev-parse "HEAD:$path")
    $sha = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    $lines.Add("product $path | worktreeBlob=$work | headBlob=$committed | same=$($work -eq $committed) | sha256=$sha")
}

# Tracked code changes, staged changes and deleted tracked files must all be empty.
$codeDiff = @(& git diff --name-only -- '*.cs' '*.csproj' '*.sln' '*.props' '*.targets')
$staged = @(& git diff --cached --name-only)
$deleted = @(& git ls-files --deleted)
$lines.Add("trackedCodeFilesChanged=$($codeDiff.Count) $($codeDiff -join ', ')")
$lines.Add("stagedFiles=$($staged.Count) $($staged -join ', ')")
$lines.Add("deletedTrackedFiles=$($deleted.Count) $($deleted -join ', ')")
$lines.Add('worktrees=' + @(& git worktree list).Count)

# Experiment files: Git status (?? = new, not committed) and SHA256.
$roots = @(
    '35.ExperimentsV2/Experiments/Rp01Micro',
    'experiments-v2/RP01-MICRO',
    'docs/plans/replanning-possible-diffs/experimets/results/2026-10-20'
)
$lines.Add('experimentStatus:')
foreach ($row in @(& git status --porcelain=v1 --untracked-files=all -- $roots)) { $lines.Add('  ' + $row) }
$lines.Add('experimentFiles:')
foreach ($root in $roots) {
    Get-ChildItem -LiteralPath $root -Recurse -File |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        Sort-Object FullName |
        ForEach-Object {
            $relative = $_.FullName.Substring($Repo.Length + 1)
            $lines.Add('  ' + (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash + '  ' + $relative)
        }
}

$card = 'docs/plans/replanning-possible-diffs/experimets/cards/N-KU-01-do-loop-label.md'
if (Test-Path -LiteralPath $card) { $lines.Add('newCardSha256AtCheck=' + (Get-FileHash -LiteralPath $card -Algorithm SHA256).Hash + '  ' + $card) }

[IO.File]::WriteAllLines($report, [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Host $_ }
exit 0
