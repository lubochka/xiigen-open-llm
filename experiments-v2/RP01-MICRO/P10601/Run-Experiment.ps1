# Launch of the hundred and sixth experiment (P106.1, the profile "Russian → English").
# The script itself builds the experiment owner in the Release configuration and itself checks the exit
# code right after every command. There is no background launch, no polling loop and no
# Start-Process here. The built library is called through dotnet exec.

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$H = Split-Path -Parent $MyInvocation.MyCommand.Path
$R = Join-Path $H 'results\attempt-0001'
$proj = Join-Path $H 'Experiment.csproj'
$dll = Join-Path $H 'bin\Release\net9.0\Experiment.dll'

New-Item -ItemType Directory -Force -Path $R | Out-Null

$buildLog = Join-Path $R 'build.log'
$runLog = Join-Path $R 'run.log'

Write-Host "ЭТАП: сборка хозяина опыта (Release)"
$buildOut = & dotnet build $proj -c Release --nologo 2>&1
$buildCode = $LASTEXITCODE
$buildOut | Out-File -FilePath $buildLog -Encoding utf8
if ($buildCode -ne 0) {
    Write-Host "СБОРКА НЕ ПРОШЛА, код выхода $buildCode. Журнал: $buildLog"
    $buildOut | Select-Object -Last 40 | ForEach-Object { Write-Host $_ }
    exit $buildCode
}
Write-Host "Сборка прошла, код выхода 0"

if (-not (Test-Path -LiteralPath $dll)) {
    Write-Host "ОШИБКА: собранная библиотека не найдена: $dll"
    exit 4
}

Write-Host "ЭТАП: выполнение опыта"
$runOut = & dotnet exec $dll $R 2>&1
$runCode = $LASTEXITCODE
$runOut | Out-File -FilePath $runLog -Encoding utf8
$runOut | ForEach-Object { Write-Host $_ }
if ($runCode -ne 0) {
    Write-Host "ВЫПОЛНЕНИЕ НЕ ЗАВЕРШЕНО, код выхода $runCode. Журнал: $runLog"
    exit $runCode
}

Write-Host "Опыт выполнен, код выхода 0. Сырые показания: $R"
exit 0
