$ErrorActionPreference = 'Stop'
$tcRoot = 'C:/Projects/llm_mvp_core'
$tcHost = "$tcRoot/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01"
$tcSource = "$tcRoot/12.SemanticCompiler/Translation/ContextualDictionary.cs"
$tcCopy = "$tcRoot/35.ExperimentsV2/Experiments/Rp01Micro/TTrainContext/ContextualDictionary.cs"
$tcCard = "$tcRoot/docs/plans/replanning-possible-diffs/experimets/cards/N62-training-context.md"
$tcManifest = "$tcHost/source-manifest.json"
$tcSnapshot = "$tcHost/card-snapshot.md"
foreach ($tcPath in @($tcCopy,$tcManifest,$tcSnapshot)) {
    if (Test-Path -LiteralPath $tcPath) { throw "Preserve existing input: $tcPath" }
}
$tcHash = (Get-FileHash -LiteralPath $tcSource -Algorithm SHA256).Hash.ToLowerInvariant()
if ($tcHash -ne 'e612528dafd05790ead98c0131a140b5b649dea1c031dff9fbeafcb515a2c4c4') {
    throw 'Source differs from the inspected card; do not substitute another implementation'
}
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($tcCopy)) | Out-Null
[IO.File]::Copy($tcSource,$tcCopy,$false)
[IO.File]::Copy($tcCard,$tcSnapshot,$false)
$tcFiles = @($tcCopy,"$tcHost/Runner.csproj","$tcHost/Program.cs","$tcHost/Prepare.ps1","$tcHost/Run.ps1",$tcSnapshot)
$tcRecords = foreach ($tcPath in $tcFiles) {
    [ordered]@{path=$tcPath;sha256=(Get-FileHash -LiteralPath $tcPath -Algorithm SHA256).Hash.ToLowerInvariant()}
}
$tcBody = [ordered]@{source=$tcSource;sourceSha256=$tcHash;files=@($tcRecords)}
$tcStream = [IO.File]::Open($tcManifest,[IO.FileMode]::CreateNew)
try {
    $tcBytes = [Text.Encoding]::UTF8.GetBytes(($tcBody | ConvertTo-Json -Depth 5))
    $tcStream.Write($tcBytes,0,$tcBytes.Length)
} finally { $tcStream.Dispose() }
