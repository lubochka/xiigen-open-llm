# The hundred and seventh experiment: the entry. Passport P107-PRIMARY-01.
#
# The order: a check of a result that already took place -> an exclusive claim ->
# a Release build -> ONE launch of the built library through dotnet exec ->
# a receipt of the exit code. This script calls not a single git command.
#
# The modes: 'all' (the default, as named in the card), 'build' and 'run' are
# two limited steps of the same entry, the same results directory and
# the same claim. They do not create a second paid run.

param([string]$Mode = 'all')

$ErrorActionPreference = 'Stop'

# On Windows Out-File appends a carriage return. This function writes exactly
# line feeds without returns; it does not change the content of the measurements.
function Write-LfText([string]$Path, [string]$Text) {
    $normalized = $Text -replace "`r`n", "`n" -replace "`r", "`n"
    if (-not $normalized.EndsWith("`n")) { $normalized += "`n" }
    [System.IO.File]::WriteAllBytes($Path, (New-Object System.Text.UTF8Encoding $false).GetBytes($normalized))
}

$hostDir = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P10701'
$result  = "$hostDir/results/attempt-0001"
New-Item -ItemType Directory -Force -Path $result | Out-Null

# 1. A result that took place is not reissued merely because of a new launch.
if (Test-Path -LiteralPath "$result/exit.json") {
    if ($Mode -ne 'build') {
        Write-Host 'Состоявшийся результат уже есть: exit.json на месте. Повторный прогон не выполняется.'
        exit 0
    }
}

# 2. The exclusive claim is created BEFORE the call to the trainable memory.
$claimPath = "$result/entry.claim"
$claimMode = if (Test-Path -LiteralPath $claimPath) { [System.IO.FileMode]::Append } else { [System.IO.FileMode]::CreateNew }
$claim  = [System.IO.File]::Open($claimPath, $claimMode, [System.IO.FileAccess]::Write)
$writer = New-Object System.IO.StreamWriter($claim)
$writer.NewLine = "`n"
$writer.WriteLine("experiment=P107-PRIMARY-01")
$writer.WriteLine("mode=$Mode")
$writer.WriteLine("host=$hostDir")
$writer.WriteLine("result=$result")
$writer.WriteLine("pid=$PID")
$writer.WriteLine("startedUtc=" + (Get-Date).ToUniversalTime().ToString('o'))
$writer.WriteLine("executor=Opus 5 (claude-opus-5), default session mode")
$writer.WriteLine("git=NONE")
$writer.Flush(); $writer.Dispose(); $claim.Dispose()

# 3. A Release build. The exit code is checked right after the command.
if ($Mode -eq 'all' -or $Mode -eq 'build') {
    $buildLog = "$result/build-1.stdout.log"
    $buildStart = Get-Date
    & dotnet build "$hostDir/Experiment.csproj" -c Release --nologo -v minimal 2>&1 |
        ForEach-Object { $_ -replace "`r", '' } | Out-File -FilePath $buildLog -Encoding utf8NoBOM
    $buildExit = $LASTEXITCODE
    $buildSeconds = ((Get-Date) - $buildStart).TotalSeconds
    $receipt = [ordered]@{
        stage            = 'сборка хозяина опыта'
        exit_code        = $buildExit
        seconds          = $buildSeconds
        deadline_seconds = 900
        within_deadline  = ($buildSeconds -le 900)
        log              = 'build-1.stdout.log'
    }
    Write-LfText "$result/build-1.receipt.json" (($receipt | ConvertTo-Json -Depth 4))
    if ($buildExit -ne 0) {
        Write-Host "Сборка не прошла, код $buildExit. Журнал: $buildLog"
        exit $buildExit
    }
    Write-Host ("Сборка прошла, код 0, секунд " + [math]::Round($buildSeconds, 1) + ".")
    if ($Mode -eq 'build') { exit 0 }
}

# 4. One launch. The built library is called through dotnet exec.
if ($Mode -eq 'all' -or $Mode -eq 'run') {
    $dll = "$hostDir/bin/Release/net9.0/P10701Experiment.dll"
    if (-not (Test-Path -LiteralPath $dll)) {
        Write-Host "Собранной библиотеки нет: $dll. Сначала шаг сборки."
        exit 2
    }
    if (Test-Path -LiteralPath "$result/runtime.stdout.log") {
        Write-Host 'Прогон уже обращался к обучаемой памяти: runtime.stdout.log на месте. Оплаченную попытку не переиздаю.'
        exit 2
    }
    $runLog = "$result/runtime.stdout.log"
    $runStart = Get-Date
    & dotnet exec "$dll" 2>&1 |
        ForEach-Object { $_ -replace "`r", '' } | Out-File -FilePath $runLog -Encoding utf8NoBOM
    $runExit = $LASTEXITCODE
    $runSeconds = ((Get-Date) - $runStart).TotalSeconds
    $runReceipt = [ordered]@{
        stage            = 'прогон опыта'
        command          = "dotnet exec $dll"
        exit_code        = $runExit
        seconds          = $runSeconds
        deadline_seconds = 900
        within_deadline  = ($runSeconds -le 900)
        log              = 'runtime.stdout.log'
        meaning          = 'код 3 означает расхождение в доказательстве продуктового пути плеча A: плечи к сравнению не допущены'
    }
    Write-LfText "$result/run-1.receipt.json" (($runReceipt | ConvertTo-Json -Depth 4))
    Write-Host ("Прогон завершён, код $runExit, секунд " + [math]::Round($runSeconds, 1) + ". Журнал: $runLog")
    exit $runExit
}

Write-Host "Неизвестный режим '$Mode'. Допустимы: all, build, run."
exit 2
