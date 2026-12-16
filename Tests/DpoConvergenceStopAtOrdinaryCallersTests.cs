// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DesignConversionDomain;
using DPO.Models;
using LoRA;
using ModelServer.DesignConversion;
using SemanticCompiler;
using Tokenizer;
using Domain = SemanticCompiler29.Domain;

namespace LlmFromScratch.Tests;

// Checks the stopping of preference training (Direct Preference
// Optimization, DPO) at two ordinary callers: at ingredient training in the
// capability training project and at the training handoff of design conversion.
//
// How this differs from the already published checks of the calculation. The neighbouring sets
// of checks feed ready numbers into the detector itself and into their copy of the loop: they
// prove the arithmetic of the first possible observation and both warnings, but they
// take the effective settings from the check's own literals. Therefore they
// will stay green even if the caller starts passing a different observation
// interval. Here the settings are not named at all: both checks launch
// the real path on an existing small example, read the request that
// the caller actually assembled, and count the steps that the real loop really
// executed. Hence both the step reached and the actual exit reason.
public sealed class DpoConvergenceStopAtOrdinaryCallersTests
{
    // Collects the diagnostic warnings of the product in order to read the reason for
    // finishing in the words of the product itself, not only derive it from the numbers.
    private sealed class CapturingTraceListener : TraceListener
    {
        // The collected warning lines of this run.
        internal List<string> Captured { get; } = new();

        // Trace.TraceWarning arrives here as one finished message.
        public override void WriteLine(string? message)
        {
            // Empty lines of the log format carry no meaning for the check.
            if (!string.IsNullOrEmpty(message))
                Captured.Add(message);
        }

        // A partial write is of no interest to us: the predicate is emitted as a whole line.
        public override void Write(string? message)
        {
        }
    }

    [Fact]
    public async Task IngredientOrdinaryTrainer_ReachesObservationMomentAndRecordsMeasuredExit()
    {
        // The ordinary ingredient training path: the settings are assembled by the capability
        // trainer itself, so the order has neither a step budget nor an observation
        // interval: they are not in the metadata of the request, and its
        // own default values are in effect.
        var topology = BuildTopology();
        var flows = new InMemoryLogicalFlowRegistry();
        var units = new InMemoryLogicalUnitRegistry();
        var checkpointRoot = Path.Combine(
            Path.GetTempPath(),
            $"dpo-stop-ingredient-caller-{Guid.NewGuid():N}");
        var trainer = new DefaultLogicalCapabilityTrainer(
            checkpointRoot,
            admissionAuthority:
                new RecordingLogicalCapabilityTrainingAdmissionAuthority());
        // The request that the ordinary caller actually passed to the training unit.
        LogicalDpoTrainingRequest? observedRequest = null;
        // Each firing is one iteration of the real training loop, that is,
        // one actually executed optimizer step.
        var executedSteps = 0;
        var previousRequestObserver = DefaultLogicalCapabilityTrainer
            .DpoRequestObserverForTesting;
        var previousSinkObserver = LogicalDpoTrainingUnit
            .OptimizerMutationSinkObserverForTesting;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);

        try
        {
            DefaultLogicalCapabilityTrainer.DpoRequestObserverForTesting =
                request => observedRequest = request;
            LogicalDpoTrainingUnit.OptimizerMutationSinkObserverForTesting =
                (_, _) => executedSteps++;

            var result = await trainer.TrainAndRegisterAsync(BuildTrainingRequest(
                "dpo-stop-ingredient-caller-0001",
                "Fix the Figma export quality issue.",
                topology,
                flows,
                units));
            Trace.Flush();
            // The listener is removed BEFORE the collected lines are read: it is shared by the
            // process, and a neighbouring class writing a trace during the enumeration
            // of the list would crash this enumeration by changing the collection. A snapshot
            // as an array fixes exactly what was collected during the run.
            Trace.Listeners.Remove(listener);
            var captured = listener.Captured.ToArray();

            // The small example must really pass, otherwise there is nothing to measure below.
            Assert.True(result.IsSuccess, result.ErrorMessage);
            // If the training order was not assembled at all, training did not start, and
            // there is nothing further to measure: we say this in words, not by a type error.
            Assert.True(
                observedRequest is not null,
                "обычный вызывающий не собрал заказ обучения: обучение не начиналось");
            var request = Assert.IsType<LogicalDpoTrainingRequest>(observedRequest);

            // The effective settings: taken from the actual order of the caller.
            var budget = request.MaxStepCount;
            var interval = request.ConvergenceWindowSteps;
            var threshold = request.ConvergenceThreshold;

            // The convergence check on this path is not switched off by a zero threshold.
            Assert.False(
                LogicalDpoTrainingUnit
                    .ConvergenceDetectionIsDisabledByZeroThreshold(threshold));
            // And the moment of observation comes at least once: the observation
            // interval is no larger than the step budget, so the question of convergence
            // is really put to this run.
            Assert.True(
                interval <= budget,
                $"interval {interval} > budget {budget}: вопрос о сходимости не задаётся ни разу");
            // The product itself considers such a configuration reachable, that is,
            // stopping here is able to shorten the run.
            Assert.False(
                LogicalDpoTrainingUnit.ConvergenceDetectionIsUnreachable(
                    budget,
                    interval,
                    threshold));

            // The step reached: this is how many iterations the loop really executed.
            Assert.InRange(executedSteps, 1, budget);
            // The actual exit reason. This loop can exit before the budget in
            // only one way, by the monitor's answer "it is time to stop",
            // because there is no other exit from the step body. So a smaller number
            // means a stop on convergence, while equality with the budget means
            // exhaustion of the budget. Measured on this harness: the run exited
            // before the budget, that is, it stopped on convergence and saved
            // steps.
            Assert.True(
                executedSteps < budget,
                $"executed {executedSteps} == budget {budget}: прогон не сократился, причина выхода другая");
            // And it exited at the earliest step at which this is possible at all: the monitor
            // answers "it is time" only at the third observation, and an observation
            // comes once per interval. This number is not in the settings: it
            // follows from the contract of the monitor and is measured on a real run.
            Assert.Equal(3 * interval, executedSteps);
            // A second independent count of the same fact: the number of steps that the trainer
            // itself put into its report. One seam alone could be counting the wrong thing.
            Assert.Equal(executedSteps, result.Value!.BatchedDpoStepCount);

            // Why the monitor said "it is time": we read the step receipts that
            // the product itself wrote, and compare the same quantities that the stop
            // guard compares. This distinguishes "the loss hardly changed" from
            // "it exited for another reason", but does NOT distinguish real convergence from
            // a loss that does not move at all: that needs a separate experiment.
            var observedLosses = ReadUnscaledLossesByStep(checkpointRoot);
            Assert.Equal(executedSteps, observedLosses.Length);
            var changes = observedLosses
                .Zip(observedLosses.Skip(1), (previous, next) => MathF.Abs(previous - next))
                .ToArray();
            // The last two comparisons in a row must be below the threshold: precisely
            // this is the stopping rule of the monitor.
            Assert.Equal(executedSteps - 1, changes.Length);
            Assert.All(
                changes.TakeLast(2),
                change => Assert.True(
                    change < threshold,
                    $"изменение потери {change} не меньше порога {threshold}: остановка объяснялась бы иначе"));

            // The loss track measured on this harness: 0.6931472 ->
            // 0.6931422 -> 0.69313693, that is, changes of 5.0e-06 and 5.2e-06 with a
            // threshold of 0.002. The first number is the natural logarithm of two,
            // the value of the loss at a zero margin, when the trained and the reference
            // models almost coincide. So the stop here means "the loss
            // hardly moves at the very start of training", and NOT "the model
            // converged": the threshold of two thousandths is coarser than the training step of this
            // harness by three orders of magnitude. This is what the check pins: comparisons
            // below the threshold, yes; proven convergence of the training, no.

            // For a reachable configuration the product does not complain about convergence. The filter
            // is assembled from the full phrase of this unit with the numbers of precisely this
            // run: such a message cannot come from the neighbouring
            // consumer of the same monitor and does not run together with a budget of 50-59.
            Assert.DoesNotContain(
                captured,
                message => message.Contains(
                    UnreachableWarningPhrase(budget, interval),
                    StringComparison.Ordinal));
        }
        finally
        {
            // A repeated removal is harmless and is needed for the path with an exception.
            Trace.Listeners.Remove(listener);
            DefaultLogicalCapabilityTrainer.DpoRequestObserverForTesting =
                previousRequestObserver;
            LogicalDpoTrainingUnit.OptimizerMutationSinkObserverForTesting =
                previousSinkObserver;
            if (Directory.Exists(checkpointRoot))
                Directory.Delete(checkpointRoot, recursive: true);
        }
    }

    [Fact]
    public async Task DesignConversionOrdinaryHandoff_NeverReachesFirstObservationAndRunsFullBudget()
    {
        // The ordinary training path of design conversion. The step budget is passed by
        // the caller, so the largest permissible one is taken here: this is the
        // case most favourable to stopping that this path allows at all.
        //
        // The honest boundary of this check. The budget is assigned by the check itself, not by
        // a product caller: the own default value of this training
        // handoff equals one step, and it has no product call site
        // at all today: only tests call it. Therefore a change of
        // its default budget does not turn red here; what turns red is a change of the observation
        // interval, for the sake of which the check was written. The conclusion does not depend on
        // the choice of the budget: an interval of twenty-five is larger than any permissible budget
        // from one to five.
        //
        // The check pins today's contract: stopping on this path
        // is unreachable. If the owner decides otherwise (work item 112.1 in
        // the card about the two diseases of the second consumer), the product and this
        // check change together by one decision, and the check is not silently fitted
        // to the new product.
        var record = BuildHandoffRecord();
        var checkpointDirectory = Path.Combine(
            Path.GetTempPath(),
            $"dpo-stop-design-caller-{Guid.NewGuid():N}");
        // The request that the training handoff actually assembled.
        LogicalDpoTrainingRequest? observedRequest = null;
        // Again one firing per one actually executed step.
        var executedSteps = 0;
        var previousRequestObserver = DesignConversionDpoTrainingHandoff
            .TrainingRequestObserverForTesting;
        var previousSinkObserver = LogicalDpoTrainingUnit
            .OptimizerMutationSinkObserverForTesting;
        var listener = new CapturingTraceListener();
        Trace.Listeners.Add(listener);

        try
        {
            DesignConversionDpoTrainingHandoff.TrainingRequestObserverForTesting =
                request => observedRequest = request;
            LogicalDpoTrainingUnit.OptimizerMutationSinkObserverForTesting =
                (_, _) => executedSteps++;

            var handoff = await DesignConversionDpoTrainingHandoff.ExecuteAsync(
                DesignConversionLegalTeacherCapabilityTestFactory.CreateAdmitted(),
                [record],
                new DesignConversionDpoPolicyBaseTestProvider(),
                BuildHandoffTokenizer(),
                checkpointDirectory,
                new LoraConfig
                {
                    Rank = 2,
                    Alpha = 4,
                    Dropout = 0,
                    TargetModules = ["q_proj", "v_proj"]
                },
                maxStepCount: LogicalDpoTrainingUnit.MaximumSupportedMaxStepCount);
            Trace.Flush();
            // The listener is removed before the collected lines are read for the same reason
            // as in the neighbouring check: it is shared by the process.
            Trace.Listeners.Remove(listener);
            var captured = listener.Captured.ToArray();

            // The small example must pass, otherwise there is nothing to measure.
            Assert.True(handoff.IsSuccess, handoff.ErrorMessage);
            // An empty order means that training did not start: for example,
            // the quality gate returned success with zero steps. We say this in words.
            Assert.True(
                observedRequest is not null,
                "передача обучения не собрала заказ: обучение не начиналось");
            var request = Assert.IsType<LogicalDpoTrainingRequest>(observedRequest);

            // The effective settings of this caller: it does not pass the observation
            // interval at all, so the default value of the request record is in effect,
            // while the step budget is limited by the ceiling of the training unit.
            var budget = request.MaxStepCount;
            var interval = request.ConvergenceWindowSteps;
            var threshold = request.ConvergenceThreshold;

            // The threshold is a working one, so this is not the case of a deliberately disabled check.
            Assert.False(
                LogicalDpoTrainingUnit
                    .ConvergenceDetectionIsDisabledByZeroThreshold(threshold));
            // The condition from which the exit reason follows: the first moment of
            // observation lies beyond the budget, so the question of convergence is not
            // asked even once in this run, and even a perfectly
            // flat loss cannot stop it.
            Assert.True(
                budget < interval,
                $"budget {budget} >= interval {interval}: момент наблюдения наступает, и причина выхода другая");
            // The product itself calls such a configuration unreachable.
            Assert.True(
                LogicalDpoTrainingUnit.ConvergenceDetectionIsUnreachable(
                    budget,
                    interval,
                    threshold));

            // The step reached equals the budget: the loop went through it entirely and did not
            // save a single step. Two independent counts of one fact are
            // the report of the training handoff itself and the number of iterations of the real loop.
            Assert.Equal(budget, handoff.Value!.DpoStepCount);
            Assert.Equal(budget, executedSteps);

            // And the product itself spoke of the unreachability with the full phrase of this
            // unit with both numbers. We take "at least one such message" and
            // not "exactly one": the diagnostic listener is shared by the process, while
            // the numbers here come from the caller and cannot be rare.
            // The full phrase at the same time excludes the neighbouring consumer of the same
            // monitor: there it starts with a different name.
            Assert.Contains(
                captured,
                message => message.Contains(
                    UnreachableWarningPhrase(budget, interval),
                    StringComparison.Ordinal));
        }
        finally
        {
            Trace.Listeners.Remove(listener);
            DesignConversionDpoTrainingHandoff.TrainingRequestObserverForTesting =
                previousRequestObserver;
            LogicalDpoTrainingUnit.OptimizerMutationSinkObserverForTesting =
                previousSinkObserver;
            if (Directory.Exists(checkpointDirectory))
                Directory.Delete(checkpointDirectory, recursive: true);
        }
    }

    // The small topology of the ordinary capability training path: one sub-phase
    // that lacks a capability, which is exactly what makes the trainer
    // start.
    private static InMemoryLogicalTopologyRegistry BuildTopology()
    {
        var topology = new InMemoryLogicalTopologyRegistry();
        var subPhase = topology.AddOrUpdateSubPhase(new LogicalSubPhase(
            "4.4",
            "4",
            "Refactoring and Code Quality",
            "Owns internal code improvement, simplification, dependency cleanup, and maintainability.",
            ["software-development"],
            ["IMPLEMENT"],
            ["dpo-convergence-stop-at-ordinary-callers-test"]));
        Assert.True(subPhase.IsSuccess, subPhase.ErrorMessage);
        return topology;
    }

    // An ordinary capability training order. The metadata is deliberately empty: that is exactly
    // why the trainer's own settings are in effect, not the numbers of the check.
    private static LogicalCapabilityTrainingRequest BuildTrainingRequest(
        string runId,
        string userRequest,
        InMemoryLogicalTopologyRegistry topology,
        InMemoryLogicalFlowRegistry flows,
        InMemoryLogicalUnitRegistry units)
    {
        var summary = new LogicalFlowSummary(
            $"summary-{runId}",
            1,
            0,
            0,
            "knowledge_edge",
            false,
            false,
            false,
            "GENERATE_CAPABILITY",
            0.70,
            "missing_sub_phase=4.4",
            "Capability is missing for routed sub-phase.",
            0,
            0);
        var branch = new LogicalFlowResult(
            $"missing-flow-{runId}",
            "missing-capability",
            "KNOWLEDGE_EDGE",
            "knowledge_edge: missing generated capability",
            summary,
            new Dictionary<string, string> { ["missing_sub_phase"] = "4.4" },
            [],
            []);
        var domain = PromptDomainClassifier.Classify(userRequest).Domain;
        var resolvedSubPhase = topology.ResolveSubPhase("4.4");
        Assert.True(resolvedSubPhase.IsSuccess, resolvedSubPhase.ErrorMessage);
        var subPhase = Assert.IsType<LogicalSubPhase>(
            resolvedSubPhase.Value!.SubPhase);
        var provenanceInputs = new LogicalTrainingContentDeterministicInputs(
            userRequest,
            domain.ToString(),
            subPhase.PhaseId,
            subPhase.SubPhaseId,
            subPhase.Name,
            subPhase.Purpose,
            subPhase.PredicateIds,
            subPhase.DomainIds);
        branch = branch with
        {
            TrainingContentProvenance =
                LogicalCapabilityTrainingAuthorityTestFactory.IssueSingle(
                    branch,
                    provenanceInputs)
        };

        return new LogicalCapabilityTrainingRequest(
            runId,
            new LogicalOrchestratorRequest(
                runId,
                AdaptiveLogicalOrchestrator.ScenarioId,
                userRequest,
                new LogicalExecutionFlags(),
                new Dictionary<string, object>()),
            [branch],
            topology,
            flows,
            units)
        {
            Domain = domain
        };
    }

    // The full phrase of this unit's warning with the numbers of one run.
    // Full, not two separate pieces: "step budget 5" runs together with a budget of
    // fifty, while the start of the phrase distinguishes this unit from the neighbouring consumer
    // of the same monitor, which writes the same kind of warning in its own words.
    private static string UnreachableWarningPhrase(int budget, int interval)
        => "CapabilityTraining DPO convergence detection is unreachable for this " +
           "run: step budget " +
           budget.ToString(CultureInfo.InvariantCulture) +
           " does not exceed three observation intervals of " +
           interval.ToString(CultureInfo.InvariantCulture) +
           " steps";

    // Reads the unscaled loss from the step receipts that the product
    // itself wrote. The stop guard compares precisely this quantity, so
    // it shows why the guard said "it is time", not only that it said so.
    private static float[] ReadUnscaledLossesByStep(string checkpointRoot)
    {
        var receipts = Directory
            .GetFiles(checkpointRoot, "dpo_step_*.json", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        var losses = new List<float>();
        foreach (var receipt in receipts)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(receipt));
            // The absence of the field would mean "the quantity was not measured", and there
            // would be nothing to compare: we say so directly and do not substitute a zero.
            Assert.True(
                document.RootElement.TryGetProperty("UnscaledLoss", out var value),
                $"в квитанции шага {receipt} нет немасштабированной потери");
            Assert.Equal(JsonValueKind.Number, value.ValueKind);
            losses.Add(value.GetSingle());
        }

        return losses.ToArray();
    }

    // A small vocabulary for the ordinary design conversion path.
    private static BpeTokenizer BuildHandoffTokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(
            "design conversion figma source unit state vector chosen rejected dashboard card layout typography spacing quality accepted failed visual qa",
            300);
        return tokenizer;
    }

    // One verdict of the render quality check: on a failure one
    // defect is added, so that the negative side of the pair is meaningful.
    private static VisualVerdict CreateVerdict(
        string verdictId,
        double score,
        bool passed)
        => new(
            VerdictId: verdictId,
            Score: score,
            Defects: passed
                ? []
                :
                [
                    new VisualDefect(
                        DefectId: $"{verdictId}:spacing",
                        Category: "spacing",
                        Severity: "major",
                        Description: "Spacing differs from expected render.",
                        X: 16,
                        Y: 24,
                        Width: 80,
                        Height: 20,
                        EvidenceImageIds: ["expected", "actual"])
                ],
            EvidenceRefs: [$"verdict:{verdictId}"],
            Passed: passed);

    // A small design conversion training record: one pair with both
    // sides from a deterministic generator, without an external teacher.
    private static DesignConversionDpoTrainingRecord BuildHandoffRecord()
    {
        var expected = new RenderQaImageRecord(
            ImageId: "dpo-stop-expected",
            Label: "expected",
            Resolution: new RenderQaResolution("desktop", 1440, 900, 1),
            Uri: "artifact://dpo-stop/expected.png",
            Sha256: "sha256:dpo-stop-expected",
            Metadata: new Dictionary<string, string> { ["kind"] = "expected" });
        var actual = expected with
        {
            ImageId = "dpo-stop-actual",
            Label = "actual",
            Uri = "artifact://dpo-stop/actual.png",
            Sha256 = "sha256:dpo-stop-actual"
        };
        var qa = new RenderQaResultRecord(
            ResultId: "dpo-stop-qa-result",
            RequestId: "dpo-stop-request",
            Expected: expected,
            Actual: actual,
            Verdict: CreateVerdict("dpo-stop-qa-verdict", 0.95, passed: true),
            Metrics: new Dictionary<string, double> { ["visual_distance"] = 0.05 },
            Warnings: []);
        var chosen = new DesignConversionImprovementOutput(
            OutputId: "dpo-stop-chosen-output",
            CandidateId: "dpo-stop-chosen-candidate",
            Html: "<main><section class=\"card\">Chosen dashboard</section></main>",
            Css: ".card{display:grid;gap:12px;color:#111827;}",
            Verdict: CreateVerdict("dpo-stop-chosen-verdict", 0.96, passed: true),
            QaResults: [qa],
            EvidenceRefs: ["dpo-stop-chosen-evidence"],
            Accepted: true);
        var rejected = new DesignConversionImprovementOutput(
            OutputId: "dpo-stop-rejected-output",
            CandidateId: "dpo-stop-rejected-candidate",
            Html: "<main><section class=\"card broken\">Rejected dashboard</section></main>",
            Css: ".card{display:block;gap:0;color:#111827;}",
            Verdict: CreateVerdict("dpo-stop-rejected-verdict", 0.21, passed: false),
            QaResults: [],
            EvidenceRefs: ["dpo-stop-rejected-evidence"],
            Accepted: false);

        return new DesignConversionDpoTrainingRecord(
            RecordId: "dpo-stop-dpo-record",
            UnitId: "DesignConversionRuntimeScaffoldCriticUnit",
            InternalUnitStatePayload: "{\"state\":\"compact-local-handoff\",\"slots\":[\"spacing\",\"hierarchy\"]}",
            InternalVectorPayload: [0.25, -0.5, 0.75, 1.0],
            SourceStructurePayload: "{\"type\":\"FRAME\",\"children\":[\"header\",\"metric-card\"]}",
            Chosen: chosen,
            Rejected: rejected,
            TieBreakerPayload: null,
            UsefulnessScore: 0.87,
            NegativeQualityReason: "spacing collapse and hierarchy loss",
            NegativeReasonTaxonomy: "visual_hierarchy",
            Provenance: new DesignConversionDpoProvenance(
                SourceRequestId: "dpo-stop-request",
                SourceKind: "Figma",
                SourceManifestRef: "artifact://dpo-stop/source-manifest.json",
                ReviewerRef: "local-test-reviewer",
                CreatedAtUtc: DateTimeOffset.Parse("2026-11-15T13:00:00Z"),
                Metadata: new Dictionary<string, string>
                {
                    ["slice"] = "DpoConvergenceStopAtOrdinaryCallers"
                }),
            License: new DesignConversionLicenseScope(
                LicenseId: "dpo-stop-local-training-license",
                RightsScope: "local-test-training",
                AllowsTraining: true,
                ContainsUserPrivateData: false,
                Metadata: new Dictionary<string, string>
                {
                    ["fixture"] = bool.TrueString
                }),
            Quarantine: new DesignConversionQuarantineState(
                IsQuarantined: false,
                Reason: string.Empty,
                EvidenceRefs: []),
            TeacherProvenance: TrainingTeacherProvenance.Deterministic(
                "dpo-stop-deterministic-source"))
        {
            ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
        };
    }
}
