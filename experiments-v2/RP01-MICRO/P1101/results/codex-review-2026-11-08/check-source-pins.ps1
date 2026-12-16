# An independent recheck of the pinning of the sources of the eleventh experiment.
# The experiment recorded two fingerprints for twelve product files: "the design snapshot" and "what was on disk during the run".
# Here we do NOT believe the recorded lines but ask the project history ourselves for the identifiers of the same files
# at three points: the design snapshot, the tip at the time of the run, the present tip.
# Only reading commands of the version control system are used (git rev-parse, git cat-file, git ls-files).

param(
    [string]$RepoRoot = 'C:/Projects/llm_mvp_core',
    [string]$PinList  = 'C:/Users/usr01/AppData/Local/Temp/claude/b44bbae46294784a/8793fc8d-1332-4588-8161-7473318bae55/scratchpad/p1101-pins.json',
    [string]$OutJson  = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1101/results/codex-review-2026-11-08/codex-source-pin-recheck.json'
)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $RepoRoot

$designSnapshot = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'  # the design snapshot from the experiment passport
$runHead        = '97d2d2cb6fbdc1f53e9e56a8eff74031bbc6dc68'  # the tip recorded by the run itself in head.txt
$today          = (& git rev-parse HEAD).Trim()

$pins = Get-Content -LiteralPath $PinList -Raw | ConvertFrom-Json
$bad = 0; $rows = @()

function Write-EvidenceText {
    # Writes text evidence AT ONCE in a form fit for publication:
    # UTF-8 encoding without a byte order mark, LF line endings, without trailing spaces.
    param([string]$Path, [string]$Text)
    $norm = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $norm = (($norm -split "`n") | ForEach-Object { $_ -replace '[ \t]+$', '' }) -join "`n"
    if (-not $norm.EndsWith("`n")) { $norm += "`n" }
    [System.IO.File]::WriteAllText($Path, $norm, (New-Object System.Text.UTF8Encoding($false)))
}

function OidAt { param([string]$rev,[string]$path)
    $o = & git rev-parse "$rev`:$path" 2>$null
    if ($LASTEXITCODE -ne 0 -or -not $o) { return 'ABSENT' }
    return "$o".Trim()
}

foreach ($p in $pins) {
    $r = [ordered]@{ path = $p.path; role = $p.role }
    $r.recorded_snapshot_object = $p.snapshot_object
    $r.recorded_runtime_object  = $p.current_object
    $r.git_object_at_design_snapshot = OidAt $designSnapshot $p.path
    $r.git_object_at_run_head        = OidAt $runHead        $p.path
    $r.git_object_today              = OidAt $today          $p.path
    # The recorded snapshot must match what the history really stores in the design snapshot.
    $r.recorded_snapshot_is_truthful = ($r.recorded_snapshot_object -eq $r.git_object_at_design_snapshot)
    # What was recorded as "on disk during the run" must match the tip at the time of the run.
    $r.recorded_runtime_is_truthful  = ($r.recorded_runtime_object  -eq $r.git_object_at_run_head)
    # A separate fact: whether this file has changed from the time of the run until today.
    $r.unchanged_since_run           = ($r.git_object_at_run_head   -eq $r.git_object_today)
    $r.recorded_matches_flag         = $p.matches
    if (-not $r.recorded_snapshot_is_truthful) { $bad++ }
    if (-not $r.recorded_runtime_is_truthful)  { $bad++ }
    $rows += $r
}

# The sources of the experiment itself: we compare the size recorded by the run with the size of the file today.
$expSources = @(
    @{ role='experiment_program';       path='experiments-v2/RP01-MICRO/P1101/Program.cs';                          recorded_bytes=94552 },
    @{ role='experiment_native_access'; path='experiments-v2/RP01-MICRO/P1101/src/NativeAccess.cs';                 recorded_bytes=5955  },
    @{ role='experiment_ablation';      path='experiments-v2/RP01-MICRO/P1101/src/EmbeddingReachabilityAblation.cs'; recorded_bytes=7749  },
    @{ role='experiment_oracle';        path='experiments-v2/RP01-MICRO/P1101/src/ScatterAddOracle.cs';             recorded_bytes=8821  },
    @{ role='experiment_loss_seam';     path='experiments-v2/RP01-MICRO/P1101/src/ProductLossSeam.cs';              recorded_bytes=6519  }
)
$expRows = @()
foreach ($e in $expSources) {
    $full = Join-Path $RepoRoot $e.path
    $now = if (Test-Path -LiteralPath $full) { (Get-Item -LiteralPath $full).Length } else { -1 }
    $expRows += [ordered]@{ role=$e.role; path=$e.path; recorded_bytes=$e.recorded_bytes; bytes_today=$now
                            size_unchanged_since_run = ($now -eq $e.recorded_bytes)
                            git_object_at_run_head = (OidAt $runHead $e.path); git_object_today = (OidAt $today $e.path) }
}

$result = [ordered]@{
    check_name='P1101 independent source-pin recheck'; checked_at_utc=[DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    design_snapshot=$designSnapshot; run_head=$runHead; today_head=$today
    product_files=$rows; experiment_files=$expRows
    untruthful_pin_count=$bad; new_model_or_native_calls=0
}
Write-EvidenceText -Path $OutJson -Text ($result | ConvertTo-Json -Depth 6)

Write-Output "design_snapshot=$designSnapshot  run_head=$runHead  today_head=$today"
Write-Output "---- двенадцать продуктовых файлов ----"
foreach ($r in $rows) { Write-Output ("snapshot_truthful={0,-5} runtime_truthful={1,-5} unchanged_since_run={2,-5}  {3}" -f $r.recorded_snapshot_is_truthful, $r.recorded_runtime_is_truthful, $r.unchanged_since_run, $r.path) }
Write-Output "---- исходники самого опыта ----"
foreach ($r in $expRows) { Write-Output ("size_unchanged={0,-5} recorded={1,7} today={2,7}  {3}" -f $r.size_unchanged_since_run, $r.recorded_bytes, $r.bytes_today, $r.path) }
Write-Output "untruthful_pin_count=$bad"
if ($bad -ne 0) { exit 2 } else { exit 0 }
