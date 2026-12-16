# Run of the check of the edit "the acceptance door refuses on an unmeasured number"
# in the module of knowledge pages about the project.
#
# Why a script file: direct build and test-run commands are forbidden
# by the project settings, and the command construction rule requires keeping long work
# in a file under the evidence folder, starting it by the file path and saving the standard
# output, the error stream and the exit code to disk.
#
# Start it only like this:
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-nonfinite-doors-gate.ps1 -Label full-rule
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-nonfinite-doors-gate.ps1 -Label weakened-rule
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-nonfinite-doors-gate.ps1 -Label restored-rule
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-nonfinite-doors-gate.ps1 -Label publication-gate-tests
#
# Without Start-Process, without waiting loops, without a background launch.

param(
    # Run label: it goes into the name of the evidence file and selects the filter.
    # full-rule: the target rule of being measured is in place, the checks must pass.
    # weakened-rule: the rule is deliberately weakened (the infinity check is removed),
    #   the checks must fail: this is the corruption oracle, the proof of sensitivity.
    # restored-rule: the rule is restored, the checks must pass again.
    # after-comment-fix: the same checks after the edit of the truthfulness of the comments:
    #   the text changed, the behaviour did not, so the checks must stay green.
    # publication-gate-tests: the existing checks of the accepted publication door.
    [Parameter(Mandatory = $true)]
    [ValidateSet('full-rule', 'weakened-rule', 'restored-rule', 'after-comment-fix', 'publication-gate-tests')]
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
$outPath = Join-Path $scriptDir ("run-nonfinite-doors-gate-" + $Label + ".txt")
$blocks = New-Object System.Collections.Generic.List[string]

# The narrow scope of the run. The first three labels check exactly the new class of checks
# of the common rule of being measured; the fourth checks the already accepted checks of the publication
# door, which must stay green. A full run of the tree is not
# ordered here and is not needed.
if ($Label -eq 'publication-gate-tests') {
    $testFilter = 'FullyQualifiedName~ProjectWikiDpoFinalCheckpointMetricGateTests'
}
else {
    $testFilter = 'FullyQualifiedName~PublicationGateMeasuredRuleRejectsNonFiniteMetrics'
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

Add-Block '=== Прогон проверки отказа двери приёмки на неизмеренном числе ==='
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

Add-Block '--- Шаг 2 из 4: сборка изменённого модуля страниц знаний о проекте ---'
# This step checks exactly the product edit: if it is green, the changed doors
# compile regardless of the state of the test project.
$domainBuildOutput = & dotnet build '42.ProjectWikiDomain\42.ProjectWikiDomain.csproj' -c Debug --nologo 2>&1
$domainBuildExitCode = $LASTEXITCODE
Add-Block (($domainBuildOutput | Out-String).TrimEnd())
Add-Block ('Код выхода сборки модуля: ' + $domainBuildExitCode)
if ($domainBuildExitCode -ne 0) {
    # This is an ordinary first edit cycle, not a permissions blocker: we edit and run again.
    Add-Block 'ОСТАНОВ: изменённый модуль не компилируется, дальше идти нельзя.'
    Save-Output
    $domainErrors = $domainBuildOutput |
        Select-String -Pattern 'error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() } |
        Sort-Object -Unique |
        Select-Object -First 25
    Write-Output ('domain_build_exit=' + $domainBuildExitCode)
    Write-Output '--- ошибки компиляции изменённого модуля ---'
    $domainErrors | ForEach-Object { Write-Output $_ }
    exit $domainBuildExitCode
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
    # Separating someone else's breakage from our own: errors are grouped by file, so that
    # it is visible at once whether they belong to this edit or not.
    $errorLines = $buildOutput |
        Select-String -Pattern 'error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() } |
        Sort-Object -Unique
    $mineFiles = 'PublicationGateMeasuredRuleRejectsNonFiniteMetricsTests|ProjectWikiDpoPublicationMetricGate|CodeTraceBuilderTrainingPipeline|NegativeDpoGeneratorTrainingPipeline|ProjectWikiQueryPlanningTrainingPipeline'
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

Add-Block '--- Шаг 4 из 4: прогон проверок узким фильтром ---'
$testOutput = & dotnet test 'Tests\LlmFromScratch.Tests.csproj' -c Debug --no-build --nologo --filter $testFilter 2>&1
$testExitCode = $LASTEXITCODE
Add-Block (($testOutput | Out-String).TrimEnd())
Add-Block ('Код выхода прогона проверок: ' + $testExitCode)
Add-Block ''
Add-Block ('Конец (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))
Save-Output

# A short summary for the launch window: the run numbers themselves and the names of the failed checks.
$testSummary = $testOutput |
    Select-String -Pattern 'Passed!|Failed!|Skipped!|Passed:|Failed:|Total:|\[FAIL\]|error [A-Z]+[0-9]+' |
    ForEach-Object { $_.Line.Trim() } |
    Select-Object -First 60
Write-Output ('label=' + $Label)
Write-Output ('domain_build_exit=' + $domainBuildExitCode)
Write-Output ('tests_build_exit=' + $buildExitCode)
Write-Output ('test_exit=' + $testExitCode)
Write-Output ('evidence_file=' + $outPath)
Write-Output '--- сводка прогона ---'
$testSummary | ForEach-Object { Write-Output $_ }

exit $testExitCode
