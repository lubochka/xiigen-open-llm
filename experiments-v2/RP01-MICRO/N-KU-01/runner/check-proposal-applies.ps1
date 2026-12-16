# N-KU-01: read-only check that the proposed product diff still applies to the current product file.
# `git apply --check` only tests the patch; it never changes the working tree or the index.
# The result is written once to proposal-apply-check.txt next to the proposal (refuses to overwrite).
param(
    [string]$Repo = 'C:\Projects\llm_mvp_core',
    [string]$Out = 'C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-20\N-KU-01'
)

$ErrorActionPreference = 'Continue'
Set-Location -LiteralPath $Repo
$report = Join-Path $Out 'proposal-apply-check.txt'
if (Test-Path -LiteralPath $report) { Write-Host "STOP: $report already exists; nothing is overwritten"; exit 1 }

$patch = Join-Path $Out 'product-change-proposal.diff'
$target = '12.SemanticCompiler/Prediction/FileActionKnn.cs'
$before = (& git hash-object $target)
$checkOutput = & cmd.exe /d /c "git apply --check -v $patch 2>&1"
$checkExit = $LASTEXITCODE
$after = (& git hash-object $target)

$lines = @(
    ('checkedUtc=' + (Get-Date).ToUniversalTime().ToString('o')),
    ('head=' + (& git rev-parse HEAD)),
    ('patch=' + $patch),
    ('patchSha256=' + (Get-FileHash -LiteralPath $patch -Algorithm SHA256).Hash),
    ('targetBlobBefore=' + $before),
    ('targetBlobAfter=' + $after),
    ('targetUnchanged=' + ($before -eq $after)),
    ('gitApplyCheckExit=' + $checkExit),
    'gitApplyCheckOutput:'
) + @($checkOutput | ForEach-Object { '  ' + $_ })

[IO.File]::WriteAllLines($report, [string[]]$lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Host $_ }
exit $checkExit
