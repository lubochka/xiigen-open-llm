$ErrorActionPreference = 'Stop'
# Preparation of experiment N62-R2: copies of the sources, the bridge, the manifests, explicit compilation lists
# and the study. The structure is the same as in N62-R1; only the declared factor differs.
$repo = 'C:/Projects/llm_mvp_core'
$id = 'N62-R2'
$srcRoot = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/$id"
$hostRoot = "$repo/experiments-v2/RP01-MICRO/$id"
$studyRoot = "$repo/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/$id-01"
$binBoundary = "$repo/tools/Rp01SimulationDpo/bin/Release/net9.0"
$bridgeSource = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/N62-R1/Common/ContinuousLearning/N62ExperimentBridge.cs"

if (Test-Path -LiteralPath "$srcRoot/Common") { throw "SOURCE_ROOT_ALREADY_PREPARED: $srcRoot/Common" }
if (Test-Path -LiteralPath "$studyRoot/study.json") { throw "STUDY_ALREADY_PREPARED" }
if (-not (Test-Path -LiteralPath $bridgeSource)) { throw "BRIDGE_SOURCE_MISSING: $bridgeSource" }

$libs = [ordered]@{
    'TrainingLoop'       = '04.TrainingLoop'
    'DPO'                = '11.DPO'
    'ContinuousLearning' = '14.ContinuousLearning'
}
function Sha([string]$p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLower() }

$entries = New-Object System.Collections.Generic.List[object]
foreach ($lib in $libs.Keys) {
    $from = Join-Path $repo $libs[$lib]
    $to = "$srcRoot/Common/$lib"
    $files = Get-ChildItem -LiteralPath $from -Recurse -File -Filter *.cs |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        Sort-Object { $_.FullName.Substring($from.Length).Replace('\','/') }
    foreach ($f in $files) {
        $rel = $f.FullName.Substring($from.Length).TrimStart('\','/').Replace('\','/')
        $target = Join-Path $to $rel
        New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
        Copy-Item -LiteralPath $f.FullName -Destination $target
        $entries.Add([ordered]@{
            library = $lib; path = $rel; sourcePath = ($libs[$lib] + '/' + $rel)
            sourceSha256 = (Sha $f.FullName); copySha256 = (Sha $target)
        })
    }
}

# The bridge is taken from the already built and checked package N62-R1 without changes of the structure.
Copy-Item -LiteralPath $bridgeSource -Destination "$srcRoot/Common/ContinuousLearning/N62ExperimentBridge.cs"

# Arms A and B: a full copy of DpoTrainer.cs. The edit of the factor is made in B separately.
$trainerSource = "$repo/11.DPO/DpoTrainer.cs"
foreach ($arm in 'A','B') {
    New-Item -ItemType Directory -Path "$srcRoot/$arm" -Force | Out-Null
    Copy-Item -LiteralPath $trainerSource -Destination "$srcRoot/$arm/DpoTrainer.cs"
}

([ordered]@{
    experiment = $id
    factor = 'DpoTrainer.BackwardLogProbs: one local softmax scratch array per backward call instead of one per active target position'
    coreSourceRoots = $libs
    fileCount = $entries.Count
    files = $entries
    bridgeSha256 = (Sha "$srcRoot/Common/ContinuousLearning/N62ExperimentBridge.cs")
    armTrainer = [ordered]@{
        sourcePath = '11.DPO/DpoTrainer.cs'
        sourceSha256 = (Sha $trainerSource)
        aSha256 = (Sha "$srcRoot/A/DpoTrainer.cs")
        bSha256 = 'APPLIED_AFTER_FACTOR_EDIT'
    }
}) | ConvertTo-Json -Depth 6 | Out-File -FilePath "$srcRoot/source-manifest.json" -Encoding utf8

function WriteProps([string[]]$includes, [string]$file) {
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('<Project>')
    [void]$sb.AppendLine('  <ItemGroup>')
    foreach ($i in $includes) { [void]$sb.AppendLine("    <Compile Include=`"$i`" />") }
    [void]$sb.AppendLine('  </ItemGroup>')
    [void]$sb.AppendLine('</Project>')
    $sb.ToString() | Out-File -FilePath $file -Encoding utf8 -NoNewline
}
New-Item -ItemType Directory -Path $hostRoot -Force | Out-Null

WriteProps (@($entries | Where-Object { $_.library -eq 'TrainingLoop' } |
    ForEach-Object { "$srcRoot/Common/TrainingLoop/$($_.path)" })) "$hostRoot/Sources.TrainingLoop.props"

$dpoFiles = @($entries | Where-Object { $_.library -eq 'DPO' -and $_.path -ne 'DpoTrainer.cs' } |
    ForEach-Object { "$srcRoot/Common/DPO/$($_.path)" })
$dpoFiles += '$(N62SourceRoot)/$(Variant)/DpoTrainer.cs'
WriteProps $dpoFiles "$hostRoot/Sources.DPO.props"

$clFiles = @($entries | Where-Object { $_.library -eq 'ContinuousLearning' } |
    ForEach-Object { "$srcRoot/Common/ContinuousLearning/$($_.path)" })
$clFiles += "$srcRoot/Common/ContinuousLearning/N62ExperimentBridge.cs"
WriteProps $clFiles "$hostRoot/Sources.ContinuousLearning.props"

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
$depEntries = New-Object System.Collections.Generic.List[object]
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine('<Project>')
[void]$sb.AppendLine('  <ItemGroup>')
foreach ($d in $dlls) {
    $p = Join-Path $binBoundary $d
    if (-not (Test-Path -LiteralPath $p)) { throw "DEPENDENCY_MISSING: $p" }
    $name = [System.IO.Path]::GetFileNameWithoutExtension($d)
    $an = [System.Reflection.AssemblyName]::GetAssemblyName($p)
    $pk = $an.GetPublicKeyToken()
    $pkt = if ($pk -and $pk.Length -gt 0) { -join ($pk | ForEach-Object { $_.ToString('x2') }) } else { 'null' }
    $depEntries.Add([ordered]@{
        file = $d; path = ($p -replace '\\','/'); sha256 = (Sha $p)
        assemblyName = $an.Name; version = $an.Version.ToString()
        culture = if ([string]::IsNullOrEmpty($an.CultureName)) { 'neutral' } else { $an.CultureName }
        publicKeyToken = $pkt
    })
    [void]$sb.AppendLine("    <Reference Include=`"$name`">")
    [void]$sb.AppendLine("      <HintPath>$($p -replace '\\','/')</HintPath>")
    [void]$sb.AppendLine('      <Private>true</Private>')
    [void]$sb.AppendLine('    </Reference>')
}
[void]$sb.AppendLine('  </ItemGroup>')
[void]$sb.AppendLine('</Project>')
$sb.ToString() | Out-File -FilePath "$hostRoot/References.props" -Encoding utf8 -NoNewline
([ordered]@{ boundary = ($binBoundary -replace '\\','/'); count = $depEntries.Count; assemblies = $depEntries }) |
    ConvertTo-Json -Depth 5 | Out-File -FilePath "$hostRoot/dependency-manifest.json" -Encoding utf8

# Study: the same two lessons of the card, verbatim.
New-Item -ItemType Directory -Path $studyRoot -Force | Out-Null
$prefix = 'Explain in one short English sentence what the method returns. Describe argument order. Code: '
$first  = 'Returns the first argument minus the second argument.'
$second = 'Returns the second argument minus the first argument.'
$lessons = @(
    [ordered]@{ id='D-T1'; dataset_version='n62-csharp-subtraction-v1'; domain='csharp'; pair_kind='CODE_TO_DOC'
        provenance='simulation'; prompt=$prefix+'int Delta(int first,int second){return first-second;}'
        chosen=$first; rejected=$second },
    [ordered]@{ id='D-T2'; dataset_version='n62-csharp-subtraction-v1'; domain='csharp'; pair_kind='CODE_TO_DOC'
        provenance='simulation'; prompt=$prefix+'int Delta(int first,int second){return second-first;}'
        chosen=$second; rejected=$first }
)
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$expected = $utf8NoBom.GetBytes([string]::Join("`n", @($lessons | ForEach-Object { $_ | ConvertTo-Json -Compress -Depth 3 })))
$inputPath = "$studyRoot/train.jsonl"
if (Test-Path -LiteralPath $inputPath) {
    $actual = [System.IO.File]::ReadAllBytes($inputPath)
    if (-not [System.Linq.Enumerable]::SequenceEqual([byte[]]$actual, [byte[]]$expected)) { throw "EXISTING_INPUT_DIFFERS" }
} else { [System.IO.File]::WriteAllBytes($inputPath, $expected) }
$inputSha = (Get-FileHash -LiteralPath $inputPath -Algorithm SHA256).Hash.ToLower()
if (-not (Test-Path -LiteralPath "$studyRoot/train.sha256")) {
    [System.IO.File]::WriteAllBytes("$studyRoot/train.sha256", $utf8NoBom.GetBytes($inputSha))
}
$saltPath = "$studyRoot/authority-salt.bin"
if (-not (Test-Path -LiteralPath $saltPath)) {
    $salt = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($salt) } finally { $rng.Dispose() }
    [System.IO.File]::WriteAllBytes($saltPath, $salt)
}

([ordered]@{
    experiment = $id; study = "$id-01"; queueRow = 5
    factor = 'DpoTrainer.BackwardLogProbs allocates one local softmax scratch array per backward call instead of one per active shifted target position'
    factorVersion = 'r2-single-scratch-v1'
    arms = @('A','B'); armOrder = 'A then B'; updatesPerArm = 2; batchSize = 1
    lessonOrder = @('D-T1','D-T2'); noRetry = $true
    input = [ordered]@{ path='train.jsonl'; sha256=$inputSha
        byteLength=(Get-Item -LiteralPath $inputPath).Length; expectedPairCount=2
        datasetVersion='n62-csharp-subtraction-v1' }
    b0 = [ordered]@{
        weightsSha256='a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911'
        manifestSha256='c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d'
        step=1; dpoApplication='InitialBaselineNoUpdate'; checkpointParameterEntries=55; baseParameters=39 }
    configuration = [ordered]@{
        configFile='config/code-documentation/generation-v1.json'
        configFileSha256=(Sha "$repo/config/code-documentation/generation-v1.json")
        tokenizerFile='config/code-documentation/tokenizer.json'
        tokenizerFileSha256=(Sha "$repo/config/code-documentation/tokenizer.json") }
    sourceIdentity = [ordered]@{
        sourceManifestSha256=(Sha "$srcRoot/source-manifest.json")
        dependencyManifestSha256=(Sha "$hostRoot/dependency-manifest.json")
        armTrainerASha256=(Sha "$srcRoot/A/DpoTrainer.cs")
        armTrainerBSha256=(Sha "$srcRoot/B/DpoTrainer.cs") }
    binaryBoundary = 'tools/Rp01SimulationDpo/bin/Release/net9.0'
}) | ConvertTo-Json -Depth 6 | Out-File -FilePath "$studyRoot/study.json" -Encoding utf8

([ordered]@{
    provenance='simulation'
    authority='Luba work order 20.10.2026: run queue row 05 N62-R2 as an isolated A/B source copy; product code unchanged.'
    teacherCalls=0; externalEvaluatorCalls=0; studentGenerationCalls=0; evaluateCalls=0
    note='Pairs are programmatically materialized simulation data from the card, not a new external author or admission.'
}) | ConvertTo-Json -Depth 3 | Out-File -FilePath "$studyRoot/provenance.json" -Encoding utf8

Write-Output "R2_PREPARED files=$($entries.Count) deps=$($depEntries.Count) sha=$inputSha"
