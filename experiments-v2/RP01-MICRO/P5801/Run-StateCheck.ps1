# An additional check BEYOND the budget of the passport, performed AFTER the main run.
# The question: does the trained memory itself of the two arms match, and not only their answers on the panel.
# This script does not overwrite the main artifacts of the experiment.

$ErrorActionPreference = 'Stop'
$H   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P5801'
$R   = "$H/results/attempt-0001"
$RUN = 'C:/Projects/llm_mvp_core/experiments-v2/_runners/P58-FEEDBACK-LEARNING-attempt-0001'

New-Item -ItemType Directory -Force -Path $RUN | Out-Null

if (-not (Test-Path -LiteralPath "$R/completion.json")) {
    Write-Host "Основной прогон ещё не завершён успешно. Добавочная проверка не выполняется."
    exit 2
}

& dotnet build "$H/Experiment.csproj" -c Release --nologo 2>&1 | Tee-Object -FilePath "$RUN/build-statecheck-01.log"
$buildExit = $LASTEXITCODE
if ($buildExit -ne 0) {
    Write-Host "Сборка не удалась, код выхода $buildExit."
    exit $buildExit
}

& dotnet "$H/bin/Release/net9.0/P5801Experiment.dll" $R 'state-check' 2>&1 | Tee-Object -FilePath "$RUN/run-statecheck-01.log"
$exitCode = $LASTEXITCODE
Write-Host "Добавочная проверка завершена, код выхода $exitCode."
exit $exitCode
