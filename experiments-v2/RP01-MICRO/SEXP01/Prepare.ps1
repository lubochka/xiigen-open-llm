# Carrying over the pinned sources and checking the precondition of the experiment.
# The model is not called here even once: only copies, hashes and presence.
param([Parameter(Mandatory = $true)][string]$OwnerNonce)

$ErrorActionPreference = 'Stop'
$host_root = Split-Path -Parent $MyInvocation.MyCommand.Path
$claim_path = Join-Path $host_root 'execution.claim'

if (-not (Test-Path -LiteralPath $claim_path)) { Write-Error 'OWNER_REQUIRED: no root claim'; exit 1 }
$claim = Get-Content -LiteralPath $claim_path -Raw | ConvertFrom-Json
if ($claim.ownerNonce -ne $OwnerNonce) { Write-Error 'OWNER_REQUIRED: nonce mismatch'; exit 1 }

function Get-Sha { param([string]$Path) (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLower() }

# ── The precondition: the accepted trained parent from experiment PARENT-ADOPTION-01 ──
$parent_root = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/PA01'
$parent_status_path = Join-Path $parent_root 'results/status.json'
$parent_handoff_path = Join-Path $parent_root 'results/accepted-parent-handoff.json'
if (-not (Test-Path -LiteralPath $parent_status_path)) { Write-Error 'DEPENDENCY_NOT_READY: no parent status'; exit 1 }
$parent_status = Get-Content -LiteralPath $parent_status_path -Raw | ConvertFrom-Json
if ($parent_status.technicalStatus -ne 'COMPLETED') { Write-Error 'DEPENDENCY_NOT_READY: parent not completed'; exit 1 }
if (-not $parent_status.handoffReady) { Write-Error 'DEPENDENCY_NOT_READY: parent handoff not ready'; exit 1 }
if (-not (Test-Path -LiteralPath $parent_handoff_path)) { Write-Error 'DEPENDENCY_NOT_READY: no handoff file'; exit 1 }
$parent_handoff = Get-Content -LiteralPath $parent_handoff_path -Raw | ConvertFrom-Json

# The common module must be a byte-for-byte copy of the parent actually executed.
$module_path = Join-Path $host_root 'host/SftAcceptedParent.cs'
$module_sha = Get-Sha $module_path
$parent_manifest = Get-Content -LiteralPath (Join-Path $parent_root 'source-manifest.json') -Raw | ConvertFrom-Json
if ($module_sha -ne $parent_manifest.moduleSha256) { Write-Error 'SOURCE_OR_DEPENDENCY_DRIFT: module is not the executed parent copy'; exit 1 }
if ($module_sha -ne $parent_handoff.moduleFileSha256) { Write-Error 'SOURCE_OR_DEPENDENCY_DRIFT: module hash differs from handoff receipt'; exit 1 }

# ── The copies of the continuous learning library ────────────────────────────
$cl_source = 'C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63I/CL'
$cl_target = Join-Path $host_root 'src/CL'
$copied = @()
foreach ($file in Get-ChildItem -LiteralPath $cl_source -Recurse -Filter *.cs) {
    $relative = $file.FullName.Substring($cl_source.Length).TrimStart('\', '/')
    $destination = Join-Path $cl_target $relative
    $directory = Split-Path -Parent $destination
    if (-not (Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Path $directory | Out-Null }
    Copy-Item -LiteralPath $file.FullName -Destination $destination -Force
    if ((Get-Sha $file.FullName) -ne (Get-Sha $destination)) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: $relative"; exit 1 }
    $copied += [pscustomobject]@{ set = 'ContinuousLearning'; relativePath = ($relative -replace '\\', '/'); sha256 = (Get-Sha $destination) }
}
if ($copied.Count -ne 81) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: expected 81 library sources, found $($copied.Count)"; exit 1 }

# ── Five common files of the training loop; the sixth is each arm's own ──────
$tl_source = 'C:/Projects/llm_mvp_core/04.TrainingLoop'
$tl_common = @('Optimizers/AdamW.cs', 'Optimizers/AdamWPortableState.cs', 'Optimizers/AdamWStateSnapshot.cs',
               'Schedulers/CosineWithWarmup.cs', 'TrainingConfig.cs')
foreach ($relative in $tl_common) {
    $from = Join-Path $tl_source $relative
    $to = Join-Path $host_root (Join-Path 'src/TrainingLoop' $relative)
    $directory = Split-Path -Parent $to
    if (-not (Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Path $directory | Out-Null }
    Copy-Item -LiteralPath $from -Destination $to -Force
    if ((Get-Sha $from) -ne (Get-Sha $to)) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: $relative"; exit 1 }
    $copied += [pscustomobject]@{ set = 'TrainingLoopCommon'; relativePath = $relative; sha256 = (Get-Sha $to) }
}

# ── The only factor: arm A must be a byte-for-byte copy of the original ──────
$pinned_trainer = Join-Path $tl_source 'Trainer.cs'
$trainer_a = Join-Path $host_root 'src/A/Trainer.cs'
$trainer_b = Join-Path $host_root 'src/B/Trainer.cs'
if ((Get-Sha $trainer_a) -ne (Get-Sha $pinned_trainer)) { Write-Error 'SOURCE_OR_DEPENDENCY_DRIFT: arm A trainer is not the pinned original'; exit 1 }
if ((Get-Sha $trainer_b) -eq (Get-Sha $pinned_trainer)) { Write-Error 'SOURCE_OR_DEPENDENCY_DRIFT: arm B trainer has no factor'; exit 1 }
$diff = Compare-Object (Get-Content -LiteralPath $trainer_a) (Get-Content -LiteralPath $trainer_b)
$diff_text = ($diff | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }) -join "`n"
[System.IO.File]::WriteAllText((Join-Path $host_root 'one-factor.diff'), $diff_text, (New-Object System.Text.UTF8Encoding($false)))

# ── The dependencies: exactly 28, the original training loop assembly is not among them ──
$references_path = Join-Path $host_root 'References.props'
$reference_paths = Select-String -LiteralPath $references_path -Pattern '<HintPath>([^<]+)</HintPath>' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value }
if ($reference_paths.Count -ne 28) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: expected 28 dependencies, found $($reference_paths.Count)"; exit 1 }
$dependencies = @()
foreach ($reference in $reference_paths) {
    if ($reference -match 'TrainingLoop\.dll$') { Write-Error 'SOURCE_OR_DEPENDENCY_DRIFT: original TrainingLoop.dll must not be a dependency'; exit 1 }
    if (-not (Test-Path -LiteralPath $reference)) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: missing $reference"; exit 1 }
    $dependencies += [pscustomobject]@{ path = $reference; sha256 = (Get-Sha $reference) }
}

$manifest = [pscustomobject]@{
    ownerNonce = $OwnerNonce
    sourcePin = 'fb9175cc752d41e1cb525e0609b7c96140940217'
    librarySources = 81
    trainingLoopCommonSources = $tl_common.Count
    sources = $copied
    dependencyCount = $dependencies.Count
    dependencies = $dependencies
    pinnedTrainerSha256 = (Get-Sha $pinned_trainer)
    armATrainerSha256 = (Get-Sha $trainer_a)
    armBTrainerSha256 = (Get-Sha $trainer_b)
    moduleSha256 = $module_sha
    programSha256 = (Get-Sha (Join-Path $host_root 'host/Program.cs'))
    parentRepository = ($parent_root + '/repos/B')
    parentHandoff = $parent_handoff_path -replace '\\', '/'
    parentAcceptedOrdinal = $parent_handoff.acceptedOrdinal
    parentOptimizerStep = $parent_handoff.optimizerStep
    parentManifestSha256 = $parent_handoff.manifestSha256
    parentModelStateSha256 = $parent_handoff.modelStateSha256
    utc = (Get-Date).ToUniversalTime().ToString('o')
}
[System.IO.File]::WriteAllText((Join-Path $host_root 'source-manifest.json'),
    ($manifest | ConvertTo-Json -Depth 6), (New-Object System.Text.UTF8Encoding($false)))
Write-Output "PREPARE_OK library=81 trainingLoopCommon=$($tl_common.Count) dependencies=$($dependencies.Count)"
