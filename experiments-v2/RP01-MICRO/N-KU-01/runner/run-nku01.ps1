# N-KU-01 run script (experiment only). Builds the runner, runs arm A and arm B in separate fresh processes,
# then scores both arms against gold.json. Product code is only read, never edited.
# Every step appends one timed line to run-log.txt; every output file carries a UTC stamp, so no earlier output is overwritten.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File run-nku01.ps1 [-Step all|build|arms|compare] [-Out <results dir>]
param(
    [string]$Repo = 'C:\Projects\llm_mvp_core',
    [string]$Out = 'C:\Projects\llm_mvp_core\docs\plans\replanning-possible-diffs\experimets\results\2026-10-20\N-KU-01',
    [ValidateSet('all', 'build', 'arms', 'compare')][string]$Step = 'all'
)

$ErrorActionPreference = 'Continue'
Set-Location -LiteralPath $Repo
$runner = Join-Path $Repo 'experiments-v2\RP01-MICRO\N-KU-01\runner'
$dll = Join-Path $runner 'bin\Release\net9.0\NKu01Runner.dll'
$log = Join-Path $Out 'run-log.txt'
$stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMdd-HHmmss')

# Header line: when, which step, which commit, and the hash of this script itself.
$head = (& git rev-parse HEAD)
$scriptHash = (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash
$header = '{0} | start step={1} | head={2} | run-nku01.ps1 sha256={3}' -f (Get-Date).ToUniversalTime().ToString('o'), $Step, $head, $scriptHash
Add-Content -LiteralPath $log -Value $header -Encoding UTF8
Write-Host $header

# Freeze check: every file hashed in freeze-before-run.txt must still have the same bytes.
$freeze = Join-Path $Out 'freeze-before-run.txt'
if (Test-Path -LiteralPath $freeze) {
    $rows = @(Get-Content -LiteralPath $freeze | Where-Object { $_ -match '^[0-9A-F]{64}  ' })
    $changed = @()
    foreach ($row in $rows) {
        $expected = $row.Substring(0, 64)
        $path = $row.Substring(66)
        $actual = (Get-FileHash -LiteralPath (Join-Path $Repo $path) -Algorithm SHA256).Hash
        if ($actual -ne $expected) { $changed += $path }
    }
    $freezeLine = '{0} | freeze check: {1} of {2} files unchanged; changed: {3}' -f (Get-Date).ToUniversalTime().ToString('o'), ($rows.Count - $changed.Count), $rows.Count, ($(if ($changed.Count -eq 0) { 'none' } else { $changed -join ', ' }))
    Add-Content -LiteralPath $log -Value $freezeLine -Encoding UTF8
    Write-Host $freezeLine
}

# Runs one dotnet command through cmd so stdout and stderr land unchanged in one file; returns the exit code.
function Invoke-Step([string]$Name, [string]$Arguments, [string]$OutputFile) {
    $startUtc = (Get-Date).ToUniversalTime().ToString('o')
    $sw = [Diagnostics.Stopwatch]::StartNew()
    & cmd.exe /d /c "dotnet $Arguments > $OutputFile 2>&1"
    $exit = $LASTEXITCODE
    $sw.Stop()
    $line = '{0} | {1} | exit={2} | {3} ms | dotnet {4} | output={5}' -f $startUtc, $Name, $exit, [math]::Round($sw.Elapsed.TotalMilliseconds), $Arguments, (Split-Path -Leaf $OutputFile)
    Add-Content -LiteralPath $log -Value $line -Encoding UTF8
    Write-Host $line
    Get-Content -LiteralPath $OutputFile -Tail 15 | ForEach-Object { Write-Host "    $_" }
    return $exit
}

if ($Step -in 'all', 'build') {
    $code = Invoke-Step 'build' "build $runner\NKu01Runner.csproj -c Release -nologo -nodeReuse:false" (Join-Path $Out "build-$stamp.log")
    if ($code -ne 0) { Write-Host 'STEP FAILED: build'; exit 1 }
}

if ($Step -in 'all', 'arms') {
    foreach ($arm in 'A', 'B') {
        # Each arm is a separate fresh process: no JIT, Roslyn or memory state is shared between A and B.
        $code = Invoke-Step "arm $arm" "$dll --arm $arm --repo $Repo --out $Out" (Join-Path $Out "arm-$arm-$stamp.console.txt")
        if ($code -ne 0) { Write-Host "STEP FAILED: arm $arm"; exit 1 }
    }
}

if ($Step -in 'all', 'compare') {
    $code = Invoke-Step 'compare' "$dll --compare --out $Out" (Join-Path $Out "compare-$stamp.console.txt")
    if ($code -ne 0) { Write-Host 'STEP FAILED: compare'; exit 1 }
}

Write-Host "ALL REQUESTED STEPS DONE (step=$Step)"
exit 0
