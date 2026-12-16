# The checker of the saved statements of the eleventh experiment (reachability of the embedding table).
#
# The main idea: it does NOT retell the numbers of the experiment but derives them anew from the saved bytes.
# The strongest independent conclusion: which rows of the embedding table had to change
# is computed from the token numbers of the training queries themselves (they are saved in the panel)
# and is not taken from what the experiment recorded about itself.
#
# There is no training, no model calls and no writing to the product here: only the files of the attempt are read.
# One and the same checker is run on honest data and on corrupted copies.

param(
    # The directory with the saved files of the attempt (honest or a corrupted copy).
    [string]$AttemptDir = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1101/results/attempt-0001',
    # The name of the run: it goes into the output, so that the honest and the corrupted case cannot be confused.
    [string]$Label = 'HONEST'
)
$ErrorActionPreference = 'Stop'

$failures = @()
function Gate {
    # One named control: if it is not fulfilled, its name goes into the list of refusals.
    param([string]$Name, [bool]$Ok, [string]$Observed)
    $status = if ($Ok) { 'PASS' } else { 'FAIL' }
    Write-Output ("  {0,-6} {1,-38} {2}" -f $status, $Name, $Observed)
    if (-not $Ok) { $script:failures += $Name }
}

$st = Get-Content -LiteralPath (Join-Path $AttemptDir 'status.json')  -Raw | ConvertFrom-Json
$be = Get-Content -LiteralPath (Join-Path $AttemptDir 'before.json')  -Raw | ConvertFrom-Json
$af = Get-Content -LiteralPath (Join-Path $AttemptDir 'after.json')   -Raw | ConvertFrom-Json
$ar = Get-Content -LiteralPath (Join-Path $AttemptDir 'arms.json')    -Raw | ConvertFrom-Json
$rc = (Get-Content -LiteralPath (Join-Path $AttemptDir 'audit-correction-r29/corrected-receipt.json') -Raw | ConvertFrom-Json).receipt

Write-Output "==== проверка сохранённых утверждений: $Label"
Write-Output "каталог: $AttemptDir"

# --- An independent derivation of the reachable rows directly from the token numbers of the training queries. ---
# A lesson presents a line of text; every byte of it addresses its own row of the embedding table.
# So the set of affected rows and the multiplicities must follow from the queries themselves.
$lessonRows = $be.panel_before | Where-Object { $_.State -eq 'A:до' -and $_.Kind -eq 'обучение и удержание' }
$allIds = @()
foreach ($row in $lessonRows) { $allIds += @($row.PromptTokenIds) }
$derivedRows = @($allIds | Sort-Object -Unique)
$derivedCounts = @{}
foreach ($id in $allIds) { $derivedCounts["$id"] = 1 + ($derivedCounts["$id"] ?? 0) }

$recordedRows = @($ar.totals.arm_b.ChangedRows | Sort-Object)
Gate 'LESSON_COUNT_IS_TWO' ($lessonRows.Count -eq 2) "уроков в панели: $($lessonRows.Count)"
Gate 'REACHABLE_ROWS_FROM_PROMPT_BYTES' (($derivedRows -join ',') -eq ($recordedRows -join ',')) `
     "выведено из запросов $($derivedRows.Count) строк; записано $($recordedRows.Count); совпадение множеств"
Gate 'REACHABLE_ROW_COUNT_MATCHES_RECORD' ($derivedRows.Count -eq $be.reachable_row_count) `
     "выведено $($derivedRows.Count) против записанного $($be.reachable_row_count)"

$countsOk = $true; $countDetail = ''
foreach ($k in $derivedCounts.Keys) {
    $rec = $be.repeat_counts.$k
    if ($null -eq $rec -or [int]$rec -ne [int]$derivedCounts[$k]) { $countsOk = $false; $countDetail += "строка ${k}: выведено $($derivedCounts[$k]), записано $rec; " }
}
Gate 'REPEAT_COUNTS_FROM_PROMPT_BYTES' $countsOk ($(if ($countsOk) { "все $($derivedCounts.Count) кратностей совпали" } else { $countDetail }))

# --- The arithmetic of the changed numbers: rows × columns must give the recorded number of coordinates. ---
$cols = [int]$be.table_shape.columns
$expectedCoords = [int]$ar.totals.arm_b.ChangedRowCount * $cols
Gate 'ROWS_TIMES_COLUMNS_MATCH_COORDINATES' ($expectedCoords -eq [int]$ar.totals.arm_b.ChangedCoordinates) `
     "$($ar.totals.arm_b.ChangedRowCount) строк x $cols столбцов = $expectedCoords; записано $($ar.totals.arm_b.ChangedCoordinates)"
Gate 'TABLE_COORDINATES_MATCH_SHAPE' (([int]$be.table_shape.rows * $cols) -eq [int]$be.table_coordinates) `
     "$($be.table_shape.rows) x $cols = $([int]$be.table_shape.rows * $cols); записано $($be.table_coordinates)"
Gate 'CHANGED_ROWS_WITHIN_REACHABLE' (@($ar.guards.arm_b_rows_outside_reachable).Count -eq 0) `
     "строк вне достижимых: $(@($ar.guards.arm_b_rows_outside_reachable).Count)"
Gate 'STATUS_AND_ARMS_AGREE_ON_COORDINATES' ([int]$st.evidence.arm_b_changed_coordinates -eq [int]$ar.totals.arm_b.ChangedCoordinates) `
     "status=$($st.evidence.arm_b_changed_coordinates); arms=$($ar.totals.arm_b.ChangedCoordinates)"

# --- Arm A: the state did not move either in the numbers of the table or in the answers. ---
Gate 'ARM_A_ZERO_MOVEMENT' (([int]$ar.totals.arm_a.ChangedCoordinates -eq 0) -and ([double]$ar.totals.arm_a.DeltaL2 -eq 0) -and ([double]$ar.totals.arm_a.MaxAbsoluteDelta -eq 0)) `
     "координат=$($ar.totals.arm_a.ChangedCoordinates); длина вектора=$($ar.totals.arm_a.DeltaL2); наибольшее=$($ar.totals.arm_a.MaxAbsoluteDelta)"

function PanelKey { param($r) "$($r.Id)|$($r.GreedyText)|$($r.LogPlus)|$($r.LogMinus)" }
$aBefore = @($be.panel_before | Where-Object { $_.State -eq 'A:до'    } | ForEach-Object { PanelKey $_ })
$aAfter  = @($af.panel_after  | Where-Object { $_.State -eq 'A:после' } | ForEach-Object { PanelKey $_ })
$bBefore = @($be.panel_before | Where-Object { $_.State -eq 'B:до'    } | ForEach-Object { PanelKey $_ })
# We count how many rows of the panel really diverge, so that the observation text does not lie on a refusal.
$aDiff = @(0..([Math]::Max($aBefore.Count, $aAfter.Count) - 1) | Where-Object { $aBefore[$_] -ne $aAfter[$_] }).Count
$sDiff = @(0..([Math]::Max($aBefore.Count, $bBefore.Count) - 1) | Where-Object { $aBefore[$_] -ne $bBefore[$_] }).Count
Gate 'ARM_A_PANEL_IDENTICAL_BEFORE_AFTER' ($aDiff -eq 0) `
     "строк до=$($aBefore.Count), после=$($aAfter.Count); расходящихся строк: $aDiff"
Gate 'BOTH_ARMS_START_IDENTICAL' ($sDiff -eq 0) `
     "панели «до» плеч A и B: расходящихся строк: $sDiff"

# --- The accuracy is recomputed from the panel answers themselves and is not taken ready. ---
foreach ($state in @(@{s='A:после';k='arm_a'}, @{s='B:после';k='arm_b'})) {
    $rows = @($af.panel_after | Where-Object { $_.State -eq $state.s })
    $correct = @($rows | Where-Object { $_.GreedyText -eq $_.Gold }).Count
    $rec = [int]$st.evidence.panel_correct_after.($state.k)
    Gate "ACCURACY_RECOMPUTED_$($state.k.ToUpper())" ($correct -eq $rec) "пересчитано $correct из $($rows.Count); записано $rec"
}
# The ceiling of the constant answer "plus": how many rows of the panel have the reference "+".
$plusGold = @($af.panel_after | Where-Object { $_.State -eq 'B:после' -and $_.Gold -eq '+' }).Count
Gate 'CONSTANT_PLUS_BASELINE_RECOMPUTED' ($plusGold -eq [int]$rc.ConstantPlusBaselineCorrect) `
     "строк с эталоном «+»: $plusGold; записанный предел: $($rc.ConstantPlusBaselineCorrect)"
$bCorrect = @($af.panel_after | Where-Object { $_.State -eq 'B:после' -and $_.GreedyText -eq $_.Gold }).Count
Gate 'DOES_NOT_BEAT_CONSTANT_PLUS' (($bCorrect -le $plusGold) -eq (-not $rc.BeatsConstantPlusBaseline)) `
     "верных у B: $bCorrect; предел: $plusGold; записано BeatsConstantPlus=$($rc.BeatsConstantPlusBaseline)"
# The constancy of the answer of arm B: are all four answers the same.
$bAnswers = @($af.panel_after | Where-Object { $_.State -eq 'B:после' } | ForEach-Object { $_.GreedyText } | Sort-Object -Unique)
Gate 'ARM_B_ANSWER_IS_CONSTANT' ($bAnswers.Count -eq 1) "различных ответов у плеча B после обучения: $($bAnswers.Count) ($($bAnswers -join '/'))"

# --- The finite difference: the sign of agreement must follow from its own tolerance. ---
$fdOk = $true; $fdDetail = ''
foreach ($c in $ar.finite_difference.coordinates) {
    $within = ([double]$c.RelativeDifference -le [double]$ar.finite_difference.own_tolerance.relative) -or
              ([double]$c.AbsoluteDifference -le [double]$ar.finite_difference.own_tolerance.absolute)
    if ($within -ne [bool]$c.Agrees) { $fdOk = $false; $fdDetail += "строка $($c.Row) столбец $($c.Column); " }
}
$fdAgreed = @($ar.finite_difference.coordinates | Where-Object { $_.Agrees }).Count
Gate 'FINITE_DIFFERENCE_FLAGS_CONSISTENT' $fdOk ($(if ($fdOk) { "согласие каждой из $($ar.finite_difference.coordinates.Count) координат выведено из допуска" } else { $fdDetail }))
Gate 'FINITE_DIFFERENCE_COUNT_MATCHES' (($fdAgreed -eq [int]$ar.finite_difference.agreed) -and ($ar.finite_difference.coordinates.Count -eq [int]$ar.finite_difference.total)) `
     "пересчитано $fdAgreed из $($ar.finite_difference.coordinates.Count); записано $($ar.finite_difference.agreed)/$($ar.finite_difference.total)"
# Separately: how many coordinates are non-trivial (the analytical side is not zero).
$nonTrivial = @($ar.finite_difference.coordinates | Where-Object { [Math]::Abs([double]$_.Analytic) -gt 1e-12 }).Count
Write-Output "  ЗАМЕТКА нетривиальных координат конечной разности: $nonTrivial из $($ar.finite_difference.coordinates.Count)"

# --- The independent oracle of addition: the recorded expectation and observation must match each other and the reachable rows. ---
Gate 'ORACLE_ROWS_MATCH_DERIVED_REACHABLE' (([int]$ar.oracle.result.ExpectedNonZeroRows -eq $derivedRows.Count) -and ([int]$ar.oracle.result.ActualNonZeroRows -eq $derivedRows.Count)) `
     "ожидалось $($ar.oracle.result.ExpectedNonZeroRows), вышло $($ar.oracle.result.ActualNonZeroRows), выведено из запросов $($derivedRows.Count)"
Gate 'ORACLE_EXACT_AGREEMENT' (([int]$ar.oracle.result.MismatchedCoordinates -eq 0) -and ([double]$ar.oracle.result.MaxAbsoluteDifference -eq 0) -and ([int]$ar.oracle.result.ComparedCoordinates -eq [int]$be.table_coordinates)) `
     "расхождений $($ar.oracle.result.MismatchedCoordinates) из $($ar.oracle.result.ComparedCoordinates); наибольшая разница $($ar.oracle.result.MaxAbsoluteDifference)"
Gate 'ABSENT_PLUS_ROW_IS_NOT_REACHABLE' ((-not $be.plus_row_is_reachable) -and ($derivedRows -notcontains [int]$be.plus_token_id)) `
     "номер знака «+» = $($be.plus_token_id); среди выведенных строк отсутствует"

# --- The completeness of the accounted dose: the totals must be the sum of the parts. ---
$mainFwd = [int]$st.counters.train_forwards + [int]$st.counters.generations + [int]$st.counters.scoring_forwards
Gate 'MAIN_FORWARDS_ARITHMETIC' ($mainFwd -eq [int]$rc.Budget.MainModelForwards) `
     "8 учебных + 16 порождений + 16 оценивающих = $mainFwd; записано $($rc.Budget.MainModelForwards)"
Gate 'TOTAL_FORWARDS_ARITHMETIC' (([int]$rc.Budget.MainModelForwards + [int]$rc.Budget.ControlModelForwards) -eq [int]$rc.Budget.TotalModelForwards) `
     "$($rc.Budget.MainModelForwards) + $($rc.Budget.ControlModelForwards) = $($rc.Budget.TotalModelForwards)"
Gate 'TOTAL_BACKWARDS_ARITHMETIC' (([int]$rc.Budget.MainModelBackwards + [int]$rc.Budget.ControlModelBackwards) -eq [int]$rc.Budget.TotalModelBackwards) `
     "$($rc.Budget.MainModelBackwards) + $($rc.Budget.ControlModelBackwards) = $($rc.Budget.TotalModelBackwards)"
Gate 'CONTROL_COUNTS_AGREE_WITH_STATUS' (([int]$st.counters.control_model_forwards -eq [int]$rc.Budget.ControlModelForwards) -and ([int]$st.counters.control_model_backwards -eq [int]$rc.Budget.ControlModelBackwards)) `
     "status $($st.counters.control_model_forwards)/$($st.counters.control_model_backwards); квитанция $($rc.Budget.ControlModelForwards)/$($rc.Budget.ControlModelBackwards)"
Gate 'EFFECTIVE_UPDATES_SPLIT' ((([int]$rc.ArmA.OptimizerCalls + [int]$rc.ArmB.OptimizerCalls) -eq [int]$st.counters.updates) -and ([int]$rc.ArmA.EffectiveUpdates -eq 0) -and ([int]$rc.ArmB.EffectiveUpdates -eq 4)) `
     "вызовов оптимизатора $($rc.ArmA.OptimizerCalls)+$($rc.ArmB.OptimizerCalls)=$($st.counters.updates); действующих A=$($rc.ArmA.EffectiveUpdates), B=$($rc.ArmB.EffectiveUpdates)"

# --- The correction of the 29th check: one failed mandatory control must lower the common result. ---
$failedControls = @($rc.MandatoryControls | Where-Object { -not $_.Passed })
Gate 'MANDATORY_CONTROL_ACCEPTANCE_CONSISTENT' (([bool]$rc.AllMandatoryControlsAccepted) -eq ($failedControls.Count -eq 0)) `
     "непрошедших контролей: $($failedControls.Count); общий признак принятия: $($rc.AllMandatoryControlsAccepted)"
Gate 'FAILED_CONTROL_LIST_CONSISTENT' (@($rc.FailedMandatoryControls).Count -eq $failedControls.Count) `
     "в списке отказов $(@($rc.FailedMandatoryControls).Count); фактически непрошедших $($failedControls.Count)"
Gate 'SEVEN_MANDATORY_CONTROLS_PRESENT' (@($rc.MandatoryControls).Count -eq 7) "обязательных контролей: $(@($rc.MandatoryControls).Count)"

# --- The absence of new training in the correction itself. ---
$rcRoot = Get-Content -LiteralPath (Join-Path $AttemptDir 'audit-correction-r29/corrected-receipt.json') -Raw | ConvertFrom-Json
Gate 'CORRECTION_MADE_ZERO_MODEL_CALLS' (([int]$rcRoot.model_calls -eq 0) -and ([int]$rcRoot.optimizer_updates -eq 0)) `
     "вызовов модели $($rcRoot.model_calls); обновлений оптимизатора $($rcRoot.optimizer_updates)"

Write-Output ""
if ($failures.Count -eq 0) {
    Write-Output "ИТОГ ($Label): все контроли пройдены; отказов 0"
    exit 0
} else {
    Write-Output "ИТОГ ($Label): ОТКАЗ по контролям: $($failures -join ', ')"
    exit 2
}
