# The only entry point of experiment P80-PRIMARY-01, subcase P80.1.
# The order: an exclusive claim -> a check that there is no terminal receipt ->
# a Release build -> one run -> a machine check of the only factor ->
# the terminal return code. The permanent claim protects from a second paid attempt.
$ErrorActionPreference = 'Stop'

$hostRoot   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P8001'
$resultRoot = Join-Path $hostRoot 'results/attempt-0001'
$utf8       = [Text.UTF8Encoding]::new($false)
New-Item -ItemType Directory -Force -Path $resultRoot | Out-Null

# A two-level protection, as the passport requires:
#  1) the exclusive claim: the file is opened without shared access, so a second
#     simultaneous run of this experiment physically does not start;
#  2) the terminal receipt: if the result is already paid for, the run is not reissued.
# The claim is opened before the build and is not deleted; records about attempts are appended.
$claimPath = Join-Path $resultRoot 'execution.claim'
$claim = [IO.File]::Open($claimPath, 'OpenOrCreate', 'Write', 'None')
$claim.Seek(0, 'End') | Out-Null
try {
    $binding = @{
        provider                 = 'Bash/PowerShell exec'
        pid                      = $PID
        start_utc                = [DateTimeOffset]::UtcNow.ToString('O')
        host                     = $hostRoot
        result                   = $resultRoot
        experiment_id            = 'P80-PRIMARY-01'
        subcase                  = 'P80.1'
        build_deadline_seconds   = 600
        runtime_deadline_seconds = 1200
        total_deadline_seconds   = 1800
    }
    $bytes = $utf8.GetBytes((($binding | ConvertTo-Json -Compress) + "`n"))
    $claim.Write($bytes, 0, $bytes.Length)
    $claim.Flush($true)

    # The terminal receipt of this ID and of the assigned directory: we do not reissue a paid attempt.
    foreach ($receipt in @('status.json', 'metrics.json')) {
        if (Test-Path -LiteralPath (Join-Path $resultRoot $receipt)) {
            throw "Existing terminal receipt $receipt in $resultRoot - inspect it and continue its recorded stage explicitly; no automatic repeat."
        }
    }

    $totalSw = [Diagnostics.Stopwatch]::StartNew()

    # ── The build ─────────────────────────────────────────────────────────────
    $buildSw = [Diagnostics.Stopwatch]::StartNew()
    & dotnet build (Join-Path $hostRoot 'Experiment.csproj') -c Release --nologo -v minimal 2>&1 |
        Tee-Object -FilePath (Join-Path $resultRoot 'build.log')
    $buildCode = $LASTEXITCODE
    $buildSw.Stop()
    [IO.File]::WriteAllText((Join-Path $resultRoot 'build-stage.json'),
        (@{ exit_code = $buildCode; seconds = [Math]::Round($buildSw.Elapsed.TotalSeconds, 3); deadline_seconds = 600; within_deadline = ($buildSw.Elapsed.TotalSeconds -le 600) } | ConvertTo-Json), $utf8)
    if ($buildCode -ne 0) { exit $buildCode }

    # ── One run ───────────────────────────────────────────────────────────────
    $runSw = [Diagnostics.Stopwatch]::StartNew()
    & dotnet (Join-Path $hostRoot 'bin/Release/net9.0/P8001Experiment.dll') $resultRoot 2>&1 |
        Tee-Object -FilePath (Join-Path $resultRoot 'run.log')
    $runCode = $LASTEXITCODE
    $runSw.Stop()
    $totalSw.Stop()

    # ── The machine check of the only factor against the code with comments taken off ──
    function Get-ArmBody([string[]]$lines, [string]$tag) {
        $b = -1; $e = -1
        for ($i = 0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -like "*ARM-$tag-BEGIN*") { $b = $i }
            elseif ($lines[$i] -like "*ARM-$tag-END*") { $e = $i }
        }
        if ($b -lt 0 -or $e -lt 0) { throw "sentinel ARM-$tag not found in Program.cs" }
        $body = New-Object System.Collections.Generic.List[string]
        for ($i = $b + 1; $i -lt $e; $i++) {
            $t = ($lines[$i] -replace '//.*$', '').Trim()
            if ($t -ne '') { $body.Add($t) }
        }
        return $body.ToArray()
    }

    $progLines = Get-Content -LiteralPath (Join-Path $hostRoot 'Program.cs') -Encoding UTF8
    $armA = Get-ArmBody $progLines 'A'
    $armB = Get-ArmBody $progLines 'B'
    $armANorm = @($armA | ForEach-Object { $_ -replace 'ArmA', 'ARM' })
    $armBNorm = @($armB | ForEach-Object { $_ -replace 'ArmB', 'ARM' })
    $diff = @(Compare-Object -ReferenceObject $armANorm -DifferenceObject $armBNorm -SyncWindow 40 |
              ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" })

    $allowedPattern = '(rowNumerator =|rowDenominator =|return new ArmReport)'
    $unexpected = @($diff | Where-Object { $_ -notmatch $allowedPattern })
    $forbidden  = @('Predict', 'Train(', 'detector', 'GenerateSynthetic')
    $leaks = New-Object System.Collections.Generic.List[string]
    foreach ($tok in $forbidden) {
        if (($armA -join "`n") -like "*$tok*") { $leaks.Add("armA:$tok") }
        if (($armB -join "`n") -like "*$tok*") { $leaks.Add("armB:$tok") }
    }

    [IO.File]::WriteAllText((Join-Path $resultRoot 'single-factor-check.json'), (@{
        source_file                 = 'Program.cs'
        comments_stripped           = $true
        arm_a_statements            = $armA.Count
        arm_b_statements            = $armB.Count
        differing_lines             = $diff
        differing_line_count        = $diff.Count
        allowed_difference_pattern  = $allowedPattern
        unexpected_differences      = $unexpected
        single_factor_proven        = ($unexpected.Count -eq 0)
        model_call_tokens_in_arms   = $leaks.ToArray()
        arms_touch_classifier       = ($leaks.Count -ne 0)
    } | ConvertTo-Json -Depth 6), $utf8)

    [IO.File]::WriteAllText((Join-Path $resultRoot 'entry-exit.json'), (@{
        exit_code                = $runCode
        finished_utc             = [DateTimeOffset]::UtcNow.ToString('O')
        build_seconds            = [Math]::Round($buildSw.Elapsed.TotalSeconds, 3)
        runtime_seconds          = [Math]::Round($runSw.Elapsed.TotalSeconds, 3)
        total_seconds            = [Math]::Round($totalSw.Elapsed.TotalSeconds, 3)
        build_deadline_seconds   = 600
        runtime_deadline_seconds = 1200
        total_deadline_seconds   = 1800
        within_all_deadlines     = (($buildSw.Elapsed.TotalSeconds -le 600) -and ($runSw.Elapsed.TotalSeconds -le 1200) -and ($totalSw.Elapsed.TotalSeconds -le 1800))
    } | ConvertTo-Json), $utf8)

    exit $runCode
}
finally { $claim.Dispose() }
