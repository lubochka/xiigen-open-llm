# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
# See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

# An addressed run of the checks of THE BACKWARD PASS of the probe neural network
# (35.ExperimentsV2/Core/ProbeNeuralNetwork.cs), the work "correct the whole
# backward pass of the probe network", section C04 of the address plan of corrections
# (number 105 in the folder docs/plans/replanning-possible-diffs/
# fixes-based-on-experiments).
# A direct call of "dotnet test" from the shell is forbidden by the policy of the environment, so
# the run goes through this file with the output, the error stream and the return code captured.
# There is almost no training here: the acceptance makes exactly one training step on
# a pinned network of three tokens and two hidden neurons, everything else is
# computing losses without updating the weights. The former 2400 updates of the old
# experiment are not repeated.

# The name of the log: every run writes into a separate file, so that the red run before
# the edit and the green one after it are kept side by side as evidence.
# The name of the receipt: for the same reason the red and the green receipts do not overwrite
# each other; the name is passed to the checks through an environment variable.
param(
    [string]$LogName = 'Run-ProbeNeuralNetworkGradientTests-attempt-01.log',
    [string]$ReceiptName = 'gradient-receipt.json'
)

# Stop the script on an unexpected error and do not continue with half of a run.
$ErrorActionPreference = 'Stop'

# Find the folder in which this script lies, so that the log always lands next to it.
$runnerDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
# The root of the repository is three levels above the folder of this run.
$repositoryRoot = Resolve-Path -LiteralPath (Join-Path $runnerDirectory '..\..\..')
# Point to the only check project to which the new class belongs.
$testProject = Join-Path $repositoryRoot 'Tests\LlmFromScratch.Tests.csproj'
# The whole output of the run is saved into this log.
$logPath = Join-Path $runnerDirectory $LogName

# The acceptance gates of this work: the only new owner of the checks of the backward
# pass of the probe network. The selection is deliberately narrow: a cold build of the whole solution
# takes about forty minutes, and this work does not require a wide run.
$filter = 'FullyQualifiedName~ProbeNeuralNetworkGradientTests'

# The name of the receipt is passed to the checks: they put it into this same evidence folder.
$env:C04_PROBENN_RECEIPT_NAME = $ReceiptName

# Show the operator which project, which selection and which receipt will now go to work.
Write-Host "Project: $testProject"
Write-Host "Filter:  $filter"
Write-Host "Receipt: $ReceiptName"

# Launch the checks and save the whole output, including the error stream, for the log.
$output = & dotnet test $testProject --filter $filter --nologo --verbosity normal 2>&1
# Take the exit code at once, before any other command.
$exitCode = $LASTEXITCODE

# Write the log in UTF-8 without a byte order mark, as the text rules of the repository require.
$text = ($output | Out-String)
# Append the exit code right into the log: otherwise the proof "zero" is visible only in the console.
$text = $text + [Environment]::NewLine + "dotnet test exit code: $exitCode" + [Environment]::NewLine
# The line feed is brought to a single one: the text rules of the repository require LF.
$text = $text.Replace("`r`n", "`n")
# The trailing spaces of the builder's output are trimmed: the text rules of the repository forbid them.
# Only spaces at line ends are trimmed, not a single visible character of the output changes.
$text = (($text -split "`n") | ForEach-Object { $_.TrimEnd(" ", "`t") }) -join "`n"
[System.IO.File]::WriteAllText($logPath, $text, (New-Object System.Text.UTF8Encoding($false)))

# Show the tail of the run, so that the verdict is visible without opening the log.
$output | Select-Object -Last 60 | ForEach-Object { Write-Host $_ }
# Report where the full log is written.
Write-Host "Log written to: $logPath"
# Report the verdict of the run itself.
Write-Host "dotnet test exit code: $exitCode"

# Return the exit code of the run so that the calling side can rely on it.
exit $exitCode
