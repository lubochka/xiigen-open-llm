# Carrying over the pinned sources and dependencies for the experiment of accepting a parent.
# The script computes nothing with a model: only copies, checks of presence and receipts.
param([Parameter(Mandatory = $true)][string]$OwnerNonce)

$ErrorActionPreference = 'Stop'
$host_root = Split-Path -Parent $MyInvocation.MyCommand.Path
$claim_path = Join-Path $host_root 'execution.claim'

# Without a valid root ownership claim the preparation does not begin.
if (-not (Test-Path -LiteralPath $claim_path)) { Write-Error 'OWNER_REQUIRED: no root claim'; exit 1 }
$claim = Get-Content -LiteralPath $claim_path -Raw | ConvertFrom-Json
if ($claim.ownerNonce -ne $OwnerNonce) { Write-Error 'OWNER_REQUIRED: nonce mismatch'; exit 1 }

# The pinned source of the copies is the bytes from the pinned set N63I.
$source_root = 'C:/Projects/llm_mvp_core/35.ExperimentsV2/Experiments/Rp01Micro/N63I/CL'
$target_root = Join-Path $host_root 'src/CL'
if (-not (Test-Path -LiteralPath $source_root)) { Write-Error 'SOURCE_OR_DEPENDENCY_DRIFT: CL source set missing'; exit 1 }

$copied = @()
foreach ($file in Get-ChildItem -LiteralPath $source_root -Recurse -Filter *.cs) {
    $relative = $file.FullName.Substring($source_root.Length).TrimStart('\', '/')
    $destination = Join-Path $target_root $relative
    $directory = Split-Path -Parent $destination
    if (-not (Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Path $directory | Out-Null }
    Copy-Item -LiteralPath $file.FullName -Destination $destination -Force
    $source_hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLower()
    $copy_hash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash.ToLower()
    if ($source_hash -ne $copy_hash) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: copy mismatch $relative"; exit 1 }
    $copied += [pscustomobject]@{ relativePath = ($relative -replace '\\', '/'); sha256 = $copy_hash; bytes = $file.Length }
}
if ($copied.Count -ne 81) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: expected 81 sources, found $($copied.Count)"; exit 1 }

# Every declared dependency must exist before the build.
$references_path = Join-Path $host_root 'References.props'
$reference_paths = Select-String -LiteralPath $references_path -Pattern '<HintPath>([^<]+)</HintPath>' -AllMatches |
    ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value }
$dependencies = @()
foreach ($reference in $reference_paths) {
    if (-not (Test-Path -LiteralPath $reference)) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: missing $reference"; exit 1 }
    $dependencies += [pscustomobject]@{
        path = $reference
        sha256 = (Get-FileHash -LiteralPath $reference -Algorithm SHA256).Hash.ToLower()
        bytes = (Get-Item -LiteralPath $reference).Length
    }
}

# The assigned donor is checked by its size and hash even before the program is launched.
$donor_root = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/RESTORE-MINIMAL-SET/results'
$donor_files = @('trained-weights.bin', 'trained-optimizer.bin', 'restore-minimal-set.json')
$donor = @()
foreach ($name in $donor_files) {
    $path = Join-Path $donor_root $name
    if (-not (Test-Path -LiteralPath $path)) { Write-Error "SOURCE_OR_DEPENDENCY_DRIFT: donor $name missing"; exit 1 }
    $donor += [pscustomobject]@{
        name = $name
        sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLower()
        bytes = (Get-Item -LiteralPath $path).Length
    }
}

$manifest = [pscustomobject]@{
    ownerNonce = $OwnerNonce
    sourcePin = 'fb9175cc752d41e1cb525e0609b7c96140940217'
    sourceRoot = $source_root
    sourceCount = $copied.Count
    sources = $copied
    dependencyCount = $dependencies.Count
    dependencies = $dependencies
    donorRoot = $donor_root
    donor = $donor
    moduleSha256 = (Get-FileHash -LiteralPath (Join-Path $host_root 'host/SftAcceptedParent.cs') -Algorithm SHA256).Hash.ToLower()
    programSha256 = (Get-FileHash -LiteralPath (Join-Path $host_root 'host/Program.cs') -Algorithm SHA256).Hash.ToLower()
    utc = (Get-Date).ToUniversalTime().ToString('o')
}
$manifest_path = Join-Path $host_root 'source-manifest.json'
[System.IO.File]::WriteAllText($manifest_path, ($manifest | ConvertTo-Json -Depth 6), (New-Object System.Text.UTF8Encoding($false)))
Write-Output "PREPARE_OK sources=$($copied.Count) dependencies=$($dependencies.Count)"
