# The only external entry of the experiment of queue row 128, the requirement
# PHRASE-COVERAGE-CAP-01 "the limit of completeness of the search over the trained phrase memory".
#
# The human order of work:
#   1. choose a free results directory (an occupied one is not overwritten);
#   2. build the experiment owner at THE TIP of the branch in the named configuration;
#   3. execute the main process: the cold point, one real training on
#      29 lessons, the guards, both arms, the factor switched off, three checks
#      of sensitivity, the reference panel of the live planner, saving;
#   4. execute a SEPARATE child process: a fresh load of the saved
#      state and a repeated reading of both panels without any training.
#
# Launch it with this shell (pwsh) and not with Windows PowerShell 5.1: the fifth version
# does not read a UTF-8 file without a byte order mark that has Russian comments.
#
# The two processes are launched by an ordinary dotnet call one after the other. A shell
# launch through Start-Process is not used.

$ErrorActionPreference = 'Stop'

# The directory of the experiment node itself.
$node = Split-Path -Parent $MyInvocation.MyCommand.Path
# The path to the build tool is added to the beginning of the search list.
$env:PATH = 'C:/Program Files/dotnet;' + $env:PATH
# The configuration is named directly by a key and is not left silently at its default.
$configuration = 'Release'

# The log of the course of the work next to the node.
$cycle = "$node/cycle.log"
function Say([string]$message) {
    "$(Get-Date -Format 'yyyy-MM-ddTHH:mm:ss') $message" | Out-File -FilePath $cycle -Encoding utf8 -Append
    Write-Output $message
}
"старт $(Get-Date -Format 'yyyy-MM-ddTHH:mm:ssK')" | Out-File -FilePath $cycle -Encoding utf8

# A free results directory: an occupied one is neither overwritten nor reused.
$resultRoot = $null
for ($i = 1; $i -le 99; $i++) {
    $candidate = "$node/results-{0:D2}" -f $i
    if (-not (Test-Path -LiteralPath $candidate)) { $resultRoot = $candidate; break }
}
if ($null -eq $resultRoot) { Say 'СВОБОДНОГО КАТАЛОГА РЕЗУЛЬТАТА НЕТ'; throw 'NO_FREE_RESULT_ROOT' }
New-Item -ItemType Directory -Path $resultRoot -Force | Out-Null
Say "каталог результата = $resultRoot"

# The identity of the build is recorded before the build: the tip of the branch and the working directory.
Set-Location -LiteralPath 'C:/Projects/llm_mvp_core'
$head = (git rev-parse HEAD).Trim()
$branch = (git rev-parse --abbrev-ref HEAD).Trim()
$dotnetVersion = (dotnet --version).Trim()
Say "вершина ветки $branch = $head; средство сборки $dotnetVersion; конфигурация $configuration"

# The build of the experiment owner. The common properties of the directory are deliberately not connected,
# so that the experiment node is built independently of the settings of the whole tree.
Say 'сборка'
dotnet build "$node/P12801.csproj" -c $configuration -nologo `
    -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false 2>&1 |
    Out-File -FilePath "$node/build.log" -Encoding utf8
if ($LASTEXITCODE -ne 0) { Say 'СБОРКА НЕ ПРОШЛА: прогона не будет'; throw 'BUILD_FAILED' }
Say 'сборка прошла'

# The path to the built library of the experiment and its fingerprint.
$dll = "$node/bin/$configuration/net9.0/P12801Experiment.dll"
if (-not (Test-Path -LiteralPath $dll)) { Say "СОБРАННОЙ БИБЛИОТЕКИ НЕТ: $dll"; throw 'DLL_MISSING' }
$dllHash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.ToLowerInvariant()
Say "библиотека опыта $dll отпечаток $dllHash"

# Writing text into a file with the LF line feed, UTF-8 without a byte order mark and
# without trailing spaces. Out-File must not be used for writing: it puts a line feed
# with a carriage return, and the barrier against spaces at line ends prints it.
function Save-Normalized([string]$text, [string]$path) {
    $lf = $text -replace "`r`n", "`n" -replace "`r", "`n"
    $lines = $lf -split "`n" | ForEach-Object { $_ -replace '[ \t]+$', '' }
    $final = ($lines -join "`n").TrimEnd("`n") + "`n"
    [System.IO.File]::WriteAllText($path, $final, (New-Object System.Text.UTF8Encoding($false)))
}

# The identity of the build is saved into the results directory as separate evidence.
[ordered]@{
    требование      = 'PHRASE-COVERAGE-CAP-01'
    строка_очереди  = '128'
    узел            = 'P12801'
    рабочий_каталог = 'C:/Projects/llm_mvp_core'
    ветка           = $branch
    вершина         = $head
    конфигурация    = $configuration
    средство_сборки = $dotnetVersion
    оболочка        = "pwsh $($PSVersionTable.PSVersion.ToString())"
    библиотека      = $dll
    отпечаток       = $dllHash
} | ConvertTo-Json -Depth 6 | ForEach-Object { Save-Normalized $_ "$resultRoot/build-identity.json" }

# The main process: the training and the measurement.
Say 'основной процесс: холод, обучение, плечи, сохранение'
& dotnet $dll producer $resultRoot *> "$node/run-producer.log"
$producerCode = $LASTEXITCODE
Say "основной процесс завершился кодом $producerCode"

# The child process is launched even when the main one returns code nine: a fresh load
# of the saved state is separate evidence, and it must not be lost.
if (Test-Path -LiteralPath "$resultRoot/checkpoint.json") {
    Say 'отдельный процесс-потомок: свежая загрузка без обучения'
    & dotnet $dll child $resultRoot *> "$node/run-child.log"
    $childCode = $LASTEXITCODE
    Say "процесс-потомок завершился кодом $childCode"
} else {
    Say 'сохранённого состояния нет: свежая загрузка невозможна'
    $childCode = 9
}

# The final codes are saved next to the result.
[ordered]@{
    код_основного_процесса = $producerCode
    код_процесса_потомка   = $childCode
} | ConvertTo-Json | ForEach-Object { Save-Normalized $_ "$resultRoot/exit-codes.json" }

Say "итог: основной $producerCode, потомок $childCode"
if ($producerCode -ne 0 -or $childCode -ne 0) { Say 'ОПЫТ ВЕРНУЛ НЕНУЛЕВОЙ КОД: свидетельства сохранены' }
