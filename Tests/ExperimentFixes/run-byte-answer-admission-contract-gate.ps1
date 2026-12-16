# Run of the corrected acceptance contract "what is not a character does not get into
# the answer" (item M02a of the addressed plan; the human name is "first correct the
# acceptance, then the generator").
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
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-byte-answer-admission-contract-gate.ps1 -Label contract
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-byte-answer-admission-contract-gate.ps1 -Label neighbour-generation-tests
#
# Without Start-Process, without waiting loops, without a background launch, without a full run of the tree.

param(
    # Run label: it goes into the name of the evidence file and selects the filter.
    # contract: the corrected acceptance contract. The positive cases and the counter
    #   controls must pass; the negative cases of the generator must FAIL,
    #   because the generator does not have the UTF-8 state yet (item M02b).
    # neighbour-generation-tests: the neighbouring already existing checks of reading an answer:
    #   their behaviour must not change.
    [Parameter(Mandatory = $true)]
    [ValidateSet('contract', 'neighbour-generation-tests')]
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
$outPath = Join-Path $scriptDir ("run-byte-answer-admission-contract-gate-" + $Label + ".txt")
$blocks = New-Object System.Collections.Generic.List[string]

# The narrow scope of the run: exactly one acceptance class or the neighbouring checks of reading
# an answer. A full run of the test tree is not ordered here and is not needed.
if ($Label -eq 'neighbour-generation-tests') {
    $testFilter = 'FullyQualifiedName~OrdinaryGenerationDoesNotInventAnEndOfAnswerMarkerTests'
}
else {
    $testFilter = 'FullyQualifiedName~AnswerReadingRejectsIncompleteCharacterIdentifiersTests'
}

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

Add-Block '=== Прогон договора: ответ читается целой последовательностью, а не по одному номеру ==='
Add-Block ('Метка прогона: ' + $Label)
Add-Block ('Начало (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))
Add-Block ('Корень дерева: ' + $repoRoot)
Add-Block ('Фильтр проверок: ' + $testFilter)
Add-Block ''

# All build and run commands are executed from the root of the tree.
Set-Location $repoRoot

Add-Block '--- Шаг 1 из 4: версия набора средств разработки ---'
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

Add-Block '--- Шаг 2 из 4: состояние допуска символа в генераторе и выборщике ---'
# This step prints into the evidence the very code of the places where admission by
# the state of the sequence must appear. While it is absent, the negative cases of the generator
# are red for this reason, and the saved output shows it instead of leaving it to guesswork.
$generatorPath = Join-Path $repoRoot '09.Inference\TextGenerator.cs'
$samplerPath = Join-Path $repoRoot '09.Inference\Sampler.cs'
$admissionHits = Select-String -LiteralPath $generatorPath, $samplerPath -Pattern 'Utf8Admission|AppendTokenBytes|CandidateStatus|VALID_COMPLETE|VALID_PREFIX'
if ($null -eq $admissionHits -or @($admissionHits).Count -eq 0) {
    Add-Block 'Состояния UTF-8 у генератора и выборщика НЕТ: совпадений по именам допуска ноль.'
    Add-Block 'Значит отрицательные случаи генератора обязаны быть красными (ожидает пункта M02b).'
}
else {
    Add-Block (($admissionHits | ForEach-Object { $_.Filename + ':' + $_.LineNumber + ': ' + $_.Line.Trim() } | Out-String).TrimEnd())
}
Add-Block ''

Add-Block '--- Шаг 3 из 4: сборка проекта проверок вместе с зависимостями ---'
$buildOutput = & dotnet build 'Tests\LlmFromScratch.Tests.csproj' -c Debug --nologo 2>&1
$buildExitCode = $LASTEXITCODE
Add-Block (($buildOutput | Out-String).TrimEnd())
Add-Block ('Код выхода сборки проекта проверок: ' + $buildExitCode)
if ($buildExitCode -ne 0) {
    Add-Block 'ОСТАНОВ: проект проверок не собрался, проверки не запускались.'
    Save-Output
    # Separating someone else's breakage from our own: errors are grouped by file, so that it is visible
    # at once whether they belong to this edit or not.
    $errorLines = $buildOutput |
        Select-String -Pattern 'error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() } |
        Sort-Object -Unique
    $mineFiles = 'AnswerReadingRejectsIncompleteCharacterIdentifiersTests'
    $mine = $errorLines | Where-Object { $_ -match $mineFiles }
    $foreign = $errorLines | Where-Object { $_ -notmatch $mineFiles }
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

Add-Block '--- Шаг 4 из 4: прогон проверок узким фильтром ---'
$testOutput = & dotnet test 'Tests\LlmFromScratch.Tests.csproj' -c Debug --no-build --nologo --filter $testFilter 2>&1
$testExitCode = $LASTEXITCODE
Add-Block (($testOutput | Out-String).TrimEnd())
Add-Block ('Код выхода прогона проверок: ' + $testExitCode)
Add-Block ''
Add-Block ('Конец (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))
Save-Output

# A short summary for the launch window: the run numbers and the names of the failed checks. For the label
# contract a non-zero exit code is expected: the negative cases of the generator are red.
$testSummary = $testOutput |
    Select-String -Pattern 'Passed!|Failed!|Skipped!|Passed:|Failed:|Total:|\[FAIL\]|error [A-Z]+[0-9]+' |
    ForEach-Object { $_.Line.Trim() } |
    Select-Object -First 80
Write-Output ('label=' + $Label)
Write-Output ('tests_build_exit=' + $buildExitCode)
Write-Output ('test_exit=' + $testExitCode)
Write-Output ('evidence_file=' + $outPath)
Write-Output '--- сводка прогона ---'
$testSummary | ForEach-Object { Write-Output $_ }

exit $testExitCode
