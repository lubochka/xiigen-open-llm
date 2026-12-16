$ErrorActionPreference = 'Stop'
# Preparation of experiment N63-INGRESS-LENGTH. There is one copy of the library, the same for the arms:
# the single factor is the admission plan in the shell before the unchanged IncrementalTrainer.
$repo = 'C:/Projects/llm_mvp_core'
$srcRoot = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/N63I/CL"
$hostRoot = "$repo/experiments-v2/RP01-MICRO/N63I"
$binBoundary = "$repo/tools/Rp01SimulationDpo/bin/Release/net9.0"
$fixture = 'C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-learning-ingress-and-retention-review/ingress/fixtures/ingress-length.json'

if (Test-Path -LiteralPath $srcRoot) { throw "SOURCE_ROOT_ALREADY_PREPARED: $srcRoot" }
if (-not (Test-Path -LiteralPath $fixture)) { throw "FIXTURE_MISSING: $fixture" }
function Sha([string]$p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLower() }

# All .cs files from 14.ContinuousLearning with relative paths, without bin/obj.
$from = "$repo/14.ContinuousLearning"
$entries = New-Object System.Collections.Generic.List[object]
$files = Get-ChildItem -LiteralPath $from -Recurse -File -Filter *.cs |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
    Sort-Object { $_.FullName.Substring($from.Length).Replace('\','/') }
foreach ($f in $files) {
    $rel = $f.FullName.Substring($from.Length).TrimStart('\','/').Replace('\','/')
    $target = Join-Path $srcRoot $rel
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath $f.FullName -Destination $target
    $entries.Add([ordered]@{
        path = $rel; sourcePath = ('14.ContinuousLearning/' + $rel)
        sourceSha256 = (Sha $f.FullName); copySha256 = (Sha $target)
    })
}

([ordered]@{
    experiment = 'N63-INGRESS-LENGTH'
    factor = 'Admission plan in the host before the unchanged IncrementalTrainer: A submits all three rows, B defers the overlength row'
    libraryCopy = '14.ContinuousLearning -> 35.ExperimentsV2/Experiments/Rp01Micro/N63I/CL'
    libraryUnchanged = $true
    fileCount = $entries.Count
    files = $entries
}) | ConvertTo-Json -Depth 5 | Out-File -FilePath "$srcRoot/../source-manifest.json" -Encoding utf8

# An explicit compilation list by the frozen composition.
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine('<Project>')
[void]$sb.AppendLine('  <ItemGroup>')
foreach ($e in $entries) { [void]$sb.AppendLine("    <Compile Include=`"$srcRoot/$($e.path)`" />") }
[void]$sb.AppendLine('  </ItemGroup>')
[void]$sb.AppendLine('</Project>')
$sb.ToString() | Out-File -FilePath "$hostRoot/Sources.ContinuousLearning.props" -Encoding utf8 -NoNewline

# The unchangeable binary boundary. The original ContinuousLearning.dll and
# Rp01SimulationDpo.dll are not connected: the first is replaced with a copy.
$dlls = @(
    'Core.dll','TensorCore.dll','Tokenizer.dll','TransformerModel.dll','TrainingLoop.dll',
    'LoRA.dll','DPO.dll','AgentInfrastructure.dll','AgentAlgorithms.dll','AutonomousLearning.dll',
    'CapabilityTraining.dll','DatasetPipeline.dll','DynamicDomains.dll','Embeddings.dll',
    'Inference.dll','ModelServer.dll','SemanticCompiler.dll','SemanticCompiler29.dll',
    'SemanticCompilerAdapter.dll','TrainableRouter.dll','VectorSearch.dll',
    '27.TranslationDomain.dll','44.DesignConversionDomain.dll',
    'Microsoft.CodeAnalysis.dll','Microsoft.CodeAnalysis.CSharp.dll','Microsoft.Data.Sqlite.dll',
    'SQLitePCLRaw.batteries_v2.dll','SQLitePCLRaw.core.dll','SQLitePCLRaw.provider.e_sqlite3.dll'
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
    excluded = @('ContinuousLearning.dll replaced by the experimental copy','Rp01SimulationDpo.dll not used')
    assemblies = $depEntries
}) | ConvertTo-Json -Depth 5 | Out-File -FilePath "$hostRoot/dependency-manifest.json" -Encoding utf8

# The data: the unchanged bytes of the assigned fixture.
New-Item -ItemType Directory -Path "$hostRoot/fixtures" -Force | Out-Null
$inputPath = "$hostRoot/fixtures/ingress-length.json"
if (-not (Test-Path -LiteralPath $inputPath)) { Copy-Item -LiteralPath $fixture -Destination $inputPath }
if ((Sha $fixture) -ne (Sha $inputPath)) { throw "FIXTURE_COPY_HASH_MISMATCH" }

([ordered]@{
    experiment = 'N63-INGRESS-LENGTH'; study = 'N63-INGRESS-LENGTH-01'; queueRow = 8
    factor = 'Explicit admission plan before TrainAsync; the length guard inside the trainer is unchanged and nothing is truncated'
    arms = @('A-full','B-bounded'); armOrder = 'A then B in one process'
    expectation = 'A: early refusal TRAINING_EXAMPLE_CONTEXT_EXCEEDED with 0 updates; B: 2 real optimizer updates'
    budget = [ordered]@{
        trainAttempts = 2; maxOptimizerUpdates = 2; scoringForwards = 20
        diagTrainExtraForwards = 0; trainingForwards = 2; trainingBackwards = 2
        dpoPairs = 0; generate = 0; warmup = 0; retries = 0 }
    input = [ordered]@{
        path = 'experiments-v2/RP01-MICRO/N63I/fixtures/ingress-length.json'
        sourceFixture = $fixture; sha256 = (Sha $inputPath)
        byteLength = (Get-Item -LiteralPath $inputPath).Length }
    libraryCopy = [ordered]@{
        root = '35.ExperimentsV2/Experiments/Rp01Micro/N63I/CL'
        fileCount = $entries.Count; unchanged = $true
        sourceManifestSha256 = (Sha "$repo/35.ExperimentsV2/Experiments/Rp01Micro/N63I/source-manifest.json") }
    dependencyManifestSha256 = (Sha "$hostRoot/dependency-manifest.json")
    binaryBoundary = 'tools/Rp01SimulationDpo/bin/Release/net9.0 without ContinuousLearning.dll and Rp01SimulationDpo.dll'
    note = 'Research base, not a restored production checkpoint; base initialization is not claimed seeded.'
}) | ConvertTo-Json -Depth 6 | Out-File -FilePath "$hostRoot/study.json" -Encoding utf8

Write-Output "N63I_PREPARED files=$($entries.Count) deps=$($depEntries.Count) fixture=$(Sha $inputPath)"
