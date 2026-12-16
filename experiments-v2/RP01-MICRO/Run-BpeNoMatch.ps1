$ErrorActionPreference = 'Stop'
$bpeSource = 'C:/Users/usr01/Documents/xiigen/llm mvp/design to code session/replanning/possibleDifs/2026-10-20-training-state-and-experiment-audit/experiments/bpe-copy/scaffold'
$bpePackage = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/BPE01'
$bpeResults = 'C:/Projects/llm_mvp_core/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/BPE-NO-MATCH-COPY-01'
$bpeArtifact = 'experiments-v2/RP01-MICRO/BPE-NO-MATCH-COPY-01'
$bpeFiles = @(
    'run.py'
    'compare.py'
    'experiment.json'
    '35.ExperimentsV2/Experiments/Rp01Micro/BPE-NO-MATCH-COPY-01/Runner.csproj'
    "$bpeArtifact/Program.cs"
    "$bpeArtifact/source-copy-manifest.json"
    "$bpeArtifact/one-factor.diff"
    "$bpeArtifact/src/01.Tokenizer/BpeTokenizer.cs"
    "$bpeArtifact/src/01.Tokenizer/RegexSplitter.cs"
)
if (-not (Test-Path -LiteralPath $bpePackage)) {
    foreach ($bpeRelative in $bpeFiles) {
        $bpeTarget = Join-Path $bpePackage $bpeRelative
        New-Item -ItemType Directory -Path (Split-Path -Parent $bpeTarget) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $bpeSource $bpeRelative) -Destination $bpeTarget
    }
}
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
& 'C:/Python314/python.exe' (Join-Path $bpePackage 'run.py') --results-root $bpeResults
if ($LASTEXITCODE -ne 0) { throw "EXPERIMENT_INCOMPLETE: $LASTEXITCODE; preserve logs; no retry" }
& 'C:/Python314/python.exe' (Join-Path $bpePackage 'compare.py') --results-root $bpeResults
if ($LASTEXITCODE -ne 0) { throw "COMPARISON_FAILED: $LASTEXITCODE; do not rerun training" }
