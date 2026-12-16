# Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
# Licensed under GNU Affero General Public License v3.0.
# SPDX-License-Identifier: AGPL-3.0-only
#
# The launcher of experiment P24-PRIMARY-01, subcase P24.1.
#
# The order is strictly one and sequential:
#   1) an exclusive claim on the experiment owner: a repeated launch is forbidden;
#   2) a check of an already existing acceptance document: do not reissue
#      a paid attempt;
#   3) a file-by-file comparison of the product sources used with the design
#      snapshot named by the passport, BEFORE the first model call;
#   4) a build of only this owner in Release mode;
#   5) one run of the built assembly with its exit code returned.
#
# Writing to Git, the product tests and the common CI are not performed here.

$ErrorActionPreference = 'Stop'

$host_root   = 'C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/P2401'
$result_root = "$host_root/results/attempt-0001"
$repository  = 'C:/Projects/llm_mvp_core'
$design_pin  = '6e58d068db4de36b82afff49fd8a8f98eba8eb9c'
$claim_path  = "$host_root/execution.claim"
$status_path = "$result_root/status.json"
$build_log   = "$result_root/build.log"
# The run log is written by the experiment owner ITSELF with its own file writer in UTF-8 without
# a byte order mark. Only an auxiliary transcript is saved through the console:
# the code page of the Windows console does not have to be UTF-8, and on
# redirection the Russian text irreversibly turns into "?".
$console_transcript = "$result_root/console-transcript.log"

# The output encoding is set explicitly and BEFORE the child processes are launched: a child
# dotnet inherits the code page of the console.
try {
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    $OutputEncoding = New-Object System.Text.UTF8Encoding($false)
} catch {
    Write-Host "предупреждение: кодировку вывода консоли выставить не удалось: $($_.Exception.Message)"
}

New-Item -ItemType Directory -Force -Path $result_root | Out-Null

# One way of writing text: UTF-8 without a byte order mark, line feeds only
# LF, without trailing spaces, from the first write and not after the event.
function Write-LfText {
    param([string] $Path, [string] $Text)
    $normalized = ($Text -replace "`r`n", "`n") -replace "`r", "`n"
    $lines = $normalized -split "`n" | ForEach-Object { $_.TrimEnd() }
    $body = ($lines -join "`n").TrimEnd("`n")
    if ($body.Length -gt 0) { $body = $body + "`n" }
    [System.IO.File]::WriteAllText($Path, $body, (New-Object System.Text.UTF8Encoding($false)))
}

# ── 1. The exclusive claim: a second simultaneous launch is impossible ────────
if (Test-Path -LiteralPath $claim_path) {
    Write-Host "ОСТАНОВКА: заявка на выполнение уже существует: $claim_path"
    Write-Host (Get-Content -LiteralPath $claim_path -Raw)
    exit 3
}
$claim_stream = [System.IO.File]::Open($claim_path, [System.IO.FileMode]::CreateNew, [System.IO.FileAccess]::Write)
$claim_writer = New-Object System.IO.StreamWriter($claim_stream, (New-Object System.Text.UTF8Encoding($false)))
# The line ending is set explicitly: by default StreamWriter takes it from the system and
# writes CRLF on Windows.
$claim_writer.NewLine = "`n"
$claim_writer.WriteLine("experiment=P24-PRIMARY-01 subcase=P24.1")
$claim_writer.WriteLine("started_utc=$([DateTime]::UtcNow.ToString('o'))")
$claim_writer.WriteLine("pid=$PID")
$claim_writer.WriteLine("host=$host_root")
$claim_writer.WriteLine("results=$result_root")
$claim_writer.Flush()
$claim_writer.Dispose()
$claim_stream.Dispose()
Write-Host "заявка на выполнение создана: $claim_path"

# ── 2. Do not reissue an attempt already paid for ─────────────────────────────
if (Test-Path -LiteralPath $status_path) {
    Write-Host "ОСТАНОВКА: приёмный документ этой попытки уже существует: $status_path"
    exit 4
}

# ── 3. Comparing the product sources with the design snapshot before the first call ──
Push-Location -LiteralPath $repository
try {
    $head = (& git rev-parse HEAD).Trim()
    Write-LfText -Path "$result_root/head.txt" -Text $head

    $used_sources = @(
        '18.CapabilityTraining/ReplayFusionRanker.cs',
        '18.CapabilityTraining/LogicalExperimentOptimizations.cs',
        '18.CapabilityTraining/DefaultLogicalCapabilityTrainer.cs',
        '18.CapabilityTraining/LlmIngredientLogicalUnits.cs',
        '18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs',
        '18.CapabilityTraining/TeachingRegistrySnapshot.cs',
        '21.AgentInfrastructure/Logical/LogicalCapabilityTrainingPreferenceProjector.cs',
        '21.AgentInfrastructure/Logical/LogicalCapabilityTrainingAdmissionContracts.cs',
        '23.SemanticCompilerAdapter/TrainingVectorBuilder.cs',
        '11.DPO/DpoTrainer.cs',
        '11.DPO/Models/DpoBatch.cs',
        '11.DPO/Models/DpoExactPairMaterial.cs',
        '04.TrainingLoop/Trainer.cs',
        '04.TrainingLoop/TrainingConfig.cs',
        '04.TrainingLoop/Optimizers/AdamW.cs',
        '04.TrainingLoop/Optimizers/AdamWPortableState.cs',
        '03.TransformerModel/LlmModel.cs',
        '03.TransformerModel/Config/ModelConfig.cs',
        '09.Inference/TextGenerator.cs',
        '10.LoRA/LoraApplicator.cs',
        '10.LoRA/LoraLinear.cs',
        '10.LoRA/LoraConfig.cs',
        '14.ContinuousLearning/Core/DpoTrainingGovernance.cs',
        '14.ContinuousLearning/Core/LegalTrainingTeacherBoundary.cs',
        '14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs',
        '01.Tokenizer/BpeTokenizer.cs'
    )

    $rows = @()
    foreach ($relative in $used_sources) {
        # The fingerprint of the bytes of the file on disk: it goes into the report as it is.
        $current_hash = (Get-FileHash -LiteralPath (Join-Path $repository $relative) -Algorithm SHA256).Hash.ToLowerInvariant()
        # The Git content identifier for the file on disk and for the same path in the design snapshot.
        $current_blob = (& git hash-object -- $relative).Trim()
        $snapshot_blob = (& git rev-parse "${design_pin}:${relative}" 2>$null)
        if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($snapshot_blob)) {
            $snapshot_blob = 'ОТСУТСТВУЕТ В СНИМКЕ'
        } else {
            $snapshot_blob = $snapshot_blob.Trim()
        }
        $rows += [ordered]@{
            path              = $relative
            current_sha256    = $current_hash
            current_git_blob  = $current_blob
            snapshot_git_blob = $snapshot_blob
            same_as_snapshot  = ($snapshot_blob -eq $current_blob)
        }
    }

    # The wrapper @(...) is mandatory: without it a single result of the filter is the line
    # dictionary itself, and its .Count returns the number of FIELDS and not the number of files.
    $same = @($rows | Where-Object { $_.same_as_snapshot }).Count
    $different = @($rows | Where-Object { -not $_.same_as_snapshot }).Count
    $comparison = [ordered]@{
        designed_source_snapshot      = $design_pin
        actual_head                   = $head
        taken_before_first_model_call = $true
        compared_count                = $rows.Count
        same_count                    = $same
        differing_count               = $different
        comparison_method             = 'идентификатор содержимого Git (git hash-object против git rev-parse <снимок>:<путь>) — он не зависит от переводов строк рабочего каталога'
        differing_files_note          = 'разбор каждого расхождения — в русском отчёте report.md, раздел «Граница вывода»'
        files                         = $rows
    }
    Write-LfText -Path "$result_root/source-snapshot-compare.json" -Text ($comparison | ConvertTo-Json -Depth 6)
    Write-Host "сверка со снимком дизайна: совпало $same из $($rows.Count), разошлось $different"
}
finally {
    Pop-Location
}

# ── 4. A build of only this experiment owner ──────────────────────────────────
Write-Host 'сборка хозяина опыта в режиме Release'
$build_started = Get-Date
$build_output = & dotnet build "$host_root/Experiment.csproj" -c Release --nologo 2>&1
$build_code = $LASTEXITCODE
$build_output | ForEach-Object { Write-Host $_ }
# The build log is written by one file writer and not by redirection.
Write-LfText -Path $build_log -Text (($build_output | ForEach-Object { "$_" }) -join "`n")
$build_seconds = ((Get-Date) - $build_started).TotalSeconds
Write-Host "сборка завершена за $([math]::Round($build_seconds, 1)) с, код выхода $build_code"
if ($build_code -ne 0) {
    # The order of this script provably excludes any model call, loading,
    # training or forward pass before the build: up to this line only
    # the claim, the check of the acceptance document and the comparison of the sources were performed. Therefore
    # a failed build is NOT a spent attempt of the experiment, and the claim
    # created by this same call is released.
    $released = [ordered]@{
        released_utc          = [DateTime]::UtcNow.ToString('o')
        reason                = 'сборка не прошла до любого вызова модели/загрузки/обучения/прямого прохода'
        build_exit_code       = $build_code
        model_calls_performed = 0
        pid                   = $PID
    }
    Write-LfText -Path "$result_root/claim-released-before-any-model-call.json" -Text ($released | ConvertTo-Json -Depth 3)
    Remove-Item -LiteralPath $claim_path -Force
    Write-Host 'ОСТАНОВКА: сборка не прошла; прогон не выполняется, заявка освобождена до любого вызова модели'
    exit 7
}

# ── 5. One run of the built assembly ──────────────────────────────────────────
Write-Host 'прогон опыта'
$run_started = Get-Date
# The run log itself (`run.log`) is written by the experiment owner with its own file writer in
# UTF-8 without a byte order mark. Only the AUXILIARY transcript
# of the console is saved here: it may be spoiled by the code page of the console and
# is not a source of numbers.
$run_output = & dotnet "$host_root/bin/Release/net9.0/P2401Experiment.dll" 2>&1
$run_code = $LASTEXITCODE
$run_output | ForEach-Object { Write-Host $_ }
Write-LfText -Path $console_transcript -Text (($run_output | ForEach-Object { "$_" }) -join "`n")
$run_seconds = ((Get-Date) - $run_started).TotalSeconds
Write-Host "прогон завершён за $([math]::Round($run_seconds, 1)) с, код выхода $run_code"

$timing = [ordered]@{
    build_seconds      = $build_seconds
    run_seconds        = $run_seconds
    total_seconds      = $build_seconds + $run_seconds
    build_deadline_sec = 600
    run_deadline_sec   = 1200
    total_deadline_sec = 1800
    build_exit_code    = $build_code
    run_exit_code      = $run_code
}
Write-LfText -Path "$result_root/timing.json" -Text ($timing | ConvertTo-Json -Depth 4)

exit $run_code
