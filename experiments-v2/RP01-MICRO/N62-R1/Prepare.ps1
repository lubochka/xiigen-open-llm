$ErrorActionPreference = 'Stop'
# Preparation of experiment N62-R1. Step 1 is a check of the preconditions that the card marks
# as unverified: the binary boundary, the configuration pins and the presence of checkpoint B0.
$repo = 'C:/Projects/llm_mvp_core'
$host0 = "$repo/experiments-v2/RP01-MICRO/N62-R1"
$binBoundary = "$repo/tools/Rp01SimulationDpo/bin/Release/net9.0"
$log = "$host0/preflight.log"

$dlls = @(
    '27.TranslationDomain.dll','44.DesignConversionDomain.dll',
    'AgentAlgorithms.dll','AgentInfrastructure.dll','AutonomousLearning.dll',
    'CapabilityTraining.dll','Core.dll','DatasetPipeline.dll','DynamicDomains.dll',
    'Embeddings.dll','Inference.dll','LoRA.dll',
    'Microsoft.CodeAnalysis.CSharp.dll','Microsoft.CodeAnalysis.dll','Microsoft.Data.Sqlite.dll',
    'ModelServer.dll','SemanticCompiler.dll','SemanticCompiler29.dll','SemanticCompilerAdapter.dll',
    'SQLitePCLRaw.batteries_v2.dll','SQLitePCLRaw.core.dll','SQLitePCLRaw.provider.e_sqlite3.dll',
    'TensorCore.dll','Tokenizer.dll','TrainableRouter.dll','TransformerModel.dll','VectorSearch.dll'
)

$out = New-Object System.Collections.Generic.List[string]
$out.Add("preflight N62-R1  " + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))

# 1. The binary boundary: all 27 DLLs of the card must be in place.
$missing = @($dlls | Where-Object { -not (Test-Path -LiteralPath (Join-Path $binBoundary $_)) })
$out.Add("dll_required = $($dlls.Count)")
$out.Add("dll_missing  = $($missing.Count)")
foreach ($m in $missing) { $out.Add("  MISSING $m") }

# 2. The pins of the configuration files from the card.
function Sha([string]$p) { if (Test-Path -LiteralPath $p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLower() } else { 'ABSENT' } }
$cfgPath = "$repo/config/code-documentation/generation-v1.json"
$tokPath = "$repo/config/code-documentation/tokenizer.json"
$cfgSha = Sha $cfgPath
$tokSha = Sha $tokPath
$out.Add("config_file_sha   = $cfgSha")
$out.Add("config_card_pin   = e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40")
$out.Add("config_pin_match  = " + ($cfgSha -eq 'e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40'))
$out.Add("tokenizer_file_sha = $tokSha")

# 3. Checkpoint B0: we look for the manifest and the weights with the pinned hashes.
$manifestPin = 'c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d'
$weightsPin  = 'a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911'
$modelsRoot = "$repo/training-artifacts/models"
$manifestHits = @()
$weightsHits = @()
$manifestCount = 0
$weightsCount = 0
if (Test-Path -LiteralPath $modelsRoot) {
    # The manifest pin in the card is its own field manifestSha256 (the canonical
    # hash of the content) and not the SHA256 of the file bytes. We compare exactly the field.
    foreach ($f in Get-ChildItem -LiteralPath $modelsRoot -Recurse -File -Filter manifest.json) {
        $manifestCount++
        $declared = $null
        try { $declared = (Get-Content -LiteralPath $f.FullName -Raw | ConvertFrom-Json).manifestSha256 } catch { $declared = $null }
        if ($declared -eq $manifestPin) { $manifestHits += $f.FullName }
    }
    foreach ($f in Get-ChildItem -LiteralPath $modelsRoot -Recurse -File -Filter weights.bin) {
        $weightsCount++
        if ((Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash.ToLower() -eq $weightsPin) { $weightsHits += $f.FullName }
    }
}
$out.Add("manifest_files_scanned = $manifestCount")
$out.Add("manifest_pin_matches   = $($manifestHits.Count)")
foreach ($h in $manifestHits) { $out.Add("  MANIFEST $h") }
$out.Add("weights_files_scanned  = $weightsCount")
$out.Add("weights_pin_matches    = $($weightsHits.Count)")
foreach ($h in $weightsHits) { $out.Add("  WEIGHTS $h") }

# 4. Occupancy of the assigned directories.
$studyRoot = "$repo/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01"
$sourceRoot = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/N62-R1"
$out.Add("study_root_exists  = " + (Test-Path -LiteralPath $studyRoot))
$out.Add("source_root_exists = " + (Test-Path -LiteralPath $sourceRoot))

# 5. A count of the sources to be copied.
foreach ($lib in '04.TrainingLoop','11.DPO','14.ContinuousLearning') {
    $n = @(Get-ChildItem -LiteralPath "$repo/$lib" -Recurse -File -Filter *.cs |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }).Count
    $out.Add("sources $lib = $n")
}

$out | Out-File -FilePath $log -Encoding utf8
Write-Output "PREFLIGHT_WRITTEN"
