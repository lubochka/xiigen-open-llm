# N-KU-01 order check (diagnostic, not the main result). Runs the same two arms in reverse order, B first and then A,
# each in its own fresh process, into a separate subfolder, so the main arm-A.json and arm-B.json are never overwritten.
# Purpose: separate time differences caused by process order (the first process after a build starts cold)
# from differences caused by the arm itself. Uses the already built runner; product code is only read.
param(
    [string]$Repo = 'C:\Projects\llm_mvp_core',
    [string]$Main = 'C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-20\N-KU-01'
)

$ErrorActionPreference = 'Continue'
Set-Location -LiteralPath $Repo
$out = Join-Path $Main 'order-check-BA'
$dll = Join-Path $Repo 'experiments-v2\RP01-MICRO\N-KU-01\runner\bin\Release\net9.0\NKu01Runner.dll'

# Never overwrite: an existing folder means this check already ran.
if (Test-Path -LiteralPath $out) { Write-Host "STOP: $out already exists; nothing is overwritten"; exit 1 }
New-Item -ItemType Directory -Path $out | Out-Null

# The runner reads its lessons and gold answers from its output folder, so both files are byte-copied and hash-checked.
foreach ($name in 'inputs.json', 'gold.json') {
    Copy-Item -LiteralPath (Join-Path $Main $name) -Destination (Join-Path $out $name)
    $source = (Get-FileHash -LiteralPath (Join-Path $Main $name) -Algorithm SHA256).Hash
    $copy = (Get-FileHash -LiteralPath (Join-Path $out $name) -Algorithm SHA256).Hash
    if ($source -ne $copy) { Write-Host "STOP: copy of $name differs from the main folder"; exit 1 }
}

$log = Join-Path $out 'run-log.txt'
$head = (& git rev-parse HEAD)
$scriptHash = (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash
$dllHash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
$header = '{0} | order check B then A | head={1} | run-order-check-ba.ps1 sha256={2} | NKu01Runner.dll sha256={3}' -f (Get-Date).ToUniversalTime().ToString('o'), $head, $scriptHash, $dllHash
Add-Content -LiteralPath $log -Value $header -Encoding UTF8
Write-Host $header

$steps = @(
    @('arm B', "$dll --arm B --repo $Repo --out $out", 'arm-B.console.txt'),
    @('arm A', "$dll --arm A --repo $Repo --out $out", 'arm-A.console.txt'),
    @('compare', "$dll --compare --out $out", 'compare.console.txt')
)

foreach ($step in $steps) {
    $outputFile = Join-Path $out $step[2]
    $startUtc = (Get-Date).ToUniversalTime().ToString('o')
    $sw = [Diagnostics.Stopwatch]::StartNew()
    & cmd.exe /d /c "dotnet $($step[1]) > $outputFile 2>&1"
    $exit = $LASTEXITCODE
    $sw.Stop()
    $line = '{0} | {1} | exit={2} | {3} ms | dotnet {4} | output={5}' -f $startUtc, $step[0], $exit, [math]::Round($sw.Elapsed.TotalMilliseconds), $step[1], $step[2]
    Add-Content -LiteralPath $log -Value $line -Encoding UTF8
    Write-Host $line
    Get-Content -LiteralPath $outputFile -Tail 8 | ForEach-Object { Write-Host "    $_" }
    if ($exit -ne 0) { Write-Host "STEP FAILED: $($step[0])"; exit 1 }
}

Write-Host 'ORDER CHECK DONE'
exit 0
