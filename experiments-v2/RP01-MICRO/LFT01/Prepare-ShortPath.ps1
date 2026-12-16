$ErrorActionPreference = 'Stop'
# Local workaround only: the prepared scaffold lives under a path whose longest
# file reaches 271 characters, over the Windows 260 limit, so Copy-Item reports
# "does not exist". We map a short drive letter onto the scaffold folder, copy
# the exact same files to the exact same targets, then drop the mapping.
# Nothing in the card, the scaffold or any other experiment is modified.
$taskSource = 'C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/linear-transpose/scaffold'
$taskPackage = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/LFT01'
$taskArtifact = 'experiments-v2/RP01-MICRO/NEURAL-FROZEN-TRANSPOSE-01'
$logPath = Join-Path $taskPackage 'prepare-short-path.log'

$letter = $null
foreach ($candidate in @('Q','R','S','T','U','V','W','Y','Z')) {
    if (-not (Test-Path -LiteralPath ($candidate + ':'))) { $letter = $candidate; break }
}
if (-not $letter) { throw 'NO_FREE_DRIVE_LETTER' }
$drive = $letter + ':'
$log = New-Object System.Collections.Generic.List[string]
$log.Add("source       = $taskSource")
$log.Add("mapped drive = $drive")

& cmd.exe /d /c "subst $drive `"$($taskSource -replace '/','\')`"" | Out-Null
if (-not (Test-Path -LiteralPath "$drive\experiment.json")) { throw "SUBST_FAILED: $drive" }

try {
    $manifest = Get-Content -LiteralPath "$drive\$($taskArtifact -replace '/','\')\source-copy-manifest.json" -Raw | ConvertFrom-Json
    $files = @(
        'run.py'
        'compare.py'
        'experiment.json'
        '35.ExperimentsV2/Experiments/Rp01Micro/NEURAL-FROZEN-TRANSPOSE-01/Runner.csproj'
        "$taskArtifact/Program.cs"
        "$taskArtifact/source-copy-manifest.json"
        "$taskArtifact/one-factor.diff"
    )
    $files += @($manifest.files | ForEach-Object { "$taskArtifact/src/$($_.path)" })
    $log.Add("files in list = $($files.Count)")

    $copied = 0; $skipped = 0
    foreach ($relative in $files) {
        $target = Join-Path $taskPackage $relative
        if (Test-Path -LiteralPath $target) { $skipped++; continue }
        $parent = Split-Path -Parent $target
        if (-not (Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
        Copy-Item -LiteralPath (Join-Path $drive ($relative -replace '/','\')) -Destination $target
        $copied++
    }
    $log.Add("copied = $copied")
    $log.Add("already present = $skipped")

    $missing = @($files | Where-Object { -not (Test-Path -LiteralPath (Join-Path $taskPackage $_)) })
    $log.Add("missing after copy = $($missing.Count)")
    foreach ($m in $missing) { $log.Add("MISSING: $m") }
}
finally {
    & cmd.exe /d /c "subst $drive /d" | Out-Null
    $log.Add("mapping removed = " + (-not (Test-Path -LiteralPath $drive)))
}

Set-Content -LiteralPath $logPath -Value $log -Encoding UTF8
Get-Content -LiteralPath $logPath
