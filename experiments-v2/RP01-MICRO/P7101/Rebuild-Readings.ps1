# Restoring the readings of experiment 71 after a recording defect.
#
# What is repaired. In the run of 31.10.2026 the records of the reader's decisions were saved as empty
# objects. The cause is proved by a direct experiment and not by an assumption: the standard
# .NET serializer writes properties by default and ignores fields
# (JsonSerializerOptions.IncludeFields = False), while the decision record in the program
# is declared through public fields.
#
# What this script does NOT do: it does not launch the experiment program, does not train a model,
# does not change the data, the factor, the budget and a single measured number. The trained
# state of BigramModelV2 is not saved anywhere (the class has neither an export nor
# an import), so a repeated run of the reader is impossible without a repeated
# training, which is forbidden. The table of decisions is assembled from the raw evidence
# already recorded, and the source of every field is named.
#
# The sources of the fields of the decision table:
#   - the arm, the law, the events of the probe, the number of predicates, the answer, the signal feature,
#     the reference, right/wrong come from the run log (metrics.json, the key "журнал_опыта", the experiment log):
#     the program itself printed these lines from the live decision record;
#   - the text of the probe and its fingerprint come from arms.json, the key "правило_пробника" (the probe rule);
#   - the events of the candidates come from arms.json, the keys "плечи[].кандидат_*_события" (arms, candidate events);
#   - the references come from arms.json, the key "эталоны" (references, obtained separately from the reader);
#   - the conditional probabilities are COMPUTED from the saved pair counters of
#     after.json and the vocabulary size of the model by the mechanism's own formula
#     12.SemanticCompiler/Prediction/NgramPredictor.cs:163
#     (count + 1.0) / (rowTotal + vocabSize); this is a computation from raw data
#     and not a reading from the model, and it is marked so in the readings.

$ErrorActionPreference = 'Stop'
Set-StrictMode -Off

# The directory of the host and the directory of the readings.
$H = $PSScriptRoot
$R = Join-Path $H 'results\attempt-0001'

# We read the readings already recorded.
$arms    = Get-Content (Join-Path $R 'arms.json')    -Raw | ConvertFrom-Json
$after   = Get-Content (Join-Path $R 'after.json')   -Raw | ConvertFrom-Json
$metrics = Get-Content (Join-Path $R 'metrics.json') -Raw | ConvertFrom-Json

# We keep the bytes before the restoration: raw evidence is not deleted.
foreach ($имя in 'metrics.json', 'after.json') {
    $копия = Join-Path $R ($имя + '.до-восстановления')
    if (-not (Test-Path -LiteralPath $копия)) {
        Copy-Item -LiteralPath (Join-Path $R $имя) -Destination $копия
        Write-Host ("[сохранено до правки] " + $копия)
    }
}

# Parses a line of counters of the form "X → Y = N" into a table.
function Разбери-Счётчики {
    param($строки)
    $t = @{}
    foreach ($s in $строки) {
        $m = [regex]::Match($s, '^(?<a>.+?) → (?<b>.+?) = (?<n>\d+)$')
        if ($m.Success) { $t[$m.Groups['a'].Value + '→' + $m.Groups['b'].Value] = [int]$m.Groups['n'].Value }
    }
    return $t
}

# Computes the conditional probability by the mechanism's formula from the saved counters.
function Вероятность-По-Счётчикам {
    param($счётчики, [string]$откуда, [string]$куда, [int]$размерСловаряМодели)
    # How many times exactly this transition was observed.
    $count = 0
    if ($счётчики.ContainsKey($откуда + '→' + $куда)) { $count = $счётчики[$откуда + '→' + $куда] }
    # The sum of all observations from this event is the denominator of the row.
    $rowTotal = 0
    foreach ($k in $счётчики.Keys) { if ($k.StartsWith($откуда + '→')) { $rowTotal += $счётчики[$k] } }
    # The same formula as in NgramPredictor.cs:163.
    return [pscustomobject]@{
        наблюдений_перехода = $count
        сумма_по_строке     = $rowTotal
        размер_словаря      = $размерСловаряМодели
        вероятность         = ($count + 1.0) / ($rowTotal + $размерСловаряМодели)
        формула             = "(наблюдений + 1) / (сумма_по_строке + размер_словаря) — собственная формула механизма NgramPredictor.cs:163"
    }
}

# We assemble the reference tables by arms.
$поПлечам = @{}
foreach ($p in $arms.плечи) { $поПлечам[$p.плечо] = $p }
$состояниеПлеч = @{}
foreach ($s in $after.состояние_после_обучения) { $состояниеПлеч[$s.плечо] = $s }

# We assemble the decision records from the run log.
$назначенные = @()
$контрольные = @()
$шаблон = '^Плечо (?<arm>\S+), закон (?<law>.+?): события пробника \[(?<ev>.*?)\], предикатов (?<pred>\d+), ответ (?<ans>\S+) \((?<sig>[^)]*)\), эталон (?<gold>\S+) — (?<ok>верно|неверно)\.$'

foreach ($строка in $metrics.журнал_опыта) {
    $m = [regex]::Match($строка, $шаблон)
    if (-not $m.Success) { continue }

    # We parse the fields printed by the program itself from the live decision record.
    $плечо  = $m.Groups['arm'].Value
    $закон  = $m.Groups['law'].Value
    $события = @()
    if ($m.Groups['ev'].Value.Trim().Length -gt 0) { $события = $m.Groups['ev'].Value -split ',\s*' }
    $предикатов = [int]$m.Groups['pred'].Value
    $ответ  = $m.Groups['ans'].Value
    $признакСигнала = $m.Groups['sig'].Value
    $эталон = $m.Groups['gold'].Value
    $верно  = ($m.Groups['ok'].Value -eq 'верно')

    # The candidates of this arm from the description of the arms.
    $кандВозврат = @($поПлечам[$плечо].кандидат_возврат_события)
    $кандБросок  = @($поПлечам[$плечо].кандидат_бросок_события)

    # The text of the probe and its fingerprint.
    $ключПробника = if ($закон -like 'контроль*') { 'контроль_C_0' } else { $закон }
    $пробник = $arms.правило_пробника.$ключПробника

    # The counters and the vocabulary size of the model of this arm.
    $счётчики = Разбери-Счётчики $состояниеПлеч[$плечо].счётчики_пар
    $размерСловаря = [int]$состояниеПлеч[$плечо].размер_словаря_модели

    # The conditioning event is the last event of the probe.
    $обусловливающее = if ($события.Count -gt 0) { $события[$события.Count - 1] } else { 'контекст пуст' }

    # The compared values of the conditional probability or the direct reason for their absence.
    $величины = @()
    $счётВозврат = 0.0; $счётБросок = 0.0; $слагВозврат = 0; $слагБросок = 0
    $причинаОтсутствия = ''
    if ($кандВозврат.Count -eq 0 -or $кандБросок.Count -eq 0) {
        $причинаОтсутствия = 'предписанная кодировка кандидатов дала пустую последовательность событий: условная вероятность не запрашивалась ни разу, оба счёта равны нулю по нулю слагаемых'
    } elseif ($события.Count -eq 0) {
        $причинаОтсутствия = 'контекст пуст: обусловить первое событие кандидата нечем, слагаемых нет, оба счёта равны нулю'
    } else {
        $pВ = Вероятность-По-Счётчикам $счётчики $обусловливающее $кандВозврат[0] $размерСловаря
        $pБ = Вероятность-По-Счётчикам $счётчики $обусловливающее $кандБросок[0]  $размерСловаря
        $величины = @(
            [pscustomobject]@{ кандидат='возврат'; переход=($обусловливающее+' → '+$кандВозврат[0]); наблюдений=$pВ.наблюдений_перехода; сумма_по_строке=$pВ.сумма_по_строке; размер_словаря=$pВ.размер_словаря; вероятность=[math]::Round($pВ.вероятность,10); логарифм_натуральный=[math]::Round([math]::Log($pВ.вероятность),10) },
            [pscustomobject]@{ кандидат='бросок';  переход=($обусловливающее+' → '+$кандБросок[0]);  наблюдений=$pБ.наблюдений_перехода; сумма_по_строке=$pБ.сумма_по_строке; размер_словаря=$pБ.размер_словаря; вероятность=[math]::Round($pБ.вероятность,10); логарифм_натуральный=[math]::Round([math]::Log($pБ.вероятность),10) }
        )
        $счётВозврат = [math]::Log($pВ.вероятность); $счётБросок = [math]::Log($pБ.вероятность)
        $слагВозврат = 1; $слагБросок = 1
    }

    # The check of agreement: the restored signal feature must match the recorded one.
    $сигналВычислен = ($счётВозврат -ne $счётБросок) -and (($слагВозврат -gt 0) -or ($слагБросок -gt 0))
    $сигналЗаписан = ($признакСигнала -ne 'сигнала нет')
    $согласие = ($сигналВычислен -eq $сигналЗаписан)

    # We assemble the full decision record.
    $запись = [pscustomobject]@{
        плечо                        = $плечо
        алфавит                      = $поПлечам[$плечо].алфавит
        закон                        = $закон
        пробник_текст                = $пробник.текст
        пробник_sha256               = $пробник.sha256
        пробник_разрез               = ('по лексеме «' + $пробник.ключевое_слово + '» (' + $пробник.вид_лексемы + ') на символе ' + $пробник.разрез_на_символе)
        пробник_события              = $события
        событий_в_пробнике           = $события.Count
        из_них_известных_предикатов  = $предикатов
        падение_уровня3_выключено    = $true
        падение_сработало_бы_в_оригинале = ($предикатов -lt 4)
        обусловливающее_событие      = $обусловливающее
        кандидат_возврат_события     = $кандВозврат
        кандидат_бросок_события      = $кандБросок
        кандидат_возврат_пуст        = ($кандВозврат.Count -eq 0)
        кандидат_бросок_пуст         = ($кандБросок.Count -eq 0)
        сравниваемые_величины        = $величины
        причина_отсутствия_величин   = $причинаОтсутствия
        счёт_возврат                 = [math]::Round($счётВозврат,10)
        счёт_бросок                  = [math]::Round($счётБросок,10)
        слагаемых_возврат            = $слагВозврат
        слагаемых_бросок             = $слагБросок
        сигнал_есть                  = $сигналЗаписан
        как_решена_ничья             = if ($сигналЗаписан) { 'ничьей не было: ответ выбран по счёту' } else { 'правилом ничьей в пользу RETURN, закреплённым заранее: различающего сигнала нет' }
        ответ                        = $ответ
        эталон                       = $эталон
        эталон_источник              = 'вид узла дерева разбора: первый ReturnStatementSyntax или ThrowStatementSyntax в порядке текста; читателю не передавался'
        верно                        = $верно
        источник_полей               = 'плечо, закон, события пробника, число предикатов, ответ, признак сигнала, эталон и верно/неверно — из журнала прогона (metrics.json, журнал_опыта), напечатанного самой программой из живой записи решения; текст и отпечаток пробника, события кандидатов и эталоны — из arms.json; условные вероятности ВЫЧИСЛЕНЫ по сохранённым счётчикам пар из after.json по формуле механизма NgramPredictor.cs:163, а не прочитаны у модели'
        восстановлено_после_прогона  = $true
        согласие_с_записанным_признаком_сигнала = $согласие
    }

    if ($закон -like 'контроль*') { $контрольные += $запись } else { $назначенные += $запись }
}

# If there is no agreement in even one row, we stop loudly and do not overwrite.
$несогласные = @($назначенные + $контрольные | Where-Object { -not $_.согласие_с_записанным_признаком_сигнала })
if ($несогласные.Count -gt 0) {
    Write-Host 'ОСТАНОВ: восстановленный признак сигнала не совпал с записанным. Показания не перезаписаны.'
    $несогласные | ForEach-Object { Write-Host ('  ' + $_.плечо + '/' + $_.закон) }
    exit 30
}
Write-Host ("Собрано записей решений: назначенных " + $назначенные.Count + ", контрольных " + $контрольные.Count + "; согласие с записанным признаком сигнала во всех строках.")

# ── Defect 1: we put the restored decision table into metrics.json ──────────
$metrics.решения_на_панели = $назначенные
$metrics.отрицательный_контроль.решения = $контрольные
$metrics | Add-Member -NotePropertyName 'дефект_записи_решений' -NotePropertyValue ([pscustomobject]@{
    что_случилось = 'в прогоне 31.10.2026 поле решения_на_панели содержало четыре пустых объекта, а отрицательный_контроль.решения — два пустых'
    причина = 'стандартный сериализатор .NET по умолчанию записывает свойства и игнорирует поля: JsonSerializerOptions.IncludeFields = False, а запись решения DecisionRecord в Program.cs объявлена через публичные поля'
    как_проверена_причина = 'прямым опытом в отдельной оболочке: объект с публичными полями при настройках по умолчанию даёт {}, тот же объект через свойства — полную запись, а с IncludeFields = true поля записываются'
    что_уцелело = 'журнал прогона из 16 строк в metrics.json и run.out.txt: он напечатан самой программой из живой записи решения и содержит плечо, закон, события пробника, число предикатов, ответ, признак сигнала, эталон и верно/неверно по всем шести решениям; текст и отпечаток пробника, события кандидатов и эталоны — в arms.json; счётчики пар — в after.json'
    что_было_потеряно_как_измерение = 'числовые значения условной вероятности и пошаговые величины; они восстановлены вычислением по сохранённым счётчикам по формуле механизма и помечены как вычисленные, а не прочитанные у модели'
    почему_не_повторён_прогон = 'повторный прогон читателя потребовал бы повторного обучения, потому что обученное состояние BigramModelV2 нигде не сохраняется: у класса нет выгрузки и загрузки. Карточка прямо запрещает повторять обучение из-за поздней ошибки сохранения или сериализации'
    исправление_в_коде = 'в Program.cs в настройки записи добавлено IncludeFields = true; прогон шёл БЕЗ этой строки, поэтому отпечаток Program.cs в before.json и step-journal.json относится к байтам до исправления'
    байты_до_восстановления = 'metrics.json.до-восстановления и after.json.до-восстановления в этом же каталоге'
}) -Force

# ── Defect 2: we put the record of allocated bytes in order ─────────────────
foreach ($s in $after.состояние_после_обучения) {
    # We keep the raw reading of the counter as it is, hiding nothing.
    $s | Add-Member -NotePropertyName 'сырая_разность_счётчика_байт' -NotePropertyValue $s.выделено_байт_за_обучение -Force
    # A zero with a non-empty overall total is not a measurement but a reading below the resolution of the counter.
    $s.выделено_байт_за_обучение = 'не измерено: разность счётчика за это обучение оказалась ниже его разрешения'
    # We name the measuring tool and the section, so that the two numbers no longer contradict each other.
    $s | Add-Member -NotePropertyName 'чем_и_на_каком_участке_мерено' -NotePropertyValue 'измеритель один и тот же — GC.GetTotalAllocatedBytes() в неточном режиме по умолчанию. Он обновляется не на каждом выделении, а при смене буфера выделения, поэтому на участке одного обучения разность может выйти нулевой. Общий итог снят на более широком участке: от точки перед обоими обучениями до точки после них, и включает не только Train, но и подсчёт пар, построение словарей и строки журнала' -Force
    # The mandatory reservation about warming up the runtime.
    $s | Add-Member -NotePropertyName 'оговорка_о_времени_обучения' -NotePropertyValue 'время обучения плеча A (19.413 мс) и плеча B (1.5 мс) сравнивать как свойство алфавита нельзя: плечо A шло первым и оплатило прогрев среды выполнения — первый разбор кода, первую загрузку сборок и первую компиляцию по месту. Отдельного контроля на прогрев в бюджете опыта нет, поэтому разница времени изучаемому фактору не приписывается' -Force
}
$after | Add-Member -NotePropertyName 'о_записи_выделенных_байтов' -NotePropertyValue ([pscustomobject]@{
    что_было = 'у каждого плеча стояло выделено_байт_за_обучение: 0 при общем итоге 8200 байт — два показания одного измерителя противоречили друг другу'
    что_стало = 'разность счётчика за отдельное обучение помечена как не измеренная и сохранена отдельным полем сырая_разность_счётчика_байт; общий итог 8200 байт не менялся, у него назван более широкий участок измерения'
    измеренное_число_не_менялось = $true
}) -Force

# ── The same reservation in the budget ───────────────────────────────────────
$metrics.бюджет.наблюдения_стоимости | Add-Member -NotePropertyName 'оговорка_о_прогреве' -NotePropertyValue 'время обучения плеча A 19.413 мс против 1.5 мс у плеча B: плечо A шло первым и оплатило прогрев среды выполнения. Приписывать эту разницу изучаемому фактору нельзя, отдельного контроля на прогрев в бюджете нет' -Force
$metrics.бюджет.наблюдения_стоимости | Add-Member -NotePropertyName 'выделено_байт_за_отдельное_обучение' -NotePropertyValue 'не измерено: ниже разрешения счётчика, см. after.json' -Force

# ── Writing ──────────────────────────────────────────────────────────────────
$metrics | ConvertTo-Json -Depth 24 | Set-Content -LiteralPath (Join-Path $R 'metrics.json') -NoNewline -Encoding utf8
$after   | ConvertTo-Json -Depth 24 | Set-Content -LiteralPath (Join-Path $R 'after.json')   -NoNewline -Encoding utf8
Write-Host '[записано] metrics.json и after.json восстановлены'

# ── A comparison: not a single measured number has changed ───────────────────
$mДо = Get-Content (Join-Path $R 'metrics.json.до-восстановления') -Raw | ConvertFrom-Json
$mПосле = Get-Content (Join-Path $R 'metrics.json') -Raw | ConvertFrom-Json
$aДо = Get-Content (Join-Path $R 'after.json.до-восстановления') -Raw | ConvertFrom-Json
$aПосле = Get-Content (Join-Path $R 'after.json') -Raw | ConvertFrom-Json
$расхождения = @()
for ($i = 0; $i -lt $mДо.измерения_затруднения.Count; $i++) {
    $x = $mДо.измерения_затруднения[$i]; $y = $mПосле.измерения_затруднения[$i]
    if ($x.затруднение -ne $y.затруднение -or $x.верных_предсказаний_доля -ne $y.верных_предсказаний_доля -or $x.непустых_пар -ne $y.непустых_пар) {
        $расхождения += ('измерение ' + $i)
    }
}
for ($i = 0; $i -lt $aДо.состояние_после_обучения.Count; $i++) {
    $x = $aДо.состояние_после_обучения[$i]; $y = $aПосле.состояние_после_обучения[$i]
    if ($x.непустых_пар_по_модели -ne $y.непустых_пар_по_модели -or $x.размер_словаря_модели -ne $y.размер_словаря_модели -or $x.время_обучения_мс -ne $y.время_обучения_мс -or (($x.счётчики_пар -join '|') -ne ($y.счётчики_пар -join '|'))) {
        $расхождения += ('состояние после обучения ' + $i)
    }
}
if ($aДо.выделено_байт_на_оба_обучения -ne $aПосле.выделено_байт_на_оба_обучения) { $расхождения += 'выделено_байт_на_оба_обучения' }
if ($расхождения.Count -gt 0) {
    Write-Host ('ВНИМАНИЕ: расхождение измеренных чисел: ' + ($расхождения -join ', '))
    exit 31
}
Write-Host 'Сверка пройдена: затруднения, доли верных, непустые пары, словари, счётчики пар, время обучения и общий итог байтов совпадают с байтами до восстановления.'
exit 0
