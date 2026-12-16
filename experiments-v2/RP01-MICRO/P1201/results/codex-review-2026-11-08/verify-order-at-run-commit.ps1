# A check of the statement about the order of actions on the product version that the experiment really executed.
# The experiment ran at the tip 47c9147 and named lines 117/118/125/126/128/129-132 of the file of the training step.
# Today's file is already different, so the HISTORICAL version must be checked, otherwise the conclusion will be about other code.
# Only reading the history: git rev-parse and git cat-file.
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'

$runHead = '47c914705e16113f2752160fe0baba6ac085629d'
$rel = '04.TrainingLoop/Trainer.cs'
$oid = (& git rev-parse "$runHead`:$rel").Trim()
Write-Output "версия учебного шага на вершине прогона: объект $oid"

# We take the bytes of the historical version into memory through a reading command of the repository.
$tmp = Join-Path $env:TEMP 'p1201-trainer-at-run.cs'
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = 'git'; $psi.Arguments = "cat-file blob $oid"
$psi.RedirectStandardOutput = $true; $psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)
$fs = [System.IO.File]::Create($tmp)
$proc.StandardOutput.BaseStream.CopyTo($fs)
$fs.Close(); $proc.WaitForExit()

$lines = [System.IO.File]::ReadAllLines($tmp)
Write-Output "всего строк в исторической версии: $($lines.Count)"
Write-Output '--- строки 108..136 исторической версии (участок, названный опытом) ---'
for ($i = 107; $i -lt [Math]::Min(136, $lines.Count); $i++) {
    $t = $lines[$i].TrimEnd()
    if ($t -ne '') { Write-Output ("{0,4}: {1}" -f ($i + 1), $t) }
}

Write-Output ''
Write-Output '--- где в исторической версии стоят ключевые действия (номера строк) ---'
$marks = @{
  'прямой проход модели'      = 'model\.Forward\('
  'расчёт потерь'             = 'CrossEntropyLoss\('
  'обратный проход'           = '\.Backward\(|Backward\(\)'
  'обрезка нормы градиента'   = 'ClipGradNorm|ClipGradient|ClipGrad'
  'запрос скорости'           = '_scheduler\.GetLr\('
  'отказ по скорости'         = 'must be finite and positive'
  'очистка градиентов'        = 'ClearGradients\('
}
foreach ($k in $marks.Keys) {
    $hits = @()
    for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i] -match $marks[$k]) { $hits += ($i + 1) } }
    Write-Output ("  {0,-26} строки: {1}" -f $k, ($hits -join ', '))
}
Remove-Item -LiteralPath $tmp -Force

Write-Output ''
Write-Output '--- арифметика расписания, посчитанная мной по продуктовой формуле ---'
# The product formula of the warm-up: at step < warmupSteps the rate = maxLr * step / max(1, warmupSteps).
$maxLr = 0.001; $warmup = 4
foreach ($s in 0..3) {
    $v = $maxLr * $s / [Math]::Max(1, $warmup)
    Write-Output ("  GetLr({0}) = {1} * {0} / {2} = {3}" -f $s, $maxLr, $warmup, $v)
}
Write-Output "  вывод: нулевой шаг даёт РОВНО 0; шаг 1 даёт $($maxLr * 1 / $warmup) — это и есть «четверть максимальной скорости» 0,00025"
