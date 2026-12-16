// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// N60-E1 arm B: the treated extracted copy (admission guard around the verifier Add). Control flow is identical to arm A; only the alias differs.

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Native = N60E1.B;

internal static class BArm
{
    internal static int Run(string armLabel, string output, string trainPath, string examPath)
    {
        var process = Process.GetCurrentProcess();
        var intervals = new List<Program.Interval>();

        // Step 1. One ParseJsonl, fixed-field check without mutation, and a machine with empty learned tables.
        var prepare = Program.Measure.Start("prepare_parse_and_machine", process);
        var trainText = File.ReadAllText(trainPath);
        var examText = File.ReadAllText(examPath);
        var pairs = Native.TranslationStructuredBatchBuilder.ParseJsonl(trainText);
        var exam = JsonSerializer.Deserialize<Program.ExamRow[]>(examText, Program.Json)
            ?? throw new InvalidDataException("Exam fixture is missing.");
        if (pairs.Count != 2 || pairs[0].Id != "V1" || pairs[1].Id != "V2")
            throw new InvalidDataException("Frozen TRAIN must be exactly V1 then V2.");
        foreach (var pair in pairs)
        {
            if (pair.Direction != "RU_EN" || pair.PairFamily != "manner-admission" || pair.ValidationOutcome != "train_ready")
                throw new InvalidDataException($"Frozen field changed on {pair.Id}.");
            if (pair.ValidationErrors is { Count: > 0 })
                throw new InvalidDataException($"Frozen validation_errors changed on {pair.Id}.");
        }

        if (exam.Length != 4)
            throw new InvalidDataException("Frozen EXAM must be exactly Q1..Q4.");

        var machine = new Native.TranslationMachine();
        intervals.Add(prepare.Stop());

        // Step 2. Store the before state, then run the four-input panel on the same tokenizer and verifier.
        // Tokenization does not teach, and no exam mapping is written anywhere.
        var exportBefore = Program.Measure.Start("export_state_before", process);
        var stateBefore = JsonSerializer.SerializeToDocument(machine.ExportObservedState(), Program.Json);
        var stateBeforeLearned = stateBefore.RootElement.GetProperty("learnedState").GetRawText();
        intervals.Add(exportBefore.Stop());

        var panelBefore = Program.Measure.Start("verify_panel_before", process);
        var recordsBefore = Panel(machine, exam, "before");
        intervals.Add(panelBefore.Stop());

        // Step 3. One native BuildGeneralBatch with the builder's own internal tokenizer left untouched.
        var buildBatch = Program.Measure.Start("build_batch", process);
        var batch = Native.TranslationStructuredBatchBuilder.BuildGeneralBatch(
            Program.BatchId, pairs, heldOut: false, signatureMode: Native.TranslationSignatureMode.Structural);
        intervals.Add(buildBatch.Stop());

        var projected = batch.Examples.Select(example => new Program.ProjectedRow(
            example.ExampleId, example.UnitId, example.FlowId, example.RejectedType,
            example.SemanticSignature, example.SourceId, example.HeldOut,
            example.InputJson, example.ChosenOutputJson, example.RejectedOutputJson)).ToArray();
        var missing = MissingRows(pairs.Select(pair => pair.Id).ToArray(), pairs.Select(pair => pair.Chosen).ToArray(), projected);

        // Step 4. One native TrainStructuredBatchAsync. The receipt is written outside the measured window.
        // The returned task is already completed, so the single call is awaited synchronously.
        var train = Program.Measure.Start("train_structured_batch", process);
        var trainResult = machine.TrainStructuredBatchAsync(batch, CancellationToken.None).GetAwaiter().GetResult();
        intervals.Add(train.Stop());

        if (!trainResult.IsSuccess)
        {
            Directory.CreateDirectory(output);
            File.WriteAllText($"{output}/failure.json", JsonSerializer.Serialize(new
            {
                experimentId = Program.ExperimentId,
                arm = armLabel,
                phase = "train_structured_batch",
                nativeErrorCode = trainResult.ErrorCode,
                nativeErrorMessage = trainResult.ErrorMessage,
                intervals,
                projectedRows = projected,
                missingRows = missing,
                note = "Native training failed; the next stage was not executed and this is not a zero-accuracy result."
            }, Program.Json));
            Console.Error.WriteLine($"TRAIN_FAILED {trainResult.ErrorCode}: {trainResult.ErrorMessage}");
            return 2;
        }

        // Step 5. Store the after state and repeat the same panel with no further training.
        var exportAfter = Program.Measure.Start("export_state_after", process);
        var stateAfter = JsonSerializer.SerializeToDocument(machine.ExportObservedState(), Program.Json);
        var stateAfterLearned = stateAfter.RootElement.GetProperty("learnedState").GetRawText();
        intervals.Add(exportAfter.Stop());

        var panelAfter = Program.Measure.Start("verify_panel_after", process);
        var recordsAfter = Panel(machine, exam, "after");
        intervals.Add(panelAfter.Stop());

        // A snapshot taken after the panel only records the absence of unexpected read mutations.
        var stateAfterPanel = JsonSerializer.SerializeToDocument(machine.ExportObservedState(), Program.Json);
        var stateAfterPanelLearned = stateAfterPanel.RootElement.GetProperty("learnedState").GetRawText();

        // Step 6. Save actual counters, projected rows, both state snapshots, the eight Verify records and the intervals.
        var save = Program.Measure.Start("save_files", process);
        Directory.CreateDirectory(output);
        File.WriteAllText($"{output}/state-before.json", stateBefore.RootElement.GetRawText());
        File.WriteAllText($"{output}/state-after.json", stateAfter.RootElement.GetRawText());
        File.WriteAllText($"{output}/state-after-panel.json", stateAfterPanel.RootElement.GetRawText());
        var saved = save.Stop();
        intervals.Add(saved);

        process.Refresh();
        var counters = machine.Counters
            .Select(counter => new { unitId = counter.UnitId, attempted = counter.Attempted, completed = counter.Completed })
            .Where(counter => counter.attempted > 0)
            .ToArray();

        var armResult = new
        {
            experimentId = Program.ExperimentId,
            arm = armLabel,
            batchId = Program.BatchId,
            runtimeStatus = "MEASURED_EXTRACTED_NATIVE_COPY",
            manifestPin = "62bcc8f2368840e22d2ea98ef16d9bd526ad9a39",
            executionUtc = DateTimeOffset.UtcNow,
            framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            os = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            signatureMode = Native.TranslationSignatureMode.Structural.ToString(),
            heldOut = false,
            scope = "extracted batch consumer with the real units; no Flow, no Translate, no neural update, no publication",
            sourcePairs = pairs.Select(pair => new { pair.Id, pair.Source, pair.Direction, pair.PairFamily, pair.ASide, pair.Chosen, pair.Rejected }).ToArray(),
            examRows = exam,
            projectedRows = projected,
            missingRows = missing,
            nativeTrainResult = new
            {
                trainResult.Value!.BatchId,
                trainResult.Value.RowsTrained,
                trainResult.Value.AccuracyBefore,
                trainResult.Value.AccuracyAfter,
                trainResult.Value.RewardMargin,
                trainResult.Value.CpuMs,
                trainResult.Value.PeakRamMb,
                trainResult.Value.ElapsedMs,
                trainResult.Value.PromotedUnitIds,
                fieldMeaning = "CpuMs is elapsed TickCount; PeakRamMb is an integer managed-heap snapshot; AccuracyAfter is unit coverage; PromotedUnitIds are touched ids, not publication."
            },
            counters,
            counterTotals = new
            {
                attempted = machine.Counters.Sum(counter => counter.Attempted),
                completed = machine.Counters.Sum(counter => counter.Completed),
                verifierAttempted = machine.Counters.Where(counter => counter.UnitId == "quality-verifier").Sum(counter => counter.Attempted),
                verifierCompleted = machine.Counters.Where(counter => counter.UnitId == "quality-verifier").Sum(counter => counter.Completed)
            },
            verifyRecords = recordsBefore.Concat(recordsAfter).ToArray(),
            panelSummary = new
            {
                before = Summarize(recordsBefore),
                after = Summarize(recordsAfter)
            },
            stateBytesBefore = Encoding.UTF8.GetByteCount(stateBeforeLearned),
            stateBytesAfter = Encoding.UTF8.GetByteCount(stateAfterLearned),
            learnedStateChanged = !string.Equals(stateBeforeLearned, stateAfterLearned, StringComparison.Ordinal),
            readMutationDetected = !string.Equals(stateAfterLearned, stateAfterPanelLearned, StringComparison.Ordinal),
            intervals,
            wholeProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
            managedLiveBytesAtEnd = GC.GetTotalMemory(forceFullCollection: false),
            resourceNote = "Peak working set covers process load and both panels; it is not a training-phase peak. Allocations are not RAM and the managed-heap snapshot is not a peak.",
            modelLayers = "N/A: no neural layers, no weights, no optimizer, no RNG",
            unitFlowLevels = "source pair -> structured unit lessons -> real learned tables -> Verify; Flow levels 0"
        };

        File.WriteAllText($"{output}/arm-result.json", JsonSerializer.Serialize(armResult, Program.Json));
        Console.WriteLine($"{output}/arm-result.json");
        return 0;
    }

    // Panel runs the same tokenizer and the same verifier on the four fixed inputs.
    // The verifier receives only the candidate text and the source tokens; gold is joined by reporting code.
    private static Program.VerifyRecord[] Panel(Native.TranslationMachine machine, Program.ExamRow[] exam, string phase)
        => exam.Select(row =>
        {
            var tokens = machine.SemanticTokenizer.Tokenize(row.Source, "ru");
            var verdict = machine.Verifier.Verify(row.Candidate, tokens);
            return Program.Join(new Program.VerifyRecord(
                row.Id, phase, row.Source, row.Candidate,
                tokens.Pattern.ToString(), tokens.Signature, tokens.PrefixSignature, tokens.StructureSignature,
                tokens.RuleTags, tokens.Tokens,
                verdict.Score, verdict.Pass, verdict.Issues, verdict.CorrectionHint,
                row.GoldPass, false, false, false));
        }).ToArray();

    private static object Summarize(Program.VerifyRecord[] records) => new
    {
        rows = records.Length,
        correct = records.Count(record => record.CorrectVerdict),
        falseReject = records.Count(record => record.FalseReject),
        falseAccept = records.Count(record => record.FalseAccept)
    };

    // MissingRows compares the projected example ids with the two source pairs.
    // A missing verifier row is labelled NO_DISTINCT_NEGATIVE when the executor row shows that the
    // computed rejected candidate equals the chosen text; the builder logic itself is not recomputed here.
    private static Program.MissingRow[] MissingRows(string[] ids, string[] chosen, Program.ProjectedRow[] projected)
    {
        var present = projected.Select(row => row.ExampleId).ToHashSet(StringComparer.Ordinal);
        var missing = new List<Program.MissingRow>();
        for (var index = 0; index < ids.Length; index++)
            foreach (var (suffix, unitId) in new[]
                     {
                         ("semantic", "semantic-tokenizer"),
                         ("executor", "executor-ru_en"),
                         ("verifier", "quality-verifier")
                     })
            {
                var exampleId = $"{ids[index]}:{suffix}";
                if (present.Contains(exampleId))
                    continue;

                var reason = "UNEXPECTED_MISSING";
                if (suffix == "verifier")
                {
                    var executorRow = projected.FirstOrDefault(row => row.ExampleId == $"{ids[index]}:executor");
                    var rejectedText = executorRow is null ? null : RejectedTextOf(executorRow.RejectedOutputJson);
                    reason = rejectedText is not null && string.Equals(rejectedText, chosen[index], StringComparison.Ordinal)
                        ? "NO_DISTINCT_NEGATIVE"
                        : "MISSING_WITHOUT_IDENTICAL_NEGATIVE";
                }

                missing.Add(new Program.MissingRow(exampleId, unitId, reason));
            }

        return missing.ToArray();
    }

    private static string? RejectedTextOf(string rejectedOutputJson)
    {
        using var document = JsonDocument.Parse(rejectedOutputJson);
        foreach (var property in document.RootElement.EnumerateObject())
            if (property.Value.ValueKind == JsonValueKind.String)
                return property.Value.GetString();

        return null;
    }
}
