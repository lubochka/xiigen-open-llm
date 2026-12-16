$ErrorActionPreference = 'Stop'

$planRepository = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'Documents\xiigen'
$documentsDirectory = Join-Path $planRepository 'llm mvp\design to code session'
$patterns = @(
    '09.09.26WorkLeft-00-*.md',
    '09.09.26WorkLeft-02-teaching-chinese-model.md',
    '09.09.26WorkLeft-05-branch-reconciliation-codex-dpo-implementation.md',
    '09.09.26WorkLeft-INTEGRATION-01-training-into-work-program.md',
    '09.09.26WorkLeft-REPORT-01-progress.md',
    '09.09.26WorkLeft-PLAN-HUMAN-01.md',
    '09.09.26WorkLeft-PRIKAZ-1808-poryadok-deystviy.md',
    '09.09.26WorkLeft-RAG-00-usage-guide.md',
    '09.09.26WorkLeft-RAG-MASTER-INDEX.md',
    '09.09.26WorkLeft-RESEARCH-03-dpo-algorithm-conformance.md'
)

$files = @(
    foreach ($pattern in $patterns) {
        Get-ChildItem -Path (Join-Path $documentsDirectory $pattern) -File
    }
)

if ($files.Count -ne 10) {
    throw "Expected 10 WorkLeft documents, found $($files.Count)."
}

$crBytes = 0
$unbalancedFences = New-Object System.Collections.Generic.List[string]
$unresolvedLinks = New-Object System.Collections.Generic.List[string]

foreach ($file in $files) {
    $crBytes += @([System.IO.File]::ReadAllBytes($file.FullName) | Where-Object { $_ -eq 13 }).Count

    $openFences = New-Object System.Collections.Generic.List[string]
    foreach ($line in [System.IO.File]::ReadAllLines($file.FullName)) {
        if ($line -match '^\s*(`{3,}|~{3,})') {
            $marker = $Matches[1]
            if ($openFences.Count -gt 0) {
                $top = $openFences[$openFences.Count - 1]
                if ($top[0] -eq $marker[0] -and $top.Length -le $marker.Length) {
                    $openFences.RemoveAt($openFences.Count - 1)
                    continue
                }
            }

            $openFences.Add($marker)
        }
    }

    if ($openFences.Count -ne 0) {
        $unbalancedFences.Add($file.Name)
    }

    $text = [System.IO.File]::ReadAllText($file.FullName)
    $linkTargets = New-Object System.Collections.Generic.List[string]
    foreach ($match in [regex]::Matches($text, '#\[\[file:([^\]\r\n]+)\]\]')) {
        $linkTargets.Add($match.Groups[1].Value)
    }
    foreach ($match in [regex]::Matches($text, '(?<!!)\[[^\]\r\n]*\]\(([^)\r\n]+)\)')) {
        $linkTargets.Add($match.Groups[1].Value)
    }

    foreach ($rawTarget in $linkTargets) {
        $target = $rawTarget.Trim().Trim('<', '>')
        if ($target -match '^(https?:|mailto:|#)') {
            continue
        }

        $target = ($target -replace '[#?].*$', '').Trim()
        if ([string]::IsNullOrWhiteSpace($target)) {
            continue
        }

        $sameDirectoryTarget = Join-Path $file.DirectoryName $target
        $repositoryRelativeTarget = Join-Path $planRepository $target
        if (-not (Test-Path -LiteralPath $sameDirectoryTarget -PathType Leaf) -and
            -not (Test-Path -LiteralPath $repositoryRelativeTarget -PathType Leaf)) {
            $unresolvedLinks.Add("$($file.Name) -> $rawTarget")
        }
    }
}

$diffCheckOutput = & git -C $planRepository diff --check -- 'llm mvp/design to code session' 2>&1
$diffCheckExitCode = $LASTEXITCODE

Write-Output "FILES=$($files.Count)"
Write-Output "CR_BYTES=$crBytes"
Write-Output "OPEN_FENCE_FILES=$($unbalancedFences.Count)"
Write-Output "UNRESOLVED_CROSS_LINKS=$($unresolvedLinks.Count)"
Write-Output "DIFF_CHECK_EXIT=$diffCheckExitCode"

if ($unbalancedFences.Count -gt 0) {
    $unbalancedFences | ForEach-Object { Write-Output "OPEN_FENCE $_" }
}
if ($unresolvedLinks.Count -gt 0) {
    $unresolvedLinks | ForEach-Object { Write-Output "UNRESOLVED_LINK $_" }
}
if ($diffCheckExitCode -ne 0) {
    $diffCheckOutput | ForEach-Object { Write-Output "DIFF_CHECK $_" }
}

if ($crBytes -ne 0 -or $unbalancedFences.Count -ne 0 -or $unresolvedLinks.Count -ne 0 -or $diffCheckExitCode -ne 0) {
    throw 'PLAN_VALIDATION=FAILED'
}

Write-Output 'PLAN_VALIDATION=PASSED'
