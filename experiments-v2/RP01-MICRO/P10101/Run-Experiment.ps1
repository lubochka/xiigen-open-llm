# The hundred and first experiment: the entry. Passport P101-PRIMARY-01.
# The order: an exclusive claim -> a check of a result that already took place ->
# a Release build -> one launch -> the closedness probe -> the exit code of the launch.
# This script does not call Git with a single command.

param([string]$Mode = 'run')

$ErrorActionPreference = 'Stop'

# A REPAIR AFTER THE RUN: Out-File on Windows appends a carriage return even
# when the returns have already been cut out of the string. Because of this the first run left
# a carriage return in three receipt files and three logs. This function writes
# exactly line feeds without returns; it does not change the content of the measurements.
function Write-LfText([string]$Path, [string]$Text) {
    $normalized = $Text -replace "`r`n", "`n" -replace "`r", "`n"
    if (-not $normalized.EndsWith("`n")) { $normalized += "`n" }
    [System.IO.File]::WriteAllBytes($Path, (New-Object System.Text.UTF8Encoding $false).GetBytes($normalized))
}

$host7 = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10101'
$result = "$host7/results/attempt-0001"
New-Item -ItemType Directory -Force -Path $result | Out-Null

# The "repair" mode: only reading the saved snapshots, not a single weight
# update. It does not reissue the paid run and does not touch the claim.
if ($Mode -eq 'repair') {
    if (-not (Test-Path -LiteralPath "$result/state/ckpt-100.weights.bin")) {
        Write-Host 'Снимков нет: сначала должен пройти основной прогон.'
        exit 2
    }
    $repairBuildLog = "$result/build-repair.stdout.log"
    & dotnet build "$host7/Experiment.csproj" -c Release --nologo -v minimal 2>&1 |
    Out-String | ForEach-Object { Write-LfText $repairBuildLog $_ }
    if ($LASTEXITCODE -ne 0) { Write-Host "Сборка починки не прошла. Журнал: $repairBuildLog"; exit $LASTEXITCODE }
    & "$host7/bin/Release/net9.0/P10101Experiment.exe" repair 2>&1 |
    Out-String | ForEach-Object { Write-LfText "$result/repair.stdout.log" $_ }
    $repairExit = $LASTEXITCODE
    Write-Host "Проход починки завершён, код $repairExit."
    exit $repairExit
}

# The "separated closedness probe" mode: two separate builds, so that an error
# at the type level in the forging probe does not hide the result of probes 1-6. The model is not
# called, the weights do not change.
if ($Mode -eq 'probe') {
    $log16 = "$result/closure-probe-1to6.compiler.log"
    & dotnet build "$host7/Experiment.csproj" -c Release --nologo -v minimal -p:ClosureProbe=true 2>&1 |
        Out-String | ForEach-Object { Write-LfText $log16 $_ }
    $exit16 = $LASTEXITCODE
    $logForge = "$result/closure-probe-forge.compiler.log"
    & dotnet build "$host7/Experiment.csproj" -c Release --nologo -v minimal -p:ClosureProbeForge=true 2>&1 |
        Out-String | ForEach-Object { Write-LfText $logForge $_ }
    $exitForge = $LASTEXITCODE
    function Get-OwnErrors([string]$Path) {
        if (-not (Test-Path -LiteralPath $Path)) { return @() }
        Get-Content -LiteralPath $Path |
            Where-Object { $_ -match 'ClosureProbe\.cs\(\d+,\d+\): error CS' } |
            ForEach-Object { ($_ -replace '^.*ClosureProbe\.cs', 'ClosureProbe.cs') -replace ' \[C:.*$', '' } |
            Sort-Object -Unique
    }
    $err16 = @(Get-OwnErrors $log16)
    $errForge = @(Get-OwnErrors $logForge)
    $split = [ordered]@{
        stage = 'разделённая проба на закрытость продуктового пути обучения'
        why = 'в первом прогоне пробы ошибка на уровне типа у пробы подделки могла скрыть результат проб 1-6; здесь признаки разделены и каждая группа измерена отдельно'
        probes_1_to_6 = [ordered]@{
            what = 'обращения к внутренним фабрикам: выдача серверного разрешения, построение тренера с проектным получателем, захват получателя, захват профиля исполнения, сборка точного материала, выдача разрешения на изменение весов'
            build_exit_code = $exit16
            own_file_error_count = $err16.Count
            own_file_errors = $err16
            verdict = if ($err16.Count -eq 0) { 'ОШИБОК НЕТ: эти обращения компилируются из внешней сборки опыта' } else { 'есть ошибки доступности' }
        }
        probe_7_forge_issuer = [ordered]@{
            what = 'попытка реализовать внутренний интерфейс выдающего разрешение'
            build_exit_code = $exitForge
            own_file_error_count = $errForge.Count
            own_file_errors = $errForge
            verdict = if ($errForge.Count -gt 0) { 'ЗАКРЫТО: внешняя сборка не может реализовать внутренний интерфейс' } else { 'открыто' }
        }
    }
    Write-LfText "$result/closure-probe-split.json" ($split | ConvertTo-Json -Depth 6)
    Write-Host "Разделённая проба: пробы 1-6 код $exit16, ошибок своего файла $($err16.Count); проба подделки код $exitForge, ошибок $($errForge.Count)."
    exit 0
}

# 1. The exclusive claim IS CREATED BEFORE the first call to the model.
$claimPath = "$result/entry.claim"
if (Test-Path -LiteralPath "$result/exit.json") {
    Write-Host 'Состоявшийся результат уже есть: exit.json на месте. Повторный запуск не выполняется.'
    exit 0
}
# The claim protects the PAID run, that is, one that reached a call to
# the model. A build failure before the first call to the model is not a run:
# the script appends such an attempt to the same claim and does not breed a second directory.
if (Test-Path -LiteralPath "$result/runtime.stdout.log") {
    Write-Host 'Прогон уже обращался к модели: runtime.stdout.log на месте. Оплаченную попытку не переиздаю.'
    exit 2
}
$claimMode = if (Test-Path -LiteralPath $claimPath) { [System.IO.FileMode]::Append } else { [System.IO.FileMode]::CreateNew }
$claim = [System.IO.File]::Open($claimPath, $claimMode, [System.IO.FileAccess]::Write)
$writer = New-Object System.IO.StreamWriter($claim)
$writer.NewLine = "`n"
$writer.WriteLine("experiment=P101-PRIMARY-01")
$writer.WriteLine("host=$host7")
$writer.WriteLine("result=$result")
$writer.WriteLine("pid=$PID")
$writer.WriteLine("startedUtc=" + (Get-Date).ToUniversalTime().ToString('o'))
$writer.WriteLine("publishedTipLabel=e6de4dc4965")
$writer.WriteLine("executor=Opus 5 (claude-opus-5), default session mode")
$writer.Flush(); $writer.Dispose(); $claim.Dispose()

# 2. A Release build with a log.
$buildLog = "$result/build-1.stdout.log"
$buildStart = Get-Date
& dotnet build "$host7/Experiment.csproj" -c Release --nologo -v minimal 2>&1 |
    Out-String | ForEach-Object { Write-LfText $buildLog $_ }
$buildExit = $LASTEXITCODE
$buildSeconds = ((Get-Date) - $buildStart).TotalSeconds
$receipt = [ordered]@{
    stage = 'сборка'
    exit_code = $buildExit
    seconds = $buildSeconds
    deadline_seconds = 600
    within_deadline = ($buildSeconds -le 600)
}
Write-LfText "$result/build-1.receipt.json" ($receipt | ConvertTo-Json -Depth 4)
if ($buildExit -ne 0) {
    Write-Host "Сборка не прошла, код $buildExit. Журнал: $buildLog"
    exit $buildExit
}

# 3. One launch.
$runLog = "$result/runtime.stdout.log"
$runStart = Get-Date
& "$host7/bin/Release/net9.0/P10101Experiment.exe" 2>&1 |
    Out-String | ForEach-Object { Write-LfText $runLog $_ }
$runExit = $LASTEXITCODE
$runSeconds = ((Get-Date) - $runStart).TotalSeconds

# 4. The probe of the closedness of the product training path: this build MUST fail,
# and its compiler errors are a measurement of the closedness, not a failure of the experiment.
$probeLog = "$result/closure-probe.compiler.log"
$probeStart = Get-Date
& dotnet build "$host7/Experiment.csproj" -c Release --nologo -v minimal -p:ClosureProbe=true 2>&1 |
    Out-String | ForEach-Object { Write-LfText $probeLog $_ }
$probeExit = $LASTEXITCODE
$probeSeconds = ((Get-Date) - $probeStart).TotalSeconds
$probeText = Get-Content -LiteralPath $probeLog -Raw
$cs0122 = ([regex]::Matches($probeText, 'CS0122')).Count
$cs0246 = ([regex]::Matches($probeText, 'CS0246')).Count
$cs1061 = ([regex]::Matches($probeText, 'CS1061')).Count
$probe = [ordered]@{
    stage = 'проба на закрытость продуктового пути обучения'
    what = 'намеренная компиляция обращений к внутренним звеньям выдачи серверного разрешения'
    build_failed_as_designed = ($probeExit -ne 0)
    exit_code = $probeExit
    seconds = $probeSeconds
    inaccessible_due_to_protection_level_CS0122 = $cs0122
    type_or_namespace_not_found_CS0246 = $cs0246
    member_not_found_CS1061 = $cs1061
    log = 'closure-probe.compiler.log'
    meaning = 'ненулевой выход с ошибками доступности означает, что внешний хозяин опыта не может получить разрешение на изменение весов; это измерение, а не чтение кода'
}
Write-LfText "$result/closure-probe.json" ($probe | ConvertTo-Json -Depth 4)

# 5. The exit code of the experiment.
$exit = [ordered]@{
    stage = 'код выхода'
    build_exit_code = $buildExit
    build_seconds = $buildSeconds
    run_exit_code = $runExit
    run_seconds = $runSeconds
    run_deadline_seconds = 1200
    run_within_deadline = ($runSeconds -le 1200)
    total_seconds = ((Get-Date) - $buildStart).TotalSeconds
    total_deadline_seconds = 1800
    closure_probe_exit_code = $probeExit
    git_commands_invoked = 0
}
Write-LfText "$result/exit.json" ($exit | ConvertTo-Json -Depth 4)
Write-Host "Запуск завершён, код $runExit; сборка $buildSeconds с, запуск $runSeconds с."
exit $runExit
