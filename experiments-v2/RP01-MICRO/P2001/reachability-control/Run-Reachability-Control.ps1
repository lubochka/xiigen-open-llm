# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
# See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

# The pre-training reachability check for the experiment about protecting edges
# (section 6 of the address plan for correcting the transfers of 29 October, file 95),
# launched under the corrected contract of binding a run
# (work R3 of repair plan 98, finding A29-03 of audit 97).
# A direct call of the runtime from the shell is forbidden by the policy, so the launch
# goes through a script file, and all the output is saved next to the attempt.
#
# What changed against the former version of this script. Formerly the script itself
# listed seven sources, itself called a launch by the project name and wrote the description
# of the binding into the hard-wired directory attempt-0001 by an ordinary overwrite. Therefore
# a repeated run silently took the place of the former one, and the recorded command did not
# match the executed one. Now the composition of the build is taken from the actual setting
# of the build system, the attempt is reserved before the build and is not overwritten, and
# exactly the checked entry point is launched.
#
# The directory results/attempt-0001 stays historical and is not overwritten by this
# script: it has two versions in the version control system, and it has no pre-launch
# signature made after the event. A new run gets a new attempt directory.

$ErrorActionPreference = 'Stop'

# The folder of this script and the directory of the experiment itself.
$runnerDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $runnerDirectory 'Experiment.csproj'
$experimentHost = Split-Path -Parent $runnerDirectory
$parentAttempt = Join-Path $experimentHost 'results/attempt-0001'

# The common binding helper: resolving the base, the reservation, the inputs, the closure of the build,
# the entry point, the repeated comparison and the only launch belong to it.
. (Join-Path $runnerDirectory '../../../_runners/run-binding/New-RunBinding.ps1')

# The name of a new attempt is set from outside; the historical attempt-0001 is not touched.
$label = if ($env:XIIGEN_RUN_LABEL) { $env:XIIGEN_RUN_LABEL } else { 'attempt-0002' }
$attemptRoot = Join-Path $runnerDirectory "results/$label"
$stdoutPath = Join-Path $attemptRoot 'run.stdout.log'
$stderrPath = Join-Path $attemptRoot 'run.stderr.log'
$exitPath = Join-Path $attemptRoot 'run.exit.txt'

# The mandatory inputs: without the saved state and the vocabulary the run is meaningless.
# The absence of any of them is a refusal before the build and not a line in the description.
# The readings of the former run are mandatory too: the entry really reads them
# to build the data: the trained vectors, the designations of the nodes and
# the pinned rows of the panel are taken from them. Formerly they stood among the optional ones, and their
# disappearance or substitution passed by the signature.
$requiredData = @(
    (Join-Path $parentAttempt 'A-trained/state.json'),
    (Join-Path $parentAttempt 'A-trained/tokenizer.json'),
    (Join-Path $parentAttempt 'metrics.json')
)
# This run has no optional inputs.
$optionalData = @()

# The root of the outputs, the designation of the attempt and the path of the binding inventory are passed into
# the entry explicitly: the launcher, the scientific outputs and the final record must refer
# to one and the same root of the run. Formerly the launcher reserved attempt-0002,
# while the entry wrote its outputs into the hard-wired attempt-0001.
$bindingManifest = Join-Path $attemptRoot 'run-binding.state.json'
$launchArguments = @(
    '--output-root', $attemptRoot,
    '--attempt-id', $label,
    '--binding-manifest', $bindingManifest
)

Write-Host "Проект:          $project"
Write-Host "Каталог попытки: $attemptRoot"
Write-Host "Корень выходов:  $attemptRoot (передаётся входу аргументом)"

# Steps 1-5 of the contract. The list of sources is no longer written here by hand:
# the linked files and the project references are taken from the build settings.
$binding = New-RunBinding `
    -ProjectPath $project `
    -AttemptRoot $attemptRoot `
    -RequiredDataPaths $requiredData `
    -OptionalDataPaths $optionalData `
    -PlannedBudget @{ train = 0; forward = 0; backward = 0; optimizer_updates = 0; note = 'доучебная проверка достижимости: обучения нет' } `
    -LaunchArguments $launchArguments `
    -WorkLabel 'P20 доучебная проверка достижимости'

Write-Host "Номер прогона:      $($binding.run_id)"
Write-Host "Отпечаток описания: $($binding.manifest_digest)"

# Steps 6-7 of the contract: a repeated comparison of the sources, the project, the data and the entry point,
# then the only launch of the checked bytes without a repeated build.
$result = Invoke-BoundRun `
    -Binding $binding `
    -LaunchArguments $launchArguments `
    -StdoutPath $stdoutPath `
    -StderrPath $stderrPath

# The return code is saved as separate evidence next to the final record.
[System.IO.File]::WriteAllText($exitPath, "$($result.exit_code)`n", (New-Object System.Text.UTF8Encoding($false)))

Get-Content -LiteralPath $stdoutPath -Tail 40 | ForEach-Object { Write-Host $_ }
Write-Host "обычный вывод:   $stdoutPath"
Write-Host "вывод ошибок:    $stderrPath"
Write-Host "код возврата:    $exitPath"
Write-Host "конечная запись: $($result.terminal_path)"
Write-Host "код возврата прогона: $($result.exit_code)"

exit $result.exit_code
