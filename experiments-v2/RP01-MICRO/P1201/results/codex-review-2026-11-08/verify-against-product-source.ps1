# An independent check of the main statement of the thirteenth experiment AGAINST THE LIVE PRODUCT CODE.
# The experiment states: the product training step rejects a non-positive learning rate
# not BEFORE the work but AFTER it. We check this not by the self-report of the experiment but by reading the product itself:
# in which order the method has the forward pass, the loss, the backward pass, the clipping of the norm,
# the request for the rate and the refusal. Read only, we launch nothing and change nothing.
$ErrorActionPreference = 'Stop'
$root = 'C:/Projects/llm_mvp_core'

Write-Output '################ 1. Порядок действий внутри продуктового учебного шага'
$trainer = Join-Path $root '04.TrainingLoop/Trainer.cs'
$lines = Get-Content -LiteralPath $trainer
Write-Output "файл: 04.TrainingLoop/Trainer.cs, всего строк: $($lines.Count)"
# We find the bounds of the method named in the statement.
$start = ($lines | Select-String -Pattern 'TrainSupervisedNextTokenStep' | Select-Object -First 1)
$startLine = ($lines | ForEach-Object { $_ } | Select-String -Pattern 'TrainSupervisedNextTokenStep' -List).LineNumber
Write-Output "первое упоминание метода в файле — строка $startLine"
Write-Output '--- строки 100..140 с номерами: это участок, который называет опыт ---'
for ($i = 99; $i -lt [Math]::Min(140, $lines.Count); $i++) {
    $n = $i + 1
    $t = $lines[$i].TrimEnd()
    if ($t -ne '') { Write-Output ("{0,4}: {1}" -f $n, $t) }
}

Write-Output ''
Write-Output '################ 2. Расписание разогрева: действительно ли нулевой шаг даёт ровно ноль'
$sched = Join-Path $root '04.TrainingLoop/Schedulers/CosineWithWarmup.cs'
$sl = Get-Content -LiteralPath $sched
Write-Output "файл: 04.TrainingLoop/Schedulers/CosineWithWarmup.cs, всего строк: $($sl.Count)"
for ($i = 0; $i -lt [Math]::Min(45, $sl.Count); $i++) {
    $n = $i + 1
    $t = $sl[$i].TrimEnd()
    if ($t -ne '') { Write-Output ("{0,4}: {1}" -f $n, $t) }
}

Write-Output ''
Write-Output '################ 3. Эти два файла совпадают со снимком дизайна?'
foreach ($rel in @('04.TrainingLoop/Trainer.cs','04.TrainingLoop/Schedulers/CosineWithWarmup.cs')) {
    $snap = (& git rev-parse "6e58d068db4de36b82afff49fd8a8f98eba8eb9c:$rel" 2>$null)
    $runh = (& git rev-parse "47c914705e16113f2752160fe0baba6ac085629d:$rel" 2>$null)
    $head = (& git rev-parse "HEAD:$rel" 2>$null)
    Write-Output "  $rel"
    Write-Output "    снимок дизайна : $("$snap".Trim())"
    Write-Output "    вершина прогона: $("$runh".Trim())"
    Write-Output "    сегодня        : $("$head".Trim())"
    Write-Output "    не менялся со времени прогона: $(("$runh".Trim()) -eq ("$head".Trim()))"
}
