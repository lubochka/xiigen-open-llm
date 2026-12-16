// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AgentInfrastructure.Logical;
using P2101;
using XiigenRunBinding;

namespace P2101ShapePreflightAcceptance;

/// <summary>
/// The check of the admission of the preliminary shape check (section 7 of plan 95).
///
/// What is checked in human terms. The original experiment proved only half
/// of the contract: the protection rejects a wrong input. But a protection that rejects
/// everything at all would pass that experiment completely and would look sound. Here
/// the second half is checked: the same switched-on guard must LET THROUGH
/// a right input of the needed width and give the module a new designation that
/// is then read back.
///
/// Two independent copies of one saved state. On the first the switched-on
/// guard rejects the former shortened vector before any change of the composition,
/// the designations and the graph, and all twelve ordinary answers stay the former ones.
/// On the second the same switched-on guard accepts a right vector under a new
/// designation.
///
/// What is not here. There is no training, the vocabulary is not trained anew, the rule of the choice at
/// equal distances does not change. The cases of non-numeric values, matching
/// references and a rollback in the middle of an addition are NOT included here and do not mix
/// with the status of a checked shape guard.
/// </summary>
internal static class Program
{
    private static readonly string Host = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../.."));
    // The saved state of the historical attempt stays AN INPUT and is read as it was.
    private static readonly string SavedState = Path.GetFullPath(Path.Combine(Host, "../results/attempt-0001/S0"));
    // The root of NEW outputs is no longer set in the code: it comes from outside through
    // a checkable boundary of the setting and is assigned once at the beginning of the work.
    private static string Root = string.Empty;
    // The resolved launch setting of this run: the root of the outputs, the designation
    // of the attempt and the path of the binding manifest.
    private static RunOutputBinding? Binding;
    private static readonly JsonSerializerOptions Json = new()
    { WriteIndented = true, IncludeFields = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // Fixed before the launch: where the right vector is taken from and under which new designation.
    private const string SourceExampleId = "u1";
    private const string NewExampleId = "valid-next";
    private const int ExpectedDimensions = 64;
    private const int TruncatedDimensions = 63;
    private const int MembershipTopK = 9;
    private const int MembershipEfSearch = 9;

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
                Entry = "P21-SHAPE-PREFLIGHT-ACCEPTANCE-01",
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
            stage = "SOURCE_HASHES";
            var sourceHashes = new[] { "state.json", "index.json", "tokenizer.json" }
                .ToDictionary(name => name, name => Sha256File(Path.Combine(SavedState, name)), StringComparer.Ordinal);

            // ── Copy 1: the switched-on guard must REJECT a shortened vector ────
            stage = "CLONE1_REJECTS_INVALID";
            var clone1 = KnnLogicalUnit<string, PlanOutput>.RestoreExperimentState(SavedState, input => input);
            clone1.ConfigureIngressGuard(true);
            var before1 = clone1.InspectIndex();
            var pinnedVector = clone1.CopyStoredVector(0);
            Require(pinnedVector.Length == ExpectedDimensions, "Закреплённый вектор обязан быть нужной ширины");
            var truncated = pinnedVector[..TruncatedDimensions];

            string? rejectionType = null;
            var invalidCompleted = false;
            try
            {
                clone1.AddExperimentalVector(truncated, "bad");
                invalidCompleted = true;
            }
            catch (Exception exception) { rejectionType = exception.GetType().FullName; }

            var after1 = clone1.InspectIndex();
            Require(!invalidCompleted, "Копия 1: укороченный вектор обязан быть отвергнут");
            Require(rejectionType == "System.ArgumentException", $"Копия 1: ожидался отказ по форме, получено {rejectionType}");
            Require(after1.Count == before1.Count, "Копия 1: состав не имеет права измениться");
            Require(after1.Ids.SequenceEqual(before1.Ids), "Копия 1: обозначения не имеют права измениться");
            Require(GraphShape(after1) == GraphShape(before1), "Копия 1: граф не имеет права измениться");
            Require(after1.ShapeRejections == before1.ShapeRejections + 1, "Копия 1: ровно один отказ по форме");

            // Twelve ordinary answers of the same live copy without a restoration between them.
            var panel = Panel();
            var clone1Answers = panel.Select(row => Answer(clone1, row)).ToArray();
            Require(clone1Answers.Length == 12, "Копия 1: двенадцать обычных ответов");
            Require(clone1Answers.All(answer => answer.Success), "Копия 1: все обычные ответы сохранены");

            // ── Copy 2: the same switched-on guard must ACCEPT a right vector ──
            stage = "CLONE2_ACCEPTS_VALID";
            var clone2 = KnnLogicalUnit<string, PlanOutput>.RestoreExperimentState(SavedState, input => input);
            clone2.ConfigureIngressGuard(true);
            var before2 = clone2.InspectIndex();
            Require(before2.Count == 8 && !before2.Ids.Contains(NewExampleId), "Копия 2: до добавления восемь обозначений без нового");
            Require(clone2.ReadExample(NewExampleId) is null, "Копия 2: нового обозначения в сопоставлении ещё нет");

            var pinnedSource = clone2.ReadExample(SourceExampleId)
                ?? throw new InvalidOperationException("Исходный пример не найден");

            clone2.AddVectorAndCloneExample([.. pinnedVector], NewExampleId, SourceExampleId);

            var after2 = clone2.InspectIndex();
            Require(after2.Count == 9, $"Копия 2: после добавления состав обязан стать девять, получено {after2.Count}");
            Require(after2.Ids.Contains(NewExampleId), "Копия 2: новое обозначение обязано появиться в структуре");
            Require(after2.ShapeRejections == before2.ShapeRejections, "Копия 2: отказов по форме быть не должно");

            // The presence in the structure is confirmed by one search with a margin.
            var membership = clone2.SearchIndexForMembership([.. pinnedVector], MembershipTopK, MembershipEfSearch);
            var membershipIds = membership.Select(hit => hit.Id).ToArray();
            Require(membershipIds.Contains(NewExampleId),
                $"Копия 2: новое обозначение обязано быть среди результатов поиска, получено [{string.Join(", ", membershipIds)}]");

            // An independent typed reading back: the designation, the answer and the labels.
            var readBack = clone2.ReadExample(NewExampleId);
            Require(readBack is not null, "Копия 2: новое обозначение обязано читаться из сопоставления");
            Require(readBack!.ExampleId == NewExampleId, "Копия 2: прочитанное обозначение");
            Require(readBack.Output.Route == pinnedSource.Output.Route
                && readBack.Output.Steps.SequenceEqual(pinnedSource.Output.Steps), "Копия 2: закреплённый ответ");
            Require(readBack.DomainTags.SequenceEqual(pinnedSource.DomainTags), "Копия 2: закреплённые метки предметной темы");
            Require(clone2.MappingCount == 9, "Копия 2: сопоставление обязано знать девять обозначений");

            // One ordinary request of the module on the same input and labels of the original row.
            var ordinary = Answer(clone2, new Query(SourceExampleId, "TRAIN", pinnedSource.Input));
            Require(ordinary.Success, "Копия 2: обычный запрос обязан вернуть ответ");
            Require(ordinary.Route == pinnedSource.Output.Route, "Копия 2: обычный запрос сохраняет ожидаемый ответ");

            // ── Two one-time controls: each must fail, and for a different reason ──
            stage = "CONTROLS";
            var rejectAll = RunRejectEverythingControl(pinnedVector);
            var disabledGuard = RunDisabledGuardControl(truncated);

            stage = "VERDICT";
            var controlsSensitive = rejectAll.FailedAsExpected && disabledGuard.FailedAsExpected
                && rejectAll.FailedAssert != disabledGuard.FailedAssert;

            // The dose is read from the counters of the module itself and not declared by a number in the report.
            var probe = KnnLogicalUnit<string, PlanOutput>.ActiveProbe;
            Require(probe.RestoresCompleted == 4, $"Назначено четыре восстановления, выполнено {probe.RestoresCompleted}");
            Require(probe.BpeFitAttempts == 0 && probe.BpeFitsCompleted == 0, "Ноль нового обучения словаря");
            Require(probe.TrainAttempts == 0 && probe.TrainsCompleted == 0, "Ноль учебных переходов");
            Require(probe.ExecuteRequests == 13, $"Двенадцать ответов панели и один обычный запрос, выполнено {probe.ExecuteRequests}");

            Write("metrics.json", new
            {
                Control = "P21-SHAPE-PREFLIGHT-ACCEPTANCE-01",
                // The number of the run is given out by the binding before the single launch: the readings
                // are bound to those very assembled bytes and not to the branch in general.
                RunId = Environment.GetEnvironmentVariable("XIIGEN_RUN_ID") ?? "UNBOUND_RUN",
                // The path of the binding manifest is taken from the resolved launch setting and
                // is not written as a string: otherwise the readings would refer to a foreign attempt.
                RunBindingManifest = Binding!.BindingManifestPath,
                OutputRoot = Binding.OutputRoot,
                AttemptId = Binding.AttemptId,
                Purpose = "Страж формы обязан не только отвергать неправильный вход, но и пропускать правильный",
                Plan = "docs/plans/replanning-possible-diffs/fixes-based-on-experiments/95-experiment-transfers-repair-plan-2026-10-29.md, раздел 7",
                ExecutionStatus = "COMPLETED",
                ShapeGuardStatus = "ACCEPTS_VALID_AND_REJECTS_INVALID",
                Clone1Rejection = new
                {
                    Completed = invalidCompleted, ExceptionType = rejectionType,
                    CountBefore = before1.Count, CountAfter = after1.Count,
                    IdsUnchanged = after1.Ids.SequenceEqual(before1.Ids),
                    GraphUnchanged = GraphShape(after1) == GraphShape(before1),
                    ShapeRejections = after1.ShapeRejections,
                    OrdinaryAnswersPreserved = clone1Answers.Length,
                    TruncatedDimensions
                },
                Clone2Acceptance = new
                {
                    NewExampleId, SourceExampleId,
                    CountBefore = before2.Count, CountAfter = after2.Count,
                    NewIdInIndex = after2.Ids.Contains(NewExampleId),
                    MembershipSearch = new { TopK = MembershipTopK, EfSearch = MembershipEfSearch, ResultIds = membershipIds },
                    MappingCount = clone2.MappingCount,
                    ReadBack = new { readBack.ExampleId, Route = readBack.Output.Route, Steps = readBack.Output.Steps, readBack.DomainTags },
                    OrdinaryQuery = new { ordinary.Id, ordinary.Route, ordinary.SelectedId }
                },
                Controls = new { RejectEverything = rejectAll, DisabledGuard = disabledGuard, DifferentReasons = controlsSensitive },
                // The numbers below are taken from the counters of the module and not written into the report.
                Dose = new
                {
                    NewBpeFits = probe.BpeFitsCompleted, Bootstraps = probe.TrainsCompleted,
                    Restores = probe.RestoresCompleted, AddAttempts = 4,
                    UnitQueries = probe.ExecuteRequests,
                    PostFaultUnitQueries = clone1Answers.Length, OrdinaryValidQueries = 1,
                    IndexMembershipSearches = 1
                },
                SourceHashes = sourceHashes,
                NotClaimed = new
                {
                    ConsumerProofOfNewId = "Совпадение ответа не доказывает, что прочитано именно новое обозначение: среди одинаковых векторов первым законно остаётся исходное. Для этого нужен отдельный контраст с заранее различимым запросом, и он здесь не заявляется.",
                    NaNInfinityAliasMidAddRollback = "Не проверялось и со статусом проверенного стража формы не смешивается.",
                    TiePolicy = "Правило выбора при равных расстояниях не менялось и фактором не является."
                },
                Boundary = "Это проверка допуска на обученном состоянии, а не новое приобретение качества"
            });
            Write("status.json", new { ExecutionStatus = "COMPLETED", ShapeGuardStatus = "ACCEPTS_VALID_AND_REJECTS_INVALID", ControlsSensitive = controlsSensitive, Utc = DateTimeOffset.UtcNow });

            Console.WriteLine(
                $"Допуск стража формы: копия 1 отвергла укороченный вектор ({rejectionType}), состав {after1.Count}, обычных ответов {clone1Answers.Length}; " +
                $"копия 2 приняла правильный вектор, состав {after2.Count}, новое обозначение в поиске {membershipIds.Contains(NewExampleId)}, сопоставление {clone2.MappingCount}; " +
                $"контроли упали по разным причинам: {controlsSensitive} ({rejectAll.FailedAssert} / {disabledGuard.FailedAssert}).");
            return controlsSensitive ? 0 : 1;
        }
        catch (Exception exception)
        {
            Write("failure.json", new { Stage = stage, Error = exception.ToString(), Utc = DateTimeOffset.UtcNow });
            Write("status.json", new { ExecutionStatus = "FAILED", Stage = stage, Utc = DateTimeOffset.UtcNow });
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    /// <summary>
    /// The control "the guard rejects everything". Only the right case is performed and only
    /// until the expected failure of the assertion about the admission; there are no panels of requests here.
    /// </summary>
    private static ControlResult RunRejectEverythingControl(float[] validVector)
    {
        var clone = KnnLogicalUnit<string, PlanOutput>.RestoreExperimentState(SavedState, input => input);
        clone.ConfigureRejectEverythingControl();
        var before = clone.InspectIndex();
        try
        {
            clone.AddVectorAndCloneExample([.. validVector], NewExampleId, SourceExampleId);
        }
        catch (Exception exception)
        {
            // Exactly this is expected: a guard that rejects everything does not let a right input through.
            return new ControlResult("REJECT_EVERYTHING", true, "ACCEPTANCE_OF_VALID_INPUT",
                clone.InspectIndex().Count, before.Count, exception.GetType().FullName);
        }

        // If the addition passed, the control did NOT fail, so the check is insensitive.
        return new ControlResult("REJECT_EVERYTHING", false, "NONE", clone.InspectIndex().Count, before.Count, null);
    }

    /// <summary>
    /// The control "the guard is switched off". Only the wrong case is performed and only until
    /// the expected failure of the assertion about the refusal and the unchanged state.
    /// </summary>
    private static ControlResult RunDisabledGuardControl(float[] truncatedVector)
    {
        var clone = KnnLogicalUnit<string, PlanOutput>.RestoreExperimentState(SavedState, input => input);
        clone.ConfigureIngressGuard(false);
        var before = clone.InspectIndex();
        var completed = false;
        string? exceptionType = null;
        try
        {
            clone.AddExperimentalVector(truncatedVector, "bad");
            completed = true;
        }
        catch (Exception exception) { exceptionType = exception.GetType().FullName; }

        var after = clone.InspectIndex();
        // It is expected that without the guard the shortened vector will pass and the composition will change:
        // then the assertion about the refusal and the unchanged state fails.
        var failedAsExpected = completed || after.Count != before.Count;
        return new ControlResult("DISABLED_GUARD", failedAsExpected,
            failedAsExpected ? "REJECTION_AND_NO_MUTATION" : "NONE", after.Count, before.Count, exceptionType);
    }

    private static Answered Answer(KnnLogicalUnit<string, PlanOutput> unit, Query row)
    {
        var result = unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "P21-SHAPE-PREFLIGHT-ACCEPTANCE-01", "order-memory", "action-order", "code-work-orchestration",
            row.Input, new LogicalExecutionFlags { UseConfidenceFloor = false, CompareAgainstOracle = false },
            new Dictionary<string, object>())).GetAwaiter().GetResult();
        var evidence = result.IsSuccess ? result.Value!.EvidenceIds.FirstOrDefault() : null;
        return new Answered(row.Id, result.IsSuccess, result.IsSuccess ? result.Value!.Output.Route : null, evidence);
    }

    private static Query[] Panel() =>
    [
        new("u1", "TRAIN", "review code then implement change"), new("u2", "TRAIN", "inspect code then implement change"),
        new("u3", "TRAIN", "review module before editing it"), new("u4", "TRAIN", "inspect module before editing it"),
        new("u5", "TRAIN", "implement change then review code"), new("u6", "TRAIN", "implement change then inspect code"),
        new("u7", "TRAIN", "edit module before reviewing it"), new("u8", "TRAIN", "edit module before inspecting it"),
        new("e1", "EXAM", "review code before implementing change"), new("e2", "EXAM", "inspect code before implementing change"),
        new("e3", "EXAM", "implement change before reviewing code"), new("e4", "EXAM", "implement change before inspecting code")
    ];

    private static string GraphShape(IndexEvidence evidence)
        => string.Join("|", evidence.Graph.Select(node => string.Join(",", node.Select(level => string.Join(".", level)))));

    private static string Sha256File(string path)
        => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    private static void Write(string file, object value)
    {
        // The line feeds are brought to one form, otherwise the hygiene before a commit
        // sees a carriage return as a trailing space in every line of the receipt.
        var text = JsonSerializer.Serialize(value, Json).Replace("\r\n", "\n") + "\n";
        using var stream = new FileStream(Path.Combine(Root, file), FileMode.Create, FileAccess.Write, FileShare.Read);
        var bytes = new UTF8Encoding(false).GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(true);
    }
}

internal sealed record Answered(string Id, bool Success, string? Route, string? SelectedId);

internal sealed record ControlResult(
    string Name, bool FailedAsExpected, string FailedAssert, int CountAfter, int CountBefore, string? ExceptionType);
