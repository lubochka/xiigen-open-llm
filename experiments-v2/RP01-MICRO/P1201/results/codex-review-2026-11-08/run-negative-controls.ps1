# The negative controls of the checker of the thirteenth experiment.
# A checker that accepts everything proves nothing. We make SEPARATE COPIES
# of the saved files, introduce into each one minimal corruption with an expected
# refusal named in advance, and run them through THE SAME working checker. The original files of the attempt do not change.
#
# Important: on honest data the checker already gives two refusals: this is the known defect
# of the divergence counter, described by the correction. Therefore we compare not the exit code but the SET of refusals:
# a mutant must show exactly the expected control that is absent on honest data.
$ErrorActionPreference = 'Stop'
$root     = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results'
$attempt  = Join-Path $root 'attempt-0001'
$outRoot  = Join-Path $root 'codex-review-2026-11-08/negative-controls'
$verifier = Join-Path $root 'codex-review-2026-11-08/verify-saved-claims.ps1'

function Write-EvidenceText {
    # We write the evidence fit for publication at once: UTF-8 without a byte order mark, LF, without trailing spaces.
    param([string]$Path, [string]$Text)
    $norm = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $norm = (($norm -split "`n") | ForEach-Object { $_ -replace '[ \t]+$', '' }) -join "`n"
    if (-not $norm.EndsWith("`n")) { $norm += "`n" }
    [System.IO.File]::WriteAllText($Path, $norm, (New-Object System.Text.UTF8Encoding($false)))
}
function Get-Failures {
    # Returns the set of names of the refused controls from the output of the checker.
    param([string]$Dir, [string]$Label)
    $out = & pwsh -NoProfile -File $verifier -AttemptDir $Dir -Label $Label 2>&1
    $line = ($out | Where-Object { $_ -match 'ОТКАЗ по контролям:' }) -join ' '
    if (-not $line) { return @() }
    return ($line -replace '.*ОТКАЗ по контролям:\s*', '') -split ',\s*' | ForEach-Object { $_.Trim() } | Where-Object { $_ }
}

Write-Output '######## базовый набор отказов на ЧЕСТНЫХ данных'
$baseline = @(Get-Failures -Dir $attempt -Label 'BASELINE')
Write-Output ("  честные данные дают отказов: $($baseline.Count) -> " + ($baseline -join ', '))

$cases = @(
  @{ id='mutant-1-second-candidate-fits'; expect='EXACTLY_ONE_CANDIDATE_RATE_FITS'
     why='второй кандидат скорости объявлен подходящим: теперь данные не различают 0,00025 и 0,0005' }
  @{ id='mutant-2-backward-denied'; expect='WORK_HAPPENED_BEFORE_REFUSAL'
     why='обратный проход объявлен невыполненным, хотя градиенты остались выделенными — это и есть подмена главного вывода' }
  @{ id='mutant-3-override-value'; expect='OVERRIDE_EQUALS_PRODUCT_STEP_ONE_RATE'
     why='подставленное значение нулевого шага заменено на 0,0005 — вдвое больше, чем даёт продуктовая формула' }
)

$results = @()
foreach ($c in $cases) {
    $dir = Join-Path $outRoot $c.id
    if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    foreach ($f in @('status.json','before.json','after.json','arms.json','metrics.json','timing.json','source-snapshot-compare.json')) {
        Copy-Item -LiteralPath (Join-Path $attempt $f) -Destination (Join-Path $dir $f) -Force
    }
    switch ($c.id) {
      'mutant-1-second-candidate-fits' {
          $p = Join-Path $dir 'arms.json'; $o = Get-Content -LiteralPath $p -Raw | ConvertFrom-Json
          $target = @($o.dose_oracle.zero_step_candidate_rates | Where-Object { [double]$_.candidate_rate -eq 0.0005 })[0]
          $target.fits = $true; $target.weight_mismatches = 0
          Write-EvidenceText -Path $p -Text ($o | ConvertTo-Json -Depth 20)
      }
      'mutant-2-backward-denied' {
          $p = Join-Path $dir 'arms.json'; $o = Get-Content -LiteralPath $p -Raw | ConvertFrom-Json
          $o.arm_a.what_happened_before_refusal.training_backward_executed = $false
          Write-EvidenceText -Path $p -Text ($o | ConvertTo-Json -Depth 20)
      }
      'mutant-3-override-value' {
          $p = Join-Path $dir 'before.json'; $o = Get-Content -LiteralPath $p -Raw | ConvertFrom-Json
          $o.schedule.arm_b_first_step_rate = 0.0005
          Write-EvidenceText -Path $p -Text ($o | ConvertTo-Json -Depth 20)
      }
    }
    Write-Output ''
    Write-Output "######## отрицательный контроль: $($c.id)"
    Write-Output "  смысл порчи: $($c.why)"
    Write-Output "  ожидаемый новый отказ: $($c.expect)"
    $f = @(Get-Failures -Dir $dir -Label $c.id)
    $appeared = $f -contains $c.expect
    $wasInBaseline = $baseline -contains $c.expect
    Write-Output ("  отказы мутанта: " + ($f -join ', '))
    Write-Output "  ожидаемый контроль появился=$appeared; его НЕ было на честных данных=$(-not $wasInBaseline)"
    $results += [ordered]@{ id=$c.id; why=$c.why; expected_gate=$c.expect
                            mutant_failures=$f; expected_gate_appeared=$appeared
                            absent_in_honest_baseline=(-not $wasInBaseline)
                            behaved_as_expected=($appeared -and (-not $wasInBaseline)) }
}

$ok = @($results | Where-Object { -not $_.behaved_as_expected }).Count -eq 0
$summary = [ordered]@{ check_name='P1201 negative controls for the saved-claims verifier'
    checked_at_utc=[DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    originals_modified=$false; new_model_or_native_calls=0
    honest_baseline_failures=$baseline
    honest_baseline_note='два отказа на честных данных — известный дефект счётчика расхождений, описанный файлом source-snapshot-compare-correction.md'
    cases=$results; all_negative_controls_behaved_as_expected=$ok }
Write-EvidenceText -Path (Join-Path $root 'codex-review-2026-11-08/codex-negative-controls.json') -Text ($summary | ConvertTo-Json -Depth 6)

Write-Output ''
Write-Output "все отрицательные контроли повели себя как ожидалось: $ok"
if ($ok) { exit 0 } else { exit 3 }
