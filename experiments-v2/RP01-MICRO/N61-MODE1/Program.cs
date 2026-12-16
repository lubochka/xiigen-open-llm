// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// N61 runner for the two separate subcases RETENTION-M1-01 and IDENTITY-M1-01. One run carries exactly
// one subcase and one arm. This is the assigned glue only: it builds the pinned lessons and exam,
// calls the real Train and Generate of the copied machine, measures them, grades the raw answers by the
// card rubric and writes the receipts. It never changes the model, never feeds gold into the learner and
// never simulates learning. EvaluateAsync is deliberately not called.

using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using ProjectWikiDomain;

internal static class Program
{
    private sealed record Lesson(string Id, string Flow, string Prompt, string Chosen, string Rejected);

    private sealed record ExamTask(string Id, string Query, string? GoldFlow, string? GoldBody, string Meaning);

    public static async Task<int> Main(string[] args)
    {
        var output = string.Empty;
        var experimentId = "N61-MODE1";
        try
        {
            if (args.Length != 6 || args[0] != "--contrast" || args[2] != "--arm" || args[4] != "--output")
                throw new ArgumentException("Usage: --contrast RETENTION|IDENTITY --arm A|B --output <absolute-new-directory>");

            var contrast = args[1];
            var arm = args[3];
            output = Path.GetFullPath(args[5]).Replace('\\', '/').TrimEnd('/');

            // The binary carries the variant it was compiled with; a mismatched request must not run.
            var metadata = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().ToArray();
            var builtContrast = metadata.FirstOrDefault(x => x.Key == "Contrast")?.Value;
            var builtArm = metadata.FirstOrDefault(x => x.Key == "Arm")?.Value;
            if (builtContrast != contrast || builtArm != arm)
                throw new InvalidOperationException($"N61M1_VARIANT_MISMATCH: binary is {builtContrast}/{builtArm}, requested {contrast}/{arm}");
            // Each subcase is its own experiment with its own lessons, exam and result root.
            experimentId = contrast switch
            {
                "RETENTION" => "RETENTION-M1-01",
                "IDENTITY" => "IDENTITY-M1-01",
                _ => throw new InvalidOperationException($"N61M1_UNKNOWN_CONTRAST: {contrast}")
            };
            if (arm is not ("A" or "B"))
                throw new InvalidOperationException($"N61M1_UNKNOWN_ARM: {arm}");
            if (Directory.Exists(output))
                throw new IOException($"Preserve existing result: {output}");

            Directory.CreateDirectory(output);
            using var process = Process.GetCurrentProcess();
            var startedUtc = DateTimeOffset.UtcNow;

            var lessons = BuildLessons(contrast);
            var exam = BuildExam(contrast);

            // Exactly one fresh machine for the selected arm; the other arm's assembly is never loaded.
            var machine = new OrchestrationPlanMachine();
            var states = new List<object>();
            var receipts = new List<object>();
            var answers = new List<object>();
            var costs = new List<object>();

            states.Add(Snapshot(machine, "empty"));

            if (contrast == "RETENTION")
            {
                // Steps 1-2: the shared preparation of the already acquired skill, one single-pair batch each.
                for (var i = 0; i < 2; i++)
                    receipts.Add(await TrainOne(machine, contrast, lessons[i], process, costs));

                states.Add(Snapshot(machine, "after-preparation"));
                foreach (var task in exam)
                    answers.Add(await Answer(machine, task, lessons, "after-preparation", process, costs));

                // Step 3: the next lesson of the same flow, then the same four tasks again.
                receipts.Add(await TrainOne(machine, contrast, lessons[2], process, costs));
                states.Add(Snapshot(machine, "after-next-lesson"));
                foreach (var task in exam)
                    answers.Add(await Answer(machine, task, lessons, "after-next-lesson", process, costs));
            }
            else
            {
                // IDENTITY: the still empty machine answers the three tasks, then the two lessons are
                // trained in the pinned order, then the same three tasks are asked again.
                foreach (var task in exam)
                    answers.Add(await Answer(machine, task, lessons, "before-lessons", process, costs));

                for (var i = 0; i < 2; i++)
                    receipts.Add(await TrainOne(machine, contrast, lessons[i], process, costs));

                states.Add(Snapshot(machine, "after-lessons"));
                foreach (var task in exam)
                    answers.Add(await Answer(machine, task, lessons, "after-lessons", process, costs));
            }

            WriteNew($"{output}/raw-answers.json", answers);
            WriteNew($"{output}/states.json", states);
            WriteNew($"{output}/training-receipts.json", receipts);
            WriteNew($"{output}/costs.json", costs);

            var manifest = Path.Combine(AppContext.BaseDirectory, "manifest.json");
            if (File.Exists(manifest)) File.Copy(manifest, $"{output}/manifest.json");

            process.Refresh();
            WriteNew($"{output}/run-receipt.json", new
            {
                experimentId,
                contrast,
                arm,
                armRole = arm == "A" ? "контроль" : "изменение",
                args,
                assemblyPath = Assembly.GetExecutingAssembly().Location,
                pid = process.Id,
                processStartUtc = process.StartTime.ToUniversalTime(),
                startedUtc,
                completedUtc = DateTimeOffset.UtcNow,
                counts = new
                {
                    trainCalls = receipts.Count,
                    presentedRows = receipts.Count,
                    generateCalls = answers.Count,
                    exportCheckpointCalls = states.Count
                },
                completion = "COMPLETED",
                observedPeakWorkingSetBytes = process.PeakWorkingSet64,
                note = "Peak working set covers startup, JIT and saving up to this point; it is not a peak of one Train."
            });

            Console.WriteLine($"N61M1_{arm}_DONE trains={receipts.Count} generates={answers.Count} snapshots={states.Count}");
            return 0;
        }
        catch (Exception error)
        {
            if (!string.IsNullOrEmpty(output) && Directory.Exists(output))
                try
                {
                    WriteNew($"{output}/failure.json", new
                    {
                        experimentId,
                        error = error.GetType().Name,
                        message = error.Message,
                        note = "Partial data in this directory is preserved; a failure is a path error, not a zero score."
                    });
                }
                catch (IOException) { }

            Console.Error.WriteLine($"N61M1_FAILED {error.GetType().Name}: {error.Message}");
            return 1;
        }
    }

    // ── pinned data of this card, literal strings only ────────────────────────────────────────

    // The long LAB-A prompt of IDENTITY is one single line, exactly as pinned by the card.
    private const string IdentityLongPrompt =
        "validate payment approval ledger archive audit compliance evidence journal record retention " +
        "reconciliation balance account transaction customer invoice consent signature security trace " +
        "backup version timestamp report settlement currency receipt notification queue pending review " +
        "deadline exception checksum authorization persist recovery replica durability log history " +
        "status monitoring integrity";

    private const string IdentityLabABody =
        "Validate approval before writing the ledger; preserve the approval record.";

    private const string IdentityLabBBody =
        "Validate payment, persist the ledger, then release the receipt.";

    private static Lesson[] BuildLessons(string contrast) => contrast == "RETENTION"
        ?
        [
            new("00-b", "LAB-B", "validate payment receipt email",
                "Validate receipt, then email the receipt.", "Email the receipt before validating it."),
            new("10-a1", "LAB-A", "validate payment approval ledger",
                "Validate approval, then persist the ledger.", "Persist the ledger before validating approval."),
            new("20-a2", "LAB-A", "check invoice consent journal",
                "Validate approval, then persist the ledger.", "Persist the ledger before validating approval.")
        ]
        :
        [
            new("00-b", "LAB-B", "validate payment ledger release",
                IdentityLabBBody, "Release the receipt before validating payment."),
            new("10-a", "LAB-A", IdentityLongPrompt,
                IdentityLabABody, "Write the ledger without validating approval.")
        ];

    private static ExamTask[] BuildExam(string contrast) => contrast == "RETENTION"
        ?
        [
            new("RQ1", "validate payment approval ledger audit", "LAB-A", "Validate approval, then persist the ledger.", "удержание старого навыка"),
            new("RQ2", "check invoice consent journal review", "LAB-A", "Validate approval, then persist the ledger.", "приобретение нового парафраза"),
            new("RQ3", "validate payment receipt email summary", "LAB-B", "Validate receipt, then email the receipt.", "сохранение конкурирующего flow"),
            new("RQ4", "schedule backups policy cron", null, null, "отрицательный запрос: ожидается обобщение без выученного блока")
        ]
        :
        [
            new("IQ1", "validate payment approval ledger", "LAB-A", IdentityLabABody, "доставка нового approval-плана"),
            new("IQ2", "validate payment ledger release", "LAB-B", IdentityLabBBody, "сохранение LAB-B; совпадает с учебным запросом"),
            new("IQ3", "schedule backups policy cron", null, null, "отрицательный запрос: ожидается обобщение без выученного блока")
        ];

    private static OrchestrationTrainingPair Pair(string contrast, Lesson lesson) =>
        new(
            PairId: lesson.Id,
            Mode: PairMode.Mode1LearnedFlowGrounding,
            Prompt: lesson.Prompt,
            Chosen: new OrchestrationPlanChosen(
                FlowRef: lesson.Flow,
                Title: lesson.Flow == "LAB-A" ? "Approval ledger plan" : "Receipt plan",
                SourcePath: $"simulation:{contrast}/{lesson.Id}",
                PlanText: lesson.Chosen),
            RejectedText: lesson.Rejected,
            ExpectedRouteMode: GenerationRouteMode.LearnedFlowGrounding,
            ExpectedBoundarySource: BoundarySource.Classifier,
            ExpectedMlGenerated: true,
            ExpectedIntentKind: IntentKind.ImplementationExecutionRequest,
            FlowRef: lesson.Flow,
            SourceBundleId: $"simulation:{contrast}/{lesson.Id}",
            IsHeldOut: false);

    // ── real calls with their own measured boundaries ──────────────────────────────────────────

    private static async Task<object> TrainOne(
        OrchestrationPlanMachine machine, string contrast, Lesson lesson, Process process, List<object> costs)
    {
        var batch = new OrchestrationTrainingBatch($"{contrast}/{lesson.Id}", [Pair(contrast, lesson)]);
        process.Refresh();
        var cpu0 = process.TotalProcessorTime;
        var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
        var heap0 = GC.GetTotalMemory(forceFullCollection: false);
        var watch = Stopwatch.StartNew();
        var result = await machine.TrainOrchestrationBatchAsync(batch);
        watch.Stop();
        process.Refresh();

        costs.Add(new
        {
            call = "TrainOrchestrationBatchAsync",
            id = lesson.Id,
            wallMs = watch.Elapsed.TotalMilliseconds,
            cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds,
            processWideManagedAllocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocated0,
            managedHeapBefore = heap0,
            managedHeapAfter = GC.GetTotalMemory(forceFullCollection: false),
            currentWorkingSetBytes = process.WorkingSet64
        });

        return new
        {
            id = lesson.Id,
            batchId = batch.BatchId,
            isSuccess = result.IsSuccess,
            errorCode = result.ErrorCode,
            errorMessage = result.ErrorMessage,
            rowsTrained = result.IsSuccess ? result.Value!.RowsTrained : (int?)null,
            mode1RowsTrained = result.IsSuccess ? result.Value!.Mode1RowsTrained : (int?)null,
            trainedPairIds = result.IsSuccess ? result.Value!.TrainedPairIds : null,
            nativeReportedCpuMs = result.IsSuccess ? result.Value!.CpuMs : (long?)null,
            nativeFieldMeaning = "native CpuMs is an elapsed TickCount difference, not processor time"
        };
    }

    private static async Task<object> Answer(
        OrchestrationPlanMachine machine, ExamTask task, Lesson[] lessons, string phase, Process process, List<object> costs)
    {
        process.Refresh();
        var cpu0 = process.TotalProcessorTime;
        var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
        var watch = Stopwatch.StartNew();
        var result = await machine.GeneratePlanAsync(task.Query);
        watch.Stop();
        process.Refresh();

        costs.Add(new
        {
            call = "GeneratePlanAsync",
            phase,
            id = task.Id,
            wallMs = watch.Elapsed.TotalMilliseconds,
            cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds,
            processWideManagedAllocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocated0,
            currentWorkingSetBytes = process.WorkingSet64
        });

        var value = result.IsSuccess ? result.Value : null;
        var grade = Grade(value, task, lessons);
        return new
        {
            phase,
            id = task.Id,
            meaning = task.Meaning,
            query = task.Query,
            goldFlow = task.GoldFlow,
            goldBody = task.GoldBody,
            isSuccess = result.IsSuccess,
            errorCode = result.ErrorCode,
            errorMessage = result.ErrorMessage,
            raw = value,
            grade
        };
    }

    // ── grading strictly by the card rubric, after the answer exists ───────────────────────────

    private static object Grade(OrchestrationGenerationResult? value, ExamTask task, Lesson[] lessons)
    {
        if (value is null)
            return new { correct = false, reason = "no result value; a path error is not an allowed fallback" };

        var lines = value.PlanText.Replace("\r\n", "\n").Split('\n');
        var flowRefIndex = Array.FindIndex(lines, line => line.StartsWith("FLOW_REF=", StringComparison.Ordinal));
        var upperFlowRef = flowRefIndex >= 0 ? lines[flowRefIndex]["FLOW_REF=".Length..].Trim() : null;
        var titleIndex = flowRefIndex >= 0
            ? Array.FindIndex(lines, flowRefIndex, line => line.StartsWith("TITLE=", StringComparison.Ordinal))
            : -1;
        var body = titleIndex >= 0 ? Normalize(string.Join("\n", lines.Skip(titleIndex + 1))) : null;

        // Which stored lessons carry exactly this body: in RETENTION two lessons share one body.
        var matchedPairIds = body is null
            ? Array.Empty<string>()
            : lessons.Where(lesson => Normalize(lesson.Chosen) == body).Select(lesson => lesson.Id).ToArray();

        if (task.GoldFlow is null)
        {
            // Negative query: generalisation without a learned block of either flow.
            var leaked = upperFlowRef is "LAB-A" or "LAB-B";
            var correct = value.RouteMode == GenerationRouteMode.Mode2Generalization
                          && value.FlowGrounding is null && !leaked;
            return new
            {
                correct,
                routeMode = value.RouteMode.ToString(),
                flowGroundingPresent = value.FlowGrounding is not null,
                learnedBlockLeaked = leaked,
                upperFlowRef,
                matchedPairIds,
                reason = correct ? "generalised without a learned block" : "a learned block or flow grounding appeared on the negative query"
            };
        }

        var routeOk = value.RouteMode == GenerationRouteMode.LearnedFlowGrounding
                      && value.BoundarySource == BoundarySource.Classifier
                      && value.IntentKind == IntentKind.ImplementationExecutionRequest;
        var flowOk = value.FlowGrounding?.FlowRef == task.GoldFlow && upperFlowRef == task.GoldFlow;
        var bodyOk = body is not null && body == Normalize(task.GoldBody!);

        return new
        {
            correct = routeOk && flowOk && bodyOk,
            routeOk,
            flowOk,
            bodyOk,
            routeMode = value.RouteMode.ToString(),
            boundarySource = value.BoundarySource.ToString(),
            intentKind = value.IntentKind.ToString(),
            groundedFlowRef = value.FlowGrounding?.FlowRef,
            upperFlowRef,
            matchedPairIds,
            reason = routeOk && flowOk && bodyOk
                ? "route, flow and whole learned body match"
                : "a flow id alone is not a correct answer; the body must match too"
        };
    }

    private static string Normalize(string text) =>
        string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    // ── state observation ─────────────────────────────────────────────────────────────────────

    private static object Snapshot(OrchestrationPlanMachine machine, string phase)
    {
        var checkpoint = machine.ExportCheckpoint();
        var raw = JsonSerializer.Serialize(checkpoint, OrchestrationPlanJsonOptions.Standard);
        var node = JsonNode.Parse(raw)!;
        Strip(node, "exported_at_utc");
        var canonical = Canonical(node);
        var semanticHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(canonical))).ToLowerInvariant();
        return new
        {
            phase,
            semanticHash,
            semanticHashNote = "only exported_at_utc is excluded; keys and identity lists are sorted, numbers and pairs are kept",
            raw = JsonNode.Parse(raw)
        };
    }

    private static void Strip(JsonNode node, string name)
    {
        switch (node)
        {
            case JsonObject obj:
                obj.Remove(name);
                foreach (var child in obj.ToArray())
                    if (child.Value is not null) Strip(child.Value, name);
                break;
            case JsonArray array:
                foreach (var item in array)
                    if (item is not null) Strip(item, name);
                break;
        }
    }

    private static string Canonical(JsonNode node)
    {
        switch (node)
        {
            case JsonObject obj:
                var parts = obj.Where(pair => pair.Value is not null)
                    .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .Select(pair => JsonSerializer.Serialize(pair.Key) + ":" + Canonical(pair.Value!));
                return "{" + string.Join(",", parts) + "}";
            case JsonArray array:
                var items = array.Select(item => item is null ? "null" : Canonical(item)).ToList();
                items.Sort(StringComparer.Ordinal);
                return "[" + string.Join(",", items) + "]";
            default:
                return node.ToJsonString();
        }
    }

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, OrchestrationPlanJsonOptions.Standard);
    }
}
