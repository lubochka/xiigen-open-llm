// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using P2001;
using XiigenRunBinding;

namespace P2001ReachabilityControl;

/// <summary>
/// The pre-training check of reachability for the experiment about protecting edges (section 6 of plan 95).
///
/// What is checked in human terms. In the original experiment the protection of edges could not
/// show itself: with eight neighbours per eight nodes every node is connected with all
/// the others, the pruning does not fire a single time, and there is nothing to protect. Here the very
/// same trained state is raised from the saved bytes, and the search
/// structure is built anew on the same frozen vectors with two neighbours.
/// Only when the pruning has fired does the question "does the pruning hinder the reachability and
/// does the protection help" become measurable at all.
///
/// What is not here. There is no new training of the vocabulary, the trained vectors do not change,
/// the seed and the search widths are not tuned to a desired answer. If the pruning again
/// does not fire or the protection prevents nothing, it will be recorded so:
/// the hypothesis stays unchecked.
/// </summary>
internal static class Program
{
    private static readonly string Host = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../.."));
    // The historical attempt of the original experiment stays AN INPUT and is read as it was.
    private static readonly string ParentAttempt = Path.GetFullPath(Path.Combine(Host, "../results/attempt-0001"));
    // The root of NEW outputs is no longer set in the code: it comes from outside through
    // a checkable boundary of the setting and is assigned once at the beginning of the work.
    private static string Root = string.Empty;
    // The resolved launch setting of this run: the root of the outputs, the designation
    // of the attempt and the path of the binding manifest.
    private static RunOutputBinding? Binding;
    private static readonly JsonSerializerOptions Json = new()
    { WriteIndented = true, IncludeFields = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // The settings of the rebuilding: assigned by the plan in advance and not changed to fit the result.
    private const int RebuiltM = 2;
    private const int EfConstruction = 64;
    private const int EfSearch = 32;
    private const int Seed = 42;

    private static int Main(string[] args)
    {
        // ── 0. The launch setting is resolved BEFORE a single file is created ────
        // Without an assigned root of outputs the entry does not guess the directory itself: exactly
        // this guessing wrote new outputs into the historical attempt.
        var configuration = RunOutputBinding.Resolve(args);
        if (!configuration.IsSuccess || configuration.Value is null)
        {
            Console.Error.WriteLine($"Настройка запуска не разрешена [{configuration.ErrorCode}]: {configuration.ErrorMessage}");
            return RunOutputBinding.ConfigurationRefusedExitCode;
        }
        Binding = configuration.Value;
        Root = Binding.OutputRoot;
        Directory.CreateDirectory(Root);

        if (Binding.PrintBindingOnly)
        {
            // The self-description mode: resolve the setting, write one receipt
            // by the very same way of writing as all other outputs and exit.
            // The experiment is not performed at that and the training is not called.
            Write("launch-binding.json", new
            {
                Mode = "PRINT_BINDING_ONLY",
                Entry = "P20-REACHABILITY-CONTROL-01",
                OutputRoot = Binding.OutputRoot,
                AttemptId = Binding.AttemptId,
                BindingManifestPath = Binding.BindingManifestPath,
                RunId = Environment.GetEnvironmentVariable("XIIGEN_RUN_ID") ?? "UNBOUND_RUN",
                Utc = DateTimeOffset.UtcNow
            });
            Console.WriteLine($"output-root={Binding.OutputRoot}; attempt-id={Binding.AttemptId}; binding-manifest={Binding.BindingManifestPath}");
            return 0;
        }

        var stage = "ENTRY";
        try
        {
            // ── 1. The fingerprints of all inputs are fixed before the content is read ─────────
            stage = "SOURCE_HASHES";
            var inputs = new[]
            {
                "A-trained/state.json", "A-trained/tokenizer.json", "metrics.json"
            }.ToDictionary(name => name, name => Sha256File(Path.Combine(ParentAttempt, name)), StringComparer.Ordinal);
            var buildInputs = new[]
            {
                "../src/KnnLogicalUnit.cs", "../src/SeededHnswIndex.cs", "../src/GraphEvidence.cs",
                "../src/ExperimentStateAdapter.cs", "src/ReindexedExperimentStateAdapter.cs", "Program.cs"
            }.ToDictionary(name => name, name => Sha256File(Path.GetFullPath(Path.Combine(Host, name))), StringComparer.Ordinal);

            // ── 2. The pinned evidence of the original experiment ──────────────────────
            stage = "READ_PINNED_EVIDENCE";
            using var metrics = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(ParentAttempt, "metrics.json")));
            var armsElement = metrics.RootElement.GetProperty("Arms").EnumerateArray().ToArray();
            var armA = armsElement.Single(arm => arm.GetProperty("Name").GetString() == "A");
            var savedVectors = armA.GetProperty("Vectors").EnumerateArray()
                .Select(vector => vector.EnumerateArray().Select(value => value.GetSingle()).ToArray()).ToArray();
            var savedIds = armA.GetProperty("Graph").GetProperty("StoredIds").EnumerateArray()
                .Select(value => value.GetString()!).ToArray();
            var pinnedRows = armA.GetProperty("After").EnumerateArray().Select(row => new PinnedRow(
                row.GetProperty("Id").GetString()!,
                row.GetProperty("Split").GetString()!,
                row.GetProperty("Input").GetString()!,
                row.GetProperty("QueryVector").EnumerateArray().Select(value => value.GetSingle()).ToArray(),
                row.GetProperty("Gold").GetProperty("Route").GetString()!,
                [.. row.GetProperty("Gold").GetProperty("Steps").EnumerateArray().Select(value => value.GetString()!)])).ToArray();
            Require(savedVectors.Length == 8 && savedIds.Length == 8, "Восемь сохранённых векторов и обозначений");
            Require(pinnedRows.Length == 12, "Двенадцать закреплённых строк панели");

            // The original structure of both arms: exactly its shortcoming is repaired by the rebuilding.
            var originalA = ReadGraphCounters(armA.GetProperty("Graph"));
            var originalB = ReadGraphCounters(armsElement.Single(arm => arm.GetProperty("Name").GetString() == "B").GetProperty("Graph"));

            // ── 3. Two arms on one and the same frozen trained state ────
            stage = "REBUILD_AND_READ";
            var arms = new List<ControlArm>
            {
                RunArm("A", protectEdges: false, savedIds, savedVectors, pinnedRows),
                RunArm("B", protectEdges: true, savedIds, savedVectors, pinnedRows)
            };

            // ── 4. The dose: not a single new training of the vocabulary ────────────────────────
            stage = "DOSE";
            var totalAdds = arms.Sum(arm => arm.IndexAdds);
            var totalExecutes = arms.Sum(arm => arm.ExecuteRequests);
            var totalOracleScans = arms.Sum(arm => arm.OracleScans);
            var totalOracleComparisons = arms.Sum(arm => arm.OracleComparisons);
            var totalBpeFits = arms.Sum(arm => arm.BpeFitAttempts);
            Require(totalBpeFits == 0, "Ноль нового обучения словаря");
            Require(totalAdds == 16, $"Шестнадцать добавлений на восстановление, получено {totalAdds}");
            Require(totalExecutes == 24, $"Двадцать четыре обычных запроса, получено {totalExecutes}");
            Require(totalOracleScans == 24, $"Двадцать четыре независимых полных перебора, получено {totalOracleScans}");
            Require(totalOracleComparisons == 192, $"Сто девяносто два сравнения расстояний эталона, получено {totalOracleComparisons}");

            // ── 5. The verdict: it is read from the counters and not assigned in advance ────
            stage = "VERDICT";
            var rebuiltA = arms[0];
            var rebuiltB = arms[1];
            var pruningTriggered = rebuiltA.ReversePruneDecisions > 0 || rebuiltB.ReversePruneDecisions > 0;
            var protectionPrevented = rebuiltB.PreventedDirectedRemovals;
            var reachabilityComplete = rebuiltA.ReachableIds.Length == 8 && rebuiltB.ReachableIds.Length == 8;

            var hypothesis = !pruningTriggered
                ? "NOT_TESTABLE_PRUNING_NEVER_TRIGGERED"
                : protectionPrevented == 0
                    ? "NOT_SUPPORTED_PROTECTION_PREVENTED_NOTHING"
                    : rebuiltB.ReachableIds.Length > rebuiltA.ReachableIds.Length
                        ? "SUPPORTED_FOR_NAMED_METRIC_REACHABILITY"
                        : "TESTABLE_BUT_NO_REACHABILITY_DIFFERENCE";

            Write("metrics.json", new
            {
                Control = "P20-REACHABILITY-CONTROL-01",
                // The number of the run is given out by the binding before the single launch: the readings
                // are bound to those very assembled bytes and not to the branch in general.
                RunId = Environment.GetEnvironmentVariable("XIIGEN_RUN_ID") ?? "UNBOUND_RUN",
                // The path of the binding manifest is taken from the resolved launch setting and
                // is not written as a string: otherwise the readings would refer to a foreign attempt.
                RunBindingManifest = Binding!.BindingManifestPath,
                OutputRoot = Binding.OutputRoot,
                AttemptId = Binding.AttemptId,
                Purpose = "Сделать проверку обрезки достижимой без повторного обучения словаря",
                Plan = "docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md, раздел 6",
                ExecutionStatus = "COMPLETED",
                HypothesisStatus = hypothesis,
                PruningTriggered = pruningTriggered,
                ProtectionPreventedRemovals = protectionPrevented,
                ReachabilityComplete = reachabilityComplete,
                Rebuilt = new { M = RebuiltM, EfConstruction, EfSearch, Seed, SameForBothArms = true },
                OriginalExperiment = new { A = originalA, B = originalB, M = 8 },
                // An honest reservation: the number of neighbours sets not only the limit of connections but also
                // the spread of levels, the level generator takes its decay from the same number.
                // Therefore the rebuilt hierarchy does NOT match the original one, and the comparison
                // "rebuilt against the original experiment" is incorrect. Correct is only
                // the comparison of two arms inside this control: they have one and the same set
                // of vectors, one seed and one set of levels, and only the protection differs.
                LevelDistributionChangedByNeighbourCount = new
                {
                    OriginalLevels = armA.GetProperty("Graph").GetProperty("Levels")
                        .EnumerateArray().Select(value => value.GetInt32()).ToArray(),
                    RebuiltLevels = arms[0].GeneratedLevels,
                    BothRebuiltArmsShareLevels = arms[0].GeneratedLevels.SequenceEqual(arms[1].GeneratedLevels),
                    Why = "RandomLevel выводит спад из числа соседей: 1/log(m). При m=8 почти все уровни нулевые, при m=2 — геометрические."
                },
                Arms = arms,
                Dose = new
                {
                    NewBpeFits = totalBpeFits, IndexAdds = totalAdds, OrdinaryQueries = totalExecutes,
                    ExactScans = totalOracleScans, OracleDistanceComparisons = totalOracleComparisons,
                    TrainedVectorsChanged = 0
                },
                SourceHashes = inputs,
                BuildHashes = buildInputs,
                Adapter = "Новый диагностический переходник RestoreReindexedExperimentState; штатное восстановление продукта этим не заявляется",
                SourceStateRestoreClaimed = false,
                Boundary = "Это контроль достижимости, а не новый самостоятельный опыт обучения; HOLD исходного опыта не снимается",
                SeedShopping = "Зерно, ширины поиска и число соседей назначены планом до запуска и после просмотра результата не менялись"
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", HypothesisStatus = hypothesis, Stage = "DONE", Utc = DateTimeOffset.UtcNow });

            Console.WriteLine(
                $"Контроль достижимости: обрезка A/B = {rebuiltA.ReversePruneDecisions}/{rebuiltB.ReversePruneDecisions}; " +
                $"защищено рёбер {rebuiltB.ProtectionRegistrations}, предотвращено удалений {protectionPrevented}; " +
                $"достижимо A/B = {rebuiltA.ReachableIds.Length}/{rebuiltB.ReachableIds.Length} из 8; " +
                $"верных ответов A/B = {rebuiltA.CorrectAnswers}/{rebuiltB.CorrectAnswers} из 12; вердикт {hypothesis}.");
            return 0;
        }
        catch (Exception exception)
        {
            Write("failure.json", new { Stage = stage, Error = exception.ToString(), Utc = DateTimeOffset.UtcNow });
            Write("status.json", new { ExecutionStatus = "FAILED", Stage = stage, Utc = DateTimeOffset.UtcNow });
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    /// <summary>One arm: the rebuilding of the structure and an ordinary reading of the same panel.</summary>
    private static ControlArm RunArm(
        string name, bool protectEdges, string[] savedIds, float[][] savedVectors, PinnedRow[] pinnedRows)
    {
        var probe = new ExperimentProbe();
        KnnLogicalUnit<string, OutputCapture>.ActiveProbe = probe;

        var restored = KnnLogicalUnit<string, OutputCapture>.RestoreReindexedExperimentState(
            Path.Combine(ParentAttempt, "A-trained"), savedIds, savedVectors, input => input,
            protectEdges, RebuiltM, EfConstruction, EfSearch, Seed);
        Require(restored.IsSuccess && restored.Value is not null,
            $"Восстановление плеча {name} не удалось: {restored.ErrorCode}: {restored.ErrorMessage}");
        var unit = restored.Value!;

        // Before the reading the designations, the order and the bytes of the vectors themselves are compared.
        var rebuiltVectors = unit.TrainedVectors();
        Require(rebuiltVectors.Length == savedVectors.Length, $"Плечо {name}: число векторов после перестроения");
        for (var index = 0; index < savedVectors.Length; index++)
        {
            Require(rebuiltVectors[index].Length == savedVectors[index].Length, $"Плечо {name}: ширина вектора {index}");
            for (var slot = 0; slot < savedVectors[index].Length; slot++)
                Require(
                    BitConverter.SingleToInt32Bits(rebuiltVectors[index][slot]) == BitConverter.SingleToInt32Bits(savedVectors[index][slot]),
                    $"Плечо {name}: байты вектора {index} на месте {slot} разошлись с источником");
        }
        var evidenceBeforeReading = unit.GraphEvidence();
        Require(evidenceBeforeReading.StoredIds.SequenceEqual(savedIds), $"Плечо {name}: порядок обозначений после перестроения");

        var observations = new List<ControlObservation>();
        foreach (var row in pinnedRows)
        {
            // The ordinary consumer call: the request is built by the same vocabulary from the text.
            var result = unit.ExecuteAsync(new LogicalUnitRequest<string>(
                "P20-REACHABILITY-CONTROL-01", "order-memory", "action-order", "code-work-orchestration",
                row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false },
                new Dictionary<string, object>())).GetAwaiter().GetResult();

            // The pinned vector of the request serves only as a reference of the comparison, it does not go into the choice.
            var capturedQuery = probe.LastQuery.ToArray();
            var queryMatchesPinned = capturedQuery.Length == row.QueryVector.Length
                && capturedQuery.Zip(row.QueryVector).All(pair =>
                    BitConverter.SingleToInt32Bits(pair.First) == BitConverter.SingleToInt32Bits(pair.Second));

            // An independent full enumeration is done AFTER the ordinary answer.
            var oracle = unit.ExactOracle(capturedQuery);
            var actual = result.IsSuccess ? result.Value!.Output : null;
            var correct = actual is not null && actual.Route == row.GoldRoute && actual.Steps.SequenceEqual(row.GoldSteps);

            observations.Add(new ControlObservation(
                row.Id, row.Split, row.Input, actual?.Route, row.GoldRoute, correct,
                result.IsSuccess, result.ErrorCode, queryMatchesPinned,
                probe.LastHits.FirstOrDefault()?.Id, oracle.Id,
                probe.LastHits.FirstOrDefault()?.Id == oracle.Id));
        }

        var evidence = unit.GraphEvidence();
        var serializedBytes = MeasureSerializedBytes(unit, name);

        return new ControlArm(
            name, protectEdges, evidence.Count, evidence.Level0Degrees, evidence.ReachableIds,
            evidence.Level0DirectedEdges, evidence.AllLevelsDirectedEdges,
            evidence.ReversePruneDecisions, evidence.ProtectionRegistrations,
            evidence.PreventedDirectedRemovals, evidence.ActualDirectedRemovals,
            evidence.ForcedParentConnections, evidence.Levels, serializedBytes,
            probe.IndexAddsCompleted, probe.ExecuteRequests, probe.BpeFitAttempts,
            evidence.OracleScans, evidence.OracleComparisons,
            observations.Count(x => x.Correct), observations.Count(x => x.QueryMatchesPinned),
            observations);
    }

    /// <summary>The size of the saved structure in bytes: it is measured and not declared.</summary>
    private static long MeasureSerializedBytes(KnnLogicalUnit<string, OutputCapture> unit, string armName)
    {
        var path = Path.Combine(Root, $"{armName}-rebuilt-index.json");
        unit.SaveRebuiltIndex(path);
        return new FileInfo(path).Length;
    }

    private static GraphCounters ReadGraphCounters(JsonElement graph) => new(
        graph.GetProperty("Count").GetInt32(),
        [.. graph.GetProperty("Level0Degrees").EnumerateArray().Select(value => value.GetInt32())],
        [.. graph.GetProperty("ReachableIds").EnumerateArray().Select(value => value.GetString()!)],
        graph.GetProperty("ReversePruneDecisions").GetInt32(),
        graph.GetProperty("ProtectionRegistrations").GetInt32(),
        graph.GetProperty("PreventedDirectedRemovals").GetInt32(),
        graph.GetProperty("ActualDirectedRemovals").GetInt32());

    private static string Sha256File(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    private static void Write(string file, object value)
    {
        // The line feeds are brought to one form: otherwise the hygiene before a commit
        // sees a carriage return as a trailing space in every line of the receipt.
        var text = JsonSerializer.Serialize(value, Json).Replace("\r\n", "\n") + "\n";
        var path = Path.Combine(Root, file);
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        var bytes = new UTF8Encoding(false).GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(true);
    }
}

internal sealed record PinnedRow(
    string Id, string Split, string Input, float[] QueryVector, string GoldRoute, ImmutableArray<string> GoldSteps);

internal sealed record ControlObservation(
    string Id, string Split, string Input, string? ActualRoute, string GoldRoute, bool Correct,
    bool Success, string ErrorCode, bool QueryMatchesPinned,
    string? NearestId, string ExactNearestId, bool RecallAt1);

internal sealed record ControlArm(
    string Name, bool ProtectEdges, int Count, int[] Level0Degrees, string[] ReachableIds,
    int Level0DirectedEdges, int AllLevelsDirectedEdges,
    int ReversePruneDecisions, int ProtectionRegistrations,
    int PreventedDirectedRemovals, int ActualDirectedRemovals,
    int ForcedParentConnections, int[] GeneratedLevels, long SerializedIndexBytes,
    int IndexAdds, int ExecuteRequests, int BpeFitAttempts,
    int OracleScans, int OracleComparisons,
    int CorrectAnswers, int QueriesMatchingPinnedVector,
    List<ControlObservation> Observations);

internal sealed record GraphCounters(
    int Count, int[] Level0Degrees, string[] ReachableIds,
    int ReversePruneDecisions, int ProtectionRegistrations,
    int PreventedDirectedRemovals, int ActualDirectedRemovals);
