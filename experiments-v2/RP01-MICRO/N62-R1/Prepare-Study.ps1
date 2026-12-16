$ErrorActionPreference = 'Stop'
# Preparation of N62-R1, step 3: the study root, the two lessons of the card verbatim, the authority salt.
# The protection goes by study.json, as in the card. The inputs are never overwritten: if a file
# already exists, its bytes are checked to match the expected ones and are not erased.
$repo = 'C:/Projects/llm_mvp_core'
$hostRoot = "$repo/experiments-v2/RP01-MICRO/N62-R1"
$srcRoot = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/N62-R1"
$studyRoot = "$repo/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/N62-R1-01"

if (Test-Path -LiteralPath "$studyRoot/study.json") { throw "STUDY_ALREADY_PREPARED: $studyRoot/study.json" }
if (Test-Path -LiteralPath "$studyRoot/A") { throw "ARM_A_ALREADY_EXISTS" }
if (Test-Path -LiteralPath "$studyRoot/B") { throw "ARM_B_ALREADY_EXISTS" }
New-Item -ItemType Directory -Path $studyRoot -Force | Out-Null

# The prefix is added exactly once, the last character is a space.
$prefix = 'Explain in one short English sentence what the method returns. Describe argument order. Code: '
$first  = 'Returns the first argument minus the second argument.'
$second = 'Returns the second argument minus the first argument.'

$lessons = @(
    [ordered]@{
        id = 'D-T1'; dataset_version = 'n62-csharp-subtraction-v1'; domain = 'csharp'
        pair_kind = 'CODE_TO_DOC'; provenance = 'simulation'
        prompt = $prefix + 'int Delta(int first,int second){return first-second;}'
        chosen = $first; rejected = $second
    },
    [ordered]@{
        id = 'D-T2'; dataset_version = 'n62-csharp-subtraction-v1'; domain = 'csharp'
        pair_kind = 'CODE_TO_DOC'; provenance = 'simulation'
        prompt = $prefix + 'int Delta(int first,int second){return second-first;}'
        chosen = $second; rejected = $first
    }
)

# Two lines in the given order, the separator is LF, without a final LF, UTF-8 without a BOM.
$lines = $lessons | ForEach-Object { $_ | ConvertTo-Json -Compress -Depth 3 }
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$expected = $utf8NoBom.GetBytes([string]::Join("`n", $lines))
$inputPath = "$studyRoot/train.jsonl"
if (Test-Path -LiteralPath $inputPath) {
    $actual = [System.IO.File]::ReadAllBytes($inputPath)
    if (-not [System.Linq.Enumerable]::SequenceEqual([byte[]]$actual, [byte[]]$expected)) {
        throw "EXISTING_INPUT_DIFFERS: $inputPath"
    }
} else {
    [System.IO.File]::WriteAllBytes($inputPath, $expected)
}
$inputSha = (Get-FileHash -LiteralPath $inputPath -Algorithm SHA256).Hash.ToLower()

$shaPath = "$studyRoot/train.sha256"
if (Test-Path -LiteralPath $shaPath) {
    if ((Get-Content -LiteralPath $shaPath -Raw).Trim() -ne $inputSha) { throw "EXISTING_SHA_DIFFERS: $shaPath" }
} else {
    [System.IO.File]::WriteAllBytes($shaPath, $utf8NoBom.GetBytes($inputSha))
}

# One authority salt per study, shared by the arms; it does not replace the student's RNG.
$saltPath = "$studyRoot/authority-salt.bin"
if (-not (Test-Path -LiteralPath $saltPath)) {
    $salt = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($salt) } finally { $rng.Dispose() }
    [System.IO.File]::WriteAllBytes($saltPath, $salt)
}
if ((Get-Item -LiteralPath $saltPath).Length -ne 32) { throw "AUTHORITY_SALT_INVALID_LENGTH" }

function Sha([string]$p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLower() }

([ordered]@{
    experiment = 'N62-R1'
    study = 'N62-R1-01'
    queueRow = 4
    factor = 'DpoProjectLoraRecipient.RequireValid compares frozen base arrays bitwise through byte spans instead of element-wise LINQ'
    factorVersion = 'r1-bytespan-v1'
    arms = @('A','B')
    armOrder = 'A then B'
    updatesPerArm = 2
    batchSize = 1
    lessonOrder = @('D-T1','D-T2')
    noRetry = $true
    input = [ordered]@{
        path = 'train.jsonl'
        sha256 = $inputSha
        byteLength = (Get-Item -LiteralPath $inputPath).Length
        expectedPairCount = 2
        datasetVersion = 'n62-csharp-subtraction-v1'
    }
    b0 = [ordered]@{
        weightsSha256 = 'a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911'
        manifestSha256 = 'c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d'
        step = 1
        dpoApplication = 'InitialBaselineNoUpdate'
        checkpointParameterEntries = 55
        baseParameters = 39
    }
    configuration = [ordered]@{
        configFile = 'config/code-documentation/generation-v1.json'
        configFileSha256 = (Sha "$repo/config/code-documentation/generation-v1.json")
        tokenizerFile = 'config/code-documentation/tokenizer.json'
        tokenizerFileSha256 = (Sha "$repo/config/code-documentation/tokenizer.json")
    }
    sourceIdentity = [ordered]@{
        sourceManifest = '35.ExperimentsV2/Experiments/Rp01Micro/N62-R1/source-manifest.json'
        sourceManifestSha256 = (Sha "$srcRoot/source-manifest.json")
        dependencyManifestSha256 = (Sha "$hostRoot/dependency-manifest.json")
        armTrainerASha256 = (Sha "$srcRoot/A/DpoTrainer.cs")
        armTrainerBSha256 = (Sha "$srcRoot/B/DpoTrainer.cs")
    }
    binaryBoundary = 'tools/Rp01SimulationDpo/bin/Release/net9.0'
}) | ConvertTo-Json -Depth 6 | Out-File -FilePath "$studyRoot/study.json" -Encoding utf8

([ordered]@{
    provenance = 'simulation'
    authority = 'Luba work order 20.10.2026: run queue row 04 N62-R1 as an isolated A/B source copy; product code unchanged.'
    teacherCalls = 0
    externalEvaluatorCalls = 0
    studentGenerationCalls = 0
    evaluateCalls = 0
    note = 'Pairs are programmatically materialized simulation data from the card, not a new external author or admission.'
}) | ConvertTo-Json -Depth 3 | Out-File -FilePath "$studyRoot/provenance.json" -Encoding utf8

Write-Output "STUDY_PREPARED sha=$inputSha"
