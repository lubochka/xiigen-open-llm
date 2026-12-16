$ErrorActionPreference = 'Stop'
# Preparation of experiment LF-03. The differences from R1/R2/E-OPT-STEP: a fourth full copy,
# of TensorCore; the reference to TensorCore.dll is excluded; the input is one unchanged set.
$repo = 'C:/Projects/llm_mvp_core'
$id = 'LF-03'
$srcRoot = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/$id"
$hostRoot = "$repo/experiments-v2/RP01-MICRO/$id"
$studyRoot = "$repo/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/$id-01"
$binBoundary = "$repo/tools/Rp01SimulationDpo/bin/Release/net9.0"
$bridgeSource = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/N62-R1/Common/ContinuousLearning/N62ExperimentBridge.cs"
$fixture = 'C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-signal-and-cost-audit/fixtures/csharp-one-pair.jsonl'

if (Test-Path -LiteralPath "$srcRoot/Common") { throw "SOURCE_ROOT_ALREADY_PREPARED" }
if (Test-Path -LiteralPath "$studyRoot/study.json") { throw "STUDY_ALREADY_PREPARED" }
if (-not (Test-Path -LiteralPath $fixture)) { throw "FIXTURE_MISSING: $fixture" }

$libs = [ordered]@{
    'TensorCore'         = '00.TensorCore'
    'TrainingLoop'       = '04.TrainingLoop'
    'DPO'                = '11.DPO'
    'ContinuousLearning' = '14.ContinuousLearning'
}
# The files from the arm. Tensor.cs carries the factor; DpoTrainer.cs in LF-03 is the same in the arms.
$armFiles = [ordered]@{
    'TensorCore' = @('Core/Tensor.cs')
    'DPO'        = @('DpoTrainer.cs')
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
            fromArm = ($armFiles.Contains($lib) -and $armFiles[$lib] -contains $rel)
        })
    }
}
$tensorCoreCount = @($entries | Where-Object { $_.library -eq 'TensorCore' }).Count

Copy-Item -LiteralPath $bridgeSource -Destination "$srcRoot/Common/ContinuousLearning/N62ExperimentBridge.cs"

$armSources = [ordered]@{
    'Core/Tensor.cs' = "$repo/00.TensorCore/Core/Tensor.cs"
    'DpoTrainer.cs'  = "$repo/11.DPO/DpoTrainer.cs"
}
foreach ($arm in 'A','B') {
    foreach ($rel in $armSources.Keys) {
        $target = "$srcRoot/$arm/$rel"
        New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
        Copy-Item -LiteralPath $armSources[$rel] -Destination $target
    }
}
$armRecord = [ordered]@{}
foreach ($rel in $armSources.Keys) {
    $armRecord[$rel] = [ordered]@{
        sourceSha256 = (Sha $armSources[$rel]); aSha256 = (Sha "$srcRoot/A/$rel")
        bSha256 = if ($rel -eq 'Core/Tensor.cs') { 'APPLIED_AFTER_FACTOR_EDIT' } else { (Sha "$srcRoot/B/$rel") }
    }
}

([ordered]@{
    experiment = $id
    factor = 'TensorCore Tensor.Backward(Tensor): one copy of the initial gradient instead of two; the TensorStorage protective copy stays'
    coreSourceRoots = $libs
    armFiles = $armFiles
    fileCount = $entries.Count
    tensorCoreFileCount = $tensorCoreCount
    files = $entries
    bridgeSha256 = (Sha "$srcRoot/Common/ContinuousLearning/N62ExperimentBridge.cs")
    armSources = $armRecord
}) | ConvertTo-Json -Depth 7 | Out-File -FilePath "$srcRoot/source-manifest.json" -Encoding utf8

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

$tcFiles = @($entries | Where-Object { $_.library -eq 'TensorCore' -and -not $_.fromArm } |
    ForEach-Object { "$srcRoot/Common/TensorCore/$($_.path)" })
$tcFiles += '$(N62SourceRoot)/$(Variant)/Core/Tensor.cs'
WriteProps $tcFiles "$hostRoot/Sources.TensorCore.props"

WriteProps (@($entries | Where-Object { $_.library -eq 'TrainingLoop' } |
    ForEach-Object { "$srcRoot/Common/TrainingLoop/$($_.path)" })) "$hostRoot/Sources.TrainingLoop.props"

$dpoFiles = @($entries | Where-Object { $_.library -eq 'DPO' -and -not $_.fromArm } |
    ForEach-Object { "$srcRoot/Common/DPO/$($_.path)" })
$dpoFiles += '$(N62SourceRoot)/$(Variant)/DpoTrainer.cs'
WriteProps $dpoFiles "$hostRoot/Sources.DPO.props"

$clFiles = @($entries | Where-Object { $_.library -eq 'ContinuousLearning' } |
    ForEach-Object { "$srcRoot/Common/ContinuousLearning/$($_.path)" })
$clFiles += "$srcRoot/Common/ContinuousLearning/N62ExperimentBridge.cs"
WriteProps $clFiles "$hostRoot/Sources.ContinuousLearning.props"

# In LF-03 TensorCore.dll is excluded: a local project replaces it.
$dlls = @(
    '27.TranslationDomain.dll','44.DesignConversionDomain.dll',
    'AgentAlgorithms.dll','AgentInfrastructure.dll','AutonomousLearning.dll',
    'CapabilityTraining.dll','Core.dll','DatasetPipeline.dll','DynamicDomains.dll',
    'Embeddings.dll','Inference.dll','LoRA.dll',
    'Microsoft.CodeAnalysis.CSharp.dll','Microsoft.CodeAnalysis.dll','Microsoft.Data.Sqlite.dll',
    'ModelServer.dll','SemanticCompiler.dll','SemanticCompiler29.dll','SemanticCompilerAdapter.dll',
    'SQLitePCLRaw.batteries_v2.dll','SQLitePCLRaw.core.dll','SQLitePCLRaw.provider.e_sqlite3.dll',
    'Tokenizer.dll','TrainableRouter.dll','TransformerModel.dll','VectorSearch.dll'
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
([ordered]@{
    boundary = ($binBoundary -replace '\\','/'); count = $depEntries.Count
    excluded = @('TensorCore.dll replaced by the local experimental project')
    assemblies = $depEntries
}) | ConvertTo-Json -Depth 5 | Out-File -FilePath "$hostRoot/dependency-manifest.json" -Encoding utf8

# The input: the unchanged bytes of the assigned set, without reserialisation.
$inputPath = "$hostRoot/train.jsonl"
$fixtureBytes = [System.IO.File]::ReadAllBytes($fixture)
if (Test-Path -LiteralPath $inputPath) {
    $actual = [System.IO.File]::ReadAllBytes($inputPath)
    if (-not [System.Linq.Enumerable]::SequenceEqual([byte[]]$actual, [byte[]]$fixtureBytes)) { throw "EXISTING_INPUT_DIFFERS" }
} else {
    Copy-Item -LiteralPath $fixture -Destination $inputPath
}
$inputSha = Sha $inputPath
if ((Sha $fixture) -ne $inputSha) { throw "FIXTURE_COPY_HASH_MISMATCH" }
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
if (-not (Test-Path -LiteralPath "$hostRoot/train.sha256")) {
    [System.IO.File]::WriteAllBytes("$hostRoot/train.sha256", $utf8NoBom.GetBytes($inputSha))
}

New-Item -ItemType Directory -Path $studyRoot -Force | Out-Null
$saltPath = "$studyRoot/authority-salt.bin"
if (-not (Test-Path -LiteralPath $saltPath)) {
    $salt = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($salt) } finally { $rng.Dispose() }
    [System.IO.File]::WriteAllBytes($saltPath, $salt)
}

([ordered]@{
    experiment = $id; study = "$id-01"; queueRow = 7
    factor = 'Tensor.Backward(Tensor) line 99: Grad = new Tensor(initialGradient.Data, ...) instead of initialGradient.Data.ToArray(); TensorStorage still keeps its own copy'
    factorVersion = 'lf03-single-initial-gradient-copy-v1'
    arms = @('A','B'); armOrder = 'A then B'; updatesPerArm = 1; batchSize = 1
    lessonCount = 1; noRetry = $true
    diagTrainPolicyForwardsPerArm = 2
    input = [ordered]@{
        path = 'experiments-v2/RP01-MICRO/LF-03/train.jsonl'
        sourceFixture = $fixture
        sha256 = $inputSha
        byteLength = (Get-Item -LiteralPath $inputPath).Length
        expectedPairCount = 1
        pairId = 'simulation-csharp-doc-f06-008'
        datasetVersion = 'rp01-simulation-csharp-code-to-doc-500-v1'
        note = 'Exact bytes of the assigned fixture; not re-serialized and no new provenance invented.'
    }
    b0 = [ordered]@{
        weightsSha256='a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911'
        manifestSha256='c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d'
        step=1; dpoApplication='InitialBaselineNoUpdate'; checkpointParameterEntries=55; baseParameters=39 }
    configuration = [ordered]@{
        configFileSha256=(Sha "$repo/config/code-documentation/generation-v1.json")
        tokenizerFileSha256=(Sha "$repo/config/code-documentation/tokenizer.json") }
    sourceIdentity = [ordered]@{
        sourceManifestSha256=(Sha "$srcRoot/source-manifest.json")
        dependencyManifestSha256=(Sha "$hostRoot/dependency-manifest.json")
        tensorCoreFileCount=$tensorCoreCount }
    binaryBoundary = 'tools/Rp01SimulationDpo/bin/Release/net9.0 without TensorCore.dll'
}) | ConvertTo-Json -Depth 6 | Out-File -FilePath "$studyRoot/study.json" -Encoding utf8

([ordered]@{
    provenance='simulation'
    authority='Luba work order 20.10.2026: run queue row 07 LF-03 as an isolated A/B source copy; product code unchanged.'
    teacherCalls=0; externalEvaluatorCalls=0; studentGenerationCalls=0; evaluateCalls=0
    csharpRuntimeVerified=$false
    note='Original csharp_runtime_verified=false of the fixture is preserved as is.'
}) | ConvertTo-Json -Depth 3 | Out-File -FilePath "$studyRoot/provenance.json" -Encoding utf8

Write-Output "LF03_PREPARED files=$($entries.Count) tensorcore=$tensorCoreCount deps=$($depEntries.Count) sha=$inputSha"
