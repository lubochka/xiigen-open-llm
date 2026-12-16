$ErrorActionPreference = 'Stop'
# Preparation of N62-R1, step 2: copies of the sources, manifests and explicit compilation lists.
# A repeated launch is forbidden: an existing Source-root means that the preparation has already taken place.
$repo = 'C:/Projects/llm_mvp_core'
$srcRoot = "$repo/35.ExperimentsV2/Experiments/Rp01Micro/N62-R1"
$hostRoot = "$repo/experiments-v2/RP01-MICRO/N62-R1"
$binBoundary = "$repo/tools/Rp01SimulationDpo/bin/Release/net9.0"

if (Test-Path -LiteralPath "$srcRoot/Common") { throw "SOURCE_ROOT_ALREADY_PREPARED: $srcRoot/Common" }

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
            library = $lib
            path = $rel
            sourcePath = ($libs[$lib] + '/' + $rel)
            sourceSha256 = (Sha $f.FullName)
            copySha256 = (Sha $target)
        })
    }
}

# Arms A and B: a full copy of DpoTrainer.cs. The edit of one factor is made in B separately.
$trainerSource = "$repo/11.DPO/DpoTrainer.cs"
foreach ($arm in 'A','B') {
    New-Item -ItemType Directory -Path "$srcRoot/$arm" -Force | Out-Null
    Copy-Item -LiteralPath $trainerSource -Destination "$srcRoot/$arm/DpoTrainer.cs"
}

# The source manifest: a sorted explicit list with the hashes of the source and of the copy.
$manifest = [ordered]@{
    experiment = 'N62-R1'
    factor = 'DpoProjectLoraRecipient.RequireValid: bitwise byte-span comparison of frozen base arrays'
    coreSourceRoots = $libs
    fileCount = $entries.Count
    files = $entries
    armTrainer = [ordered]@{
        sourcePath = '11.DPO/DpoTrainer.cs'
        sourceSha256 = (Sha $trainerSource)
        aSha256 = (Sha "$srcRoot/A/DpoTrainer.cs")
        bSha256 = 'APPLIED_AFTER_FACTOR_EDIT'
    }
}
$manifest | ConvertTo-Json -Depth 6 | Out-File -FilePath "$srcRoot/source-manifest.json" -Encoding utf8

# Explicit compilation lists. Absolute paths, one Compile Include per file.
function WriteProps([string]$lib, [string[]]$includes, [string]$file) {
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('<Project>')
    [void]$sb.AppendLine('  <ItemGroup>')
    foreach ($i in $includes) { [void]$sb.AppendLine("    <Compile Include=`"$i`" />") }
    [void]$sb.AppendLine('  </ItemGroup>')
    [void]$sb.AppendLine('</Project>')
    $sb.ToString() | Out-File -FilePath $file -Encoding utf8 -NoNewline
}

$tlFiles = $entries | Where-Object { $_.library -eq 'TrainingLoop' } | ForEach-Object { "$srcRoot/Common/TrainingLoop/$($_.path)" }
WriteProps 'TrainingLoop' $tlFiles "$hostRoot/Sources.TrainingLoop.props"

# DPO: all the shared files except DpoTrainer.cs; the file of the selected arm is used instead of it.
$dpoFiles = $entries | Where-Object { $_.library -eq 'DPO' -and $_.path -ne 'DpoTrainer.cs' } |
    ForEach-Object { "$srcRoot/Common/DPO/$($_.path)" }
$dpoFiles += '$(N62SourceRoot)/$(Variant)/DpoTrainer.cs'
WriteProps 'DPO' $dpoFiles "$hostRoot/Sources.DPO.props"

# ContinuousLearning: all the shared files plus the shared bridge.
$clFiles = $entries | Where-Object { $_.library -eq 'ContinuousLearning' } |
    ForEach-Object { "$srcRoot/Common/ContinuousLearning/$($_.path)" }
$clFiles += "$srcRoot/Common/ContinuousLearning/N62ExperimentBridge.cs"
WriteProps 'ContinuousLearning' $clFiles "$hostRoot/Sources.ContinuousLearning.props"

# References to the unchangeable binary boundary: 27 DLLs, an explicit HintPath, Private=true.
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
    # Reading PE metadata does not execute the code of the assembly.
    $an = [System.Reflection.AssemblyName]::GetAssemblyName($p)
    $pk = $an.GetPublicKeyToken()
    $pkt = if ($pk -and $pk.Length -gt 0) { -join ($pk | ForEach-Object { $_.ToString('x2') }) } else { 'null' }
    $depEntries.Add([ordered]@{
        file = $d
        path = ($p -replace '\\','/')
        sha256 = (Sha $p)
        assemblyName = $an.Name
        version = $an.Version.ToString()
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
    boundary = ($binBoundary -replace '\\','/')
    count = $depEntries.Count
    assemblies = $depEntries
}) | ConvertTo-Json -Depth 5 | Out-File -FilePath "$hostRoot/dependency-manifest.json" -Encoding utf8

Write-Output "SOURCES_PREPARED files=$($entries.Count) deps=$($depEntries.Count)"
