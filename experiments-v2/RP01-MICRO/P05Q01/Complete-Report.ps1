# Postprocess only saved files. No model construction, inference, training, or assembly loading.
# Provenance: executed once as ./Complete-Report.ps1 (exec session14618, exit0).
# Numeric parsers and calculations are unchanged since that execution. Only report wording
# and this provenance comment were edited afterwards. This is not a pre-execution snapshot.
# The postprocessor was not rerun after editorial edits; report-analysis.json is the original output.
$ErrorActionPreference = 'Stop'
$hostPath = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P05Q01'
$result = Join-Path $hostPath 'results/attempt-0001'
$utf8 = [System.Text.UTF8Encoding]::new($false)
function Read-Json([string]$Path) { Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json }
function Write-New([string]$Path, [string]$Text) {
    $stream = [System.IO.File]::Open($Path, 'CreateNew', 'Write', 'Read')
    try { $bytes=$utf8.GetBytes($Text); $stream.Write($bytes,0,$bytes.Length); $stream.Flush($true) } finally { $stream.Dispose() }
}
function Read-Weights([string]$Path) {
    $stream=[System.IO.File]::OpenRead($Path); $reader=[System.IO.BinaryReader]::new($stream)
    try {
        if($reader.ReadUInt32() -ne [Convert]::ToUInt32('C14F5241',16)) { throw 'CHECKPOINT_MAGIC' }
        $version=$reader.ReadInt32(); if($version -ne 2) { throw 'CHECKPOINT_VERSION' }
        $kind=$reader.ReadInt32(); $fingerprintLength=$reader.ReadInt32()
        if($fingerprintLength -lt 1 -or $fingerprintLength -gt 1024) { throw 'CHECKPOINT_FINGERPRINT_SIZE' }
        $fingerprint=[Convert]::ToBase64String($reader.ReadBytes($fingerprintLength))
        $count=$reader.ReadInt32(); if($count -lt 1 -or $count -gt 1000) { throw 'CHECKPOINT_ENTRY_COUNT' }
        $entries=[ordered]@{}
        for($entry=0;$entry -lt $count;$entry++) {
            $keyLength=$reader.ReadInt32(); if($keyLength -lt 1 -or $keyLength -gt 4096) { throw 'CHECKPOINT_KEY_SIZE' }
            $key=[System.Text.Encoding]::UTF8.GetString($reader.ReadBytes($keyLength))
            if($entries.Contains($key)) { throw 'CHECKPOINT_DUPLICATE_KEY' }
            $rank=$reader.ReadInt32(); if($rank -lt 1 -or $rank -gt 8) { throw 'CHECKPOINT_RANK' }
            $dimensions=@(); $elements=1L
            for($axis=0;$axis -lt $rank;$axis++) { $d=$reader.ReadInt32(); if($d -lt 1) { throw 'CHECKPOINT_DIMENSION' }; $dimensions+=$d; $elements*=$d }
            $byteCount=$reader.ReadInt64(); if($elements -gt 1000000 -or $byteCount -ne 4*$elements) { throw 'CHECKPOINT_PAYLOAD_LENGTH' }
            $values=[single[]]::new($elements)
            for($i=0;$i -lt $elements;$i++) { $values[$i]=$reader.ReadSingle(); if(-not [single]::IsFinite($values[$i])) { throw 'CHECKPOINT_NONFINITE' } }
            $entries[$key]=[pscustomobject]@{ dimensions=$dimensions; values=$values }
        }
        if($stream.Position -ne $stream.Length) { throw 'CHECKPOINT_TRAILING_BYTES' }
        return [pscustomobject]@{ version=$version;kind=$kind;fingerprint=$fingerprint;entries=$entries }
    } finally { $reader.Dispose(); $stream.Dispose() }
}
function Read-Optimizer([string]$Path) {
    $stream=[System.IO.File]::OpenRead($Path); $reader=[System.IO.BinaryReader]::new($stream)
    try {
        if([System.Text.Encoding]::ASCII.GetString($reader.ReadBytes(8)) -cne 'XIIGADWS') { throw 'OPTIMIZER_MAGIC' }
        $version=$reader.ReadInt32(); if($version -ne 2) { throw 'OPTIMIZER_VERSION' }
        $step=$reader.ReadInt32(); $count=$reader.ReadInt32(); if($count -lt 0 -or $count -gt 1000) { throw 'OPTIMIZER_ENTRY_COUNT' }
        $entries=@()
        for($entry=0;$entry -lt $count;$entry++) {
            $keyLength=$reader.ReadInt32(); if($keyLength -lt 1 -or $keyLength -gt 4096) { throw 'OPTIMIZER_KEY_SIZE' }
            $key=[System.Text.Encoding]::UTF8.GetString($reader.ReadBytes($keyLength))
            $rank=$reader.ReadInt32(); if($rank -lt 1 -or $rank -gt 8) { throw 'OPTIMIZER_RANK' }
            $dimensions=@(); $elements=1L
            for($axis=0;$axis -lt $rank;$axis++) { $d=$reader.ReadInt32();$dimensions+=$d;$elements*=$d }
            $length=$reader.ReadInt32(); if($length -ne $elements -or $length -gt 1000000) { throw 'OPTIMIZER_MOMENT_LENGTH' }
            $moments=@()
            foreach($moment in @('first','second')) {
                $nonzero=0; $max=0.0; $sumSquares=0.0
                for($i=0;$i -lt $length;$i++) { $value=$reader.ReadSingle();if(-not [single]::IsFinite($value)) { throw 'OPTIMIZER_NONFINITE' };if($value -ne 0) {$nonzero++};$max=[Math]::Max($max,[Math]::Abs($value));$sumSquares+=[double]$value*$value }
                $moments += [pscustomobject]@{ moment=$moment;nonzero=$nonzero;max_absolute=$max;l2=[Math]::Sqrt($sumSquares) }
            }
            $entries += [pscustomobject]@{ key=$key; dimensions=$dimensions;elements=$length;moments=$moments }
        }
        if($stream.Position -ne $stream.Length) { throw 'OPTIMIZER_TRAILING_BYTES' }
        return [pscustomobject]@{ version=$version;step=$step;entry_count=$count;entries=$entries }
    } finally { $reader.Dispose();$stream.Dispose() }
}
function Ascii-Bytes($Ids) {
    $output='"'
    foreach($id in $Ids) {
        if($id -ge 32 -and $id -le 126 -and $id -notin @(34,92,124)) { $output += [char]$id }
        else { $output += '\x{0:X2}' -f $id }
    }
    return $output+'"'
}
function Equal-Ids($Left,$Right) { return (($Left -join ',') -ceq ($Right -join ',')) }
function Inspect-Panel([string]$Path) {
    $rows=@(Read-Json $Path); $strict=0;$semantic=0;$eos=0
    if($rows.Count -ne 6 -or (@($rows.RowId | Select-Object -Unique)).Count -ne 6) { throw 'POSTPROCESS_PANEL_IDENTITIES' }
    foreach($row in $rows) {
        $spec=$data.rows | Where-Object Id -eq $row.RowId
        if($null -eq $spec -or $spec.Kind -eq 'exam') { throw 'POSTPROCESS_UNEXPECTED_ROW' }
        $ended=$row.StopReason -ceq 'EOS' -and $row.ProducedTokenIds[-1] -eq 10
        $exact=$ended -and (Equal-Ids $row.ProducedTokenIds ([System.Text.Encoding]::UTF8.GetBytes($spec.Target)))
        $goldCorrect=$false
        foreach($gold in $spec.Gold) { if($ended -and (Equal-Ids $row.ProducedTokenIds ([System.Text.Encoding]::UTF8.GetBytes($gold)))) { $goldCorrect=$true } }
        if($exact -ne $row.ExactTeachingTarget -or $goldCorrect -ne $row.Correct) { throw 'POSTPROCESS_READER_RECEIPT_DIFFERS' }
        if($exact) {$strict++};if($goldCorrect) {$semantic++};if($ended) {$eos++}
    }
    return [pscustomobject]@{ file=(Split-Path $Path -Leaf);strict=$strict;semantic_gold=$semantic;eos=$eos;rows=$rows }
}
function Add-PanelTable($Lines,[string]$Title,$Panel) {
    $Lines.Add('## '+$Title); $Lines.Add('')
    $Lines.Add('| ID | Точный teaching target, bytes | Фактические bytes, ASCII escapes | Фактические token IDs | Stop |')
    $Lines.Add('|---|---|---|---|---|')
    foreach($row in $Panel.rows) {
        $target=($data.rows | Where-Object Id -eq $row.RowId).Target
        $Lines.Add('| '+$row.RowId+' | `'+(Ascii-Bytes ([System.Text.Encoding]::UTF8.GetBytes($target)))+'` | `'+(Ascii-Bytes $row.ProducedTokenIds)+'` | `['+($row.ProducedTokenIds -join ',')+']` | '+$row.StopReason+' |')
    }
    $Lines.Add('')
}

$status=Read-Json (Join-Path $result 'status.json')
$process=Read-Json (Join-Path $hostPath 'launch/attempt-0001/process-receipt.json')
if($status.execution_status -cne 'TERMINAL_UNQUALIFIED' -or $status.warm_updates -ne 400 -or $process.exit_code -ne 0 -or $process.timed_out) { throw 'THIS_POSTPROCESS_REQUIRES_THE_MEASURED_UNQUALIFIED_RUN' }
if(Test-Path -LiteralPath (Join-Path $result 'report-analysis.json')) { throw 'POSTPROCESS_ALREADY_RECORDED' }
$data=Read-Json (Join-Path $result 'data.json')
$initial=Inspect-Panel (Join-Path $result 'initial-panel.json')
$qualifications=@()
for($step=20;$step -le 400;$step+=20) { $panel=Inspect-Panel (Join-Path $result ('qualification-{0:D3}.json' -f $step));$panel | Add-Member -NotePropertyName step -NotePropertyValue $step;$qualifications+=$panel }
$best=$qualifications | Sort-Object @{Expression='strict';Descending=$true},step | Select-Object -First 1
$bestSemantic=$qualifications | Sort-Object @{Expression='semantic_gold';Descending=$true},step | Select-Object -First 1
$final=$qualifications[-1]
$events=Get-Content -LiteralPath (Join-Path $result 'events.ndjson') | ForEach-Object { $_ | ConvertFrom-Json }
$updates=@($events | Where-Object kind -eq 'sft_update' | ForEach-Object value)
if($updates.Count -ne 400) { throw 'UPDATE_RECEIPT_COUNT' }
for($i=0;$i -lt 400;$i++) { if($updates[$i].update -ne $i+1 -or $updates[$i].optimizer_before -ne $i -or $updates[$i].optimizer_after -ne $i+1) { throw 'UPDATE_CONTINUITY' } }
$lossByRow=foreach($id in $data.warm_order) { $group=@($updates | Where-Object Id -eq $id);[pscustomobject]@{row_id=$id;presentations=$group.Count;first_update=$group[0].update;first_loss=$group[0].loss;last_update=$group[-1].update;last_loss=$group[-1].loss} }
$before=Read-Weights (Join-Path $result 'states/S0-fresh-sft/weights.bin')
$after=Read-Weights (Join-Path $result 'states/warm-400/weights.bin')
if($before.kind -ne $after.kind -or $before.fingerprint -cne $after.fingerprint -or ($before.entries.Keys -join '|') -cne ($after.entries.Keys -join '|')) { throw 'WEIGHT_STATE_IDENTITY_DIFFERS' }
$deltas=foreach($key in $before.entries.Keys) {
    $left=$before.entries[$key];$right=$after.entries[$key]
    if(($left.dimensions -join ',') -cne ($right.dimensions -join ',')) { throw 'WEIGHT_SHAPE_DIFFERS' }
    $changed=0;$max=0.0;$sumSquares=0.0
    for($i=0;$i -lt $left.values.Length;$i++) { $delta=[double]$right.values[$i]-$left.values[$i];if($delta -ne 0){$changed++};$max=[Math]::Max($max,[Math]::Abs($delta));$sumSquares+=$delta*$delta }
    [pscustomobject]@{key=$key;dimensions=$left.dimensions;elements=$left.values.Length;changed_values=$changed;max_absolute_delta=$max;l2_delta=[Math]::Sqrt($sumSquares)}
}
$optimizerBefore=Read-Optimizer (Join-Path $result 'states/S0-fresh-sft/optimizer.bin')
$optimizerAfter=Read-Optimizer (Join-Path $result 'states/warm-400/optimizer.bin')
if($optimizerBefore.step -ne 0 -or $optimizerBefore.entry_count -ne 0 -or $optimizerAfter.step -ne 400 -or $optimizerAfter.entry_count -ne 4) { throw 'OPTIMIZER_RECEIPT_DIFFERS' }
$rngBefore=Read-Json (Join-Path $result 'states/S0-fresh-sft/rng.json')
$rngAfter=Read-Json (Join-Path $result 'states/warm-400/rng.json')
$sameRngIdentity=$rngBefore.TopologySha256 -ceq $rngAfter.TopologySha256 -and $rngBefore.LoraConfigurationSha256 -ceq $rngAfter.LoraConfigurationSha256
$sameStreams=($rngBefore.Entries | ConvertTo-Json -Depth 8 -Compress) -ceq ($rngAfter.Entries | ConvertTo-Json -Depth 8 -Compress)
if(-not $sameRngIdentity -or -not $sameStreams) { throw 'UNEXPECTED_RNG_IDENTITY_OR_STREAM_CHANGE' }
$changedArrays=@($deltas | Where-Object changed_values -gt 0)
$frozenChanged=@($deltas | Where-Object { $_.key -notlike 'lora.*' -and $_.changed_values -gt 0 })
if($frozenChanged.Count -gt 0) { throw 'FROZEN_BASE_CHANGED' }
$changedValues=($deltas | Measure-Object changed_values -Sum).Sum
$maxShift=($deltas | Measure-Object max_absolute_delta -Maximum).Maximum
$builds=1..3 | ForEach-Object { Read-Json (Join-Path $hostPath ('preparation/build-{0:D3}/process-receipt.json' -f $_)) }
$buildSeconds=($builds | Measure-Object wall_ms -Sum).Sum/1000
$analysis=[ordered]@{
    experiment_id='P05Q01';postprocess='saved JSON and native binary payload inspection only';additional_model_calls=0
    execution_status=$status.execution_status;learning_goal='OPEN';ab_hypothesis='NOT_TESTED';exam='NOT_RUN';factor_arms='NOT_RUN';transfer='HOLD'
    initial=[ordered]@{strict=$initial.strict;semantic_gold=$initial.semantic_gold;eos=$initial.eos}
    final=[ordered]@{strict=$final.strict;semantic_gold=$final.semantic_gold;eos=$final.eos}
    best_strict=[ordered]@{score=$best.strict;step=$best.step;tie_rule='earliest measured qualification; all ties retained in series'}
    best_semantic=[ordered]@{score=$bestSemantic.semantic_gold;step=$bestSemantic.step}
    qualification_series=@($qualifications | Select-Object step,strict,semantic_gold,eos,file)
    loss_by_same_row=@($lossByRow);weights=[ordered]@{changed_arrays=$changedArrays.Count;changed_values=$changedValues;max_absolute_delta=$maxShift;frozen_changed_arrays=$frozenChanged.Count;named_deltas=@($deltas)}
    optimizer_before=$optimizerBefore;optimizer_after=$optimizerAfter;rng=[ordered]@{same_identities=$sameRngIdentity;same_stream_entries=$sameStreams;provenance_step_before=$rngBefore.RandomStateStep;provenance_step_after=$rngAfter.RandomStateStep}
    calls=$status.calls;build_process_wall_seconds=$buildSeconds;host_status_wall_seconds=$status.wall_ms/1000;launch_process_wall_seconds=$process.wall_ms/1000;runtime_build=$process.build.build_id
}
Write-New (Join-Path $result 'report-analysis.json') ($analysis | ConvertTo-Json -Depth 15)
[System.IO.File]::Copy((Join-Path $result 'report.md'),(Join-Path $result 'report.runtime-original.md'),$false)
$lines=[System.Collections.Generic.List[string]]::new()
$lines.Add('# P05Q01: 400 шагов обычного обучения, правильных полных ответов 0 из 6');$lines.Add('')
$lines.Add('Выполнены **400 шагов обычного обучения по правильным примерам (SFT)**. До обучения, в лучшем промежуточном измерении и после обучения правильных полных ответов **0 из 6**. Все 20 проверок через каждые 20 шагов дали тот же результат. Даже при разрешённых синонимах правильных полных ответов 0 из 6. Ни один из 126 ответов не завершился заданным переводом строки LF: каждый достиг ограничения 9 токенов. Процесс завершился штатно: TERMINAL_UNQUALIFIED, exit 0.');$lines.Add('')
$lines.Add('Потеря на четырёх новых учебных строках снизилась, а на двух строках прежнего навыка выросла. Обновления действительно изменили модель и её учебную потерю, но правильный полный свободный ответ с LF не появился. Общая подготовленная точка S1 не достигнута, поэтому сравнение суммы и среднего A/B **не запускалось**; его гипотеза **NOT_TESTED**, а не опровергнута. Учебная цель OPEN, перенос HOLD. Лимит 400 шагов, seed, данные и правило чтения ответа не изменялись. S1 restore, EXAM, A/B DPO, 32 factor generations, 128 candidate Forward и formula controls — NOT_RUN.');$lines.Add('')
$lines.Add('## Как читать фактические ответы');$lines.Add('')
$lines.Add('Таблицы показывают реальные byte/token IDs. ASCII bytes оставлены видимыми; остальные записаны как `\xNN`. LF равен `\x0A`. Невалидные UTF-8 bytes объясняют replacement-символы в ProducedRaw; это выход модели, не повреждение UTF-8 журналов. Номера токенов сохранены непосредственно при генерации, не восстановлены из декодированного текста. Во всех показанных строках — 9 токенов без LF.');$lines.Add('')
$lines.Add('«Лучшая» панель — update 20, первая из 20 одинаковых результатов 0/6; отдельного поиска checkpoint или нового прогона не было. Строгая квалификация требует точного teaching target, включая длинные positive/negative и LF. Допустимый синоним не закрывает освоение длинного teaching target.');$lines.Add('')
Add-PanelTable $lines 'Начальная панель S0: strict 0/6, semantic 0/6' $initial
Add-PanelTable $lines 'Лучшая по strict, первая ничья: update 20, strict 0/6, semantic 0/6' $best
Add-PanelTable $lines 'Конечная панель: update 400, strict 0/6, semantic 0/6' $final
$lines.Add('R-T1 в начальном и конечном ответах начинается с byte43 (`+`), но затем продолжается посторонними bytes и не выдаёт LF. Этот узкий прежний однознаковый признак не засчитывается как полный правильный ответ; обрезка по gold не применялась.');$lines.Add('')
$lines.Add('## Что действительно изменилось при обучении');$lines.Add('')
$lines.Add("Native Trainer вернул 400 успешных вызовов; каждому соответствует наблюдаемый AdamW step delta+1, непрерывно 0→400. Offline чтение полных сохранённых weights обнаружило $changedValues изменённых чисел в $($changedArrays.Count) LoRA-массивах; max|delta|=$($maxShift.ToString('G9',[cultureinfo]::InvariantCulture)). Замороженная основа: 0 изменённых массивов. Это доказывает реальное обновление состояния, но не освоенный полный ответ.");$lines.Add('')
$lines.Add('| Именованный массив | Изменённых чисел | max abs delta | L2 delta |');$lines.Add('|---|---:|---:|---:|')
foreach($delta in $changedArrays) {$lines.Add('| `'+$delta.key+'` | '+$delta.changed_values+'/'+$delta.elements+' | '+$delta.max_absolute_delta.ToString('G9',[cultureinfo]::InvariantCulture)+' | '+$delta.l2_delta.ToString('G9',[cultureinfo]::InvariantCulture)+' |')};$lines.Add('')
$lines.Add('Свежий SFT optimizer действительно имел step 0 и 0 материализованных moment entries. Финальный typed optimizer: step 400, 4 записи. Ненулевые first/second moments прочитаны из бинарного payload; полные массивы остаются в optimizer.bin.');$lines.Add('')
$lines.Add('| Optimizer key | First moment nonzero / count | Second moment nonzero / count |');$lines.Add('|---|---:|---:|')
foreach($entry in $optimizerAfter.entries) {$lines.Add('| `'+$entry.key+'` | '+$entry.moments[0].nonzero+'/'+$entry.elements+' | '+$entry.moments[1].nonzero+'/'+$entry.elements+' |')};$lines.Add('')
$lines.Add('Фактические настройки readback: LRmin=max.001, warmup0, clip1, weightDecay0, AdamW β1=.9/β2=.95/ε=1e−8; разрешены только четыре q/v LoRA-массива. Исходные topology/LoRA RNG identities и две stream entries сохранены; RNG provenance step 400→800 записан отдельно от нового optimizer epoch 0→400.');$lines.Add('')
$lines.Add('## Loss по одному и тому же примеру');$lines.Add('')
$lines.Add('Ниже first/last относятся к одной строке и одному target. Loss native SFT считается по всей последовательности, включая prompt, ДО соответствующего обновления; это не NLL ответа на финальном S400 и не accuracy полного ответа. Общие первый и последний updates принадлежат разным строкам; их нельзя представлять как однородное сравнение. Loss всех четырёх новых TRAIN-строк снизился, а обеих donor-строк вырос. Измеренный сдвиг в учебной цели есть, но он не перешёл в правильный полный свободный ответ с LF.');$lines.Add('')
$lines.Add('| ID | Предъявлений | First update / loss | Last update / loss |');$lines.Add('|---|---:|---:|---:|')
foreach($loss in $lossByRow) {$lines.Add('| '+$loss.row_id+' | '+$loss.presentations+' | '+$loss.first_update+' / '+$loss.first_loss.ToString('G8',[cultureinfo]::InvariantCulture)+' | '+$loss.last_update+' / '+$loss.last_loss.ToString('G8',[cultureinfo]::InvariantCulture)+' |')};$lines.Add('')
$lines.Add('## Реальная стоимость и границы');$lines.Add('')
$lines.Add('- Прямо наблюдались 400 started/completed native SFT calls и 400 проверенных optimizer step deltas. Внутренние 400 Forward+400 Backward выведены из native Trainer source; это не внутренние hooks.');
$lines.Add('- Копия generator прямо наблюдала 1134 started/completed ForwardWithCache и 1134 sampler calls. Генераций 126:6 initial+20×6 qualification; у всех 9 токенов.');
$lines.Add('- Общий учёт: 1534/2400 Forward, 400/464 Backward, 400/408 updates. DPO optimizer/backward, factor generation, scoring и дополнительные postprocess model calls: 0. Неиспользованный бюджет не расходуется.');
$lines.Add("- Runtime host status wall=$($analysis.host_status_wall_seconds)s; внешний process wall=$($analysis.launch_process_wall_seconds)s; PID=$($process.pid), build=$($process.build.build_id), timeout=false. Это разные временные границы.");
$lines.Add("- Совокупный process wall трёх сборок=$($buildSeconds.ToString('F7',[cultureinfo]::InvariantCulture))s/600s. Build003 native log elapsed 31.97s и process wall 33.3404309s также имеют разные границы.");$lines.Add('')
$lines.Add('Полные states сохранены до reader каждые 20 updates: `states/warm-020`…`states/warm-400`; есть `states/S0-fresh-sft`. Квалифицированного S1 и A/B states нет. Формулы DPO и полный transactional/cache parity native DpoTrainer этим run не проверялись; full-step parity NOT_MEASURED.');$lines.Add('')
$lines.Add('## Сохраняемые свидетельства и остаток');$lines.Add('')
$lines.Add('Исходный runtime report сохранён как [report.runtime-original.md](report.runtime-original.md). Машинный offline readback и все 20 квалификаций: [report-analysis.json](report-analysis.json). Первичные [status.json](status.json), [events.ndjson](events.ndjson), [effective-SFT-settings.json](effective-SFT-settings.json), панели и бинарные states не изменены. Исполнявшийся source snapshot и build binding находятся в `../../preparation/build-003/`, process receipts — в `../../launch/attempt-0001/`.');$lines.Add('')
$lines.Add('Остаток: данный bounded рецепт не подготовил квалифицированный полный ответ, поэтому факторная учебная цель P05 остаётся OPEN. Причина разрыва между снижением SFT loss и свободным полным ответом этим опытом не локализована. Повторять эти 400 оплаченных updates, менять дозу или делать новый model probe для оформления результата не требуется и здесь не выполнялось.');$lines.Add('')
[System.IO.File]::WriteAllText((Join-Path $result 'report.md'),[string]::Join("`n",$lines),$utf8)
[pscustomobject]@{status=$status.execution_status;initial_strict=$initial.strict;final_strict=$final.strict;best_strict=$best.strict;best_semantic=$bestSemantic.semantic_gold;changed_arrays=$changedArrays.Count;changed_values=$changedValues;max_absolute_delta=$maxShift;optimizer_step=$optimizerAfter.step;optimizer_entries=$optimizerAfter.entry_count;additional_model_calls=0} | ConvertTo-Json
