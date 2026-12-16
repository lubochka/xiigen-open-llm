[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path,
    [string]$RunRoot = '',
    [string]$BatchesFile = (Join-Path $PSScriptRoot 'batches.tsv'),
    [string]$SummaryPath = '',
    [string]$NotRunReportPath = '',
    [switch]$AllowIncomplete,
    [switch]$SelfCheck
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$Utf8NoBom = [System.Text.UTF8Encoding]::new($false)

function Write-AtomicText {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Text
    )

    $directory = [System.IO.Path]::GetDirectoryName([System.IO.Path]::GetFullPath($Path))
    if (-not [string]::IsNullOrWhiteSpace($directory)) {
        [System.IO.Directory]::CreateDirectory($directory) | Out-Null
    }

    # The plain meaning: a reader must not see half of a report if the process
    # breaks off while writing. Therefore we write a temporary file and replace the whole.
    $temporary = $Path + ".tmp." + ([System.Guid]::NewGuid().ToString('N'))
    [System.IO.File]::WriteAllText($temporary, $Text, $Utf8NoBom)
    if (Test-Path -LiteralPath $Path -PathType Leaf) {
        Remove-Item -LiteralPath $Path -Force
    }
    Move-Item -LiteralPath $temporary -Destination $Path -Force
}

function Get-RepoRelativePath {
    param([string]$Path)

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $root = [System.IO.Path]::GetFullPath($RepoRoot).TrimEnd('\', '/')
    if ($fullPath.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $fullPath.Substring($root.Length).TrimStart('\', '/').Replace('\', '/')
    }

    return $fullPath
}

function Resolve-ToolPath {
    param(
        [string]$Path,
        [string]$PrimaryBase,
        [string]$SecondaryBase
    )

    if ([string]::IsNullOrWhiteSpace($Path)) {
        return ''
    }

    $candidate = $Path.Trim()
    if ($candidate -match '^/mnt/([A-Za-z])/(.*)$') {
        $drive = $Matches[1].ToUpperInvariant() + ':'
        $tail = $Matches[2].Replace('/', '\')
        return [System.IO.Path]::GetFullPath((Join-Path ($drive + '\') $tail))
    }

    if ([System.IO.Path]::IsPathRooted($candidate)) {
        return [System.IO.Path]::GetFullPath($candidate)
    }

    if (-not [string]::IsNullOrWhiteSpace($PrimaryBase)) {
        $fromPrimary = [System.IO.Path]::GetFullPath((Join-Path $PrimaryBase $candidate))
        if (Test-Path -LiteralPath $fromPrimary -PathType Leaf) {
            return $fromPrimary
        }
    }

    if (-not [string]::IsNullOrWhiteSpace($SecondaryBase)) {
        return [System.IO.Path]::GetFullPath((Join-Path $SecondaryBase $candidate))
    }

    return [System.IO.Path]::GetFullPath($candidate)
}

function Read-TsvRows {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [switch]$SkipCommentRows
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "TSV file not found: $Path"
    }

    $rawLines = @(Get-Content -LiteralPath $Path -Encoding UTF8)
    $headerLine = ''
    $startIndex = 0
    for ($index = 0; $index -lt $rawLines.Count; $index++) {
        $line = $rawLines[$index]
        if ([string]::IsNullOrWhiteSpace($line)) {
            continue
        }

        if ($SkipCommentRows -and $line.StartsWith('#')) {
            $headerLine = $line.Substring(1).TrimStart()
            $startIndex = $index + 1
            break
        }

        $headerLine = $line
        $startIndex = $index + 1
        break
    }

    if ([string]::IsNullOrWhiteSpace($headerLine)) {
        throw "TSV header not found: $Path"
    }

    $headers = @($headerLine.TrimEnd("`r") -split "`t" | ForEach-Object {
        $name = [string]$_
        if ($name.StartsWith('#')) {
            $name = $name.Substring(1).TrimStart()
        }
        $name
    })
    $rows = New-Object System.Collections.Generic.List[object]
    for ($index = $startIndex; $index -lt $rawLines.Count; $index++) {
        $line = $rawLines[$index].TrimEnd("`r")
        if ([string]::IsNullOrWhiteSpace($line)) {
            continue
        }

        if ($SkipCommentRows -and $line.StartsWith('#')) {
            continue
        }

        $parts = @($line -split "`t", 0)
        $row = [ordered]@{
            _line_number = $index + 1
            _raw = $line
        }

        for ($column = 0; $column -lt $headers.Count; $column++) {
            $value = if ($column -lt $parts.Count) { $parts[$column] } else { '' }
            $row[$headers[$column]] = $value
        }

        $rows.Add([pscustomobject]$row)
    }

    return $rows.ToArray()
}

function Convert-NonNegativeInt {
    param(
        [string]$Value,
        [string]$FieldName,
        [string]$Where
    )

    if ($Value -notmatch '^[0-9]+$') {
        throw "Bad non-negative integer in $Where field $FieldName`: '$Value'"
    }

    return [int64]$Value
}

function Get-TsvField {
    param(
        [Parameter(Mandatory = $true)]$Row,
        [Parameter(Mandatory = $true)][string]$Name
    )

    $property = $Row.PSObject.Properties[$Name]
    if ($null -eq $property) {
        return ''
    }

    return [string]$property.Value
}

function Get-AttributeValue {
    param(
        [System.Xml.XmlElement]$Element,
        [string]$Name
    )

    if ($Element.HasAttribute($Name)) {
        return $Element.GetAttribute($Name)
    }

    return ''
}

function Get-LocalNameNodes {
    param(
        [xml]$Document,
        [string]$LocalName
    )

    return @($Document.SelectNodes("//*[local-name()='$LocalName']"))
}

function Read-TrxRows {
    param([Parameter(Mandatory = $true)][string]$Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "TRX file not found: $Path"
    }

    [xml]$document = Get-Content -LiteralPath $Path -Raw -Encoding UTF8
    $definitionById = @{}
    foreach ($unitTest in Get-LocalNameNodes -Document $document -LocalName 'UnitTest') {
        $testId = Get-AttributeValue -Element $unitTest -Name 'id'
        if ([string]::IsNullOrWhiteSpace($testId)) {
            continue
        }

        $method = $unitTest.SelectSingleNode("./*[local-name()='TestMethod']")
        $definitionById[$testId] = [pscustomobject]@{
            CodeBase = if ($null -ne $method) { Get-AttributeValue -Element $method -Name 'codeBase' } else { Get-AttributeValue -Element $unitTest -Name 'storage' }
            ClassName = if ($null -ne $method) { Get-AttributeValue -Element $method -Name 'className' } else { '' }
            MethodName = if ($null -ne $method) { Get-AttributeValue -Element $method -Name 'name' } else { '' }
        }
    }

    $rows = New-Object System.Collections.Generic.List[object]
    foreach ($result in Get-LocalNameNodes -Document $document -LocalName 'UnitTestResult') {
        $outcome = Get-AttributeValue -Element $result -Name 'outcome'
        $testName = Get-AttributeValue -Element $result -Name 'testName'
        $testId = Get-AttributeValue -Element $result -Name 'testId'
        if ($outcome -notin @('Passed', 'Failed', 'NotExecuted')) {
            throw "Unsupported UnitTestResult outcome '$outcome' in $Path"
        }

        $definition = if ($definitionById.ContainsKey($testId)) { $definitionById[$testId] } else { $null }
        $rows.Add([pscustomobject]@{
            Outcome = $outcome
            TestName = $testName
            TestId = $testId
            CodeBase = if ($null -ne $definition) { [string]$definition.CodeBase } else { '' }
            ClassName = if ($null -ne $definition) { [string]$definition.ClassName } else { '' }
            MethodName = if ($null -ne $definition) { [string]$definition.MethodName } else { '' }
        })
    }

    if ($rows.Count -eq 0) {
        throw "TRX has no UnitTestResult rows: $Path"
    }

    $counters = $document.SelectSingleNode("//*[local-name()='Counters']")
    $counterNotExecuted = ''
    if ($null -ne $counters) {
        $counterNotExecuted = Get-AttributeValue -Element $counters -Name 'notExecuted'
    }

    return [pscustomobject]@{
        Rows = $rows.ToArray()
        CounterNotExecuted = $counterNotExecuted
    }
}

function New-CountObject {
    param(
        [int64]$Total = 0,
        [int64]$Passed = 0,
        [int64]$Failed = 0,
        [int64]$NotExecuted = 0,
        [string]$Provenance = 'NONE',
        [int64]$JournalOnlyTotal = 0,
        [int64]$JournalOnlyExecuted = 0
    )

    # The plain meaning: a number without an origin lies silently. A result line read from
    # a results file and a number that a log states about itself are different kinds of evidence, and
    # after they are added they can no longer be told apart if the source did not travel with the number. Therefore
    # the counter has an origin, a separate count of log lines and a separate count of log
    # lines DECLARED AS EXECUTED (passed plus failed) without a single raw confirmation.
    return [pscustomobject]@{
        Total = $Total
        Passed = $Passed
        Failed = $Failed
        NotExecuted = $NotExecuted
        Provenance = $Provenance
        JournalOnlyTotal = $JournalOnlyTotal
        JournalOnlyExecuted = $JournalOnlyExecuted
    }
}

function Merge-Provenance {
    param(
        [string]$Left,
        [string]$Right
    )

    # An empty side does not change the origin: there is nothing to add.
    if ($Right -eq 'NONE') { return $Left }
    if ($Left -eq 'NONE') { return $Right }

    # Identical sources remain themselves; different ones give an honest "mixed".
    if ($Left -eq $Right) { return $Left }
    return 'MIXED'
}

function Add-Counts {
    param(
        [object]$Left,
        [object]$Right
    )

    $Left.Total += [int64]$Right.Total
    $Left.Passed += [int64]$Right.Passed
    $Left.Failed += [int64]$Right.Failed
    $Left.NotExecuted += [int64]$Right.NotExecuted

    # The origin is carried over together with the numbers, otherwise the addition would erase it.
    $Left.JournalOnlyTotal += [int64]$Right.JournalOnlyTotal
    $Left.JournalOnlyExecuted += [int64]$Right.JournalOnlyExecuted
    $Left.Provenance = Merge-Provenance -Left $Left.Provenance -Right $Right.Provenance
}

function Count-TrxRows {
    param([object[]]$Rows)

    # These numbers are read from real lines of the results file, so the source is named TRX.
    $counts = New-CountObject -Provenance 'TRX'
    foreach ($row in $Rows) {
        $counts.Total++
        switch ($row.Outcome) {
            'Passed' { $counts.Passed++ }
            'Failed' { $counts.Failed++ }
            'NotExecuted' { $counts.NotExecuted++ }
        }
    }

    return $counts
}

function New-NotRunRow {
    param(
        [int64]$Quantity,
        [string]$BatchId,
        [string]$HumanName,
        [string]$Source,
        [string]$TestName,
        [string]$CodeBase,
        [string]$Reason
    )

    return [pscustomobject]@{
        Quantity = $Quantity
        BatchId = $BatchId
        HumanName = $HumanName
        Source = $Source
        TestName = $TestName
        CodeBase = $CodeBase
        Reason = $Reason
    }
}

function Summarize-TrxFile {
    param(
        [string]$Path,
        [string]$BatchId,
        [string]$HumanName,
        [string]$SourceLabel,
        [System.Collections.Generic.List[object]]$Warnings
    )

    $trx = Read-TrxRows -Path $Path
    $counts = Count-TrxRows -Rows $trx.Rows
    if ($trx.CounterNotExecuted -match '^[0-9]+$') {
        $counterValue = [int64]$trx.CounterNotExecuted
        if ($counterValue -ne 0 -and $counterValue -ne $counts.NotExecuted) {
            $Warnings.Add("TRX $SourceLabel сообщает Counters.notExecuted=$counterValue, но физические строки дают $($counts.NotExecuted).")
        }
        elseif ($counterValue -eq 0 -and $counts.NotExecuted -gt 0) {
            $Warnings.Add("TRX $SourceLabel имеет ноль в Counters.notExecuted, поэтому неисполненные проверки считались по строкам UnitTestResult.")
        }
    }

    $notRunRows = New-Object System.Collections.Generic.List[object]
    foreach ($row in $trx.Rows) {
        if ($row.Outcome -eq 'NotExecuted') {
            $notRunRows.Add((New-NotRunRow `
                -Quantity 1 `
                -BatchId $BatchId `
                -HumanName $HumanName `
                -Source $SourceLabel `
                -TestName $row.TestName `
                -CodeBase $row.CodeBase `
                -Reason 'TRX outcome NotExecuted; counted from UnitTestResult row, not from header'))
        }
    }

    return [pscustomobject]@{
        Counts = $counts
        NotRunRows = $notRunRows.ToArray()
    }
}

function Summarize-LeafJournal {
    param(
        [string]$LeafJournalPath,
        [string]$BatchDirectory,
        [string]$BatchId,
        [string]$HumanName,
        [System.Collections.Generic.List[object]]$Warnings
    )

    $latestByLeaf = [ordered]@{}
    foreach ($leaf in Read-TsvRows -Path $LeafJournalPath) {
        $latestByLeaf[(Get-TsvField -Row $leaf -Name 'leaf_id')] = $leaf
    }

    $counts = New-CountObject
    $notRunRows = New-Object System.Collections.Generic.List[object]
    foreach ($leafId in $latestByLeaf.Keys) {
        $leaf = $latestByLeaf[$leafId]
        $state = Get-TsvField -Row $leaf -Name 'state'
        $resultPath = Get-TsvField -Row $leaf -Name 'result_path'
        $leafDirectory = Join-Path $BatchDirectory $leafId
        if (-not [string]::IsNullOrWhiteSpace($resultPath)) {
            $trxPath = Resolve-ToolPath -Path $resultPath -PrimaryBase $leafDirectory -SecondaryBase $BatchDirectory
            if (Test-Path -LiteralPath $trxPath -PathType Leaf) {
                $leafSummary = Summarize-TrxFile `
                    -Path $trxPath `
                    -BatchId $BatchId `
                    -HumanName $HumanName `
                    -SourceLabel (Get-RepoRelativePath -Path $trxPath) `
                    -Warnings $Warnings
                Add-Counts -Left $counts -Right $leafSummary.Counts
                foreach ($notRun in $leafSummary.NotRunRows) {
                    $notRunRows.Add($notRun)
                }
                continue
            }
        }

        # THE BRANCH OF A LEAF WITHOUT A READABLE RESULTS FILE. The numbers are taken from the portion log, that is,
        # this is a statement of the run about itself, not a result line that was read. Therefore they travel with
        # the label JOURNAL_ONLY, and it is counted separately how many of them are declared as EXECUTED.
        $leafTotal = Convert-NonNegativeInt -Value (Get-TsvField -Row $leaf -Name 'total') -FieldName 'total' -Where "$LeafJournalPath/$leafId"
        $leafPassed = Convert-NonNegativeInt -Value (Get-TsvField -Row $leaf -Name 'passed') -FieldName 'passed' -Where "$LeafJournalPath/$leafId"
        $leafFailed = Convert-NonNegativeInt -Value (Get-TsvField -Row $leaf -Name 'failed') -FieldName 'failed' -Where "$LeafJournalPath/$leafId"
        $leafNotExecuted = Convert-NonNegativeInt -Value (Get-TsvField -Row $leaf -Name 'not_executed') -FieldName 'not_executed' -Where "$LeafJournalPath/$leafId"
        $journalCounts = New-CountObject `
            -Total $leafTotal `
            -Passed $leafPassed `
            -Failed $leafFailed `
            -NotExecuted $leafNotExecuted `
            -Provenance 'JOURNAL_ONLY' `
            -JournalOnlyTotal $leafTotal `
            -JournalOnlyExecuted ($leafPassed + $leafFailed)
        Add-Counts -Left $counts -Right $journalCounts

        # A declared pass or failure without raw confirmation is named aloud.
        if (($leafPassed + $leafFailed) -gt 0) {
            $Warnings.Add("NOT_PROVEN_RAW: порция $leafId батча $BatchId заявляет исполненными $($leafPassed + $leafFailed) проверок, но читаемого файла результатов у неё нет; числа взяты из журнала порции (JOURNAL_ONLY) и подтверждённой полнотой не являются.")
        }
        if ($journalCounts.NotExecuted -gt 0) {
            $notRunRows.Add((New-NotRunRow `
                -Quantity $journalCounts.NotExecuted `
                -BatchId $BatchId `
                -HumanName $HumanName `
                -Source (Get-RepoRelativePath -Path $LeafJournalPath) `
                -TestName "$leafId" `
                -CodeBase '' `
                -Reason "leaf state $state without readable TRX; counted as explicit not executed"))
        }
    }

    return [pscustomobject]@{
        Counts = $counts
        NotRunRows = $notRunRows.ToArray()
    }
}

function Summarize-RunRoot {
    param(
        [Parameter(Mandatory = $true)][string]$RunRootPath,
        [Parameter(Mandatory = $true)][string]$ManifestPath
    )

    $runRootFull = [System.IO.Path]::GetFullPath($RunRootPath)
    $manifestRows = @(Read-TsvRows -Path $ManifestPath -SkipCommentRows)
    $journalPath = Join-Path $runRootFull 'journal.tsv'
    $journalRows = @(Read-TsvRows -Path $journalPath)
    $latestByBatch = [ordered]@{}
    foreach ($row in $journalRows) {
        $latestByBatch[(Get-TsvField -Row $row -Name 'batch_id')] = $row
    }

    $warnings = New-Object System.Collections.Generic.List[object]
    $batchSummaries = New-Object System.Collections.Generic.List[object]
    $notRunRows = New-Object System.Collections.Generic.List[object]
    $totalCounts = New-CountObject
    $openCount = 0
    $invalidCount = 0
    $platformSkipCount = 0
    $emptyCount = 0
    $readableBatchCount = 0

    foreach ($manifest in $manifestRows) {
        $batchId = Get-TsvField -Row $manifest -Name 'batch_id'
        $humanName = Get-TsvField -Row $manifest -Name 'human_name'
        if ([string]::IsNullOrWhiteSpace($batchId)) {
            $properties = @($manifest.PSObject.Properties.Name) -join ','
            throw "Manifest row has empty batch_id at line $(Get-TsvField -Row $manifest -Name '_line_number'): $(Get-TsvField -Row $manifest -Name '_raw'). Properties: $properties"
        }

        if (-not $latestByBatch.Contains($batchId)) {
            $openCount++
            $batchSummaries.Add([pscustomobject]@{
                Order = Get-TsvField -Row $manifest -Name 'order'
                BatchId = $batchId
                HumanName = $humanName
                State = 'MISSING_JOURNAL_ROW'
                Counts = New-CountObject
                Source = ''
            })
            continue
        }

        $journal = $latestByBatch[$batchId]
        $state = Get-TsvField -Row $journal -Name 'state'
        $source = Get-TsvField -Row $journal -Name 'result_path'
        $batchDirectory = Join-Path $runRootFull ("batch-{0}-{1}" -f (Get-TsvField -Row $manifest -Name 'order'), $batchId)
        $counts = $null

        if ($state -eq 'EMPTY_VERIFIED') {
            $emptyCount++

            # A CONFIRMED EMPTY GROUP: THE NUMBERS REMAIN ZEROS, BUT THE STATEMENT OF THE LOG IS READ.
            #
            # Which trouble this closes. Formerly this branch built the counter with a call WITHOUT A SINGLE
            # argument, that is, it did not look at the log line at all. Therefore a line with
            # the state "confirmed empty" that declared three passed gave zero
            # unproved, entered the confirmed ones, printed no warning and returned
            # zero, silently. This is the same class as with the platform skip: a closed state
            # plus a statement about executed checks plus the absence of a raw file, passed off as
            # a confirmed result.
            #
            # Why the executed counters remain zeros. The state asserts EMPTINESS: there was nothing to run in this
            # group. The zeros here are the meaning of the state, not a consequence of laziness.
            #
            # WHY THE TOTAL COUNT IS NOT READ. The rejected option: read the total count in order to
            # return to this branch the protection by arithmetic mismatch. It is rejected: reading
            # the declared total count would drag the lie straight into the total, while catching the lie is the duty of the new
            # counter of those declared as executed, not of arithmetic. Therefore not a single log number
            # enters the total from here, and the source truthfully remains NONE: the total does not contain these
            # numbers.
            $emptyClaimedPassed = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'passed') -FieldName 'passed' -Where "$journalPath/$batchId"
            $emptyClaimedFailed = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'failed') -FieldName 'failed' -Where "$journalPath/$batchId"
            $counts = New-CountObject -JournalOnlyExecuted ($emptyClaimedPassed + $emptyClaimedFailed)

            # A damaged empty group is named aloud: it declares execution where
            # the state asserts emptiness.
            if (($emptyClaimedPassed + $emptyClaimedFailed) -gt 0) {
                $warnings.Add("NOT_PROVEN_RAW: батч $batchId помечен подтверждённо пустым, но журнал заявляет исполненными $($emptyClaimedPassed + $emptyClaimedFailed) проверок; сырого файла результатов у пустой группы нет, поэтому это заявление не подтверждено.")
            }
        }
        elseif ($state -eq 'SKIPPED_PLATFORM') {
            $platformSkipCount++

            # THE NUMBERS OF A PLATFORM SKIP ARE TAKEN FROM THE LOG, AND THIS MUST BE NAMED.
            #
            # A skip has no results file by design: nothing was run on this platform.
            # But the total count and the count of those not executed are still read from the log, that
            # is, they are a statement of the run about itself. Formerly the source remained NONE, the log count
            # was zero, and merging TRX with NONE returned TRX, so a run of proved packages and one
            # skip printed "Origin of the numbers: TRX" and "declared by the log: 0", although part
            # of the numbers in the total came from the log. No false green arose there, because
            # for a skip the number declared as executed is forced to zero; it was exactly the origin that lied.
            #
            # A separate source name for "skip by design" is deliberately NOT introduced: the fact is one and
            # the same: the numbers are taken from the log. The difference between "non-execution declared by design" and
            # "execution declared without confirmation" is carried by the separate count of those declared
            # as executed, and exactly that count controls both the gate and the conditional line about completeness.
            #
            # WHY THE COUNT OF THOSE DECLARED AS EXECUTED IS READ AND NOT HARD-CODED TO ZERO. Passed and failed
            # are set to zero below deliberately, and it was so before too: nothing was run on this
            # platform. But if the new count of those declared as executed were also HARD-CODED to zero, then a log
            # line with the state "skipped on the platform" that declares three passed would pass
            # the arithmetic check (passed is set to zero above) and get zero in the new counter,
            # that is, the new counter WOULD TELL AN UNTRUTH ABOUT IT, the package would enter those read and would not
            # increase the count of the unclosed ones. Therefore the count is read from the same log fields as in
            # the two other branches: for an honest skip line it is zero anyway, for a damaged one it becomes
            # non-zero and brings the package to the unclosed state by itself.
            $skipTotal = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'total') -FieldName 'total' -Where "$journalPath/$batchId"
            $skipNotExecuted = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'not_executed') -FieldName 'not_executed' -Where "$journalPath/$batchId"
            $skipClaimedPassed = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'passed') -FieldName 'passed' -Where "$journalPath/$batchId"
            $skipClaimedFailed = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'failed') -FieldName 'failed' -Where "$journalPath/$batchId"
            $counts = New-CountObject `
                -Total $skipTotal `
                -Passed 0 `
                -Failed 0 `
                -NotExecuted $skipNotExecuted `
                -Provenance 'JOURNAL_ONLY' `
                -JournalOnlyTotal $skipTotal `
                -JournalOnlyExecuted ($skipClaimedPassed + $skipClaimedFailed)

            # A damaged skip line is named aloud: it declares execution where
            # nothing was run on this platform.
            if (($skipClaimedPassed + $skipClaimedFailed) -gt 0) {
                $warnings.Add("NOT_PROVEN_RAW: батч $batchId помечен пропуском на этой платформе, но журнал заявляет исполненными $($skipClaimedPassed + $skipClaimedFailed) проверок; сырого файла результатов у пропуска нет, поэтому это заявление не подтверждено.")
            }
            if ($counts.NotExecuted -gt 0) {
                $notRunRows.Add((New-NotRunRow `
                    -Quantity $counts.NotExecuted `
                    -BatchId $batchId `
                    -HumanName $humanName `
                    -Source 'journal.tsv' `
                    -TestName $batchId `
                    -CodeBase (Get-TsvField -Row $manifest -Name 'dll') `
                    -Reason "batch skipped on this platform: $(Get-TsvField -Row $journal -Name 'platform_reason')"))
            }
        }
        elseif ($source -match 'leaf-journal\.tsv$') {
            $leafJournalPath = Resolve-ToolPath -Path $source -PrimaryBase $batchDirectory -SecondaryBase $runRootFull
            $leafSummary = Summarize-LeafJournal `
                -LeafJournalPath $leafJournalPath `
                -BatchDirectory $batchDirectory `
                -BatchId $batchId `
                -HumanName $humanName `
                -Warnings $warnings
            $counts = $leafSummary.Counts
            foreach ($notRun in $leafSummary.NotRunRows) {
                $notRunRows.Add($notRun)
            }
        }
        elseif (-not [string]::IsNullOrWhiteSpace($source)) {
            $trxPath = Resolve-ToolPath -Path $source -PrimaryBase $batchDirectory -SecondaryBase $runRootFull
            if (Test-Path -LiteralPath $trxPath -PathType Leaf) {
                $trxSummary = Summarize-TrxFile `
                    -Path $trxPath `
                    -BatchId $batchId `
                    -HumanName $humanName `
                    -SourceLabel (Get-RepoRelativePath -Path $trxPath) `
                    -Warnings $warnings
                $counts = $trxSummary.Counts
                foreach ($notRun in $trxSummary.NotRunRows) {
                    $notRunRows.Add($notRun)
                }
            }
            else {
                # THE "OTHERWISE" BRANCH THAT WAS MISSING HERE. The log declared a result path, but there is no file at
                # this path. Formerly the counter stayed empty and below it was silently filled with numbers
                # from the log, so a statement of the run about itself became indistinguishable from
                # a result that was read. Now the absence of the file is named aloud.
                $warnings.Add("NOT_PROVEN_RAW: батч $batchId объявил файл результатов $source, но файла по этому пути нет; числа взяты из журнала прогона (JOURNAL_ONLY) и подтверждённой полнотой не являются.")
            }
        }

        if ($null -eq $counts) {
            # NUMBERS FROM THE RUN LOG. This is a statement of the run about itself: not a single result line that was read
            # stands behind them, so they travel with the label JOURNAL_ONLY, and it is counted separately
            # how many of them are declared as EXECUTED: passed plus failed.
            $batchTotal = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'total') -FieldName 'total' -Where "$journalPath/$batchId"
            $batchPassed = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'passed') -FieldName 'passed' -Where "$journalPath/$batchId"
            $batchFailed = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'failed') -FieldName 'failed' -Where "$journalPath/$batchId"
            $batchNotExecuted = Convert-NonNegativeInt -Value (Get-TsvField -Row $journal -Name 'not_executed') -FieldName 'not_executed' -Where "$journalPath/$batchId"
            $counts = New-CountObject `
                -Total $batchTotal `
                -Passed $batchPassed `
                -Failed $batchFailed `
                -NotExecuted $batchNotExecuted `
                -Provenance 'JOURNAL_ONLY' `
                -JournalOnlyTotal $batchTotal `
                -JournalOnlyExecuted ($batchPassed + $batchFailed)
        }

        if ($counts.Total -ne ($counts.Passed + $counts.Failed + $counts.NotExecuted)) {
            throw "Arithmetic mismatch for batch $batchId"
        }

        # Declared execution without raw confirmation: the package is not closed, whatever the log called it.
        #
        # Why exactly "passed plus failed" and not any log number. A platform skip and
        # a confirmed empty group legitimately have no results file: they declare ZERO
        # executed checks, and their honesty does not suffer from this. The lie appears where
        # the log declares EXECUTED checks without presenting a single line that was read.
        $journalOnlyExecutedWithoutRaw = [int64]$counts.JournalOnlyExecuted

        if ($state -notmatch '^COMPLETED_' -and $state -ne 'EMPTY_VERIFIED' -and $state -ne 'SKIPPED_PLATFORM') {
            $openCount++
        }
        elseif ($journalOnlyExecutedWithoutRaw -gt 0) {
            # The state looks closed but there is no raw evidence: the package stays unclosed,
            # and the existing non-zero exit by the number of unclosed packages will fire by itself.
            $openCount++
        }

        if ($state -in @('INVALID_RESULT', 'INVALID_TOO_FEW_ROWS', 'RETRY_REQUIRED_TIMEOUT', 'SPLIT_REQUIRED') -or $state -match '^TIMED_OUT') {
            $invalidCount++
        }

        # Only a package whose executed checks are confirmed by a raw file counts as read.
        #
        # Formerly this counter grew from the log state alone, without asking whether a results
        # file exists. Therefore a package with the state "completed" and a missing file entered
        # the number of those read, and a person read from this line "the run is proved".
        if (($state -match '^COMPLETED_' -or $state -eq 'EMPTY_VERIFIED' -or $state -eq 'SKIPPED_PLATFORM') `
            -and $journalOnlyExecutedWithoutRaw -eq 0) {
            $readableBatchCount++
        }

        Add-Counts -Left $totalCounts -Right $counts
        $batchSummaries.Add([pscustomobject]@{
            Order = Get-TsvField -Row $manifest -Name 'order'
            BatchId = $batchId
            HumanName = $humanName
            State = $state
            Counts = $counts
            Source = $source
        })
    }

    if ($openCount -gt 0 -and -not $AllowIncomplete) {
        $warnings.Add("Есть незакрытые батчи: $openCount. Для чтения неполного каталога используйте -AllowIncomplete.")
    }

    # UNPROVED COMPLETENESS IS NAMED REGARDLESS OF THE FLAG FOR READING AN INCOMPLETE DIRECTORY.
    #
    # Why this warning stands apart from the warning about unclosed batches. The flag
    # -AllowIncomplete means "the directory is honestly unfinished, I read it as it is"; it never
    # meant "accept the numbers without evidence". These are two different troubles, and the second must not be muted
    # by the first: otherwise, in the documented launch, where the flag is printed right in the command, a package
    # that declared a pass without a single line that was read would go through silently.
    if ([int64]$totalCounts.JournalOnlyExecuted -gt 0) {
        $warnings.Add("NOT_PROVEN_RAW: итог содержит $($totalCounts.JournalOnlyExecuted) проверок, заявленных исполненными без сырого файла результатов. Это не подтверждённая полнота, и флаг -AllowIncomplete этого не меняет.")
    }

    return [pscustomobject]@{
        RunRoot = $runRootFull
        ManifestPath = [System.IO.Path]::GetFullPath($ManifestPath)
        ManifestBatchCount = $manifestRows.Count
        JournalRawRows = $journalRows.Count
        ReadableBatchCount = $readableBatchCount
        OpenCount = $openCount
        InvalidCount = $invalidCount
        PlatformSkipCount = $platformSkipCount
        EmptyCount = $emptyCount
        Counts = $totalCounts
        BatchSummaries = $batchSummaries.ToArray()
        NotRunRows = $notRunRows.ToArray()
        Warnings = $warnings.ToArray()
    }
}

function Format-MarkdownTableCell {
    param([string]$Value)
    return (($Value -replace '\|', '\|') -replace "`r?`n", ' ').Trim()
}

function Render-SummaryMarkdown {
    param([object]$Summary)

    $arithmeticOk = $Summary.Counts.Total -eq ($Summary.Counts.Passed + $Summary.Counts.Failed + $Summary.Counts.NotExecuted)
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('# Сводка результатов пакетного тестирования')
    $lines.Add('')
    $lines.Add("Папка результата: ``$($Summary.RunRoot)``")
    $lines.Add('')
    $lines.Add('Смысл: этот файл читает уже созданные результаты батчей и даёт один честный итог. Он не запускает тесты, не превращает красный результат в зелёный и считает неисполненные проверки по строкам `UnitTestResult`, а не по ошибочной шапке TRX.')
    $lines.Add('')
    $lines.Add('## Итог')
    $lines.Add('')
    $lines.Add("- Батчей в реестре: $($Summary.ManifestBatchCount)")
    $lines.Add("- Сырых строк журнала: $($Summary.JournalRawRows)")
    # The counter is renamed to follow its meaning: it requires not only a readable state
    # of the log but also that the checks declared as executed are confirmed by a raw file.
    $lines.Add("- Батчей с прочитанным и подтверждённым результатом: $($Summary.ReadableBatchCount)")
    $lines.Add("- Незакрытых или требующих отдельного статуса: $($Summary.OpenCount)")
    $lines.Add("- Недействительных или оборванных батчей: $($Summary.InvalidCount)")
    $lines.Add("- Платформенных пропусков: $($Summary.PlatformSkipCount)")
    $lines.Add("- Подтверждённо пустых остаточных групп: $($Summary.EmptyCount)")
    $lines.Add("- Всего строк результата: $($Summary.Counts.Total)")
    $lines.Add("- Прошло: $($Summary.Counts.Passed)")
    $lines.Add("- Упало: $($Summary.Counts.Failed)")
    $lines.Add("- Не исполнялось: $($Summary.Counts.NotExecuted)")
    # The origin of the numbers stands next to the numbers themselves: without it a number lies silently.
    # The legend names ALL four values, including "none".
    #
    # Why the fourth value must be explained. Formerly NONE was reachable only on a run
    # without any numbers at all, and a person almost never saw it. Now it is an ordinary outcome of the case that
    # the edit deliberately catches: for a damaged confirmed empty group, the declared total count is
    # deliberately not imported into the total, so there really is not a single number in the total, while
    # the statement about executed checks is named in a separate line below. Without the explanation
    # a person would see a value that is not in the legend.
    $lines.Add("- Происхождение чисел: $($Summary.Counts.Provenance) (TRX — прочитано из файлов результатов; JOURNAL_ONLY — заявлено журналом о себе; MIXED — и то и другое; NONE — в итоге нет ни одного числа)")
    $lines.Add("- Из них заявлено журналом без сырого файла результатов: $($Summary.Counts.JournalOnlyTotal)")
    # This line does NOT say "of them": a statement about executed checks also occurs where
    # not a single log number entered the total. So it is with a confirmed empty group: its declared
    # total count is deliberately not imported into the total, but the statement about executed checks must still
    # be named. The prefix "of them" would read in this case as a subset of zero.
    $lines.Add("- Заявлено ИСПОЛНЕННЫМИ без сырого подтверждения (NOT_PROVEN_RAW): $($Summary.Counts.JournalOnlyExecuted)")
    if ([int64]$Summary.Counts.JournalOnlyExecuted -gt 0) {
        $lines.Add("- Подтверждённой полнотой этот итог НЕ является: заявленные исполненными проверки без сырого файла результатов не доказаны (JOURNAL_ONLY / NOT_PROVEN_RAW).")
    }
    $lines.Add("- Арифметика `всего = прошло + упало + не исполнялось`: $arithmeticOk")
    $lines.Add('')
    $lines.Add('## Предупреждения')
    $lines.Add('')
    if ($Summary.Warnings.Count -eq 0) {
        $lines.Add('- Нет.')
    }
    else {
        foreach ($warning in $Summary.Warnings) {
            $lines.Add("- $warning")
        }
    }
    $lines.Add('')
    $lines.Add('## Батчи')
    $lines.Add('')
    $lines.Add('| Порядок | Батч | Человеческое название | Состояние | Всего | Прошло | Упало | Не исполнялось | Происхождение | Не доказано сырым | Источник |')
    $lines.Add('|---|---|---|---|---:|---:|---:|---:|---|---:|---|')
    foreach ($batch in $Summary.BatchSummaries) {
        $lines.Add(('| {0} | {1} | {2} | {3} | {4} | {5} | {6} | {7} | {8} | {9} | {10} |' -f `
            (Format-MarkdownTableCell $batch.Order), `
            (Format-MarkdownTableCell $batch.BatchId), `
            (Format-MarkdownTableCell $batch.HumanName), `
            (Format-MarkdownTableCell $batch.State), `
            $batch.Counts.Total, `
            $batch.Counts.Passed, `
            $batch.Counts.Failed, `
            $batch.Counts.NotExecuted, `
            (Format-MarkdownTableCell $batch.Counts.Provenance), `
            $batch.Counts.JournalOnlyExecuted, `
            (Format-MarkdownTableCell $batch.Source)))
    }
    $lines.Add('')

    return ($lines -join "`n") + "`n"
}

function Render-NotRunMarkdown {
    param([object]$Summary)

    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('# Неисполненные проверки пакетного прогона')
    $lines.Add('')
    $lines.Add("Папка результата: ``$($Summary.RunRoot)``")
    $lines.Add('')
    $lines.Add('Смысл: здесь перечислено, что не было исполнено. Строки из TRX считаются по физическим `UnitTestResult`; таймауты и платформенные пропуски записываются отдельными строками с количеством, чтобы не притворяться зелёным прогоном.')
    $lines.Add('')
    $lines.Add('| Количество | Батч | Человеческое название | Тест или порция | Сборка | Источник | Причина |')
    $lines.Add('|---:|---|---|---|---|---|---|')
    if ($Summary.NotRunRows.Count -eq 0) {
        $lines.Add('| 0 | — | — | — | — | — | Неисполненных проверок не найдено |')
    }
    else {
        foreach ($row in $Summary.NotRunRows) {
            $lines.Add(('| {0} | {1} | {2} | {3} | {4} | {5} | {6} |' -f `
                $row.Quantity, `
                (Format-MarkdownTableCell $row.BatchId), `
                (Format-MarkdownTableCell $row.HumanName), `
                (Format-MarkdownTableCell $row.TestName), `
                (Format-MarkdownTableCell $row.CodeBase), `
                (Format-MarkdownTableCell $row.Source), `
                (Format-MarkdownTableCell $row.Reason)))
        }
    }
    $lines.Add('')

    return ($lines -join "`n") + "`n"
}

function New-SyntheticTrx {
    param(
        [string]$Path,
        [object[]]$Rows,
        [int]$HeaderNotExecuted
    )

    $total = $Rows.Count
    $passed = @($Rows | Where-Object Outcome -eq 'Passed').Count
    $failed = @($Rows | Where-Object Outcome -eq 'Failed').Count
    $notExecuted = @($Rows | Where-Object Outcome -eq 'NotExecuted').Count
    $executed = $passed + $failed
    $builder = [System.Text.StringBuilder]::new()
    [void]$builder.AppendLine('<?xml version="1.0" encoding="utf-8"?>')
    [void]$builder.AppendLine('<TestRun>')
    [void]$builder.AppendLine('  <TestDefinitions>')
    foreach ($row in $Rows) {
        [void]$builder.AppendLine(("    <UnitTest name=""{0}"" id=""{1}"" storage=""{2}""><TestMethod codeBase=""{2}"" className=""{3}"" name=""{4}"" /></UnitTest>" -f `
            [System.Security.SecurityElement]::Escape($row.Name), `
            [System.Security.SecurityElement]::Escape($row.Id), `
            [System.Security.SecurityElement]::Escape($row.CodeBase), `
            [System.Security.SecurityElement]::Escape($row.ClassName), `
            [System.Security.SecurityElement]::Escape($row.MethodName)))
    }
    [void]$builder.AppendLine('  </TestDefinitions>')
    [void]$builder.AppendLine('  <Results>')
    foreach ($row in $Rows) {
        [void]$builder.AppendLine(("    <UnitTestResult testId=""{0}"" testName=""{1}"" outcome=""{2}"" />" -f `
            [System.Security.SecurityElement]::Escape($row.Id), `
            [System.Security.SecurityElement]::Escape($row.Name), `
            [System.Security.SecurityElement]::Escape($row.Outcome)))
    }
    [void]$builder.AppendLine('  </Results>')
    [void]$builder.AppendLine(("  <ResultSummary><Counters total=""{0}"" executed=""{1}"" passed=""{2}"" failed=""{3}"" notExecuted=""{4}"" error=""0"" timeout=""0"" aborted=""0"" inconclusive=""0"" passedButRunAborted=""0"" notRunnable=""0"" disconnected=""0"" warning=""0"" completed=""0"" inProgress=""0"" pending=""0"" /></ResultSummary>" -f `
        $total, $executed, $passed, $failed, $HeaderNotExecuted))
    [void]$builder.AppendLine('</TestRun>')
    Write-AtomicText -Path $Path -Text $builder.ToString()

    return [pscustomobject]@{
        Total = $total
        Passed = $passed
        Failed = $failed
        NotExecuted = $notExecuted
    }
}

function Invoke-SelfCheck {
    $stamp = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ', [Globalization.CultureInfo]::InvariantCulture)
    $selfRoot = Join-Path $RepoRoot (Join-Path 'TestResults' "summarizer-self-check-$stamp")
    try {
        [System.IO.Directory]::CreateDirectory($selfRoot) | Out-Null
        $manifest = Join-Path $selfRoot 'batches.tsv'
        Write-AtomicText -Path $manifest -Text ("# order`tbatch_id`thuman_name`tdll`tfilter`tmin_rows`tsplit_on_repeat_timeout`tplatform`tplatform_reason`n" +
            "01`talpha`tПервая синтетическая группа`tA.dll`tFullyQualifiedName~Example.Alpha`t1`tfalse`tany`tself-check`n" +
            "02`tbeta`tВторая синтетическая группа`tB.dll`tFullyQualifiedName~Example.Beta`t1`tfalse`tany`tself-check`n" +
            "03`tleaf-timeout`tСинтетическая маленькая порция с таймаутом`tC.dll`tFullyQualifiedName~Example.Leaf`t2`ttrue`tany`tself-check`n")

        $alphaDir = Join-Path $selfRoot 'batch-01-alpha'
        $betaDir = Join-Path $selfRoot 'batch-02-beta'
        $leafDir = Join-Path $selfRoot 'batch-03-leaf-timeout'
        [System.IO.Directory]::CreateDirectory($alphaDir) | Out-Null
        [System.IO.Directory]::CreateDirectory($betaDir) | Out-Null
        [System.IO.Directory]::CreateDirectory($leafDir) | Out-Null

        $alphaTrx = Join-Path $alphaDir 'result.trx'
        New-SyntheticTrx -Path $alphaTrx -HeaderNotExecuted 0 -Rows @(
            [pscustomobject]@{ Id = 'test-a-shared'; Name = 'Example.Shared.Name'; Outcome = 'Passed'; CodeBase = 'A.dll'; ClassName = 'Example.Shared'; MethodName = 'Name' },
            [pscustomobject]@{ Id = 'test-a-windows'; Name = 'Example.Windows.Only'; Outcome = 'NotExecuted'; CodeBase = 'A.dll'; ClassName = 'Example.Windows'; MethodName = 'Only' }
        ) | Out-Null

        $betaTrx = Join-Path $betaDir 'result.trx'
        New-SyntheticTrx -Path $betaTrx -HeaderNotExecuted 0 -Rows @(
            [pscustomobject]@{ Id = 'test-b-shared'; Name = 'Example.Shared.Name'; Outcome = 'Passed'; CodeBase = 'B.dll'; ClassName = 'Example.Shared'; MethodName = 'Name' }
        ) | Out-Null

        $leafJournal = Join-Path $leafDir 'leaf-journal.tsv'
        Write-AtomicText -Path $leafJournal -Text ("leaf_id`tbatch_id`tstarted_utc`tfinished_utc`tseconds`tstate`texit_code`ttotal`tpassed`tfailed`tnot_executed`tresult_path`tmethod_count`testimated_rows`tfilter`n" +
            "leaf-001`tleaf-timeout`t2026-09-01T00:00:00Z`t2026-09-01T00:00:10Z`t10`tLEAF_TIMED_OUT`t124`t2`t0`t0`t2`t`t2`t2`tFullyQualifiedName=Example.Leaf.Hangs`n")

        Write-AtomicText -Path (Join-Path $selfRoot 'journal.tsv') -Text ("order`tbatch_id`thuman_name`tstarted_utc`tfinished_utc`tseconds`tstate`texit_code`ttotal`tpassed`tfailed`tnot_executed`tresult_path`tplatform`tplatform_reason`tsplit_on_repeat_timeout`n" +
            "01`talpha`tПервая синтетическая группа`t2026-09-01T00:00:00Z`t2026-09-01T00:00:01Z`t1`tCOMPLETED_GREEN`t0`t2`t1`t0`t1`t$alphaTrx`tany`tself-check`tfalse`n" +
            "02`tbeta`tВторая синтетическая группа`t2026-09-01T00:00:02Z`t2026-09-01T00:00:03Z`t1`tCOMPLETED_GREEN`t0`t1`t1`t0`t0`t$betaTrx`tany`tself-check`tfalse`n" +
            "03`tleaf-timeout`tСинтетическая маленькая порция с таймаутом`t2026-09-01T00:00:04Z`t2026-09-01T00:00:14Z`t10`tLEAF_INCOMPLETE`tleaf-pack`t2`t0`t0`t2`t$leafJournal`tany`tself-check`ttrue`n")

        $summary = Summarize-RunRoot -RunRootPath $selfRoot -ManifestPath $manifest
        if ($summary.Counts.Total -ne 5 -or $summary.Counts.Passed -ne 2 -or $summary.Counts.Failed -ne 0 -or $summary.Counts.NotExecuted -ne 3) {
            throw "Self-check failed totals: total=$($summary.Counts.Total) passed=$($summary.Counts.Passed) failed=$($summary.Counts.Failed) notExecuted=$($summary.Counts.NotExecuted)"
        }

        $notRunQuantity = 0
        foreach ($row in $summary.NotRunRows) {
            $notRunQuantity += [int64]$row.Quantity
        }

        if ($notRunQuantity -ne 3) {
            throw "Self-check failed not-run quantity: $notRunQuantity"
        }

        if (-not (@($summary.Warnings) -join "`n").Contains('Counters.notExecuted')) {
            throw 'Self-check failed: header-notExecuted trap was not reported.'
        }

        $summaryText = Render-SummaryMarkdown -Summary $summary
        $notRunText = Render-NotRunMarkdown -Summary $summary
        if (-not $summaryText.Contains('- Всего строк результата: 5') -or -not $notRunText.Contains('Example.Windows.Only') -or -not $notRunText.Contains('leaf-001')) {
            throw 'Self-check failed: rendered reports do not contain required human evidence.'
        }

        Write-Output 'Самопроверка сводчика прошла: посчитано 5 строк результата, 2 прошли, 0 упали, 3 не исполнялись; одинаковые имена из разных сборок не склеены; неисполненный тест найден по строкам TRX несмотря на ноль в шапке; timeout маленькой порции попал в отчёт.'
    }
    finally {
        if (Test-Path -LiteralPath $selfRoot -PathType Container) {
            Remove-Item -LiteralPath $selfRoot -Recurse -Force
        }
    }
}

if ($SelfCheck) {
    Invoke-SelfCheck
    exit 0
}

if ([string]::IsNullOrWhiteSpace($RunRoot)) {
    throw 'RunRoot is required unless -SelfCheck is used.'
}

$resolvedRunRoot = [System.IO.Path]::GetFullPath($RunRoot)
$resolvedSummaryPath = if ([string]::IsNullOrWhiteSpace($SummaryPath)) { Join-Path $resolvedRunRoot 'summary.md' } else { [System.IO.Path]::GetFullPath($SummaryPath) }
$resolvedNotRunPath = if ([string]::IsNullOrWhiteSpace($NotRunReportPath)) { Join-Path $resolvedRunRoot 'notrun-report.md' } else { [System.IO.Path]::GetFullPath($NotRunReportPath) }

$result = Summarize-RunRoot -RunRootPath $resolvedRunRoot -ManifestPath $BatchesFile
Write-AtomicText -Path $resolvedSummaryPath -Text (Render-SummaryMarkdown -Summary $result)
Write-AtomicText -Path $resolvedNotRunPath -Text (Render-NotRunMarkdown -Summary $result)

Write-Output "summary=$resolvedSummaryPath"
Write-Output "notrun_report=$resolvedNotRunPath"
Write-Output "total=$($result.Counts.Total) passed=$($result.Counts.Passed) failed=$($result.Counts.Failed) notExecuted=$($result.Counts.NotExecuted) open=$($result.OpenCount)"

# The origin of the numbers is visible in the external output too, not only in the recorded summary.
Write-Output "provenance=$($result.Counts.Provenance) journalOnly=$($result.Counts.JournalOnlyTotal) notProvenRaw=$($result.Counts.JournalOnlyExecuted)"

# UNPROVED COMPLETENESS HAS ITS OWN RETURN CODE, AND THE FLAG DOES NOT REMOVE IT.
#
# Why a separate code and not the former exit by unclosed batches. The former exit stands under
# the condition "the flag for reading an incomplete directory is not set", while both guides print this flag
# right in the sample launch command. So in the documented launch a package that declared
# completion and a pass without a single result line that was read would give zero, that is,
# a native success made of log numbers, which the test execution contract forbids.
#
# Why not a second value of the same flag. This would add surface and a new way to make a mistake,
# and it would require explaining to the user a difference that need not be created. The flag
# keeps one meaning: "the directory is honestly unfinished". Unproved completeness is another trouble, and it
# now has its own exit 66, different from exit 65 for unclosed batches.
if ([int64]$result.Counts.JournalOnlyExecuted -gt 0) {
    exit 66
}

if ($result.OpenCount -gt 0 -and -not $AllowIncomplete) {
    exit 65
}
