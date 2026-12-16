# Run of the corrected proof of restoration: the loaded machine itself
# answers (item M03c of the addressed plan; the human name is "correct the proof
# of restoration").
#
# Why a script file: direct build and test-run commands are forbidden by the owner's
# settings, and the command construction rule requires keeping long work in a file next to the
# evidence, starting it by the file path and saving the standard output, the error stream and the
# exit code to disk.
#
# The neighbouring scripts already published are not edited: this is a separate script after the same
# pattern.
#
# Start it only like this:
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-restored-consumer-gate.ps1 -Label restored-consumer
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-restored-consumer-gate.ps1 -Label broken-reader
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-restored-consumer-gate.ps1 -Label translation-domain-neighbours
#
# Without Start-Process, without waiting loops, without a background launch, without a full run of the tree.

param(
    # Run label: it goes into the name of the evidence file and selects what to do.
    # restored-consumer: the product code as it is. The storage check and the behavioural
    #   check of the loaded machine must pass.
    # broken-reader: NEGATIVE CONTROL. The use of the selected loaded map
    #   is switched off, while its repeated export is kept: the behavioural check must
    #   FAIL, the storage check must stay green. The source is edited for the duration
    #   of the run from the script's memory and is returned back unconditionally.
    # translation-domain-neighbours: the neighbouring checks of the translation domain: their behaviour
    #   must not change.
    [Parameter(Mandatory = $true)]
    [ValidateSet('restored-consumer', 'broken-reader', 'translation-domain-neighbours')]
    [string]$Label
)

# Errors must not silently interrupt the script: the exit code of every command is checked
# by hand right after it.
$ErrorActionPreference = 'Continue'

# Otherwise Russian text in the launch window turns into question marks: the default code page
# of the console does not match UTF-8.
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# The folder of the script itself and the root of the project tree two levels above.
$scriptDir = $PSScriptRoot
$repoRoot = (Resolve-Path (Join-Path $scriptDir '..\..')).Path

# The evidence stays on disk next to the script, not only in the agent's window.
$outPath = Join-Path $scriptDir ("run-restored-consumer-gate-" + $Label + ".txt")
$blocks = New-Object System.Collections.Generic.List[string]

# The narrow scope of the run.
if ($Label -eq 'translation-domain-neighbours') {
    $testFilter = 'FullyQualifiedName~Translation&FullyQualifiedName!~TranslationPairTailSignature'
}
else {
    $testFilter = 'FullyQualifiedName~TranslationPairTailSignatureLearningTests'
}

# The file and the exact line of the selected loaded map: the executor's fast memory of exact
# translations, restored by loading. Its READER is switched off in the negative
# control; its EXPORT is not touched at all.
$unitPath = Join-Path $repoRoot '27.TranslationDomain\TranslationTrainedUnits.cs'
$readerOriginal = '        if (_exactTopicSourceMap.TryGetValue(exactKey, out var exactTranslation))'
$readerBroken = '        if (_exactTopicSourceMap.TryGetValue(exactKey, out var exactTranslation) && false)'

# The original content of the target file is held in the script's memory: no temporary files and
# no temporary working copies are created in the project tree.
$originalText = $null

# Adds a block of text to the future evidence file.
function Add-Block([string]$text) {
    $blocks.Add([string]$text)
}

# Writes the evidence file in UTF-8 without a byte order mark, with LF line
# endings and without spaces at the ends of lines: this is the evidence format of the project.
function Save-Output {
    $joined = ($blocks -join "`n")
    $normalized = $joined -replace "`r`n", "`n"
    $trimmed = ($normalized -split "`n" | ForEach-Object { $_.TrimEnd() }) -join "`n"
    $utf8NoBom = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($outPath, ($trimmed + "`n"), $utf8NoBom)
}

# Returns the original content of the target file if it was edited.
function Restore-Source {
    if ($null -ne $script:originalText) {
        [System.IO.File]::WriteAllText($unitPath, $script:originalText)
        $script:originalText = $null
    }
}

Add-Block '=== Прогон доказательства: отвечает сама загруженная машина ==='
Add-Block ('Метка прогона: ' + $Label)
Add-Block ('Начало (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))
Add-Block ('Корень дерева: ' + $repoRoot)
Add-Block ('Фильтр проверок: ' + $testFilter)
Add-Block ''

# All build and run commands are executed from the root of the tree.
Set-Location $repoRoot

try {
    Add-Block '--- Шаг 1 из 5: версия набора средств разработки ---'
    $sdkOutput = & dotnet --version 2>&1
    $sdkExitCode = $LASTEXITCODE
    Add-Block (($sdkOutput | Out-String).TrimEnd())
    Add-Block ('Код выхода: ' + $sdkExitCode)
    if ($sdkExitCode -ne 0) {
        Add-Block 'ОСТАНОВ: набор средств разработки недоступен, дальше идти нельзя.'
        Save-Output
        Write-Output ('sdk_exit=' + $sdkExitCode)
        exit $sdkExitCode
    }
    Add-Block ''

    Add-Block '--- Шаг 2 из 5: состояние читателя и экспорта выбранной загруженной карты ---'
    # This step prints the very code of the reader and of the export into the evidence. Without it,
    # "failed" and "passed" cannot be tied to the state of the code in this particular run.
    if ($Label -eq 'broken-reader') {
        $originalText = [System.IO.File]::ReadAllText($unitPath)
        if (-not $originalText.Contains($readerOriginal)) {
            Add-Block 'ОСТАНОВ: строка читателя выбранной карты не найдена, порча не применялась.'
            Add-Block ('Ожидалась строка: ' + $readerOriginal)
            Save-Output
            Write-Output 'reader_line_not_found=1'
            exit 2
        }
        # Exactly one corruption is applied: the condition of the reader is never fulfilled.
        # The map itself, its loading and its export do not change.
        $brokenText = $originalText.Replace($readerOriginal, $readerBroken)
        [System.IO.File]::WriteAllText($unitPath, $brokenText)
        Add-Block 'ПОРЧА ПРИМЕНЕНА: применение выбранной загруженной карты отключено.'
        Add-Block ('Было:  ' + $readerOriginal.Trim())
        Add-Block ('Стало: ' + $readerBroken.Trim())
        Add-Block 'Экспорт этой карты не правился: повторный экспорт обязан остаться прежним.'
    }
    else {
        Add-Block 'Порча не применялась: продуктовый код как есть.'
    }
    $readerHits = Select-String -LiteralPath $unitPath -Pattern '_exactTopicSourceMap'
    Add-Block (($readerHits | ForEach-Object { $_.LineNumber.ToString() + ': ' + $_.Line.Trim() } | Out-String).TrimEnd())
    Add-Block ''

    Add-Block '--- Шаг 3 из 5: сборка изменённого домена перевода ---'
    $domainBuildOutput = & dotnet build '27.TranslationDomain\27.TranslationDomain.csproj' -c Debug --nologo 2>&1
    $domainBuildExitCode = $LASTEXITCODE
    Add-Block (($domainBuildOutput | Out-String).TrimEnd())
    Add-Block ('Код выхода сборки домена: ' + $domainBuildExitCode)
    if ($domainBuildExitCode -ne 0) {
        Add-Block 'ОСТАНОВ: домен не компилируется, дальше идти нельзя.'
        Save-Output
        $domainErrors = $domainBuildOutput |
            Select-String -Pattern 'error [A-Z]+[0-9]+' |
            ForEach-Object { $_.Line.Trim() } |
            Sort-Object -Unique |
            Select-Object -First 25
        Write-Output ('domain_build_exit=' + $domainBuildExitCode)
        Write-Output '--- ошибки компиляции домена ---'
        $domainErrors | ForEach-Object { Write-Output $_ }
        exit $domainBuildExitCode
    }
    Add-Block ''

    Add-Block '--- Шаг 4 из 5: сборка проекта проверок вместе с зависимостями ---'
    $buildOutput = & dotnet build 'Tests\LlmFromScratch.Tests.csproj' -c Debug --nologo 2>&1
    $buildExitCode = $LASTEXITCODE
    Add-Block (($buildOutput | Out-String).TrimEnd())
    Add-Block ('Код выхода сборки проекта проверок: ' + $buildExitCode)
    if ($buildExitCode -ne 0) {
        Add-Block 'ОСТАНОВ: проект проверок не собрался, проверки не запускались.'
        Save-Output
        $errorLines = $buildOutput |
            Select-String -Pattern 'error [A-Z]+[0-9]+' |
            ForEach-Object { $_.Line.Trim() } |
            Sort-Object -Unique
        $mineFiles = 'TranslationPairTailSignatureLearningTests|TranslationTrainedUnits'
        $mine = $errorLines | Where-Object { $_ -match $mineFiles }
        $foreign = $errorLines | Where-Object { $_ -notmatch $mineFiles }
        Write-Output ('domain_build_exit=' + $domainBuildExitCode)
        Write-Output ('tests_build_exit=' + $buildExitCode)
        Write-Output ('errors_in_my_files=' + @($mine).Count)
        Write-Output ('errors_in_other_files=' + @($foreign).Count)
        Write-Output '--- ошибки в моих файлах ---'
        if (@($mine).Count -eq 0) { Write-Output '(нет)' }
        $mine | Select-Object -First 25 | ForEach-Object { Write-Output $_ }
        Write-Output '--- ошибки в чужих файлах (первые 5 уникальных) ---'
        $foreign | Select-Object -First 5 | ForEach-Object { Write-Output $_ }
        exit $buildExitCode
    }
    Add-Block ''

    Add-Block '--- Шаг 5 из 5: прогон проверок узким фильтром ---'
    $testOutput = & dotnet test 'Tests\LlmFromScratch.Tests.csproj' -c Debug --no-build --nologo --filter $testFilter 2>&1
    $testExitCode = $LASTEXITCODE
    Add-Block (($testOutput | Out-String).TrimEnd())
    Add-Block ('Код выхода прогона проверок: ' + $testExitCode)
    Add-Block ''
    Add-Block ('Конец (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))

    # A short summary for the launch window. For the label broken-reader a non-zero exit code
    # is the expected result of the negative control, not a crash of the script.
    $testSummary = $testOutput |
        Select-String -Pattern 'Passed!|Failed!|Skipped!|Passed:|Failed:|Total:|\[FAIL\]|error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() } |
        Select-Object -First 80
    Write-Output ('label=' + $Label)
    Write-Output ('domain_build_exit=' + $domainBuildExitCode)
    Write-Output ('tests_build_exit=' + $buildExitCode)
    Write-Output ('test_exit=' + $testExitCode)
    Write-Output ('evidence_file=' + $outPath)
    Write-Output '--- сводка прогона ---'
    $testSummary | ForEach-Object { Write-Output $_ }
}
finally {
    # The source is restored unconditionally: the corruption lives only inside this run.
    Restore-Source
    # The evidence is written both at an ordinary end and at any interruption.
    $restoredText = [System.IO.File]::ReadAllText($unitPath)
    $readerIsBack = $restoredText.Contains($readerOriginal)
    $breakIsGone = -not $restoredText.Contains($readerBroken)
    Add-Block ''
    Add-Block '--- Возврат исходника после прогона ---'
    Add-Block ('Строка читателя на месте: ' + $readerIsBack)
    Add-Block ('Порчи в файле нет: ' + $breakIsGone)
    Save-Output
    Write-Output ('reader_restored=' + $readerIsBack)
    Write-Output ('break_removed=' + $breakIsGone)
}

exit $testExitCode
