# Measuring the number of compilation errors of the test project, broken down by file owner.
#
# Why a separate script: a comparable "before / after" is needed around one edit in
# someone else's file, and the evidence must stay on disk.
#
# Start it only like this:
#   pwsh -NoProfile -File Tests/ExperimentFixes/measure-tests-build-errors.ps1 -Label before
#   pwsh -NoProfile -File Tests/ExperimentFixes/measure-tests-build-errors.ps1 -Label after
#
# Without Start-Process, without waiting loops, without a background launch.

param(
    # Measurement label: it goes into the name of the evidence file and into its heading.
    [Parameter(Mandatory = $true)]
    [ValidateSet('before', 'after')]
    [string]$Label
)

# The exit code of every command is checked by hand right after it.
$ErrorActionPreference = 'Continue'

# Otherwise Russian text in the launch window turns into question marks.
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$scriptDir = $PSScriptRoot
$repoRoot = (Resolve-Path (Join-Path $scriptDir '..\..')).Path
$outPath = Join-Path $scriptDir ("measure-tests-build-errors-" + $Label + ".txt")

# The six files of the transfer of final metrics are my piece of work.
$metricsSliceFiles = @(
    'ProjectWikiDpoPublicationMetricGate.cs',
    'ProjectWikiDomainModels.cs',
    'ProjectWikiDpoMetricRunner.cs',
    'CrossStackBusinessFlowGraphManifestPublisher.cs',
    'CrossStackBusinessFlowGraphTrainingPipeline.cs',
    'ProjectWikiDpoFinalCheckpointMetricGateTests.cs'
)
# The file of a separate finding: it refers to a type whose namespace it does not
# import. I count it separately, so that the numbers are not mixed with my piece.
$separateDefectFile = 'LowConfidenceLessonSignalContractTests.cs'

Set-Location $repoRoot

# A build of the test project together with its dependencies.
$buildOutput = & dotnet build 'Tests\LlmFromScratch.Tests.csproj' -c Debug --nologo 2>&1
$buildExitCode = $LASTEXITCODE

# All error lines as they are, then the same lines without repeats: one and the same
# defect is printed twice if the build target goes over the project two times.
$allErrorLines = @(
    $buildOutput |
        Select-String -Pattern 'error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() }
)
# The key of a repeat is "file(line,column): error CODE", without the message text.
$uniqueErrorLines = @(
    $allErrorLines |
        ForEach-Object {
            if ($_ -match '^(?<file>.+?)\((?<pos>\d+,\d+)\): (?<kind>error [A-Z]+[0-9]+)') {
                '{0}({1}): {2}' -f $Matches['file'], $Matches['pos'], $Matches['kind']
            }
            else { $_ }
        } |
        Sort-Object -Unique
)

function Get-Bucket([string]$errorLine) {
    foreach ($name in $metricsSliceFiles) {
        if ($errorLine -like ('*' + $name + '*')) { return 'metrics_slice' }
    }
    if ($errorLine -like ('*' + $separateDefectFile + '*')) { return 'separate_defect' }
    return 'other_untouched'
}

$metricsSliceErrors = @($uniqueErrorLines | Where-Object { (Get-Bucket $_) -eq 'metrics_slice' })
$separateDefectErrors = @($uniqueErrorLines | Where-Object { (Get-Bucket $_) -eq 'separate_defect' })
$otherErrors = @($uniqueErrorLines | Where-Object { (Get-Bucket $_) -eq 'other_untouched' })

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('=== Замер ошибок компиляции проекта тестов: ' + $Label + ' ===')
$lines.Add('Время (всемирное): ' + (Get-Date).ToUniversalTime().ToString('o'))
$lines.Add('Корень дерева: ' + $repoRoot)
$lines.Add('Код выхода сборки: ' + $buildExitCode)
$lines.Add('')
$lines.Add('Всего строк ошибок (с повторами): ' + $allErrorLines.Count)
$lines.Add('Уникальных ошибок: ' + $uniqueErrorLines.Count)
$lines.Add('Из них в моём куске переноса конечных показателей: ' + $metricsSliceErrors.Count)
$lines.Add('Из них в файле отдельной находки: ' + $separateDefectErrors.Count)
$lines.Add('Из них в прочих файлах, которых я не касался: ' + $otherErrors.Count)
$lines.Add('')
$lines.Add('--- Уникальные ошибки в моём куске переноса конечных показателей ---')
if ($metricsSliceErrors.Count -eq 0) { $lines.Add('(нет)') }
$metricsSliceErrors | ForEach-Object { $lines.Add($_) }
$lines.Add('')
$lines.Add('--- Уникальные ошибки в файле отдельной находки ---')
if ($separateDefectErrors.Count -eq 0) { $lines.Add('(нет)') }
$separateDefectErrors | ForEach-Object { $lines.Add($_) }
$lines.Add('')
$lines.Add('--- Уникальные ошибки в прочих файлах, которых я не касался ---')
if ($otherErrors.Count -eq 0) { $lines.Add('(нет)') }
$otherErrors | ForEach-Object { $lines.Add($_) }
$lines.Add('')
$lines.Add('--- Полный вывод сборки ---')
$lines.Add((($buildOutput | Out-String).TrimEnd()))

# The evidence format of the project: UTF-8 without a byte order mark, LF line
# endings, without spaces at the ends of lines.
$joined = ($lines -join "`n") -replace "`r`n", "`n"
$trimmed = ($joined -split "`n" | ForEach-Object { $_.TrimEnd() }) -join "`n"
[System.IO.File]::WriteAllText(
    $outPath,
    ($trimmed + "`n"),
    (New-Object System.Text.UTF8Encoding $false))

Write-Output ('label=' + $Label)
Write-Output ('build_exit=' + $buildExitCode)
Write-Output ('errors_total_with_duplicates=' + $allErrorLines.Count)
Write-Output ('errors_unique=' + $uniqueErrorLines.Count)
Write-Output ('errors_unique_metrics_slice=' + $metricsSliceErrors.Count)
Write-Output ('errors_unique_separate_defect=' + $separateDefectErrors.Count)
Write-Output ('errors_unique_other_untouched=' + $otherErrors.Count)
Write-Output ('evidence_file=' + $outPath)
Write-Output '--- ошибки в моём куске ---'
if ($metricsSliceErrors.Count -eq 0) { Write-Output '(нет)' }
$metricsSliceErrors | ForEach-Object { Write-Output $_ }
Write-Output '--- ошибки в прочих файлах, которых я не касался ---'
if ($otherErrors.Count -eq 0) { Write-Output '(нет)' }
$otherErrors | ForEach-Object { Write-Output $_ }

exit $buildExitCode
