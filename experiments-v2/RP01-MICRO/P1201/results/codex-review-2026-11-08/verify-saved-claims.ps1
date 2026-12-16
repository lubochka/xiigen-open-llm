# The checker of the saved statements of the thirteenth experiment (the bounds of the optimizer: rate, clipping, partial state).
# It does NOT retell the numbers of the experiment but derives anew what can be derived from the saved bytes:
# the arithmetic of the schedule, the arithmetic of the coordinates, the accuracy from the panel answers themselves,
# the agreement of the total fields and the rejection of the rate candidates.
# There is no training and no model calls: only the files of the attempt are read.
param(
    [string]$AttemptDir = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001',
    [string]$Label = 'HONEST'
)
$ErrorActionPreference = 'Stop'
$failures = @()
function Gate {
    param([string]$Name, [bool]$Ok, [string]$Observed)
    Write-Output ("  {0,-6} {1,-42} {2}" -f $(if ($Ok) { 'PASS' } else { 'FAIL' }), $Name, $Observed)
    if (-not $Ok) { $script:failures += $Name }
}
$st = Get-Content -LiteralPath "$AttemptDir/status.json" -Raw | ConvertFrom-Json
$be = Get-Content -LiteralPath "$AttemptDir/before.json" -Raw | ConvertFrom-Json
$af = Get-Content -LiteralPath "$AttemptDir/after.json"  -Raw | ConvertFrom-Json
$ar = Get-Content -LiteralPath "$AttemptDir/arms.json"   -Raw | ConvertFrom-Json
$me = Get-Content -LiteralPath "$AttemptDir/metrics.json" -Raw | ConvertFrom-Json
$ti = Get-Content -LiteralPath "$AttemptDir/timing.json" -Raw | ConvertFrom-Json
$sc = Get-Content -LiteralPath "$AttemptDir/source-snapshot-compare.json" -Raw | ConvertFrom-Json

Write-Output "==== проверка сохранённых утверждений: $Label"

# --- The arithmetic of the trainable coordinates: the sum over the keys must give the recorded number. ---
$perKey = @(@($ar.dose_oracle.per_step)[0].keys)
$sumCoords = ($perKey | Measure-Object -Property Coordinates -Sum).Sum
Gate 'TRAINABLE_COORDINATES_ARITHMETIC' ($sumCoords -eq [int]$be.trainable_coordinates) `
     "сумма по ключам ($(($perKey | ForEach-Object { $_.Coordinates }) -join '+')) = $sumCoords; записано $($be.trainable_coordinates)"
Gate 'TRAINABLE_KEY_COUNT' ((@($be.trainable_keys).Count -eq 4) -and ($perKey.Count -eq 4)) `
     "ключей в паспорте: $(@($be.trainable_keys).Count); в оракуле дозы: $($perKey.Count)"

# --- Arm B: all coordinates changed, exactly in the permitted keys. ---
$tc = $ar.arm_b.total_change
Gate 'ARM_B_ALL_COORDINATES_CHANGED' (([int]$tc.ChangedCoordinates -eq [int]$tc.TotalCoordinates) -and ([int]$tc.TotalCoordinates -eq $sumCoords)) `
     "изменено $($tc.ChangedCoordinates) из $($tc.TotalCoordinates)"
$allowed = @($be.trainable_keys | Sort-Object); $changed = @($tc.ChangedKeys | Sort-Object)
Gate 'ARM_B_ONLY_ALLOWED_KEYS_CHANGED' (($allowed -join ',') -eq ($changed -join ',')) `
     "изменённые ключи совпадают с разрешёнными: $($changed.Count) из $($allowed.Count)"

# --- Arm A: the refusal is clean, the state did not move. ---
$cmp = $ar.arm_a.state_comparison
Gate 'ARM_A_ZERO_MOVEMENT' (([int]$cmp.ChangedCoordinates -eq 0) -and ([double]$cmp.MaxWeightDelta -eq 0) -and ([int]$cmp.ChangedMomentNumbers -eq 0) -and [bool]$cmp.Identical) `
     "координат=0, моментов=0, счётчики целы, тождественно=$($cmp.Identical)"
$sb = $ar.arm_a.state_before; $sa = $ar.arm_a.state_after
Gate 'ARM_A_STATE_HASHES_IDENTICAL' (($sb.weights -eq $sa.weights) -and ($sb.moments -eq $sa.moments) -and ($sb.rng -eq $sa.rng) -and ([int]$sb.optimizer_step -eq [int]$sa.optimizer_step) -and ([int]$sb.supervised_step -eq [int]$sa.supervised_step)) `
     "веса/моменты/генератор совпали; счётчик оптимизатора $($sa.optimizer_step); счётчик расписания $($sa.supervised_step)"
Gate 'ARM_A_NOT_SILENTLY_RESTORED' (-not [bool]$ar.arm_a.silently_restored_before_comparison) `
     "молча восстановлено перед сравнением: $($ar.arm_a.silently_restored_before_comparison)"

# --- THE MAIN THING: the work was done BEFORE the refusal. ---
$w = $ar.arm_a.what_happened_before_refusal
$grads = @($w.gradients_after_refusal)
$allAlloc = @($grads | Where-Object { $_.grad_allocated -eq $true }).Count
$allZero  = @($grads | Where-Object { $_.grad_all_zero  -eq $true }).Count
Gate 'WORK_HAPPENED_BEFORE_REFUSAL' ([bool]$w.training_forward_executed -and [bool]$w.training_backward_executed -and ($allAlloc -eq 4) -and ($allZero -eq 4) -and (-not [bool]$w.optimizer_step_called)) `
     "прямой=$($w.training_forward_executed), обратный=$($w.training_backward_executed), градиенты выделены $allAlloc/4 и обнулены $allZero/4, шаг оптимизатора вызван=$($w.optimizer_step_called)"
Gate 'REFUSAL_CAME_FROM_PRODUCT_CODE' ([bool]$ar.arm_a.refusal.from_product_code -and ($ar.arm_a.refusal.method -like '*TrainSupervisedNextTokenStep') -and ([int]$ar.arm_a.refusal.line -eq 132)) `
     "из продукта=$($ar.arm_a.refusal.from_product_code), метод=$($ar.arm_a.refusal.method), строка=$($ar.arm_a.refusal.line)"
Gate 'DISCARDED_WORK_HAS_NO_LOSS' ($null -eq $ar.arm_a.refusal.loss_if_completed) `
     "потеря первого урока плеча A не сохранена (работа выброшена): $($null -eq $ar.arm_a.refusal.loss_if_completed)"

# --- Both arms started identically; the reference and the frozen base. ---
$ha = $be.start_hashes.arm_a; $hb = $be.start_hashes.arm_b
Gate 'BOTH_ARMS_START_IDENTICAL' (($ha.weights -eq $hb.weights) -and ($ha.moments -eq $hb.moments) -and ($ha.rng -eq $hb.rng) -and ([int]$ha.optimizer_step -eq [int]$hb.optimizer_step)) `
     "веса/моменты/генератор совпали; счётчик оптимизатора $($ha.optimizer_step) у обоих"
Gate 'REFERENCE_INTACT_BEFORE_AFTER' ($be.start_hashes.reference -eq $af.final_hashes.reference) `
     "отпечаток эталона до и после одинаков"
Gate 'FROZEN_BASE_SAME_IN_BOTH_ARMS' ($af.final_hashes.arm_a.frozen -eq $af.final_hashes.arm_b.frozen) `
     "замороженная основа у плеч A и B в конце совпала"

# --- The arithmetic of the schedule computed anew by the product formula of the warm-up. ---
$sch = $be.schedule
$derivedZero = [double]$sch.max_lr * 0 / [Math]::Max(1, [int]$sch.warmup_steps)
$derivedOne  = [double]$sch.max_lr * 1 / [Math]::Max(1, [int]$sch.warmup_steps)
Gate 'SCHEDULE_ZERO_STEP_IS_EXACTLY_ZERO' (($derivedZero -eq 0) -and ([double]@($sch.arm_a_rates)[0] -eq 0)) `
     "моя формула: $($sch.max_lr) * 0 / $($sch.warmup_steps) = 0; записано у плеча A: $(@($sch.arm_a_rates)[0])"
Gate 'OVERRIDE_EQUALS_PRODUCT_STEP_ONE_RATE' ([Math]::Abs($derivedOne - [double]$sch.arm_b_first_step_rate) -lt 1e-9) `
     "моя формула шага 1: $derivedOne; подставленное значение: $($sch.arm_b_first_step_rate) — это четверть максимальной скорости"
# Variable names in PowerShell are case-insensitive: the short $aR overwrites $ar with the data of the arms.
# Therefore we keep the rates in explicitly named variables.
$ratesA = @($sch.arm_a_rates); $ratesB = @($sch.arm_b_rates)
$tailSame = $true
for ($i = 1; $i -lt $ratesA.Count; $i++) { if ([double]$ratesA[$i] -ne [double]$ratesB[$i]) { $tailSame = $false } }
Gate 'ONLY_STEP_ZERO_DIFFERS_BETWEEN_ARMS' ($tailSame -and ([double]$ratesA[0] -ne [double]$ratesB[0])) `
     "шаги 1..$($ratesA.Count-1) совпадают, нулевой различается: $($ratesA[0]) против $($ratesB[0])"
Gate 'OVERRIDE_LIVED_ONE_STEP_AND_GUARD_KEPT' ([bool]$ar.arm_b.first_step_override.installed_only_for_step_zero -and [bool]$ar.arm_b.first_step_override.product_schedule_restored_after_step_zero -and (-not [bool]$ar.arm_b.first_step_override.product_nonpositive_rate_guard_disabled)) `
     "подмена только на нулевом шаге=$($ar.arm_b.first_step_override.installed_only_for_step_zero); расписание возвращено=$($ar.arm_b.first_step_override.product_schedule_restored_after_step_zero); продуктовый запрет отключён=$($ar.arm_b.first_step_override.product_nonpositive_rate_guard_disabled)"

# --- The rejection of the rate candidates: the strongest place of the record. ---
$cands = @($ar.dose_oracle.zero_step_candidate_rates)
$fitting = @($cands | Where-Object { $_.fits -eq $true })
Gate 'EXACTLY_ONE_CANDIDATE_RATE_FITS' ($fitting.Count -eq 1) `
     "подходит кандидатов: $($fitting.Count) из $($cands.Count) ($(($cands | ForEach-Object { "$($_.candidate_rate)->$($_.weight_mismatches)" }) -join ', '))"
Gate 'FITTING_CANDIDATE_IS_THE_CLAIMED_RATE' (($fitting.Count -eq 1) -and ([Math]::Abs([double]$fitting[0].candidate_rate - [double]$ar.dose_oracle.zero_step_summary.claimed_rate) -lt 1e-12)) `
     "подошедший кандидат $($fitting[0].candidate_rate) равен заявленной скорости $($ar.dose_oracle.zero_step_summary.claimed_rate)"
# An independent check: the bracket of the derived rate must include the declared one and exclude all other candidates.
$lo = [double]$ar.dose_oracle.zero_step_summary.implied_rate_min
$hi = [double]$ar.dose_oracle.zero_step_summary.implied_rate_max
$claim = [double]$ar.dose_oracle.zero_step_summary.claimed_rate
Gate 'IMPLIED_RATE_BRACKET_CONTAINS_CLAIM' (($claim -ge $lo) -and ($claim -le $hi)) `
     "вилка [$lo; $hi] содержит $claim"
$excluded = @($cands | Where-Object { $_.fits -ne $true } | Where-Object { ([double]$_.candidate_rate -lt $lo) -or ([double]$_.candidate_rate -gt $hi) })
Gate 'BRACKET_EXCLUDES_EVERY_REJECTED_CANDIDATE' ($excluded.Count -eq @($cands | Where-Object { $_.fits -ne $true }).Count) `
     "вилка исключает $($excluded.Count) из $(@($cands | Where-Object { $_.fits -ne $true }).Count) отклонённых кандидатов"
$stepRows = @($ar.dose_oracle.per_step)
$badSteps = @($stepRows | Where-Object { [int]$_.weight_mismatches -ne 0 -or [int]$_.moment_mismatches -ne 0 })
Gate 'DOSE_ORACLE_ZERO_MISMATCH_ALL_STEPS' ($badSteps.Count -eq 0) `
     "шагов с расхождениями: $($badSteps.Count) из $($stepRows.Count)"
Gate 'DOSE_ORACLE_USED_NO_EXTRA_MODEL_CALLS' ([bool]$ar.dose_oracle.no_extra_model_calls) `
     "оракул дозы обошёлся без дополнительных вызовов модели: $($ar.dose_oracle.no_extra_model_calls)"

# --- The budget: the totals must be the sum of the parts, the guards cost no passes over the model. ---
$pl = $me.budget.planned; $ac = $me.budget.actual; $gc = $me.budget.guard_calls_outside_training_and_panel
Gate 'TRAIN_FORWARDS_EQUAL_SUM_OF_ARM_STEPS' (([int]$pl.arm_a_steps + [int]$pl.arm_b_steps) -eq [int]$ac.train_forwards) `
     "$($pl.arm_a_steps) + $($pl.arm_b_steps) = $([int]$pl.arm_a_steps + [int]$pl.arm_b_steps); фактических прямых проходов $($ac.train_forwards)"
Gate 'PLANNED_EQUALS_ACTUAL_BUDGET' ((([int]$pl.train_forwards) -eq [int]$ac.train_forwards) -and (([int]$pl.train_backwards) -eq [int]$ac.train_backwards) -and (([int]$pl.updates_arm_a) -eq [int]$ac.updates_arm_a) -and (([int]$pl.updates_arm_b) -eq [int]$ac.updates_arm_b) -and (([int]$pl.generations) -eq [int]$ac.generations) -and (([int]$pl.scoring_forwards) -eq [int]$ac.scoring_forwards)) `
     "план и факт совпали по всем шести счётчикам"
Gate 'GUARDS_COST_NO_MODEL_PASSES' ((([int]$gc.model_forwards) -eq 0) -and (([int]$gc.model_backwards) -eq 0)) `
     "сторожа: запросов расписания $($gc.schedule_queries), снимков состояния $($gc.state_captures), проходов по модели $($gc.model_forwards)/$($gc.model_backwards)"
Gate 'STATUS_AND_METRICS_AGREE_ON_UPDATES' ((([int]$st.counters.updates_arm_a) -eq [int]$ac.updates_arm_a) -and (([int]$st.counters.updates_arm_b) -eq [int]$ac.updates_arm_b)) `
     "обновления A=$($st.counters.updates_arm_a), B=$($st.counters.updates_arm_b)"

# --- The accuracy is recomputed from the panel answers themselves. ---
foreach ($pair in @(@{s='A:после';k='arm_a'}, @{s='B:после';k='arm_b'})) {
    $rows = @($af.panel_after | Where-Object { $_.State -eq $pair.s })
    if ($rows.Count -eq 0) { $rows = @($af.panel_after | Where-Object { "$($_.State)" -like "*$($pair.k.Substring(4).ToUpper())*после*" }) }
    $correct = @($rows | Where-Object { $_.GreedyText -eq $_.Gold }).Count
    $rec = [int]$st.evidence.panel_correct_after.($pair.k)
    Gate "ACCURACY_RECOMPUTED_$($pair.k.ToUpper())" (($rows.Count -gt 0) -and ($correct -eq $rec)) `
         "пересчитано $correct из $($rows.Count); записано $rec"
}

# --- Worsening: the margin of the reference over the rows, computed anew. ---
$before = @($be.panel_before | Where-Object { $_.State -like '*B*до*' })
$after  = @($af.panel_after  | Where-Object { $_.State -like '*B*после*' })
if ($before.Count -eq 0) { $before = @($be.panel_before | Select-Object -First 4) }
Write-Output "  --- запас верного знака над неверным у плеча B (считаю сам: LogGold - LogOther) ---"
$fell = 0; $rose = 0
foreach ($r in $after) {
    $b = $before | Where-Object { $_.Id -eq $r.Id } | Select-Object -First 1
    if ($null -eq $b) { continue }
    $mb = [double]$b.LogGold - [double]$b.LogOther
    $ma = [double]$r.LogGold - [double]$r.LogOther
    $d  = $ma - $mb
    if ($d -lt 0) { $fell++ } elseif ($d -gt 0) { $rose++ }
    Write-Output ("      {0} эталон={1} вид={2}  запас до={3:N6} после={4:N6} изменение={5:N6}" -f $r.Id, $r.Gold, $r.Kind, $mb, $ma, $d)
}
Gate 'MARGIN_CHANGED_ON_EVERY_ROW' (($fell + $rose) -eq $after.Count) "упал на $fell строках, вырос на $rose, всего $($after.Count)"

# --- The agreement of the total fields of the source comparison: I count the flags myself. ---
$files = @($sc.files)
$same = @($files | Where-Object { $_.same_as_snapshot -eq $true }).Count
$diff = @($files | Where-Object { $_.same_as_snapshot -ne $true }).Count
Gate 'SOURCE_COMPARE_FILES_COUNT_MATCHES' ($files.Count -eq [int]$sc.compared_count) `
     "файлов в массиве $($files.Count); записано compared_count=$($sc.compared_count)"
Gate 'SOURCE_COMPARE_SAME_COUNT_MATCHES' ($same -eq [int]$sc.same_count) `
     "совпало по моему пересчёту $same; записано same_count=$($sc.same_count)"
Gate 'SOURCE_COMPARE_DIFFERING_COUNT_MATCHES' ($diff -eq [int]$sc.differing_count) `
     "разошлось по моему пересчёту $diff; записано differing_count=$($sc.differing_count)"
Gate 'SOURCE_COMPARE_SUMMARY_ADDS_UP' (([int]$sc.same_count + [int]$sc.differing_count) -eq [int]$sc.compared_count) `
     "$($sc.same_count) + $($sc.differing_count) = $([int]$sc.same_count + [int]$sc.differing_count); должно быть $($sc.compared_count)"

# --- The time limits and the exit codes. ---
Gate 'DEADLINES_HELD' ((([double]$ti.build_seconds) -le [double]$ti.build_deadline_sec) -and (([double]$ti.run_seconds) -le [double]$ti.run_deadline_sec)) `
     "сборка $([math]::Round([double]$ti.build_seconds,1)) с из $($ti.build_deadline_sec); прогон $([math]::Round([double]$ti.run_seconds,1)) с из $($ti.run_deadline_sec)"
Gate 'RECORDED_EXIT_CODES_ZERO' ((([int]$ti.build_exit_code) -eq 0) -and (([int]$ti.run_exit_code) -eq 0)) `
     "сборка=$($ti.build_exit_code), прогон=$($ti.run_exit_code)"

Write-Output ''
if ($failures.Count -eq 0) { Write-Output "ИТОГ ($Label): все контроли пройдены; отказов 0"; exit 0 }
else { Write-Output "ИТОГ ($Label): ОТКАЗ по контролям: $($failures -join ', ')"; exit 2 }
