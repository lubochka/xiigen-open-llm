# Negative controls of the checker of saved statements.
#
# Why this is needed: a checker that accepts everything proves nothing.
# Therefore we make SEPARATE COPIES of the saved files, introduce into each one
# minimal corruption with an expected refusal named IN ADVANCE, and run them through
# THE SAME working checker. The original files of the attempt are not changed.
#
# There is no training and no model calls here: only copying and editing numbers in the copies.

$ErrorActionPreference = 'Stop'
$root     = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1101/results'
$attempt  = Join-Path $root 'attempt-0001'
$outRoot  = Join-Path $root 'codex-review-2026-11-08/negative-controls'
$verifier = Join-Path $root 'codex-review-2026-11-08/verify-saved-claims.ps1'

function Write-EvidenceText {
    # Writes text evidence AT ONCE in a form fit for publication:
    # UTF-8 encoding without a byte order mark, LF line endings, without trailing spaces.
    # The copies of the inputs of the negative controls are our evidence too, the format is the same.
    param([string]$Path, [string]$Text)
    $norm = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $norm = (($norm -split "`n") | ForEach-Object { $_ -replace '[ \t]+$', '' }) -join "`n"
    if (-not $norm.EndsWith("`n")) { $norm += "`n" }
    [System.IO.File]::WriteAllText($Path, $norm, (New-Object System.Text.UTF8Encoding($false)))
}

# Each case: a name, the human meaning of the corruption and the control expected to refuse.
$cases = @(
  @{ id='mutant-1-coordinate-count'; why='число изменённых чисел таблицы занижено с 1088 до 1080 при прежних 17 строках';
     expect='ROWS_TIMES_COLUMNS_MATCH_COORDINATES' }
  @{ id='mutant-2-failed-control-hidden'; why='один обязательный контроль объявлен непрошедшим, но общий признак принятия оставлен прежним';
     expect='MANDATORY_CONTROL_ACCEPTANCE_CONSISTENT' }
  @{ id='mutant-3-arm-a-moved'; why='у плеча A подменён один логарифм вероятности в панели «после», то есть состояние будто бы сдвинулось';
     expect='ARM_A_PANEL_IDENTICAL_BEFORE_AFTER' }
  @{ id='mutant-4-lesson-prompt-byte'; why='в учебном запросе T1 подменён один номер знака: 57 («9») на 56 («8»)';
     expect='REACHABLE_ROWS_FROM_PROMPT_BYTES' }
)

$results = @()
foreach ($c in $cases) {
    $dir = Join-Path $outRoot $c.id
    if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $dir 'audit-correction-r29') -Force | Out-Null
    foreach ($f in @('status.json','before.json','after.json','arms.json')) {
        Copy-Item -LiteralPath (Join-Path $attempt $f) -Destination (Join-Path $dir $f) -Force
    }
    Copy-Item -LiteralPath (Join-Path $attempt 'audit-correction-r29/corrected-receipt.json') `
              -Destination (Join-Path $dir 'audit-correction-r29/corrected-receipt.json') -Force

    switch ($c.id) {
      'mutant-1-coordinate-count' {
          # We understate the number of changed coordinates only in the copy of arms.json.
          $p = Join-Path $dir 'arms.json'; $o = Get-Content -LiteralPath $p -Raw | ConvertFrom-Json
          $o.totals.arm_b.ChangedCoordinates = 1080
          Write-EvidenceText -Path $p -Text ($o | ConvertTo-Json -Depth 20)
      }
      'mutant-2-failed-control-hidden' {
          # One mandatory control did not pass, but the common result is left accepted.
          $p = Join-Path $dir 'audit-correction-r29/corrected-receipt.json'; $o = Get-Content -LiteralPath $p -Raw | ConvertFrom-Json
          $o.receipt.MandatoryControls[1].Passed = $false
          Write-EvidenceText -Path $p -Text ($o | ConvertTo-Json -Depth 20)
      }
      'mutant-3-arm-a-moved' {
          # We shift one logarithm of the probability of arm A in the "after" panel.
          $p = Join-Path $dir 'after.json'; $o = Get-Content -LiteralPath $p -Raw | ConvertFrom-Json
          $target = @($o.panel_after | Where-Object { $_.State -eq 'A:после' })[0]
          $target.LogPlus = [double]$target.LogPlus - 0.25
          Write-EvidenceText -Path $p -Text ($o | ConvertTo-Json -Depth 20)
      }
      'mutant-4-lesson-prompt-byte' {
          # We change one token number in the training query: the derived set of rows must diverge from the recorded one.
          $p = Join-Path $dir 'before.json'; $o = Get-Content -LiteralPath $p -Raw | ConvertFrom-Json
          $row = @($o.panel_before | Where-Object { $_.State -eq 'A:до' -and $_.Id -eq 'T1' })[0]
          # We convert to an array of integers: after parsing JSON the numbers come wrapped, and a search by value does not work.
          $ids = [int[]]@($row.PromptTokenIds); $idx = [Array]::IndexOf($ids, [int]57)
          if ($idx -lt 0) { throw 'в запросе T1 не найден номер знака 57; порча невозможна' }
          $ids[$idx] = 56; $row.PromptTokenIds = $ids
          Write-EvidenceText -Path $p -Text ($o | ConvertTo-Json -Depth 20)
      }
    }

    Write-Output ""
    Write-Output "######## отрицательный контроль: $($c.id)"
    Write-Output "смысл порчи: $($c.why)"
    Write-Output "ожидаемый отказавший контроль: $($c.expect)"
    $out = & pwsh -NoProfile -File $verifier -AttemptDir $dir -Label $c.id 2>&1
    $code = $LASTEXITCODE
    $out | Where-Object { $_ -match 'FAIL|ИТОГ' } | ForEach-Object { Write-Output "  $_" }
    $rejected = ($code -eq 2)
    $namedGate = (($out -join "`n") -match [regex]::Escape($c.expect))
    Write-Output "  код выхода: $code (ожидался 2); отклонено=$rejected; назван ожидаемый контроль=$namedGate"
    $results += [ordered]@{ id=$c.id; why=$c.why; expected_gate=$c.expect; exit_code=$code
                            rejected_as_expected=$rejected; expected_gate_named=$namedGate }
}

$ok = @($results | Where-Object { -not ($_.rejected_as_expected -and $_.expected_gate_named) }).Count -eq 0
$summary = [ordered]@{ check_name='P1101 negative controls for the saved-claims verifier'
    checked_at_utc=[DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    originals_modified=$false; new_model_or_native_calls=0
    cases=$results; all_negative_controls_behaved_as_expected=$ok }
Write-EvidenceText -Path (Join-Path $root 'codex-review-2026-11-08/codex-negative-controls.json') -Text ($summary | ConvertTo-Json -Depth 6)

Write-Output ""
Write-Output "все отрицательные контроли повели себя как ожидалось: $ok"
if ($ok) { exit 0 } else { exit 3 }
