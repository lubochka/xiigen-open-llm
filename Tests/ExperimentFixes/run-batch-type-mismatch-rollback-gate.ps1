# Run of the transfer check "a training batch is applied as a whole or not at all"
# in the translation domain.
#
# Why a script file: direct build and test-run commands are forbidden
# by the owner's settings, and the command construction rule requires keeping long
# work in a file next to the evidence, starting it by the file path and saving
# the standard output, the error stream and the exit code to disk.
#
# The sample script next to it (the run of the choice doors by the measured rule) is not
# edited: it is already published. This is a separate script after the same pattern.
#
# Start it only like this:
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-batch-type-mismatch-rollback-gate.ps1 -Label before-fix
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-batch-type-mismatch-rollback-gate.ps1 -Label after-fix
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-batch-type-mismatch-rollback-gate.ps1 -Label controls-before-fix
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-batch-type-mismatch-rollback-gate.ps1 -Label controls-after-fix
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-batch-type-mismatch-rollback-gate.ps1 -Label domain-tests
#
# Without Start-Process, without waiting loops, without a background start.

param(
    # Run label: it goes into the name of the evidence file and selects the filter.
    # before-fix: the new checks on the UNCHANGED product code:
    #   they must FAIL, otherwise they prove nothing.
    # after-fix: the same new checks after the edit: they must pass.
    # controls-before-fix: the positive and regression control before the edit:
    #   it must be green already now.
    # controls-after-fix: the same control after the edit: it must stay green,
    #   and in this run the file with the readings of the cost of the snapshot and rollback is written.
    # domain-tests: the already accepted checks of the translation domain: their behaviour
    #   must not change, so they must stay green.
    [Parameter(Mandatory = $true)]
    [ValidateSet('before-fix', 'after-fix', 'controls-before-fix', 'controls-after-fix', 'domain-tests')]
    [string]$Label
)

# Errors must not silently interrupt the script: the exit code of every command
# is checked by hand right after it.
$ErrorActionPreference = 'Continue'

# Otherwise Russian text in the launch window turns into question marks: the default
# code page of the console does not match UTF-8.
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# The folder of the script itself and the root of the project tree two levels above.
$scriptDir = $PSScriptRoot
$repoRoot = (Resolve-Path (Join-Path $scriptDir '..\..')).Path

# The evidence stays on disk next to the script, not only in the agent's window.
$outPath = Join-Path $scriptDir ("run-batch-type-mismatch-rollback-gate-" + $Label + ".txt")
$blocks = New-Object System.Collections.Generic.List[string]

# The narrow scope of the run. The first two labels check exactly the new class of checks
# of the batch rollback; the next two check the class of the positive and regression
# control; the last one checks the already accepted checks of the translation domain. A full run
# of the test tree is not ordered here and is not needed.
if ($Label -eq 'domain-tests') {
    $testFilter = 'FullyQualifiedName~TranslationDomainTests|FullyQualifiedName~TranslationBatchJsonLearningTests|FullyQualifiedName~TranslationDomainLawTests'
}
elseif ($Label -eq 'controls-before-fix' -or $Label -eq 'controls-after-fix') {
    $testFilter = 'FullyQualifiedName~TranslationBatchTypeMismatchRollbackControlTests'
}
else {
    $testFilter = 'FullyQualifiedName~TranslationBatchTypeMismatchRollbackTests'
}

# Adds a block of text to the future evidence file.
function Add-Block([string]$text) {
    $blocks.Add([string]$text)
}

# Writes the evidence file in UTF-8 without a byte order mark,
# with LF line endings and without spaces at the ends of lines: this is the evidence
# format adopted in the project.
function Save-Output {
    $joined = ($blocks -join "`n")
    $normalized = $joined -replace "`r`n", "`n"
    $trimmed = ($normalized -split "`n" | ForEach-Object { $_.TrimEnd() }) -join "`n"
    $utf8NoBom = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($outPath, ($trimmed + "`n"), $utf8NoBom)
}

Add-Block '=== Прогон проверки отката партии обучения в домене перевода ==='
Add-Block ('Метка прогона: ' + $Label)
Add-Block ('Начало (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))
Add-Block ('Корень дерева: ' + $repoRoot)
Add-Block ('Фильтр проверок: ' + $testFilter)
Add-Block ''

# All build and run commands are executed from the root of the tree.
Set-Location $repoRoot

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

Add-Block '--- Шаг 2 из 5: текущее состояние правила в машине перевода ---'
# This step prints the rule itself into the evidence file, so that the saved
# output shows whether the snapshot and rollback stand in this run or the product code
# is still unchanged. Without this, "failed" and "passed" cannot be tied to the state of the code.
$rulePath = Join-Path $repoRoot '27.TranslationDomain\TranslationMachine.cs'
$ruleLine = Select-String -LiteralPath $rulePath -Pattern 'BATCH_ROW_UNREADABLE|BATCH_ROW_TRAINING_FAILED|snapshotBeforeBatch|ValidateStructuredBatchRowsReadable'
Add-Block (($ruleLine | ForEach-Object { $_.LineNumber.ToString() + ': ' + $_.Line.Trim() } | Out-String).TrimEnd())
Add-Block ''

Add-Block '--- Шаг 3 из 5: сборка изменённого домена перевода ---'
# This step checks exactly the product edit: if it is green, the changed translation
# machine compiles regardless of the state of the test project.
$domainBuildOutput = & dotnet build '27.TranslationDomain\27.TranslationDomain.csproj' -c Debug --nologo 2>&1
$domainBuildExitCode = $LASTEXITCODE
Add-Block (($domainBuildOutput | Out-String).TrimEnd())
Add-Block ('Код выхода сборки домена: ' + $domainBuildExitCode)
if ($domainBuildExitCode -ne 0) {
    # This is an ordinary first edit cycle, not a permissions blocker: we edit and run again.
    Add-Block 'ОСТАНОВ: изменённый домен не компилируется, дальше идти нельзя.'
    Save-Output
    $domainErrors = $domainBuildOutput |
        Select-String -Pattern 'error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() } |
        Sort-Object -Unique |
        Select-Object -First 25
    Write-Output ('domain_build_exit=' + $domainBuildExitCode)
    Write-Output '--- ошибки компиляции изменённого домена ---'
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
    # Separating someone else's breakage from our own: errors are grouped by file, so that
    # it is visible at once whether they belong to this edit or not.
    $errorLines = $buildOutput |
        Select-String -Pattern 'error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() } |
        Sort-Object -Unique
    $mineFiles = 'TranslationBatchTypeMismatchRollback|TranslationMachine'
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
Save-Output

# A short summary for the launch window: the run numbers themselves and the names of the failed checks.
# For the label before-fix a non-zero exit code is the EXPECTED result, not
# a crash of the script: the new checks must fail on the unchanged code.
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

exit $testExitCode
