# The checker of the saved evidence of the eleventh experiment (reachability of the embedding table).
# The task of the script: only to READ the saved bytes and to prove that they are identical
# to what is recorded in the project history. There is no training, no model calls and no writing to the product here.
# Git calls are limited to reading: git rev-parse / git cat-file / git ls-files.
# The Git object identifier is computed locally (SHA1 of the header "blob <длина>\0" ("длина" = length) plus the content),
# so the git hash-object command is not needed and the scope of the permitted commands is not violated.

param(
    # The project root: the only permitted working copy.
    [string]$RepoRoot = 'C:/Projects/llm_mvp_core',
    # Where to put the machine result of the check.
    [string]$OutJson = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1101/results/codex-review-2026-11-08/codex-evidence.json'
)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $RepoRoot

# The counter of divergences: any non-zero value means that the check found a defect.
$script:mismatches = 0

function Write-EvidenceText {
    # Writes text evidence AT ONCE in a form fit for publication:
    # UTF-8 encoding without a byte order mark, LF line endings, without trailing spaces.
    # The worker that creates it does this itself: a format clean-up by the parent would hide the defect.
    param([string]$Path, [string]$Text)
    $norm = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $norm = (($norm -split "`n") | ForEach-Object { $_ -replace '[ \t]+$', '' }) -join "`n"
    if (-not $norm.EndsWith("`n")) { $norm += "`n" }
    [System.IO.File]::WriteAllText($Path, $norm, (New-Object System.Text.UTF8Encoding($false)))
}

function Get-GitBlobId {
    # Computes the Git object identifier for the RAW bytes of a file on disk.
    param([byte[]]$Bytes)
    $header = [System.Text.Encoding]::ASCII.GetBytes("blob $($Bytes.Length)`0")
    $buffer = New-Object byte[] ($header.Length + $Bytes.Length)
    [System.Array]::Copy($header, 0, $buffer, 0, $header.Length)
    [System.Array]::Copy($Bytes, 0, $buffer, $header.Length, $Bytes.Length)
    $sha1 = [System.Security.Cryptography.SHA1]::Create()
    try { return (($sha1.ComputeHash($buffer) | ForEach-Object { $_.ToString('x2') }) -join '') }
    finally { $sha1.Dispose() }
}

function Get-Sha256 {
    # Computes the SHA-256 of the raw bytes: with it we check the donors against the experiment passport.
    param([byte[]]$Bytes)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return (($sha.ComputeHash($Bytes) | ForEach-Object { $_.ToString('x2') }) -join '') }
    finally { $sha.Dispose() }
}

function Test-TextFormat {
    # Looks in text evidence for signs of a format unfit for publication:
    # a byte order mark, a Windows line ending, trailing spaces.
    param([byte[]]$Bytes)
    $bom = ($Bytes.Length -ge 3 -and $Bytes[0] -eq 0xEF -and $Bytes[1] -eq 0xBB -and $Bytes[2] -eq 0xBF)
    $cr = 0; $trail = 0
    for ($i = 0; $i -lt $Bytes.Length; $i++) {
        if ($Bytes[$i] -eq 13) { $cr++ }
        if ($Bytes[$i] -eq 10 -and $i -gt 0 -and ($Bytes[$i-1] -eq 32 -or $Bytes[$i-1] -eq 9)) { $trail++ }
    }
    return @{ bom = $bom; cr_count = $cr; trailing_ws_lines = $trail }
}

# We take the list of the experiment files from Git itself and not from memory.
# It is important to separate two different things:
#  - the saved evidence of THE EXPERIMENT ITSELF (the attempt and the sources of the experiment owner): its bytes must be unchanged;
#  - the files of THIS check (the directory codex-review-*): they are new and have not yet been published by the parent,
#    so a divergence of their working bytes from the index is expected and does not concern the integrity of the experiment.
$all = @(& git ls-files -- 'experiments-v2/RP01-MICRO/P1101') | Where-Object { $_ }
$reviewPrefix = 'experiments-v2/RP01-MICRO/P1101/results/codex-review-'
$tracked = @($all | Where-Object { -not $_.StartsWith($reviewPrefix) })
$ownReviewFiles = @($all | Where-Object { $_.StartsWith($reviewPrefix) })
Write-Output "experiment_saved_files_count=$($tracked.Count)"
Write-Output "own_review_files_excluded_from_integrity_scope=$($ownReviewFiles.Count)"

$rows = @()
foreach ($rel in $tracked) {
    $full = Join-Path $RepoRoot $rel
    $row = [ordered]@{ path = $rel }
    if (-not (Test-Path -LiteralPath $full)) {
        $row.exists = $false; $row.verdict = 'MISSING_ON_DISK'
        $script:mismatches++
        $rows += $row; continue
    }
    $bytes = [System.IO.File]::ReadAllBytes($full)
    $row.exists = $true
    $row.size_bytes = $bytes.Length
    $row.working_git_blob_id = Get-GitBlobId -Bytes $bytes
    $row.sha256 = Get-Sha256 -Bytes $bytes

    # What is recorded in the history: at the current tip and in the commit of the original result of the experiment.
    $headOid = (& git rev-parse "HEAD:$rel" 2>$null)
    $recOid = (& git rev-parse "a680a8453b3615097f0abdcbe538baae5d777be3:$rel" 2>$null)
    $row.head_blob_id = if ($LASTEXITCODE -eq 0 -or $headOid) { "$headOid".Trim() } else { 'ABSENT' }
    $row.recorded_result_blob_id = if ($recOid) { "$recOid".Trim() } else { 'ABSENT_IN_RESULT_COMMIT' }

    # The main conclusion: do the raw bytes on disk match what Git stores.
    $row.bytes_match_head = ($row.working_git_blob_id -eq $row.head_blob_id)
    if (-not $row.bytes_match_head) { $script:mismatches++ }
    $row.bytes_match_recorded_result = ($row.working_git_blob_id -eq $row.recorded_result_blob_id)

    # A sign of a large file pointer instead of the bytes themselves.
    $head128 = [System.Text.Encoding]::ASCII.GetString($bytes, 0, [Math]::Min(128, $bytes.Length))
    $row.is_lfs_pointer = $head128.StartsWith('version https://git-lfs')

    # The format of text evidence and the parsing of JSON.
    if ($rel -match '\.(json|md|txt|log|ps1|cs|csproj|jsonl)$') {
        $fmt = Test-TextFormat -Bytes $bytes
        $row.bom = $fmt.bom; $row.cr_count = $fmt.cr_count; $row.trailing_ws_lines = $fmt.trailing_ws_lines
    }
    if ($rel -match '\.json$') {
        try { [void]([System.Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json); $row.json_parses = $true }
        catch { $row.json_parses = $false; $script:mismatches++ }
    }
    $row.verdict = if ($row.bytes_match_head) { 'EXACT_BYTES_PRESERVED' } else { 'BYTES_DIFFER_FROM_GIT' }
    $rows += $row
}

# The donors of the trained start: the experiment passport refers to h64-rms-row,
# while the damaged p11-embedding-r29 belongs to another owner and is checked only by reading.
$donors = @(
    @{ name = 'h64-rms-row/v1 S0.weights.bin (старт этого опыта)';     rel = 'experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1/S0.weights.bin';         expect_sha256 = '8721dd57b11fa61b11acf37c337611129891a1d3096ae0392a89455d6d58fdec'; expect_size = $null; owner = 'P1101 PRIMARY passport' },
    @{ name = 'p11-embedding-r29/v1 S1.weights.bin (чужой владелец 29-D3)'; rel = 'experiments-v2/RP01-MICRO/_shared-learned-starts/p11-embedding-r29/v1/S1.weights.bin'; expect_sha256 = 'e5c01297f5fe4347005eb2bb2d93a70ac6b72a93e519a9e73c3694b32b010a37'; expect_size = 320620; owner = '29-D3 / plan 88 (NOT this task scope)' }
)
$donorRows = @()
foreach ($d in $donors) {
    $full = Join-Path $RepoRoot $d.rel
    $r = [ordered]@{ name = $d.name; path = $d.rel; owner = $d.owner }
    if (-not (Test-Path -LiteralPath $full)) { $r.exists = $false; $r.verdict = 'MISSING'; $donorRows += $r; continue }
    $b = [System.IO.File]::ReadAllBytes($full)
    $r.exists = $true; $r.size_bytes = $b.Length; $r.sha256 = Get-Sha256 -Bytes $b
    $r.expected_sha256 = $d.expect_sha256; $r.expected_size = $d.expect_size
    $r.working_git_blob_id = Get-GitBlobId -Bytes $b
    $oid = (& git rev-parse "HEAD:$($d.rel)" 2>$null); $r.head_blob_id = "$oid".Trim()
    $r.bytes_match_head = ($r.working_git_blob_id -eq $r.head_blob_id)
    $h128 = [System.Text.Encoding]::ASCII.GetString($b, 0, [Math]::Min(128, $b.Length))
    $r.is_lfs_pointer = $h128.StartsWith('version https://git-lfs')
    $r.sha256_matches_expected = ($r.sha256 -eq $d.expect_sha256)
    $r.verdict = if ($r.sha256_matches_expected) { 'MATCHES_PINNED_EXPECTATION' } else { 'DIFFERS_FROM_PINNED_EXPECTATION' }
    $donorRows += $r
}

$result = [ordered]@{
    check_name = 'P1101 saved-evidence byte-identity and format check'
    checked_at_utc = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    repo_root = $RepoRoot
    head = (& git rev-parse HEAD).Trim()
    recorded_result_commit = 'a680a8453b3615097f0abdcbe538baae5d777be3'
    experiment_saved_files_count = $tracked.Count
    own_review_files_excluded_from_integrity_scope = $ownReviewFiles
    integrity_scope_note = 'Проверяются только сохранённые доказательства самого опыта. Файлы этой проверки исключены: они новые и публикуются родителем.'
    files = $rows
    shared_donors = $donorRows
    new_model_or_native_calls = 0
    mismatch_count = $script:mismatches
}
Write-EvidenceText -Path $OutJson -Text ($result | ConvertTo-Json -Depth 8)

# A human summary to the output stream.
Write-Output "---- сводка ----"
foreach ($r in $rows) { Write-Output ("{0,-30} {1,8}  {2}" -f $r.verdict, $r.size_bytes, $r.path) }
Write-Output "---- доноры обученного старта ----"
foreach ($r in $donorRows) { Write-Output ("{0,-34} size={1} sha256_ok={2}  {3}" -f $r.verdict, $r.size_bytes, $r.sha256_matches_expected, $r.path) }
Write-Output "mismatch_count=$($script:mismatches)"
if ($script:mismatches -ne 0) { exit 2 } else { exit 0 }
