# A dump of the nodes of the thirteenth experiment that are needed to rederive the main statements. Read only.
$ErrorActionPreference = 'Stop'
$R = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P1201/results/attempt-0001'
$ar = Get-Content -LiteralPath "$R/arms.json" -Raw | ConvertFrom-Json
$me = Get-Content -LiteralPath "$R/metrics.json" -Raw | ConvertFrom-Json
$be = Get-Content -LiteralPath "$R/before.json" -Raw | ConvertFrom-Json
$af = Get-Content -LiteralPath "$R/after.json" -Raw | ConvertFrom-Json
$sc = Get-Content -LiteralPath "$R/source-snapshot-compare.json" -Raw | ConvertFrom-Json

Write-Output '######## плечо A: что произошло ДО отказа (главное утверждение)'
$ar.arm_a | ConvertTo-Json -Depth 7
Write-Output '######## оракул дозы: допуск, сводка нулевого шага, отбраковка кандидатов'
$ar.dose_oracle.method
$ar.dose_oracle.no_extra_model_calls
$ar.dose_oracle.tolerance | ConvertTo-Json -Depth 4
$ar.dose_oracle.zero_step_summary | ConvertTo-Json -Depth 4
Write-Output '--- кандидаты скорости нулевого шага ---'
$ar.dose_oracle.zero_step_candidate_rates | ConvertTo-Json -Depth 4
Write-Output '--- по шагам (первый элемент) ---'
@($ar.dose_oracle.per_step)[0] | ConvertTo-Json -Depth 4
Write-Output '--- число шагов в оракуле дозы ---'
@($ar.dose_oracle.per_step).Count
Write-Output '######## расписание и обучаемые ключи'
$be.schedule | ConvertTo-Json -Depth 4
"обучаемые ключи: " + (@($be.trainable_keys) -join ' | ')
Write-Output '######## плечо B: подмена первого шага и итог изменения'
$ar.arm_b.first_step_override | ConvertTo-Json -Depth 4
$ar.arm_b.total_change | ConvertTo-Json -Depth 4
"число шагов плеча B: " + (@($ar.arm_b.steps).Count)
Write-Output '######## изменение весов из after.json'
$af.weight_change | ConvertTo-Json -Depth 5
Write-Output '######## бюджет'
$me.budget | ConvertTo-Json -Depth 5
Write-Output '######## потери уроков'
$me.training_losses | ConvertTo-Json -Depth 3
Write-Output '######## отпечатки старта и финала'
$be.start_hashes | ConvertTo-Json -Depth 3
$af.final_hashes | ConvertTo-Json -Depth 3
Write-Output '######## граница A/B'
$sc0 = Get-Content -LiteralPath "$R/source-hashes.json" -Raw | ConvertFrom-Json
$sc0.ab_difference | ConvertTo-Json -Depth 4
Write-Output '######## ПЕРЕСЧЁТ флагов совпадения исходников (я считаю сам, не верю полям-итогам)'
$files = @($sc.files)
$same = @($files | Where-Object { $_.same_as_snapshot -eq $true }).Count
$diff = @($files | Where-Object { $_.same_as_snapshot -ne $true }).Count
"всего файлов в массиве: $($files.Count); совпало: $same; разошлось: $diff"
"записанные итоги: compared_count=$($sc.compared_count) same_count=$($sc.same_count) differing_count=$($sc.differing_count)"
Write-Output '--- какие именно разошлись ---'
$files | Where-Object { $_.same_as_snapshot -ne $true } | ForEach-Object { "  $($_.path)  current=$($_.current_git_blob)  snapshot=$($_.snapshot_git_blob)" }
