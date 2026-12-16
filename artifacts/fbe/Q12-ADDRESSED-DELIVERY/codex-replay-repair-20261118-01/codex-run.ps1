param([Parameter(Mandatory=$true)][ValidateSet('red-build','red-discovery','red-test','green-build','green-discovery','green-test')][string]$Stage)
$ErrorActionPreference = 'Stop'
$evidence = $PSScriptRoot
$methods = @('CompletedDeliveryDoesNotTrainAgain','FailedApplicationLeavesLessonApplicableWithoutDedupMark','PublicationOfAnotherOwnerIsRefused','TransientOwnerRecheckFailureDoesNotTrainAgain','LegacyReceiptWithoutMaterialBindingRefusesReplay')
if ($Stage.StartsWith('red-')) { $methods = @('TransientOwnerRecheckFailureDoesNotTrainAgain') }
$filter = ($methods | ForEach-Object { 'FullyQualifiedName=LlmFromScratch.Tests.ExperimentFixes.KnnAddressedCorrectionTests.' + $_ }) -join '|'
if ($Stage.EndsWith('-build')) {
    $arguments = @('build','Tests/LlmFromScratch.Tests.csproj','-c','Release','-p:UseSharedCompilation=false','-m:1','-nr:false','-v:normal')
    if ($Stage -eq 'red-build') { $arguments += '--no-incremental' }
} elseif ($Stage.EndsWith('-discovery')) {
    $arguments = @('test','Tests/LlmFromScratch.Tests.csproj','-c','Release','--no-build','--list-tests','--filter',$filter)
} else {
    $arguments = @('test','Tests/LlmFromScratch.Tests.csproj','-c','Release','--no-build','--filter',$filter,'--results-directory',(Join-Path $evidence $Stage),'--logger',('trx;LogFileName=' + $Stage + '.trx'),'--logger','console;verbosity=detailed')
    $env:XIIGEN_ADDRESSED_CORRECTION_EVIDENCE_ROOT = Join-Path $evidence $Stage
}
$receipt = Join-Path $evidence ($Stage + '-receipt.json')
$stdout = Join-Path $evidence ($Stage + '-stdout.log')
$stderr = Join-Path $evidence ($Stage + '-stderr.log')
if ((Test-Path -LiteralPath $receipt) -or (Test-Path -LiteralPath $stdout) -or (Test-Path -LiteralPath $stderr)) { throw "Evidence already exists for $Stage" }
$started = [DateTime]::UtcNow.ToString('o')
& dotnet @arguments 1> $stdout 2> $stderr
$code = $LASTEXITCODE
$ended = [DateTime]::UtcNow.ToString('o')
[pscustomobject]@{stage=$Stage;executable='dotnet';arguments=$arguments;cwd=(Get-Location).Path;startUtc=$started;endUtc=$ended;exitCode=$code;stdout=$stdout;stderr=$stderr;evidenceRoot=$env:XIIGEN_ADDRESSED_CORRECTION_EVIDENCE_ROOT} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $receipt -Encoding utf8NoBOM
Get-Content -LiteralPath $receipt
Get-Content -LiteralPath $stdout -Tail 35
Get-Content -LiteralPath $stderr
exit $code
