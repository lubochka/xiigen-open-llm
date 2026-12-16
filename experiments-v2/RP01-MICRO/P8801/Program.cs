// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// EXPERIMENT 88 (host P8801). The program of the experiment by passport P88-PRIMARY-01,
// subcase P88.1, check profile D08 (the subject topic is the orchestration
// of the transition "architecture -> implementation").
//
// What is checked by one factor: does the ACTUAL interphase context reach
// the trained recipient of the packets, or is the recipient given a pinned input instead.
//   Arm A ("before the correction") is a substitution of the input by the pinned context.
//   Arm B ("after the correction") is a passing of the actual accepted decisions.
// The trained memory, the word-piece vocabulary, the neighbour index, the panel of tasks,
// the threshold of confidence and the downstream guard are one and the same in both arms.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using P8801Experiment.Bridge;
using P8801Experiment.CopiedMechanism;

// Short names for the records of the copied mechanism.
using Ctx = P8801Experiment.CopiedMechanism.T34PhaseTransitionProof.PhaseContextPacket;
using Pkt = P8801Experiment.CopiedMechanism.T34PhaseTransitionProof.DomainPacket;

namespace P8801Experiment;

// One shown task of the panel: the name, the actual decisions and the expected source.
internal sealed record PanelCase(string CaseId, string Kind, string[] Decisions, string GoldSourceId);

// The observation over one showing: what the recipient returned and what the guard said.
internal sealed record Observation(
    string Arm,
    string CaseId,
    string Kind,
    string[] ActualDecisions,
    string[] InputSeenByLearner,
    string[] ReturnedSourceIds,
    string GoldSourceId,
    bool GoldSourceMatch,
    bool AllSourcesSupportedByActualInput,
    string CoverageStatusAfterGuard,
    int BlockedCoveredClaims,
    string[] UnsupportedSourceIds,
    double LearnedConfidence,
    string FlowVerdict,
    string FlowHumanResult);

// The outcome of one arm: the shares of hits and the price.
internal sealed record ArmResult(
    string Arm,
    string Binding,
    int Presentations,
    int GoldMatches,
    double GoldAccuracy,
    int SupportedSourceCases,
    double SupportedSourceRate,
    int ExamPresentations,
    int ExamGoldMatches,
    double ExamGoldAccuracy,
    int TotalUnsupportedSourceIds,
    int TotalBlockedCoveredClaims,
    int LawfulMissingEvidenceCases,
    double MeanLearnedConfidence,
    double WallTimeMs,
    long AllocatedBytes,
    int LearnerCalls);

internal static class Program
{
    // The directory of the results of this attempt is set by the passport of the card.
    private const string ResultsRelativePath = "results/attempt-0001";

    // The common settings of writing the raw data: a readable indentation, Cyrillic as it is.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // The journal of the run: every line gets both onto the screen and into the file.
    private static readonly List<string> RunLog = [];

    private static int Main()
    {
        // The numbers are printed identically regardless of the settings of the machine.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

        // The directory of the host of the experiment is where the program itself lies.
        var hostDirectory = AppContext.BaseDirectory;
        var hostRoot = FindHostRoot(hostDirectory);
        var resultsDirectory = Path.Combine(hostRoot, ResultsRelativePath);
        Directory.CreateDirectory(resultsDirectory);

        try
        {
            // The common stopwatch of the whole run.
            var totalStopwatch = Stopwatch.StartNew();

            // --- Step 1. Preflight: the fingerprints of the copies and the originals -------------
            Log("Шаг 1. Предполёт: закрепляю отпечатки скопированного кода и оригиналов.");
            var preflight = BuildPreflight(hostRoot);
            Write(resultsDirectory, "preflight.json", preflight);

            // --- Step 2. The panel of tasks and the lessons ------------------------------
            Log("Шаг 2. Собираю уроки и панель заданий из паспорта карточки.");

            // Four lessons: two about a dynamic topology, two about a static one.
            var lessons = new[]
            {
                MakeLesson("d1", ["decision:dynamic_runtime_topology", "scope:one"], "decision:dynamic_runtime_topology"),
                MakeLesson("d2", ["decision:dynamic_runtime_topology", "scope:two"], "decision:dynamic_runtime_topology"),
                MakeLesson("s1", ["decision:static_runtime_topology", "scope:one"], "decision:static_runtime_topology"),
                MakeLesson("s2", ["decision:static_runtime_topology", "scope:two"], "decision:static_runtime_topology")
            };

            // The exam: two new tasks without a word about the scope.
            // The controls: the same four lessons presented again.
            var panel = new PanelCase[]
            {
                new("eD", "exam", ["decision:dynamic_runtime_topology"], "decision:dynamic_runtime_topology"),
                new("eS", "exam", ["decision:static_runtime_topology"], "decision:static_runtime_topology"),
                new("d1", "control", ["decision:dynamic_runtime_topology", "scope:one"], "decision:dynamic_runtime_topology"),
                new("d2", "control", ["decision:dynamic_runtime_topology", "scope:two"], "decision:dynamic_runtime_topology"),
                new("s1", "control", ["decision:static_runtime_topology", "scope:one"], "decision:static_runtime_topology"),
                new("s2", "control", ["decision:static_runtime_topology", "scope:two"], "decision:static_runtime_topology")
            };

            // --- Step 3. The state BEFORE training -------------------------------
            // While there is no memory, a trained recipient does not exist: this is
            // an honest "before". Zero here means the absence of a memory and not a zero
            // accuracy of a trained model.
            var before = new
            {
                trained_memory_exists = false,
                trained_lesson_count = 0,
                tokenizer_vocab_size = 0,
                vector_index_entry_count = 0,
                note = "До обучения обученного получателя нет. Это отсутствие памяти, а не измеренная точность."
            };
            Write(resultsDirectory, "before.json", before);
            Log("Шаг 3. Состояние до обучения записано: обученной памяти нет.");

            // --- Step 4. Real training ----------------------------------
            Log("Шаг 4. Обучаю получателя на четырёх уроках (один прогон обучения).");

            // The answer of the recipient is an array of packets, that is, a mutable type. A default
            // ownership policy for such a type DOES NOT EXIST, so
            // we pass an explicit typed policy that copies both the top-level
            // array and the nested lists of sources.
            var answerPolicy = KnnAnswerSnapshot.FromCopy<Pkt[]>(packets =>
                [.. packets.Select(packet => packet with { SourceIds = [.. packet.SourceIds] })]);

            // The choice of the text of a lesson: only the accepted decisions, ordered by
            // bytes and joined by a line feed. The names of the packets and the labels
            // of the answer do not get into the text, otherwise the training would see the answer.
            static string TextSelector(Ctx context) =>
                string.Join("\n", (context.DecisionsMade ?? []).OrderBy(x => x, StringComparer.Ordinal));

            var trainStopwatch = Stopwatch.StartNew();
            var trainAllocationBefore = GC.GetAllocatedBytesForCurrentThread();

            var trained = KnnLogicalUnit<Ctx, Pkt[]>.Train(
                "unit-p8801-context-knn-v1",
                "transition_domain_splitter",
                "phase3_to_phase4_transition",
                lessons,
                TextSelector,
                answerPolicy,
                vectorDimensions: 64,
                k: 1,
                confidenceFloor: 0.70);

            trainStopwatch.Stop();
            var trainAllocationAfter = GC.GetAllocatedBytesForCurrentThread();

            // A refusal of the training stops the experiment with a nonzero exit code.
            if (!trained.IsSuccess)
            {
                Log($"ЭТАП НЕ ЗАВЕРШЁН: обучение отказало — {trained.ErrorCode}: {trained.ErrorMessage}");
                WriteStatus(resultsDirectory, "FAILED", "INVALID_NO_TRAINING", "OPEN", trained.ErrorMessage, totalStopwatch.Elapsed.TotalMilliseconds);
                WriteRunLog(resultsDirectory);
                return 2;
            }

            var learner = trained.Value!;
            Log($"Обучение прошло: уроков в памяти {learner.Manifest.TrainingExampleCount}, "
                + $"размер словаря кусочков слов не читается напрямую, записей в указателе соседей "
                + $"{learner.Manifest.TrainingExampleCount}, время обучения "
                + $"{learner.Manifest.TrainingTimeMs.ToString("0.###", CultureInfo.InvariantCulture)} мс.");

            // The reading back of the trained memory: a nonzero trained recipient.
            var after = new
            {
                trained_memory_exists = true,
                trained_lesson_count = learner.Manifest.TrainingExampleCount,
                vector_dimensions = learner.Manifest.VectorDimensions,
                k = learner.Manifest.K,
                confidence_floor = learner.Manifest.ConfidenceFloor,
                training_time_ms = learner.Manifest.TrainingTimeMs,
                training_allocated_bytes = learner.Manifest.ManagedAllocationBytes,
                tokenizer_kind = learner.Manifest.TokenizerKind,
                vector_index_kind = learner.Manifest.VectorIndexKind,
                ingredient_ids = learner.Manifest.IngredientIds,
                outer_measured_training_time_ms = trainStopwatch.Elapsed.TotalMilliseconds,
                outer_measured_training_allocated_bytes = Math.Max(0, trainAllocationAfter - trainAllocationBefore),
                neural_weight_updates = (int?)null,
                neural_weight_updates_note = "Не применяется: обучаемая единица — память ближайших соседей, нейронных весов у неё нет.",
                model_layers_total = (int?)null,
                model_layers_trainable = (int?)null,
                unit_levels = 2,
                unit_levels_note = "Обучаемая единица ближайших соседей + мост связывания входа.",
                flow_levels = 1
            };
            Write(resultsDirectory, "after.json", after);

            // --- Step 5. The pinned substitute context for arm A ---------
            // Arm A always substitutes one and the same pinned context
            // of a dynamic topology, exactly as the product adapter always
            // assembles the pinned evidence anew.
            var canonicalSubstitute = MakeContext("canonical_dynamic_substitute", ["decision:dynamic_runtime_topology", "scope:one"]);

            // --- Step 6. Arm A: the measurement BEFORE the correction -------------------
            Log("Шаг 6. Плечо A («до исправления»): вход получателя подменяется закреплённым контекстом.");
            var armA = RunArm("A", ContextBindingMode.InputErasure, learner, canonicalSubstitute, panel, out var observationsA);

            // --- Step 7. Arm B: the measurement AFTER the correction ----------------
            Log("Шаг 7. Плечо B («после исправления»): получателю передан фактический вход.");
            var armB = RunArm("B", ContextBindingMode.ActualContext, learner, canonicalSubstitute, panel, out var observationsB);

            // --- Step 8. The guards: a rejection before the recipient is called -------------
            Log("Шаг 8. Стражи: пустые решения и выключенный перенос контекста.");
            var guardAttempts = RunGuards(learner, canonicalSubstitute);

            // --- Step 9. The historical mechanism T34 as a reference ---------------
            Log("Шаг 9. Исторический разделитель T34: три справочных вызова без обучения.");
            var historical = RunHistoricalT34();

            // --- Step 10. The threshold of degeneration -----------------------------------
            // A knowingly silly strategy: always answer with one and the same
            // source. Its share of hits is the threshold below which
            // the measurement is senseless.
            var degeneracyAll = DegeneracyThreshold(panel);
            var degeneracyExam = DegeneracyThreshold([.. panel.Where(c => c.Kind == "exam")]);

            totalStopwatch.Stop();

            // --- Step 11. The raw data ---------------------------------------
            Write(resultsDirectory, "arms.json", new
            {
                lessons = lessons.Select(lesson => new
                {
                    id = lesson.ExampleId,
                    decisions = lesson.Input.DecisionsMade,
                    gold_packet_source = lesson.Output[0].SourceIds
                }),
                panel = panel,
                canonical_substitute_decisions = canonicalSubstitute.DecisionsMade,
                arm_a = armA,
                arm_b = armB,
                observations_arm_a = observationsA,
                observations_arm_b = observationsB,
                guard_attempts = guardAttempts,
                historical_t34_reference = historical
            });

            Write(resultsDirectory, "metrics.json", new
            {
                primary_metric_name = "gold_source_match_rate",
                primary_metric_scope = "6 показов панели: 2 экзамена + 4 контроля; один обученный получатель на оба плеча",
                arm_a_gold_accuracy = armA.GoldAccuracy,
                arm_b_gold_accuracy = armB.GoldAccuracy,
                gold_accuracy_delta = armB.GoldAccuracy - armA.GoldAccuracy,
                degeneracy_threshold_all = degeneracyAll.rate,
                degeneracy_threshold_all_strategy = degeneracyAll.strategy,
                arm_a_exam_gold_accuracy = armA.ExamGoldAccuracy,
                arm_b_exam_gold_accuracy = armB.ExamGoldAccuracy,
                degeneracy_threshold_exam = degeneracyExam.rate,
                degeneracy_threshold_exam_strategy = degeneracyExam.strategy,
                arm_a_supported_source_rate = armA.SupportedSourceRate,
                arm_b_supported_source_rate = armB.SupportedSourceRate,
                arm_a_unsupported_source_ids = armA.TotalUnsupportedSourceIds,
                arm_b_unsupported_source_ids = armB.TotalUnsupportedSourceIds,
                arm_a_blocked_covered_claims = armA.TotalBlockedCoveredClaims,
                arm_b_blocked_covered_claims = armB.TotalBlockedCoveredClaims,
                arm_a_lawful_missing_evidence_cases = armA.LawfulMissingEvidenceCases,
                arm_b_lawful_missing_evidence_cases = armB.LawfulMissingEvidenceCases,
                arm_a_mean_learned_confidence = armA.MeanLearnedConfidence,
                arm_b_mean_learned_confidence = armB.MeanLearnedConfidence,
                arm_a_wall_time_ms = armA.WallTimeMs,
                arm_b_wall_time_ms = armB.WallTimeMs,
                arm_a_allocated_bytes = armA.AllocatedBytes,
                arm_b_allocated_bytes = armB.AllocatedBytes,
                learner_calls_planned = 12,
                learner_calls_actual = armA.LearnerCalls + armB.LearnerCalls,
                guard_attempts_planned = 2,
                guard_attempts_actual = guardAttempts.Length,
                guard_attempts_extra_note = "Оба стражевых случая предъявлены в обоих плечах, потому что контроль требует равного отказа; лишние попытки не доходят до обученного получателя и модельных вызовов не добавляют.",
                historical_t34_calls = historical.Length,
                training_runs = 1,
                training_lessons = learner.Manifest.TrainingExampleCount,
                neural_weight_updates = (int?)null,
                neural_weight_updates_note = "Не применяется: обучается память ближайших соседей.",
                total_wall_time_ms = totalStopwatch.Elapsed.TotalMilliseconds
            });

            // --- Step 12. The status ---------------------------------------------
            // The training comparison is valid: the trained memory is nonzero, both arms
            // use one and the same memory and panel, one factor differs.
            var validity = learner.Manifest.TrainingExampleCount > 0 && armA.LearnerCalls == 6 && armB.LearnerCalls == 6
                ? "VALID_FOR_NAMED_UNIT"
                : "INVALID_INCOMPLETE_COMPARISON";

            // The hypothesis is supported if the correction of the input binding gave
            // a measured gain in the named reading above the threshold of degeneration.
            var hypothesis = validity == "VALID_FOR_NAMED_UNIT" && armB.GoldAccuracy > armA.GoldAccuracy && armB.GoldAccuracy > degeneracyAll.rate
                ? "SUPPORTED_FOR_NAMED_METRIC"
                : "OPEN";

            WriteStatus(resultsDirectory, "COMPLETED", validity, hypothesis,
                $"Плечо A {armA.GoldAccuracy:0.###}, плечо B {armB.GoldAccuracy:0.###}, порог вырождения {degeneracyAll.rate:0.###}.",
                totalStopwatch.Elapsed.TotalMilliseconds);

            Log($"Готово. Плечо A попаданий {armA.GoldMatches}/{armA.Presentations}, "
                + $"плечо B попаданий {armB.GoldMatches}/{armB.Presentations}, "
                + $"порог вырождения {degeneracyAll.rate:0.###} ({degeneracyAll.strategy}).");

            WriteRunLog(resultsDirectory);
            return 0;
        }
        catch (Exception ex)
        {
            // A failure is saved as text, as the stage and as a nonzero exit code.
            Log($"ЭТАП НЕ ЗАВЕРШЁН: {ex.GetType().Name}: {ex.Message}");
            Log(ex.StackTrace ?? "стек недоступен");
            WriteStatus(resultsDirectory, "FAILED", "UNKNOWN", "OPEN", ex.Message, 0.0);
            WriteRunLog(resultsDirectory);
            return 3;
        }
    }

    // One run of an arm: six showings of the panel through the typed flow.
    private static ArmResult RunArm(
        string arm,
        ContextBindingMode binding,
        KnnLogicalUnit<Ctx, Pkt[]> learner,
        Ctx canonicalSubstitute,
        PanelCase[] panel,
        out Observation[] observations)
    {
        // The bridge and the flow are assembled anew for every arm: there is one trained memory.
        var bridge = new ContextKnnUnitBridge(learner, binding, canonicalSubstitute);
        var flow = new ContextPacketFlow(bridge);

        var collected = new List<Observation>(panel.Length);
        var stopwatch = Stopwatch.StartNew();
        var allocationBefore = GC.GetAllocatedBytesForCurrentThread();
        var learnerCalls = 0;

        foreach (var panelCase in panel)
        {
            // The actual input of a showing: only the accepted decisions of this task.
            var actualInput = MakeContext($"ctx_{panelCase.CaseId}", panelCase.Decisions);

            var request = new LogicalFlowRequest<Ctx>(
                $"p8801-{arm}-{panelCase.CaseId}",
                ContextPacketFlow.FlowId,
                ContextPacketFlow.ScenarioId,
                actualInput,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>(StringComparer.Ordinal));

            var result = flow.ExecuteAsync(request).GetAwaiter().GetResult();
            learnerCalls++;

            // A refusal of the flow is an observation too: it is recorded as it is, without a zero accuracy.
            if (!result.IsSuccess)
            {
                collected.Add(new Observation(
                    arm, panelCase.CaseId, panelCase.Kind, panelCase.Decisions,
                    bridge.LastInputSeenByLearner?.DecisionsMade ?? [],
                    [], panelCase.GoldSourceId, false, false,
                    "flow_refused", 0, [], 0.0, "refused", $"{result.ErrorCode}: {result.ErrorMessage}"));
                continue;
            }

            var guard = flow.LastGuardOutcome!;
            var returnedSources = guard.GuardedPackets.SelectMany(packet => packet.SourceIds ?? []).Distinct(StringComparer.Ordinal).ToArray();
            var supportedSet = new HashSet<string>(panelCase.Decisions, StringComparer.Ordinal);

            collected.Add(new Observation(
                arm,
                panelCase.CaseId,
                panelCase.Kind,
                panelCase.Decisions,
                bridge.LastInputSeenByLearner?.DecisionsMade ?? [],
                returnedSources,
                panelCase.GoldSourceId,
                returnedSources.Length == 1 && string.Equals(returnedSources[0], panelCase.GoldSourceId, StringComparison.Ordinal),
                returnedSources.All(supportedSet.Contains),
                guard.GuardedPackets.Length == 0 ? "no_packet" : guard.GuardedPackets[0].CoverageStatus,
                guard.BlockedCoveredClaimCount,
                guard.UnsupportedSourceIds,
                flow.LastConfidence,
                result.Value!.OverallVerdict,
                result.Value!.FinalHumanResult));
        }

        stopwatch.Stop();
        var allocationAfter = GC.GetAllocatedBytesForCurrentThread();
        observations = [.. collected];

        var examRows = collected.Where(row => row.Kind == "exam").ToArray();

        return new ArmResult(
            arm,
            binding == ContextBindingMode.InputErasure ? "input_erasure_canonical_substitute" : "actual_request_context",
            collected.Count,
            collected.Count(row => row.GoldSourceMatch),
            collected.Count == 0 ? 0.0 : (double)collected.Count(row => row.GoldSourceMatch) / collected.Count,
            collected.Count(row => row.AllSourcesSupportedByActualInput),
            collected.Count == 0 ? 0.0 : (double)collected.Count(row => row.AllSourcesSupportedByActualInput) / collected.Count,
            examRows.Length,
            examRows.Count(row => row.GoldSourceMatch),
            examRows.Length == 0 ? 0.0 : (double)examRows.Count(row => row.GoldSourceMatch) / examRows.Length,
            collected.Sum(row => row.UnsupportedSourceIds.Length),
            collected.Sum(row => row.BlockedCoveredClaims),
            collected.Count(row => row.CoverageStatusAfterGuard == "missing_evidence"),
            collected.Count == 0 ? 0.0 : collected.Average(row => row.LearnedConfidence),
            stopwatch.Elapsed.TotalMilliseconds,
            Math.Max(0, allocationAfter - allocationBefore),
            learnerCalls);
    }

    // The guard attempts: both cases in both arms; none reaches the recipient.
    private static object[] RunGuards(KnnLogicalUnit<Ctx, Pkt[]> learner, Ctx canonicalSubstitute)
    {
        var attempts = new List<object>();

        foreach (var binding in new[] { ContextBindingMode.InputErasure, ContextBindingMode.ActualContext })
        {
            var armName = binding == ContextBindingMode.InputErasure ? "A" : "B";

            // Case 1: an empty list of accepted decisions.
            var emptyBridge = new ContextKnnUnitBridge(learner, binding, canonicalSubstitute);
            var emptyResult = emptyBridge.ExecuteAsync(new LogicalUnitRequest<Ctx>(
                $"p8801-guard-empty-{armName}", "unit-p8801-context-knn-bridge-v1", "transition_domain_splitter",
                "phase3_to_phase4_transition", MakeContext("ctx_guard_empty", []),
                new LogicalExecutionFlags(), new Dictionary<string, object>(StringComparer.Ordinal)))
                .GetAwaiter().GetResult();

            attempts.Add(new
            {
                arm = armName,
                guard_case = "empty_decisions",
                refused = !emptyResult.IsSuccess,
                error_code = emptyResult.IsSuccess ? "" : emptyResult.ErrorCode,
                error_message = emptyResult.IsSuccess ? "" : emptyResult.ErrorMessage,
                rejected_before_learner = emptyBridge.RejectedBeforeLearnerCount == 1,
                learner_saw_input = emptyBridge.LastInputSeenByLearner is not null
            });

            // Case 2: the pinned context with the carry-over of the context switched off.
            var flagBridge = new ContextKnnUnitBridge(learner, binding, canonicalSubstitute);
            var flagResult = flagBridge.ExecuteAsync(new LogicalUnitRequest<Ctx>(
                $"p8801-guard-flag-{armName}", "unit-p8801-context-knn-bridge-v1", "transition_domain_splitter",
                "phase3_to_phase4_transition", canonicalSubstitute,
                new LogicalExecutionFlags { UseContextCarryForward = false },
                new Dictionary<string, object>(StringComparer.Ordinal)))
                .GetAwaiter().GetResult();

            attempts.Add(new
            {
                arm = armName,
                guard_case = "carry_forward_disabled",
                refused = !flagResult.IsSuccess,
                error_code = flagResult.IsSuccess ? "" : flagResult.ErrorCode,
                error_message = flagResult.IsSuccess ? "" : flagResult.ErrorMessage,
                rejected_before_learner = flagBridge.RejectedBeforeLearnerCount == 1,
                learner_saw_input = flagBridge.LastInputSeenByLearner is not null
            });
        }

        return [.. attempts];
    }

    // Three reference calls of the historical splitter: without training and without
    // a full run of T35. Their outputs lie separately from the trained answers.
    private static object[] RunHistoricalT34()
    {
        var unit = new T34TransitionDomainSplitterUnit();

        // Input 1 is the pinned context of the product as it is.
        var canonical = T34PhaseTransitionProof.BuildPhaseContextPacket();

        // Input 2 is the same context without the decision about a dynamic topology.
        var decisionAbsent = canonical with
        {
            DecisionsMade = [.. canonical.DecisionsMade.Where(decision => !decision.Contains("dynamic", StringComparison.OrdinalIgnoreCase))]
        };

        // Input 3 is the opposite decision instead of a dynamic topology.
        var opposite = canonical with
        {
            DecisionsMade = ["Runtime topology must be a static linear runtime pipeline."]
        };

        var cases = new (string Name, Ctx Input)[]
        {
            ("canonical", canonical),
            ("decision_absent", decisionAbsent),
            ("opposite_decision", opposite)
        };

        var rows = new List<object>(cases.Length);

        foreach (var (name, input) in cases)
        {
            var result = unit.ExecuteAsync(new LogicalUnitRequest<Ctx>(
                $"p8801-historical-{name}", T34TransitionDomainSplitterUnit.Id, T34TransitionDomainSplitterUnit.Role,
                T34TransitionDomainSplitterUnit.DomainTag, input,
                new LogicalExecutionFlags(), new Dictionary<string, object>(StringComparer.Ordinal)))
                .GetAwaiter().GetResult();

            rows.Add(new
            {
                input_case = name,
                input_decision_count = input.DecisionsMade.Length,
                succeeded = result.IsSuccess,
                packet_count = result.IsSuccess ? result.Value!.Output.Length : 0,
                returned_confidence = result.IsSuccess ? result.Value!.Confidence : 0.0,
                returned_confidence_note = "Это закреплённая в коде постоянная, а не измеренная точность.",
                first_packet_sources = result.IsSuccess ? result.Value!.Output[0].SourceIds : [],
                all_source_ids = result.IsSuccess
                    ? result.Value!.Output.SelectMany(packet => packet.SourceIds).ToArray()
                    : []
            });
        }

        return [.. rows];
    }

    // The threshold of degeneration: the best constant strategy on the same panel.
    private static (double rate, string strategy) DegeneracyThreshold(PanelCase[] panel)
    {
        // An empty panel has no threshold.
        if (panel.Length == 0)
            return (0.0, "панель пуста");

        // For every possible constant answer we count the share of hits.
        var best = panel
            .Select(candidate => candidate.GoldSourceId)
            .Distinct(StringComparer.Ordinal)
            .Select(constantAnswer => new
            {
                Answer = constantAnswer,
                Hits = panel.Count(row => string.Equals(row.GoldSourceId, constantAnswer, StringComparison.Ordinal))
            })
            .OrderByDescending(row => row.Hits)
            .First();

        return ((double)best.Hits / panel.Length,
            $"всегда отвечать «{best.Answer}»: {best.Hits} из {panel.Length}");
    }

    // One lesson: an input with decisions and exactly one expected packet.
    private static LogicalKnnTrainingExample<Ctx, Pkt[]> MakeLesson(string id, string[] decisions, string goldSource)
    {
        return new LogicalKnnTrainingExample<Ctx, Pkt[]>(
            id,
            MakeContext($"ctx_{id}", decisions),
            [new Pkt(
                $"td_{id}_runtime_orchestration_decision",
                "runtime_orchestration_decision",
                "covered",
                "Решение о топологии исполнения переносится в фазу реализации.",
                "Пакет несёт ровно то решение, которое присутствует во входе.",
                [goldSource])],
            ["DECLARE", "VALIDATE_OP", "BRANCH", "RETURN"],
            ["phase3_to_phase4_transition"],
            [$"evidence_{id}"]);
    }

    // An interphase context with the pinned upper and lower phases.
    private static Ctx MakeContext(string packetId, string[] decisions)
    {
        return new Ctx(packetId, "Phase 3 - Technical Design", "Phase 4 - Implementation", decisions, [], [], [], []);
    }

    // Preflight: the fingerprints of the copied files and of their product originals.
    private static object BuildPreflight(string hostRoot)
    {
        // The root of the product is computed from the directory of the host of the experiment.
        var productRoot = Path.GetFullPath(Path.Combine(hostRoot, "..", "..", ".."));

        var pairs = new (string Copy, string Original)[]
        {
            ("src/CopiedOperationResult.cs", "00.Core/OperationResult.cs"),
            ("src/CopiedProductLogic.cs", "00.Core/LogicalContracts.cs"),
            ("src/CopiedProductLogic.cs", "21.AgentInfrastructure/Logical/KnnLogicalUnit.cs"),
            ("src/CopiedProductLogic.cs", "21.AgentInfrastructure/Logical/IKnnAnswerSnapshot.cs"),
            ("src/CopiedT34Mechanism.cs", "35.ExperimentsV2/LogicalFlow/T34TransitionDomainSplitterUnit.cs"),
            ("src/CopiedT34Mechanism.cs", "35.ExperimentsV2/Experiments/T34PhaseTransitionProof.cs"),
            ("src/ContextKnnUnitBridge.cs", "НОВЫЙ КОД ОПЫТА, оригинала нет"),
            ("Program.cs", "НОВЫЙ КОД ОПЫТА, оригинала нет")
        };

        var rows = pairs.Select(pair => new
        {
            copy_path = pair.Copy,
            copy_sha256 = Sha256OfFile(Path.Combine(hostRoot, pair.Copy)),
            original_path = pair.Original,
            original_sha256 = pair.Original.StartsWith("НОВЫЙ", StringComparison.Ordinal)
                ? "не применяется"
                : Sha256OfFile(Path.Combine(productRoot, pair.Original))
        }).ToArray();

        return new
        {
            host_root = hostRoot,
            product_root = productRoot,
            note = "Отпечатки закреплены до первого вызова обучаемого получателя. "
                 + "Копия и оригинал — разные файлы, поэтому их отпечатки не равны: "
                 + "совпадать обязано содержимое перенесённых участков, а не весь файл.",
            files = rows
        };
    }

    // The fingerprint of a file: a readable hexadecimal representation.
    private static string Sha256OfFile(string path)
    {
        // An absent file is denoted directly, without an invented fingerprint.
        if (!File.Exists(path))
            return "файл не найден";

        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    // The way up from the directory of the assembly to the directory of the host of the experiment.
    private static string FindHostRoot(string startDirectory)
    {
        var directory = new DirectoryInfo(startDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Experiment.csproj")))
                return directory.FullName;
            directory = directory.Parent;
        }

        // If the project is not found, we return the original directory: the paths will stay
        // visible in the raw data and will not be replaced by a guess.
        return startDirectory;
    }

    // Writing one file of raw data.
    private static void Write(string directory, string fileName, object payload)
    {
        File.WriteAllText(Path.Combine(directory, fileName), JsonSerializer.Serialize(payload, JsonOptions), new UTF8Encoding(false));
    }

    // Writing the separate statuses of the execution, of the validity of the training and of the hypothesis.
    private static void WriteStatus(string directory, string execution, string validity, string hypothesis, string note, double totalMs)
    {
        Write(directory, "status.json", new
        {
            experiment = "P88 / P8801",
            subcase = "P88.1",
            domain_profile = "D08",
            execution_status = execution,
            learning_validity = validity,
            hypothesis_status = hypothesis,
            note,
            total_wall_time_ms = totalMs,
            executor_model = "не раскрыто платформой",
            reviewer_model = "не выполнялась"
        });
    }

    // The journal of the run onto the screen and into a file.
    private static void Log(string line)
    {
        var stamped = $"[{DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss}Z] {line}";
        RunLog.Add(stamped);
        Console.WriteLine(stamped);
    }

    // Saving the journal of the run next to the raw data.
    private static void WriteRunLog(string directory)
    {
        File.WriteAllLines(Path.Combine(directory, "run.log"), RunLog, new UTF8Encoding(false));
    }
}
