# Only an analysis of an already saved attempt. There is no call of a DLL, Train, Load or Flow.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/ProcessTools.ps1"
$r = "$PSScriptRoot/results-01"
function Read-Json([string]$Name) { Get-Content -LiteralPath "$r/$Name" -Raw | ConvertFrom-Json -Depth 100 }
$p = Read-Json 'terminal-producer.json'
$c = Read-Json 'terminal-child.json'
$s = Read-Json 'terminal-shell.json'
$v = Read-Json 'validation.json'
$build = Read-Json 'build-identity.json'
$admissions = @(Read-Json 'admissions-producer.json')
$answers = @((Read-Json 'answers-producer.json')) + @((Read-Json 'answers-child.json'))
$a = $admissions | Where-Object stage -EQ 'A-malformed'
$b = $admissions | Where-Object stage -EQ 'B-malformed'
$ca = $admissions | Where-Object stage -EQ 'A-corrected'
$cb = $admissions | Where-Object stage -EQ 'B-corrected'
$io = @((Read-Json 'io-producer.json')) + @((Read-Json 'io-child.json'))
$summaries = @()
foreach ($stage in @('cold','S0','A-pre','A-failure','A-final','B-pre','B-failure','B-final','A-child','B-child')) {
    $panel = @($answers | Where-Object stage -EQ $stage)
    if ($panel.Count -ne 2) { throw "PANEL_KEYSET:$stage" }
    $summaries += [ordered]@{ stage=$stage; correct=@($panel | Where-Object correct).Count; total=2;
        constant_answer_ceiling=1; distinct_actual_answers=@($panel.actual | Sort-Object -Unique).Count;
        confidence_min=($panel.confidence | Measure-Object -Minimum).Minimum;
        confidence_max=($panel.confidence | Measure-Object -Maximum).Maximum; answers=$panel }
}
$metrics = [ordered]@{
    experiment='HELDOUT-ADMISSION-ATOMICITY-01'; queue='Q129'; attempt='results-01'; execution_status='COMPLETED';
    result_status='RESULT_RECORDED'; package_accepted_by_saved_consumer=$v.accepted;
    parent_independent_review='PENDING'; learning_validity='VALID_FOR_NAMED_UNIT_EXACT_RECALL';
    integrity_hypothesis='NOT_SUPPORTED_IN_VALID_COMPARISON'; early_rejection='OBSERVED_LESS_WORK_ON_THIS_FIXTURE'; transfer='HOLD';
    scientific_attempts=1; native_batches=4; successful_native_batches=3; failed_native_batches=1;
    completed_training_iterations=4; counter_kind='runtime completed-training-iteration, not direct TrainOnExample hook';
    published_lessons_reported=3; discarded_staged_lessons=1; outer_admissions=5; outer_rows=9; native_rows=7;
    ordinary_flow=20; explicit_exports=7; native_saves=3; native_loads=4;
    source_derived=[ordered]@{ internal_execute=2; save_internal_exports=3; learning_AddPair=12; staging_AddPair=9; load_AddPair=18; all_physical_AddPair=39 };
    base_acquired_from_cold=@('keep'); acquired_after_corrected_A=@('open file'); acquired_after_corrected_B=@('open file');
    lost_after_failure_A=@(); lost_after_failure_B=@(); lost_after_corrected_A=@(); lost_after_corrected_B=@();
    child_correct_A=2; child_correct_B=2; child_train=0; child_explicit_exports=0;
    panel_summaries=$summaries; admissions=$admissions;
    refusal_delta_B_minus_A=[ordered]@{ elapsed_ms=$b.cost.elapsed_ms-$a.cost.elapsed_ms; cpu_ms=$b.cost.process_cpu_ms-$a.cost.process_cpu_ms;
        allocated_bytes=$b.cost.allocated_bytes-$a.cost.allocated_bytes; native_calls=-1; completed_training_iterations=-1; integrity_delta=0 };
    corrected_delta_B_minus_A=[ordered]@{ elapsed_ms=$cb.cost.elapsed_ms-$ca.cost.elapsed_ms; allocated_bytes=$cb.cost.allocated_bytes-$ca.cost.allocated_bytes };
    io=$io; producer_cost=$p.cost; child_cost=$c.cost; shell=$s; build=$build;
    neural_optimizer='N/A: executor updates exact/KNN memory; no neural optimizer or DPO loss';
    additional_train=0; additional_flow=0; additional_native_load=0;
    limits=@('N=1; fixed A then B order; no statistical inference','observer stack collection is included in admission costs',
        'CPU zero is a sampled counter result, not absence of work','peak is process cumulative peak, not per-arm allocation',
        'two presented phrases, heldout repeats new training phrase; no generalization test','internal Execute and nested AddPair are source-derived, not direct hooks',
        'outer ProcessTools peak_working_set_bytes unavailable/null; inner native-process peak is measured');
    claim_scope='one Q129 PRIMARY and its saved consumer/exit controls'; evidence_scope='native producer, separate child, seven full snapshots, three checkpoints, raw iteration stacks and terminal receipts';
    count_claimed=1; independent_evidence_count=1; subagent_id_or_NONE='/root/experiment_129'; downgrade_needed=$false;
    requested_model='gpt-6-astra'; requested_reasoning_effort='xhigh'; git_mutations=$false; must_stop_after_report=$true
}
Save-Json "$r/metrics.json" $metrics
Save-Json "$r/observations.json" ([ordered]@{
    answers=$answers; atomicity_A=(Read-Json 'A-atomicity.json'); atomicity_B=(Read-Json 'B-atomicity.json');
    failure_A=$a.outcome; failure_B=$b.outcome; finalizer=$v; shell_controls=(Get-Content -LiteralPath "$PSScriptRoot/checks-exit-01/results.json" -Raw | ConvertFrom-Json);
    recovery='not needed; exact native final checkpoints preserved; saved report reanalysis only'; additional_train=0;
    interpretation='S0 retained before any restore; corrected new phrase acquired; independent process restores exact recall; transfer remains HOLD'
})
$report = @'
# Q129: что происходит при повреждённой отложенной строке

**Обе живые модели сохранили `keep → сохрани` сразу после отказа, без отката. Исправленная партия затем научила обе `open file → открой файл`. Отдельный процесс загрузил оба конечных сохранения и дал 2/2 правильных ответа у каждого, без обучения.**

Состояние опыта: RESULT_RECORDED, единственный PRIMARY `results-01`, 3 ноября 2026. Собственный потребитель сохранённых свидетельств принял полный пакет; независимая приёмка родителем ещё не выполнена. Гипотеза о нарушении живой атомарности при позднем JSON-отказе не подтвердилась: действующий продукт уже обучает закрытую копию. Ранний отказ B сэкономил один нативный вызов и одну завершённую учебную итерацию. Пригодность переноса в продукт — HOLD: этот узкий опыт не заменяет продуктовую приёмку общего preflight.

## Ответы и обучение

| Точка | keep | open file | Верно |
|---|---|---|---:|
| Холодная машина | `[EN_RU:BOOTSTRAP] keep` | `[EN_RU:BOOTSTRAP] open file` | 0/2 |
| Общая обученная S0 | сохрани | `[EN_RU:BOOTSTRAP] open file` | 1/2 |
| A до партии и сразу после отказа | сохрани | `[EN_RU:BOOTSTRAP] open file` | 1/2 |
| B до партии и сразу после отказа | сохрани | `[EN_RU:BOOTSTRAP] open file` | 1/2 |
| A после corrected | сохрани | открой файл | 2/2 |
| B после corrected | сохрани | открой файл | 2/2 |
| Новый процесс, загрузка A | сохрани | открой файл | 2/2 |
| Новый процесс, загрузка B | сохрани | открой файл | 2/2 |

База приобрела один ответ, каждое плечо после corrected приобрело один новый ответ; потерянных ответов — 0. Успешные ответы пришли через `executor-en_ru-exact-source`, verdict `TRANSLATED`, confidence 0,99. Холодные/неизученные ответы — bootstrap, verdict `TRANSLATION_LOW_CONFIDENCE`, confidence 0,5. В каждой панели два различных текста. Предел одного постоянного ответа — 1/2: два эталона различны; конечные 2/2 его превышают. Конечная confidence одинакова у двух строк, её различение не выдаётся за доказательство обучения.

Это **точное усвоение двух предъявленных фраз**, а не обобщение. `hoa-eval` повторяет новую учебную фразу; он служит проверкой допуска/измерения, не независимым языковым экзаменом. Нейронных слоёв, градиентов, optimizer-state и DPO-обновлений в этом пути нет: ExecutorUnit записывает точную память и KNN. Поле rejected задано прежним fixture, но обучатель исполнителя его не использует.

## Что произошло внутри

A получил настоящий `System.Text.Json.JsonException` из `ExecutorUnit.MeasureAccuracy` после обработки `hoa-new` в закрытой копии. Полный stack сохранён в `A-malformed.admission.json`; до публикации выполнение не дошло. B вернул `HELDOUT_ROW_UNREADABLE`, offending row `hoa-eval`, до нативного вызова. Исправление изменило только chosen JSON отложенной строки; IDs, порядок, unit и batch остались прежними.

После отказа у A и B немедленно сохранён full state, затем прочитана панель. Между отказом и снимком нет Load/Import/restore. Это проверяется порядком событий в `events.ndjson`, полным снимком и тем же живым holder/runtime/flow/KNN/trainer. Общий нормализованный hash S0/pre/failure у обоих:

`605f0883d8de53ad1b70719cf80e3b28fd31dad3453d767cae3808859eff79df`.

Нормализация исключает только время ExportedAtUtc, а обученное содержимое, история и её ресурсные поля остаются. Публикация до/после отказа — 2, semantic version — 0.1.1, KNN — 3 записи, точная карта — 1, identity — только hoa-base. После corrected публикация — 3, semantic version — 0.1.2, KNN — 6, точная карта — 2, identities hoa-base/hoa-new по одному. hoa-eval не обучен. Phrase/word/surface карты и tokenizer/verifier corrections пусты. HasStructuredTraining уже true от S0 и отдельно ничего не доказывает. История — один принятый batch в S0, два в final. Свежезагруженная машина имеет локальную публикацию 2, сохраняя semantic version 0.1.2; номер публикации не является глобальным номером сохранения.

Неопубликованная повреждённая A-копия не объявляется сохранённым кандидатом: этот JSON-exception путь выбрасывает её до candidateVersion. Реально сохранены S0 и оба corrected final через native SaveCheckpointAsync. Это отдельные вещи.

## Доза и наблюдение

| Измеренное на внешней/учебной границе | Значение |
|---|---:|
| Допуски / внешние строки | 5 / 9 |
| Нативные batch / строки | 4 / 7 |
| Успешные / неуспешные native batch | 3 / 1 |
| Completed-training-iteration | 4 |
| Из них опубликованные / отброшенная staged | 3 / 1 |
| Обычный Flow | 20 = producer16 + child4 |
| Native Save / Load | 3 / 4 |
| Явный ExportCheckpoint | 7 |
| Дополнительный Train / Flow / Load при отчёте | 0 / 0 / 0 |

Счётчик уроков не подставляет `+1` по факту NativeCalled. В raw `*.iterations.json` есть четыре `resumed` на native foreach `TranslationMachine.cs:487`, **IL offset804**: hoa-base, A malformed hoa-new, A corrected hoa-new, B corrected hoa-new. B malformed — 0. Это runtime **completed-training-iteration**, не прямой hook TrainOnExample. Прозрачная коллекция сохраняет Count/индексатор/значения/порядок. Для этих данных известный executor-en_ru присутствует в live trainers, HeldOut=false, input/chosen ненулевые и непустые, поэтому исходник не имеет применимого skip/continue до вызова. Нативный RowsTrained каждого успешного batch независимо сообщил 1. Отложенные строки в наблюдаемые учебные события не включены. Raw стек/файл/line/IL позволяет пересчёт без обучения.

**Выведено из source, а не измерено прямыми внутренними hooks:** 2 внутренних Execute в двух успешных heldout evaluation; 3 внутренних Export у Save; AddPair 12 учебных +9 при staging +18 при четырёх загрузках =39 физических. Основание: TrainOnExample делает три AddPair, StageRuntimeCopy/Load вызывают ImportCheckpoint, который восстанавливает каждую запись через AddPair. Результаты native accuracy 1 на каждом единственном corrected heldout согласуются с двумя Execute. Ошибка A возникла до его Execute.

## Цена и полезный эффект

| Допуск | Полное время, мс | CPU процесса, мс | Выделено байт | Накопленный peak процесса, байт |
|---|---:|---:|---:|---:|
| База | 127,2648 | 93,75 | 528024 | 41750528 |
| A malformed | 26,7294 | 31,25 | 696344 | 49352704 |
| B malformed | 1,6911 | 0 | 118688 | 53911552 |
| A corrected | 31,3208 | 31,25 | 734432 | 53207040 |
| B corrected | 13,8104 | 0 | 775064 | 53911552 |

В этой последовательности B malformed: −25,0383 мс, −577656 выделенных байт, на один native call и один обработанный staged урок меньше. Изменение целостности и качества после отказа — **0**. B corrected выделил на 40632 байта больше A corrected: цена раннего чтения не исчезает на правильной партии. Время B corrected меньше на 17,5104 мс, но это не оценка причинной цены preflight.

**N=1, порядок A→B фиксирован, прогрева/повторов нет.** Сбор стеков наблюдателя входит в цену, запись raw событий на диск выполняется после замера допуска; полное внешнее измерение включает оформление отказа/stack. Поэтому разница не является чистым production-speedup и не имеет статистической оценки. CPU0 — показание счётчика с конечным разрешением, не отсутствие CPU-работы; наблюдаемые ненулевые шаги кратны 15,625 мс. Peak накоплен с начала процесса, B наследует уже достигнутый пик A; сравнивать его как независимую память плеч нельзя. AllocatedBytes — прирост GC total allocated, не retained heap. Внешний ProcessTools не получил peak после завершения и сохранил null; внутренний процессный peak измерен и приведён выше.

Producer: 1964,7291 мс, CPU 1078,125 мс, allocation 12627328 байт, peak 55721984 байт. Child: 764,6105 мс, CPU 609,375 мс, allocation 3963472 байт, peak 41697280 байт. Полные построчные затраты 20 Flow — в answers и metrics, а не скрыты в цене Train.

| Native I/O | Время, мс | CPU, мс | Allocation, байт | Размер checkpoint, байт |
|---|---:|---:|---:|---:|
| Save S0 | 28,0902 | 31,25 | 386896 | 2921 |
| Load S0 для A | 12,4747 | 31,25 | 82680 | 2921 |
| Save A | 14,6100 | 0 | 24440 | 3899 |
| Load S0 для B | 3,1286 | 0 | 78104 | 2921 |
| Save B | 9,9425 | 0 | 24440 | 3899 |
| Child Load A | 95,9599 | 93,75 | 121360 | 3899 |
| Child Load B | 11,1002 | 15,625 | 86552 | 3899 |

Native store locators — полные абсолютные пути в bundle/io. Имена файлов в каталоге results-01: `S0.checkpoint.json`, `A.checkpoint.json`, `B.checkpoint.json`. Все три UTF-8 без BOM. Hash относится к тем же физическим bytes, которые проверил child до Load:

- S0: `d3e8cf59197de85e6cae11fc43667212f60bcdb5eef2b8d9222d29d7709cd6a7`.
- A: `6bd47bbda416710e05592fd2fe307e3cdeb1dfe654b25b3034580c6002b7ca07`.
- B: `48bad803eb00b9622d442f0611689533ebe4c95b49d23bbd343f1ee22e31552c`.

## Пакет, отказы и внешний итог

Один и тот же SavedEvidence.Validate принял честный пакет и отверг 10 адресных порч: отсутствующий immediate poststate; отсутствующий final checkpoint; изменённый target при тех же counts; mandatory same_state=false; ненулевой producer; ненулевой child; отсутствующий ключ счётчика; подменённый ID панели при том же count; confidence="NaN"; добавленный BOM при прежнем hash. Это сохранённый анализ, не дополнительные научные запуски. Имена predicates/потребителей/влияние на общий exit перечислены в `consumer-contract.md`; точные причины — `validation.json`.

Отдельно реальные маленькие helper-процессы проверили общий PowerShell Get-CombinedExit: 0/0→0,0/9→9,9/0→9,9/9→9. Их raw logs и terminal receipts сохранены в `../checks-exit-01`; Train/Flow0. В основной попытке ненулевой producer/child/verifier также даёт shell9. Честный полный путь вернул producer0/child0/verifier0/shell0. Полнота пакета — не только число строк: проверены contents, exact/keysets, finite confidence/cost, identities/history, actual checkpoint bytes, отдельный PID и немедленный порядок снимка.

## Исполнение и границы

Команда: `pwsh -NoProfile -File C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P12901/Run-Experiment.ps1`. Один Release build PID 20324 exit 0, 96,3588 с; producer PID 19904, child PID 2516. Внешняя попытка 104,9970 с, лимиты build 600 с / producer+child 180 с / total 900 с соблюдены. Сборка SDK 10.0.302 для net9.0, фактическое исполнение .NET 9.0.18. Raw команды/argv/времена в process-*.json. Никаких внешних teacher/model API, новых worktree/clone или Git mutations.

Сборка дала 50 warnings, 0 errors. Один warning относится к host и сохранён без косметической правки уже измеренного исходника:

`SavedEvidence.cs(29,21): warning CS8714: The type 'string?' cannot be used as type parameter 'TKey' in the generic type or method 'Enumerable.ToDictionary<TSource, TKey, TElement>(IEnumerable<TSource>, Func<TSource, TKey>, Func<TSource, TElement>)'. Nullability of type argument 'string?' doesn't match 'notnull' constraint.`

Остальные 49 — в неизменённых зависимостях; их прежнее существование отдельной baseline-сборкой не проверялось. Полные строки находятся в `run-build-1.stdout.log`. Общий solution/full test-suite не запускался. Это ограниченная нативная приёмка данного host и его frozen recipe; поздняя отмена Evaluate, конфликты публикации, ошибки store, typed-invalid JSON и общий языковой preflight не проверены и продуктовыми правками не закрывались.

Source HEAD 739e510b4d41c0a4f419656a18c2ed5bb4323dc1; старый pin паспорта f8784df037b59cf878889eef4d0956f5d0c985e7 сохранён. Новая оснастка — dirty bytes внутри P12901, их SHA в build-identity. Настоящий ProjectReference 27: TrainStructuredBatchAsync → StageRuntimeCopy → ExecutorUnit.TrainOnExample/MeasureAccuracy → TryPublishVersion; обычный путь GetOrchestratorAsync.RunAsync → TranslationRoutingFlow → TrainedTranslationAdapter → Execute. Единственная experimental copy — чистый DescribeUnreadableJson в wrapper. OperationResult фактически из Core.dll, namespace AgentInfrastructure. DLL host `d2532ff0744e9b2f86b742a616f0b116ace95f3ac3c750975806836f501f7960`; native27 `165a360e2bd7e9950cbe00fed04a5f31888b43296ef27d5b0d0095d9b6a40789`. Producer и child использовали одни DLL; после измерения перечисленные в build-identity исполняемые исходники и runner не правились; Write-Report.ps1 добавлен отдельно для анализа сохранённых данных.

При обнаружении старой попытки действовал PRE_MODEL; прежнего terminal receipt не найдено, исторический Train0 не заявлялся. Точные поисковые границы и личное полное чтение обязательного стека — `../preflight.md`. Восстановления/повторного Train для отчёта не потребовалось: конечные native сохранения сохранены, отчёт получен из них и raw. Процесс наблюдения, усвоение двух фраз, отсутствие обобщающего экзамена и HOLD переноса — разные выводы.

claim_scope: один Q129 PRIMARY и собственная проверка пакета. evidence_scope: producer, отдельный child,7 full snapshots,3 checkpoints,4 raw completed-iteration witnesses, терминалы и адресные controls. count_claimed:1 научная траектория. independent_evidence_count:1 научная траектория;20 ответов не объявлены20 независимыми опытами. subagent_id_or_NONE:/root/experiment_129. requested_model:gpt-6-astra; requested_reasoning_effort:xhigh. downgrade_needed:false в этой узкой формулировке. git_mutations:false. must_stop_after_report:true; Q130 не запускался.
'@
[IO.File]::WriteAllText("$r/report.md", ($report -replace "`r`n","`n") + "`n", [Text.UTF8Encoding]::new($false))
Write-Output 'Saved metrics.json, observations.json, report.md; additional Train/Flow/native Load = 0'
