# Build-local evidence. Source copies and two modified-assembly identities bind a run
# to one build; this is not a repository checksum campaign.
function Get-OwnedBuildSources {
    $files = @('Program.cs', 'Experiment.csproj', 'pre-run-manifest.json') | ForEach-Object {
        [pscustomobject]@{ live = (Join-Path $hostPath $_); snapshot = ('host/' + $_) }
    }
    $sourceRoot = Join-Path $hostPath 'src'
    $files += Get-ChildItem -LiteralPath $sourceRoot -Recurse -File | Where-Object {
        $_.FullName -notmatch '[/\\](bin|obj)[/\\]' -and $_.Extension -in @('.cs', '.csproj', '.json')
    } | ForEach-Object {
        [pscustomobject]@{ live = $_.FullName; snapshot = ('host/src/' + [System.IO.Path]::GetRelativePath($sourceRoot, $_.FullName).Replace('\', '/')) }
    }
    foreach ($name in @('P0501LearningQualificationReport.cs', 'P0501AuditCorrectionR29.cs')) {
        $files += [pscustomobject]@{ live = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P0501/src/$name"; snapshot = "linked-P0501/$name" }
    }
    return $files
}
function Save-BuildSources([string]$BuildDirectory, [string]$Timing) {
    $folder = Join-Path $BuildDirectory 'source-snapshot'
    if (Test-Path -LiteralPath $folder) { throw 'BUILD_SOURCE_SNAPSHOT_ALREADY_EXISTS' }
    $null = New-Item -ItemType Directory -Path $folder
    $records = foreach ($source in Get-OwnedBuildSources) {
        $destination = Join-Path $folder $source.snapshot
        $null = New-Item -ItemType Directory -Force -Path ([System.IO.Path]::GetDirectoryName($destination))
        $bytes = [System.IO.File]::ReadAllBytes($source.live)
        $stream = [System.IO.File]::Open($destination, 'CreateNew', 'Write', 'Read')
        try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
        [ordered]@{ live_path=$source.live; snapshot=$source.snapshot; bytes=$bytes.Length; source_last_write_utc=(Get-Item -LiteralPath $source.live).LastWriteTimeUtc }
    }
    Write-NewText (Join-Path $BuildDirectory 'source-snapshot.json') (([ordered]@{ captured_utc=[DateTimeOffset]::UtcNow; capture_timing=$Timing; files=@($records) }) | ConvertTo-Json -Depth 8)
}
function Assert-BuildSources([string]$BuildDirectory) {
    $manifest = Get-Content -LiteralPath (Join-Path $BuildDirectory 'source-snapshot.json') -Raw | ConvertFrom-Json
    $liveSources = @(Get-OwnedBuildSources)
    if ($liveSources.Count -ne $manifest.files.Count) { throw 'BUILD_SOURCE_SET_CHANGED' }
    foreach ($file in $manifest.files) {
        if (-not ($liveSources | Where-Object { $_.live -eq $file.live_path -and $_.snapshot -eq $file.snapshot })) { throw 'BUILD_SOURCE_PATH_CHANGED' }
        $saved = [System.IO.File]::ReadAllBytes((Join-Path (Join-Path $BuildDirectory 'source-snapshot') $file.snapshot))
        $current = [System.IO.File]::ReadAllBytes($file.live_path)
        if ([Convert]::ToBase64String($saved) -cne [Convert]::ToBase64String($current)) { throw "BUILD_SOURCE_CHANGED:$($file.live_path)" }
    }
}
function Save-BuildBinding([string]$BuildDirectory) {
    Assert-BuildSources $BuildDirectory
    $receiptPath = Join-Path $BuildDirectory 'process-receipt.json'
    $receipt = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json
    if ($receipt.exit_code -ne 0 -or $receipt.timed_out) { throw 'CANNOT_BIND_FAILED_BUILD' }
    $assemblies = foreach ($name in @('P05Q01Experiment.dll', 'ContinuousLearning.dll')) {
        $path = Join-Path $hostPath "bin/Release/net9.0/$name"
        [ordered]@{ path=$path; sha256=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash; bytes=(Get-Item -LiteralPath $path).Length }
    }
    Write-NewText (Join-Path $BuildDirectory 'build-binding.json') (([ordered]@{ build_id=(Split-Path $BuildDirectory -Leaf); process_receipt=$receiptPath; source_manifest=(Join-Path $BuildDirectory 'source-snapshot.json'); source_snapshot=(Join-Path $BuildDirectory 'source-snapshot'); captured_utc=[DateTimeOffset]::UtcNow; modified_assemblies=@($assemblies) }) | ConvertTo-Json -Depth 8)
}
function Get-VerifiedBuild {
    # No mutable success pointer. Later failed/incomplete builds cannot be mistaken for the selected binary.
    $directories = @(Get-ChildItem -LiteralPath (Join-Path $hostPath 'preparation') -Directory | Where-Object { $_.Name -match '^build-\d+$' } | Sort-Object { [int]($_.Name -replace '^build-', '') } -Descending)
    foreach ($directory in $directories) {
        $bindingPath = Join-Path $directory.FullName 'build-binding.json'
        if (-not (Test-Path -LiteralPath $bindingPath)) { continue }
        $binding = Get-Content -LiteralPath $bindingPath -Raw | ConvertFrom-Json
        $receipt = Get-Content -LiteralPath $binding.process_receipt -Raw | ConvertFrom-Json
        if ($receipt.exit_code -ne 0 -or $receipt.timed_out) { continue }
        Assert-BuildSources $directory.FullName
        foreach ($assembly in $binding.modified_assemblies) {
            if ((Get-FileHash -LiteralPath $assembly.path -Algorithm SHA256).Hash -cne $assembly.sha256) { throw 'CURRENT_BINARY_DIFFERS_FROM_BUILD_BINDING' }
        }
        return $binding
    }
    throw 'VERIFIABLE_SUCCESSFUL_BUILD_REQUIRED'
}
