# Exporting the already paid trained start of the family h512-ref-two into the shared directory.
# Contract 33, section 5: zero model calls, zero training, zero generations; the bytes of the donor do not change.
# The missing optimizer state and generator snapshot are NOT restored by a guess:
# the outcome is recorded as EXPORT_INCOMPLETE_SOURCE, and bundle.json is not published at all.
param(
    [Parameter(Mandatory = $true)][string]$ContractPath,
    [string]$FamilyId = 'h512-ref-two'
)

$ErrorActionPreference = 'Stop'

# 1. We read the pinned contract and take the literal paths of exactly the assigned family.
if (-not (Test-Path -LiteralPath $ContractPath)) { throw "CONTRACT_NOT_FOUND: $ContractPath" }
$contract = Get-Content -LiteralPath $ContractPath -Raw | ConvertFrom-Json
$family = $contract.families | Where-Object { $_.family_id -eq $FamilyId }
if ($null -eq $family) { throw "FAMILY_NOT_IN_CONTRACT: $FamilyId" }
if (-not $family.export_only) { throw "FAMILY_NOT_EXPORT_ONLY: $FamilyId" }

$sharedRoot = $family.shared_root
$donorWeights = $family.weights_only_reuse.source_weights
$donorQualification = $family.weights_only_reuse.source_qualification
$donorCommon = $family.producer_original_common_root
$dataSource = $family.data_source

# 2. The donor must exist; its bytes are only read.
foreach ($required in @($donorWeights, $donorQualification, $dataSource)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "DONOR_INPUT_MISSING: $required" }
}

# 3. The shared directory of the family is reserved once; an existing one is not erased.
if (Test-Path -LiteralPath $sharedRoot) {
    $existing = Get-ChildItem -LiteralPath $sharedRoot -File | Where-Object { $_.Name -ne 'Export-Existing.ps1' }
    if ($existing) { throw "SHARED_ROOT_ALREADY_POPULATED: $sharedRoot" }
} else {
    [IO.Directory]::CreateDirectory($sharedRoot) | Out-Null
}

$nonce = [Guid]::NewGuid().ToString('N')
$startedUtc = (Get-Date).ToUniversalTime().ToString('o')
$claimPath = Join-Path $sharedRoot 'execution.claim'
$claimBody = [ordered]@{
    family_id = $FamilyId
    scope = 'shared-start-export'
    owner_nonce = $nonce
    pid = $PID
    issued_utc = $startedUtc
    entry = 'Export-Existing.ps1'
    model_calls = 0
}
$claimStream = [IO.File]::Open($claimPath, [IO.FileMode]::CreateNew)
try {
    $claimBytes = [Text.Encoding]::UTF8.GetBytes(($claimBody | ConvertTo-Json -Depth 5))
    $claimStream.Write($claimBytes, 0, $claimBytes.Length)
} finally { $claimStream.Dispose() }

# 4. Byte copies of what really exists. Nothing is serialized again.
$generationSource = 'C:/Projects/llm_mvp_core/config/code-documentation/generation-v1.json'
$tokenizerSource = 'C:/Projects/llm_mvp_core/config/code-documentation/tokenizer.json'
$copies = [ordered]@{
    'S0.weights.bin'   = $donorWeights
    'preparation.json' = $donorQualification
    'generation.json'  = $generationSource
    'tokenizer.json'   = $tokenizerSource
    'data.source.jsonl' = $dataSource
}
$copied = @()
foreach ($name in $copies.Keys) {
    $target = Join-Path $sharedRoot $name
    [IO.File]::Copy($copies[$name], $target, $false)
    $copied += [ordered]@{
        file = $name
        origin = 'byte_copy_of_assigned_input'
        source = $copies[$name]
        bytes = (Get-Item -LiteralPath $target).Length
        sha256 = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}

# 5. What the donor does not have. The contract forbids restoring it by a seed or a guess.
$missing = @()
foreach ($name in @('S0.optimizer.bin', 'S0.rng.json')) {
    if (-not (Test-Path -LiteralPath (Join-Path $donorCommon $name))) {
        $missing += [ordered]@{
            file = $name
            state = 'NOT_CAPTURED_AT_SOURCE'
            donor_path = (Join-Path $donorCommon $name)
            contract_note = 'optimizer/RNG отсутствуют у донора; восстановление по seed или догадке запрещено'
            reconstructed = $false
        }
    }
}

# 6. Metadata derived without training and without a single pass of the model.
$qualification = Get-Content -LiteralPath $donorQualification -Raw | ConvertFrom-Json

$authority = [ordered]@{
    family_id = $FamilyId
    origin = 'derived_for_export'
    b0_manifest_sha256 = 'c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d'
    b0_weights_sha256 = 'a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911'
    policy_origin = 'SFT-derived policy from the pinned W0 root; not a canonical DPO parent manifest'
    reference = 'independent frozen copy of the same B0 root'
    lora = [ordered]@{ rank = 8; alpha = 16; dropout = 0; target_modules = @('q_proj','v_proj') }
    named_tensors = [ordered]@{ total = 55; base_frozen = 39; adapter_trainable = 16 }
    transferable_admission_lease_capability = 'not serialised by design'
    data_provenance = [ordered]@{ source = $dataSource; recipe = $family.data_recipe }
}
$authorityStream = [IO.File]::Open((Join-Path $sharedRoot 'authority.json'), [IO.FileMode]::CreateNew)
try {
    $authorityBytes = [Text.Encoding]::UTF8.GetBytes(($authority | ConvertTo-Json -Depth 6))
    $authorityStream.Write($authorityBytes, 0, $authorityBytes.Length)
} finally { $authorityStream.Dispose() }

# The donor did not save data.material. Deriving it here would mean building a host with the real
# tokenizer, which goes beyond the limit of the assignment "only an export"; therefore null with a reason.
$material = [ordered]@{
    family_id = $FamilyId
    origin = $null
    reason = 'донор не сохранил material; детерминированный вывод требует сборки хоста с настоящим токенизатором, что вне границы export-only'
    exact_ids = $null
    valid_lengths = $null
    response_masks = $null
    causal_masks = $null
    presentation_order = $family.data_recipe
    source = $dataSource
}
$materialStream = [IO.File]::Open((Join-Path $sharedRoot 'data.material.json'), [IO.FileMode]::CreateNew)
try {
    $materialBytes = [Text.Encoding]::UTF8.GetBytes(($material | ConvertTo-Json -Depth 6))
    $materialStream.Write($materialBytes, 0, $materialBytes.Length)
} finally { $materialStream.Dispose() }

$manifest = [ordered]@{
    family_id = $FamilyId
    produced_by = 'Export-Existing.ps1'
    contract = $ContractPath
    producer_card = $family.producer_card
    producer_host = $family.producer_host
    producer_original_common_root = $donorCommon
    model_calls = 0
    training_calls = 0
    generate_calls = 0
    files_present = @($copied)
    files_missing_at_source = @($missing)
    exported_utc = (Get-Date).ToUniversalTime().ToString('o')
}
$manifestStream = [IO.File]::Open((Join-Path $sharedRoot 'source-manifest.json'), [IO.FileMode]::CreateNew)
try {
    $manifestBytes = [Text.Encoding]::UTF8.GetBytes(($manifest | ConvertTo-Json -Depth 7))
    $manifestStream.Write($manifestBytes, 0, $manifestBytes.Length)
} finally { $manifestStream.Dispose() }

# 7. The result. bundle.json is published only with a full set, so it is NOT created here.
$outcome = if ($missing.Count -gt 0) { 'EXPORT_INCOMPLETE_SOURCE' } else { 'EXPORT_READY_FOR_VALIDATION' }
$receipt = [ordered]@{
    family_id = $FamilyId
    outcome = $outcome
    bundle_published = $false
    bundle_reason = 'bundle.json публикуется последним и только при полном наборе обязательных артефактов; состояние оптимизатора и снимок генератора отсутствуют у донора'
    reusable_now = 'только веса: потребитель восстанавливает веса и создаёт свежий оптимизатор обучения предпочтений с нуля; снимок генератора обучения с учителем не восстанавливается'
    consumer_mode_from_contract = $family.consumer_mode
    contract_status = $family.status
    learning_qualified_at_source = $qualification.learning_qualified
    acquired_ids_at_source = $qualification.acquired_ids
    completed_updates_at_source = $qualification.completed_updates
    files_present = @($copied | ForEach-Object { $_.file })
    files_missing = @($missing | ForEach-Object { $_.file })
    forbidden_actions_not_taken = @(
        'восстановление отсутствующих моментов оптимизатора или генератора',
        'новые Forward/Train/Generate',
        'изменение байтов донора',
        'использование отсутствия как разрешения запустить подготовку'
    )
    owner_nonce = $nonce
    exported_utc = (Get-Date).ToUniversalTime().ToString('o')
}
$receiptStream = [IO.File]::Open((Join-Path $sharedRoot 'export-receipt.json'), [IO.FileMode]::CreateNew)
try {
    $receiptBytes = [Text.Encoding]::UTF8.GetBytes(($receipt | ConvertTo-Json -Depth 6))
    $receiptStream.Write($receiptBytes, 0, $receiptBytes.Length)
} finally { $receiptStream.Dispose() }

Write-Output "EXPORT_OUTCOME=$outcome"
Write-Output ("FILES_PRESENT=" + (($copied | ForEach-Object { $_.file }) -join ','))
Write-Output ("FILES_MISSING=" + (($missing | ForEach-Object { $_.file }) -join ','))
Write-Output 'BUNDLE_PUBLISHED=false'
