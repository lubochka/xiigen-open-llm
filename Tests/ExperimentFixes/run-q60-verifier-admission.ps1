# Run of the checks of the card "The checker does not learn to reject a correct answer"
# (file 11 in the folder of fixes based on the experiments; work item 60 of the transfer register).
#
# Why a script file: long work with a build, a run and a corruption is kept in a file next
# to the evidence, is started by the file path and saves the standard output, the error stream
# and the exit code to disk. The neighbouring scripts already published are not edited: this is a separate
# script after the same pattern.
#
# Start it only like this:
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-q60-verifier-admission.ps1 -Label clean
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-q60-verifier-admission.ps1 -Label no-guard
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-q60-verifier-admission.ps1 -Label drop-second-real-lesson
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-q60-verifier-admission.ps1 -Label drop-real-lessons
#   pwsh -NoProfile -File Tests/ExperimentFixes/run-q60-verifier-admission.ps1 -Label neighbours
#
# Without Start-Process, without waiting loops, without a background launch, without a full run of the tree.

param(
    # Run label: it goes into the name of the evidence file, into the directory of the run log and
    # selects what exactly is corrupted for the duration of this run.
    #
    # clean: the product code and the training set as they are. Both checks must pass.
    #
    # no-guard: CORRUPTION OF THE PRODUCT within the bounds of the logic: the guard condition of the builder is never
    #   fulfilled, that is, the former unconditional creation of the checker's lesson is brought back.
    #   The first check (the narrow one, about the creation of the lesson) must FAIL by value: the list
    #   of built lessons will contain "Q60-A1:verifier". The second check, meanwhile, stays
    #   green: the requirement for the marker does not disappear because of this.
    #
    # drop-second-real-lesson: CORRUPTION OF THE TRAINING SET: the second real refusal lesson
    #   is removed from the set of the second check. One word remains in the list of admissible words, so
    #   a fit translation that conveyed the same meaning with the second word must be rejected, and
    #   the SECOND main statement must FAIL by value.
    #
    # drop-real-lessons: CORRUPTION OF THE TRAINING SET: BOTH real refusal lessons are removed, and
    #   only the poisoned pair remains in the set. This is exactly the measured state of the cost
    #   of the guard: there is no requirement for the marker at all, the omission of the words of the manner of action passes
    #   as fit, and the FIRST main statement must FAIL by value.
    #
    # neighbours: the neighbouring already published checks of the same area: their behaviour
    #   must not change.
    #
    # clean-final: the same run without corruption as clean, but performed THE VERY LAST,
    #   after all corruptions and restorations, into its own subdirectory of the results file. It closes
    #   the last gap: after three edits and three restorations the files not only look
    #   the same by content but also behave the same way as before. Both checks must
    #   pass, and the observations must match the first clean run.
    [Parameter(Mandatory = $true)]
    [ValidateSet('clean', 'clean-final', 'no-guard', 'drop-second-real-lesson', 'drop-real-lessons', 'neighbours')]
    [string]$Label
)

# Errors must not silently interrupt the script: the exit code of every command is checked by hand
# right after it.
$ErrorActionPreference = 'Continue'

# Otherwise Russian text in the launch window turns into question marks: the default code page
# of the console does not match UTF-8.
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# The folder of the script itself and the root of the project tree two levels above.
$scriptDir = $PSScriptRoot
$repoRoot = (Resolve-Path (Join-Path $scriptDir '..\..')).Path

# The evidence stays on disk next to the script, not only in the agent's window.
$outPath = Join-Path $scriptDir ("run-q60-verifier-admission-" + $Label + ".txt")
$blocks = New-Object System.Collections.Generic.List[string]

# The log of the test run is put into a NEW attempt directory of this card, and each label
# has its own subdirectory: other attempts' directories that are already accepted are not touched.
$attemptRoot = Join-Path $repoRoot 'artifacts\fbe\FIX-N60\attempt-0001'
$resultsDir = Join-Path $attemptRoot ("tests\" + $Label)

# The narrow scope of the run: our own checks or the neighbouring already published ones.
if ($Label -eq 'neighbours') {
    # Five already published checks of this area, named by the card and the work order:
    # the negative control of admission of the translation checker; the family "three lessons per pair"
    # of the builder of training batches; the family "three lessons per record" of the builder of frequency
    # correspondences; the check that a quality marker is not bound to a broad rule
    # signature; the round-trip saving and loading of the checker's state. Their data sets are not
    # changed by a single character: the run proves that I moved nothing in them.
    $testFilter = 'FullyQualifiedName~TranslationVerifierAdmissionNegativeControlTests|FullyQualifiedName~TranslationStructuredBatchBuilder_BuildsThreeUnitExamples|FullyQualifiedName~FrequencyQuoteMapBatchBuilder_BuildsThreeUnitExamples|FullyQualifiedName~QualityVerifier_DoesNotBindQualityMarkerToBroadRuleSignature|FullyQualifiedName~TranslationMachine_CheckpointRoundTrip_QualityVerifierConceptRule'
}
else {
    $testFilter = 'FullyQualifiedName~Q60TranslationVerifierAdmissionTests'
}

# The two files that this script may edit for the duration of the run, and their original content.
$builderPath = Join-Path $repoRoot '27.TranslationDomain\TranslationStructuredBatchBuilder.cs'
$testPath = Join-Path $scriptDir 'Q60TranslationVerifierAdmissionTests.cs'

# The exact guard line of the builder and its corrupted form: the condition is never fulfilled.
$guardOriginal = '            if (verifierLessonWouldRejectCorrectAnswer)'
$guardBroken = '            if (verifierLessonWouldRejectCorrectAnswer && false)'

# The exact lines of the training set of the second check and their corrupted form: a line of the set
# turns into a comment, so the refusal lesson does not get into the set.
$calmlyOriginal = '        trainingSet.Add(RealRejectionPairTeachingCalmly());'
$calmlyBroken = '        // trainingSet.Add(RealRejectionPairTeachingCalmly());'
$serenelyOriginal = '        trainingSet.Add(RealRejectionPairTeachingSerenely());'
$serenelyBroken = '        // trainingSet.Add(RealRejectionPairTeachingSerenely());'

# The original content of every edited file is held in the script's memory: no temporary files
# and no temporary working copies are created in the project tree.
$originals = @{}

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

# Remembers the original content of a file exactly once, so that the restoration is byte-exact.
function Remember-Source([string]$path) {
    if (-not $script:originals.ContainsKey($path)) {
        $script:originals[$path] = [System.IO.File]::ReadAllText($path)
    }
}

# Replaces one exact line in the file with its corrupted form. Returns false if
# the original line is not found: then the corruption was not applied and the run stops.
function Apply-Break([string]$path, [string]$from, [string]$to) {
    Remember-Source $path
    $text = [System.IO.File]::ReadAllText($path)
    if (-not $text.Contains($from)) {
        return $false
    }

    [System.IO.File]::WriteAllText($path, $text.Replace($from, $to))
    return $true
}

# Returns all edited files to their original content byte for byte.
function Restore-Sources {
    foreach ($path in @($script:originals.Keys)) {
        [System.IO.File]::WriteAllText($path, $script:originals[$path])
    }
}

Add-Block '=== Прогон проверок: проверяющий не учится отвергать правильный ответ ==='
Add-Block ('Метка прогона: ' + $Label)
Add-Block ('Начало (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))
Add-Block ('Корень дерева: ' + $repoRoot)
Add-Block ('Фильтр проверок: ' + $testFilter)
Add-Block ('Каталог журнала прогона: ' + $resultsDir)
Add-Block ''

# All build and run commands are executed from the root of the tree.
Set-Location $repoRoot

# The directory of the run log is created in advance, one per label.
New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null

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

    Add-Block '--- Шаг 2 из 5: применение порчи этой метки ---'
    if ($Label -eq 'no-guard') {
        if (-not (Apply-Break $builderPath $guardOriginal $guardBroken)) {
            Add-Block 'ОСТАНОВ: строка охраны построителя не найдена, порча не применялась.'
            Add-Block ('Ожидалась строка: ' + $guardOriginal)
            Save-Output
            Write-Output 'guard_line_not_found=1'
            exit 2
        }

        Add-Block 'ПОРЧА ПРОДУКТА ПРИМЕНЕНА: охрана построителя никогда не срабатывает.'
        Add-Block ('Было:  ' + $guardOriginal.Trim())
        Add-Block ('Стало: ' + $guardBroken.Trim())
        Add-Block 'Ожидание: первая проверка обязана упасть по значению, вторая обязана остаться зелёной.'
    }
    elseif ($Label -eq 'drop-second-real-lesson') {
        if (-not (Apply-Break $testPath $serenelyOriginal $serenelyBroken)) {
            Add-Block 'ОСТАНОВ: строка второго настоящего урока-отказа не найдена, порча не применялась.'
            Add-Block ('Ожидалась строка: ' + $serenelyOriginal)
            Save-Output
            Write-Output 'serenely_line_not_found=1'
            exit 2
        }

        Add-Block 'ПОРЧА УЧЕБНОГО НАБОРА ПРИМЕНЕНА: второй настоящий урок-отказ убран из набора.'
        Add-Block ('Было:  ' + $serenelyOriginal.Trim())
        Add-Block ('Стало: ' + $serenelyBroken.Trim())
        Add-Block 'Ожидание: второе главное утверждение обязано упасть по значению (годный перевод отклонён).'
    }
    elseif ($Label -eq 'drop-real-lessons') {
        $calmlyApplied = Apply-Break $testPath $calmlyOriginal $calmlyBroken
        $serenelyApplied = Apply-Break $testPath $serenelyOriginal $serenelyBroken
        if (-not ($calmlyApplied -and $serenelyApplied)) {
            Add-Block 'ОСТАНОВ: строки настоящих уроков-отказов не найдены, порча не применялась.'
            Add-Block ('Первая строка найдена: ' + $calmlyApplied)
            Add-Block ('Вторая строка найдена: ' + $serenelyApplied)
            Save-Output
            Write-Output 'real_lesson_lines_not_found=1'
            exit 2
        }

        Add-Block 'ПОРЧА УЧЕБНОГО НАБОРА ПРИМЕНЕНА: оба настоящих урока-отказа убраны, осталась только отравленная пара.'
        Add-Block ('Убрано:  ' + $calmlyOriginal.Trim())
        Add-Block ('Убрано:  ' + $serenelyOriginal.Trim())
        Add-Block 'Ожидание: первое главное утверждение обязано упасть по значению (пропуск слова принят).'
    }
    else {
        Add-Block 'Порча не применялась: продуктовый код и учебный набор как есть.'
    }
    Add-Block ''

    Add-Block '--- Шаг 3 из 5: состояние охраны построителя в этом прогоне ---'
    # This step prints the very code of the guard into the evidence. Without it, "failed"
    # and "passed" cannot be tied to the state of the code of exactly this run.
    $guardHits = Select-String -LiteralPath $builderPath -Pattern 'verifierLessonWouldRejectCorrectAnswer'
    Add-Block (($guardHits | ForEach-Object { $_.LineNumber.ToString() + ': ' + $_.Line.Trim() } | Out-String).TrimEnd())
    $setHits = Select-String -LiteralPath $testPath -Pattern 'trainingSet\.Add\('
    Add-Block 'Строки учебного набора второй проверки:'
    Add-Block (($setHits | ForEach-Object { $_.LineNumber.ToString() + ': ' + $_.Line.Trim() } | Out-String).TrimEnd())
    Add-Block ''

    Add-Block '--- Шаг 4 из 5: сборка домена перевода и проекта проверок ---'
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
        $mineFiles = 'Q60TranslationVerifierAdmissionTests|TranslationStructuredBatchBuilder'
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
    $trxName = 'q60-' + $Label + '.trx'
    $testOutput = & dotnet test 'Tests\LlmFromScratch.Tests.csproj' -c Debug --no-build --nologo `
        --filter $testFilter `
        --logger ('trx;LogFileName=' + $trxName) `
        --results-directory $resultsDir 2>&1
    $testExitCode = $LASTEXITCODE
    Add-Block (($testOutput | Out-String).TrimEnd())
    Add-Block ('Код выхода прогона проверок: ' + $testExitCode)
    Add-Block ('Файл результатов прогона: ' + (Join-Path $resultsDir $trxName))
    Add-Block ''
    Add-Block ('Конец (всемирное время): ' + (Get-Date).ToUniversalTime().ToString('o'))

    # A short summary for the launch window. For the corruption labels a non-zero exit code is the expected
    # result of the sensitivity check, not a crash of the script.
    $testSummary = $testOutput |
        Select-String -Pattern 'Passed!|Failed!|Skipped!|Passed:|Failed:|Total:|\[FAIL\]|Assert\.|Ожидал|error [A-Z]+[0-9]+' |
        ForEach-Object { $_.Line.Trim() } |
        Select-Object -First 80
    Write-Output ('label=' + $Label)
    Write-Output ('domain_build_exit=' + $domainBuildExitCode)
    Write-Output ('tests_build_exit=' + $buildExitCode)
    Write-Output ('test_exit=' + $testExitCode)
    Write-Output ('evidence_file=' + $outPath)
    Write-Output ('trx_file=' + (Join-Path $resultsDir $trxName))
    Write-Output '--- сводка прогона ---'
    $testSummary | ForEach-Object { Write-Output $_ }
}
finally {
    # The sources are restored unconditionally: the corruption lives only inside this run.
    Restore-Sources
    Add-Block ''
    Add-Block '--- Возврат исходников после прогона ---'
    # The restoration is proved by reading the files from disk again, not by the script's memory.
    $builderText = [System.IO.File]::ReadAllText($builderPath)
    $testText = [System.IO.File]::ReadAllText($testPath)
    Add-Block ('Охрана построителя на месте: ' + $builderText.Contains($guardOriginal))
    Add-Block ('Порчи охраны в файле нет: ' + (-not $builderText.Contains($guardBroken)))
    Add-Block ('Первый настоящий урок-отказ в наборе: ' + $testText.Contains($calmlyOriginal))
    Add-Block ('Второй настоящий урок-отказ в наборе: ' + $testText.Contains($serenelyOriginal))
    Add-Block ('Закомментированных строк набора нет: ' + (-not ($testText.Contains($calmlyBroken) -or $testText.Contains($serenelyBroken))))
    # The evidence is written both at an ordinary end and at any interruption.
    Save-Output
    Write-Output ('guard_restored=' + $builderText.Contains($guardOriginal))
    Write-Output ('guard_break_removed=' + (-not $builderText.Contains($guardBroken)))
    Write-Output ('training_set_restored=' + ($testText.Contains($calmlyOriginal) -and $testText.Contains($serenelyOriginal)))
}

exit $testExitCode
