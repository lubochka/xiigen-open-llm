// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using ProjectWikiDomain;
using Xunit;

/// <summary>
/// The product behaviour being checked: the trainable router of requests to the pages of knowledge about
/// the project must know two missing training classes, the system boundary mapper and the
/// cross-stack business flow graph, and must read already saved states without a silent
/// substitution of coordinates.
///
/// Why this is not cosmetic. The position of a label name in the list is the very address of the learned weight
/// of the corresponding route. While the list of labels did not change, the reader of the state could
/// not look at it at all: it silently fitted the length of the vectors to the current number of labels, and the fitting was
/// an identity. Extending the list turns the same fitting into a transfer of the learned meaning to
/// a foreign coordinate, and silently at that: the lengths agree, a route is chosen confidently, and it is the wrong one.
/// The second trouble of the same extension: an unfamiliar lesson label went to the LAST coordinate
/// of the list, and the coordinate it was meant for is no longer the last.
///
/// The honest boundary of these checks. The numbers of the taxonomy experiment (after training 2 right choices of 6
/// against 4 of 6, a worsened negative control, a production admission that was not passed)
/// are HISTORICAL evidence of that experiment. These checks do not remeasure them, do not
/// improve them and do not pass them off as a current admission. The production admission of a migrated
/// state is closed, and not a single check here opens it.
///
/// What these checks do NOT prove. They do not prove a passed production admission, do not
/// prove the equality of the answers before and after the migration (the answers are measured anew) and are
/// not a new experiment: the only training here is the assigned small one, 4 rows of the experiment's
/// set in a fixed order, and one more row with an unfamiliar label.
/// </summary>
public sealed class ExperimentBasedWikiRoutingTests
{
    // The identifier of the experiment's set and its directory of copies. The original evidence of the experiment is not edited:
    // what is read here is precisely the copies, whose fingerprints are recorded in the origin passport next to them.
    private const string FixtureId = "WT01";

    // The names of the two added training classes. They are written as enumeration names, not as strings:
    // renaming a class must break the build of the check, not its meaning.
    private const string SystemBoundaryLabel = nameof(ProjectWikiRequestRouteKind.SystemBoundaryMapperTraining);
    private const string CrossStackLabel = nameof(ProjectWikiRequestRouteKind.CrossStackBusinessFlowGraphTraining);
    private const string NotProjectWikiLabel = nameof(ProjectWikiRequestRouteKind.NotProjectWiki);

    // The identifiers of the recipients, set by the corresponding branches of the STATIC router.
    // The trained choice must name the same recipients, otherwise the trained coordinate leads to
    // a different executor than the static recognition of the same request.
    private const string SystemBoundaryTargetUnitId = "system-boundary-mapper-unit";
    private const string CrossStackTargetUnitId = "cross-stack-business-flow-graph-unit";

    // The former order of label names, verbatim: fifteen classes, the last one negative.
    // This list is an EXPECTATION of the check here, not a convenience: it is precisely its preservation
    // by positions that the migration check proves.
    private static readonly string[] LegacyFifteenLabelNames =
    [
        nameof(ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining),
        nameof(ProjectWikiRequestRouteKind.NegativeDpoTraining),
        nameof(ProjectWikiRequestRouteKind.ProjectValidation),
        nameof(ProjectWikiRequestRouteKind.AnswerComposerTraining),
        nameof(ProjectWikiRequestRouteKind.DocumentationGeneratorTraining),
        nameof(ProjectWikiRequestRouteKind.CodeTraceTraining),
        nameof(ProjectWikiRequestRouteKind.EntityImpactTraining),
        nameof(ProjectWikiRequestRouteKind.DocumentationBuild),
        nameof(ProjectWikiRequestRouteKind.StackVersionTraining),
        nameof(ProjectWikiRequestRouteKind.AnswerVerifierTraining),
        nameof(ProjectWikiRequestRouteKind.TraceAggregatorTraining),
        nameof(ProjectWikiRequestRouteKind.QueryPlanningTraining),
        nameof(ProjectWikiRequestRouteKind.ContextRoutingTraining),
        nameof(ProjectWikiRequestRouteKind.WikiQuestionAnswer),
        NotProjectWikiLabel
    ];

    // The expected order of label names after the transfer: the same fifteen at the same positions, then
    // the system boundary mapper, then the cross-stack business flow graph. This order
    // matches verbatim the order of the measured arm B of the taxonomy experiment.
    private static readonly string[] ExpectedSeventeenLabelNames =
        [.. LegacyFifteenLabelNames, SystemBoundaryLabel, CrossStackLabel];

    // The same parsing parameters with which the experiment wrote its states: names in lower
    // camel case and enumeration names as strings.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    // The only assigned small training: 4 rows of the experiment's set in a fixed order,
    // 18 epochs inside the model itself. It is trained ONCE for the whole file; there is no search for a seed or a number
    // of epochs until green here at all. Each check takes from it an independent copy
    // of the state, so the checks cannot influence each other.
    private static readonly Lazy<ProjectWikiRequestRoutingModelSnapshot> TrainedOnFixtureSnapshot =
        new(() => ProjectWikiRequestRoutingTrainableModel
            .Train(BuildTrainingPairs(LoadFixture().Train))
            .ToSnapshot());

    // ------------------------------------------------------------------
    // 1. Binding of a training label to its coordinate and decoding of its name into a recipient
    // ------------------------------------------------------------------

    /// <summary>
    /// The heart of the transfer: a lesson with a known new label must update ITS OWN coordinate, not
    /// the negative class, and the name of this coordinate must decode into its own recipient.
    ///
    /// How the delivery of the update is checked. A word is taken that exists in exactly one lesson:
    /// `boundary` only in the boundary mapper lesson, `graph` only in the flow graph lesson.
    /// In the vector of such a word the largest coordinate must belong precisely to its class.
    /// This is the very answer to the question "to which coordinate was the update delivered".
    ///
    /// How the decoding of the name is checked. Separately, on a state with a known winner: this way
    /// the decoding of the route name into a recipient is checked without depending on whether
    /// training on four rows converged.
    /// </summary>
    [Fact]
    public void WT01_LearnedLabelUpdateLandsOnItsOwnCoordinate()
    {
        // An independent copy of the single trained state.
        var snapshot = ProjectWikiRequestRoutingTrainableModel
            .FromSnapshot(TrainedOnFixtureSnapshot.Value)
            .ToSnapshot();

        // The coordinates of the two new classes and of the negative class are looked up BY NAME: the position
        // number is not written in the check, otherwise the check would stop noticing a shift.
        var systemBoundaryIndex = IndexOfLabel(snapshot, SystemBoundaryLabel);
        var crossStackIndex = IndexOfLabel(snapshot, CrossStackLabel);
        var notProjectWikiIndex = IndexOfLabel(snapshot, NotProjectWikiLabel);

        // The boundary mapper lesson: the word `boundary` exists only in it.
        var boundaryWeights = UnigramWeights(snapshot, "boundary");

        // The update is delivered to ITS OWN coordinate: it is strictly positive.
        Assert.True(
            boundaryWeights[systemBoundaryIndex] > 0,
            $"Урок сопоставителя границ обязан поднять свою координату, а поднял {boundaryWeights[systemBoundaryIndex]}.");

        // And it is also the largest: no other coordinate got more from this word.
        Assert.Equal(systemBoundaryIndex, ArgMax(boundaryWeights));

        // The negative class did NOT get this lesson: that is precisely where it would have gone if
        // an unfamiliar label and a new one had kept being considered one and the same case.
        Assert.True(
            boundaryWeights[notProjectWikiIndex] <= 0,
            $"Урок сопоставителя границ не имеет права учить отрицательный класс, а дал {boundaryWeights[notProjectWikiIndex]}.");

        // The cross-stack business flow graph lesson: the word `graph` exists only in it.
        var graphWeights = UnigramWeights(snapshot, "graph");

        // The same pair of assertions for the second new class.
        Assert.True(
            graphWeights[crossStackIndex] > 0,
            $"Урок графа потока обязан поднять свою координату, а поднял {graphWeights[crossStackIndex]}.");
        Assert.Equal(crossStackIndex, ArgMax(graphWeights));
        Assert.True(
            graphWeights[notProjectWikiIndex] <= 0,
            $"Урок графа потока не имеет права учить отрицательный класс, а дал {graphWeights[notProjectWikiIndex]}.");

        // Decoding the name of the winning coordinate into a recipient: for each of the two new classes
        // a state is assembled with a known winner precisely at its coordinate.
        var systemBoundaryDecision = DecodingProbe(systemBoundaryIndex).Route("Train system boundary mapper.");

        // The choice must take place and name its route and its recipient.
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.Selected, systemBoundaryDecision.DecisionStatus);
        Assert.Equal(ProjectWikiRequestRouteKind.SystemBoundaryMapperTraining, systemBoundaryDecision.RouteKind);
        Assert.Equal(SystemBoundaryTargetUnitId, systemBoundaryDecision.TargetUnitId);

        // The required inputs must match those set by the corresponding branch of the
        // static router: the trained and the static choice demand from the recipient
        // one and the same thing.
        Assert.Equal(
            new[] { "project_evidence", "route_or_call_markers", "data_markers", "boundary_taxonomy" },
            systemBoundaryDecision.RequiredInputs);

        // The same for the cross-stack business flow graph.
        var crossStackDecision = DecodingProbe(crossStackIndex).Route("Learn cross-stack business flow graph.");
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.Selected, crossStackDecision.DecisionStatus);
        Assert.Equal(ProjectWikiRequestRouteKind.CrossStackBusinessFlowGraphTraining, crossStackDecision.RouteKind);
        Assert.Equal(CrossStackTargetUnitId, crossStackDecision.TargetUnitId);
        Assert.Equal(
            new[]
            {
                "system_boundary_map",
                "angular_client_markers",
                "server_api_markers",
                "stored_procedure_markers",
                "ui_consumer_markers"
            },
            crossStackDecision.RequiredInputs);
    }

    // ------------------------------------------------------------------
    // 2. An unfamiliar label still goes to the negative class
    // ------------------------------------------------------------------

    /// <summary>
    /// Protection against the very trouble that extending the list creates: an unfamiliar lesson label
    /// must go to the EXPLICITLY found negative class, not to the last coordinate
    /// of the list. After the two classes were added the last coordinate belongs to the cross-stack
    /// business flow graph, and a lesson with an unfamiliar label would teach precisely it.
    ///
    /// This check is the assigned sensitivity control of the transfer: if the former
    /// "last coordinate" is returned, it must turn red by its own assertion.
    /// </summary>
    [Fact]
    public void WT01_UnknownLabelStillMapsToNotProjectWiki()
    {
        // One lesson with a label that does not exist in the enumeration at all: this is exactly how an unfamiliar
        // value can arrive in training together with a foreign or a damaged set.
        var unknownLabel = (ProjectWikiRequestRouteKind)999;

        // Training on exactly this row: 18 epochs inside the model, one order, no choice.
        var snapshot = ProjectWikiRequestRoutingTrainableModel.Train(
            [
                new ProjectWikiRequestRoutingDpoPair(
                    "WT01-UNKNOWN-LABEL",
                    "unknown-route-kind",
                    "Do something entirely outside the project wiki taxonomy.",
                    unknownLabel,
                    "Do something entirely outside the project wiki taxonomy.",
                    "route_kind: NotProjectWiki\ntarget_unit_id: main-orchestrator",
                    "[WRONG: wrong_training_unit]\nroute_kind: CrossStackBusinessFlowGraphTraining",
                    "wrong_training_unit")
            ])
            .ToSnapshot();

        // The coordinates are looked up by names, not by numbers.
        var notProjectWikiIndex = IndexOfLabel(snapshot, NotProjectWikiLabel);
        var crossStackIndex = IndexOfLabel(snapshot, CrossStackLabel);

        // The new LAST coordinate must stay untouched, exactly zero: neither the lesson nor
        // the bias may shift it. It is this assertion that turns red when the former
        // rule "last coordinate of the list" is returned.
        Assert.Equal(0.0, snapshot.Biases[crossStackIndex]);

        // And not a single word of the lesson may put a weight on this coordinate.
        foreach (var (token, weights) in snapshot.TokenWeights)
        {
            Assert.Equal(0.0, weights[crossStackIndex]);
            _ = token;
        }

        // While the negative class, on the contrary, must get the lesson: an unfamiliar label is its
        // case, and it remains its case.
        Assert.True(
            snapshot.Biases[notProjectWikiIndex] > 0,
            $"Урок незнакомой метки обязан уйти в отрицательный класс, а его смещение равно {snapshot.Biases[notProjectWikiIndex]}.");

        // The check does not mistake the place: the negative class and the new last coordinate are
        // two different addresses, otherwise the assertions above would be about one and the same thing.
        Assert.NotEqual(notProjectWikiIndex, crossStackIndex);
    }

    // ------------------------------------------------------------------
    // 3. An old 15-dimensional state keeps its named coordinates
    // ------------------------------------------------------------------

    /// <summary>
    /// The main danger of the transfer: positional fitting carries the learned meaning into a foreign
    /// coordinate. Here the REAL saved state of arm A of the taxonomy experiment is read,
    /// written in the former order of fifteen names, and it is checked that every former
    /// NAMED coordinate stayed itself, while the two added ones equal zero.
    ///
    /// The second built-in sensitivity control: the number of non-zero coordinates must not
    /// change. The migration appends ZEROS; if this number moved, then the padding
    /// wrote something other than zeros, and this is a defect of the transfer, not a reason to re-pin the number.
    ///
    /// The equality of the former answers is NOT assumed here: the answers are measured anew, because
    /// adding even zero coordinates is able to change the best route, the second
    /// largest and the margin between them.
    /// </summary>
    [Fact]
    public void WT01_LegacySnapshotPreservesNamedCoordinates()
    {
        // A real saved state of the former order, a copy of the experiment's evidence.
        var legacy = LoadSnapshot("legacy-15-snapshot.json");

        // The original record must be precisely fifteen-dimensional: otherwise the check would prove
        // not the migration but something else.
        Assert.Equal(LegacyFifteenLabelNames, legacy.Labels);
        Assert.Equal(LegacyFifteenLabelNames.Length, legacy.Biases.Length);

        // Reading the state: it is precisely here that the migration to the current order happens.
        var migrated = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(legacy).ToSnapshot();

        // The order of names after the migration: the former fifteen at their positions, then the two
        // new classes, and in exactly the order in which arm B of the experiment wrote them.
        Assert.Equal(ExpectedSeventeenLabelNames, migrated.Labels);

        // The compatibility version of the label order is recorded next to the order itself.
        Assert.Equal(
            ProjectWikiRequestRoutingTrainableModel.ExtendedSeventeenLabelOrderVersion,
            migrated.LabelOrderVersion);

        // The encoder of the feature coordinate names is not substituted in the process: for a state written
        // before that axis appeared it must stay the old concatenated one, otherwise the learned weights
        // would stop being found at their addresses.
        Assert.Equal(
            ProjectWikiRequestRoutingTrainableModel.LegacyJoinedFeatureKeyCodecVersion,
            migrated.FeatureKeyCodecVersion);

        // The coordinates of the two added classes are looked up by names.
        var systemBoundaryIndex = IndexOfLabel(migrated, SystemBoundaryLabel);
        var crossStackIndex = IndexOfLabel(migrated, CrossStackLabel);

        // Every former NAMED bias coordinate stayed itself, by name and by place.
        for (var index = 0; index < LegacyFifteenLabelNames.Length; index++)
        {
            Assert.Equal(legacy.Biases[index], migrated.Biases[index]);
            Assert.Equal(LegacyFifteenLabelNames[index], migrated.Labels[index]);
        }

        // The two added bias coordinates equal exactly zero, checked by name, not by number.
        Assert.Equal(0.0, migrated.Biases[systemBoundaryIndex]);
        Assert.Equal(0.0, migrated.Biases[crossStackIndex]);

        // Not a single learned word is lost or renamed.
        Assert.Equal(legacy.TokenWeights.Count, migrated.TokenWeights.Count);

        // And the same for every word: the former fifteen coordinates are preserved, the two new ones
        // equal zero.
        foreach (var (token, legacyWeights) in legacy.TokenWeights)
        {
            var migratedWeights = Assert.Contains(token, migrated.TokenWeights);
            Assert.Equal(ExpectedSeventeenLabelNames.Length, migratedWeights.Length);
            for (var index = 0; index < LegacyFifteenLabelNames.Length; index++)
                Assert.Equal(legacyWeights[index], migratedWeights[index]);
            Assert.Equal(0.0, migratedWeights[systemBoundaryIndex]);
            Assert.Equal(0.0, migratedWeights[crossStackIndex]);
        }

        // The second sensitivity control: the migration appends zeros, so the number
        // of non-zero coordinates must stay the same.
        Assert.Equal(NonZeroCoordinateCount(legacy), NonZeroCoordinateCount(migrated));

        // The admission of the migrated state is closed: the former admission numbers were measured on a different
        // model and cannot be a current permission.
        Assert.False(migrated.GatePassed);

        // The answers are measured ANEW, without assuming that they equal the former ones. What is checked is
        // only that an answer is obtained at all and that its confidence is measured.
        var reread = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(legacy);
        foreach (var row in LoadFixture().Exam)
        {
            var measured = reread.RouteForEvaluation(row.Prompt);
            Assert.True(
                ProjectWikiMeasuredNumberRule.IsMeasured(measured.Confidence),
                $"Ответ на отложенный запрос «{row.Id}» обязан нести измеренную уверенность.");
            Assert.Contains(measured.RouteKind.ToString(), ExpectedSeventeenLabelNames);
        }
    }

    // ------------------------------------------------------------------
    // 4. A damaged label order is not accepted by fitting the length
    // ------------------------------------------------------------------

    /// <summary>
    /// The former reader did not look at the list of labels at all and silently fitted the length of the vectors. Here
    /// it is checked that every kind of damaged record gets an EXPLICIT load error, not
    /// truncation or padding by positions.
    ///
    /// Five kinds of damage and why each is dangerous: a missing set of labels does not say to which
    /// route a coordinate belongs; permuted names carry the weight to a foreign route;
    /// a duplicate name makes an address ambiguous; a foreign list length means a foreign model;
    /// a vector of a foreign length with a recognised list means a damaged record.
    /// </summary>
    [Fact]
    public void WT01_InvalidLabelOrderIsRejected()
    {
        // An empty set of labels: there is nothing to read such a state with.
        Assert.Throws<InvalidDataException>(
            () => ProjectWikiRequestRoutingTrainableModel.FromSnapshot(SnapshotWith([], Zeros(0))));

        // Two names swapped: the order is different, so the addresses are different.
        var swapped = (string[])LegacyFifteenLabelNames.Clone();
        (swapped[0], swapped[1]) = (swapped[1], swapped[0]);
        Assert.Throws<InvalidDataException>(
            () => ProjectWikiRequestRoutingTrainableModel.FromSnapshot(
                SnapshotWith(swapped, Zeros(swapped.Length))));

        // A duplicate name with the right length: the address became ambiguous.
        var duplicated = (string[])LegacyFifteenLabelNames.Clone();
        duplicated[^1] = duplicated[0];
        Assert.Throws<InvalidDataException>(
            () => ProjectWikiRequestRoutingTrainableModel.FromSnapshot(
                SnapshotWith(duplicated, Zeros(duplicated.Length))));

        // Sixteen names: neither of the two recognised orders, so a foreign model.
        string[] sixteen = [.. LegacyFifteenLabelNames, SystemBoundaryLabel];
        Assert.Throws<InvalidDataException>(
            () => ProjectWikiRequestRoutingTrainableModel.FromSnapshot(
                SnapshotWith(sixteen, Zeros(sixteen.Length))));

        // A recognised list of fifteen names, but a bias vector of fourteen numbers:
        // the former reader would have silently padded it with a zero.
        Assert.Throws<InvalidDataException>(
            () => ProjectWikiRequestRoutingTrainableModel.FromSnapshot(
                SnapshotWith(LegacyFifteenLabelNames, Zeros(LegacyFifteenLabelNames.Length - 1))));

        // The same list, but the vector of a LEARNED WORD has a foreign length: the former reader would have
        // silently truncated it.
        Assert.Throws<InvalidDataException>(
            () => ProjectWikiRequestRoutingTrainableModel.FromSnapshot(
                SnapshotWith(
                    LegacyFifteenLabelNames,
                    Zeros(LegacyFifteenLabelNames.Length),
                    new Dictionary<string, double[]>(StringComparer.Ordinal)
                    {
                        ["ambiguous"] = Zeros(LegacyFifteenLabelNames.Length + 1)
                    })));

        // A legitimate record of the former order must at the same time be readable: otherwise the check
        // would prove a ban on reading in general, not a refusal to fit.
        var legal = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(
            SnapshotWith(LegacyFifteenLabelNames, Zeros(LegacyFifteenLabelNames.Length)));
        Assert.Equal(ExpectedSeventeenLabelNames, legal.ToSnapshot().Labels);
    }

    // ------------------------------------------------------------------
    // 5. A migrated state must pass a repeated evaluation
    // ------------------------------------------------------------------

    /// <summary>
    /// Why a migrated state loses its former admission. Adding even ZERO coordinates
    /// is able to change the best route, the second largest and the margin between them: it is enough
    /// for the former scores to be negative, and then a fresh zero becomes higher than them.
    ///
    /// Here this is shown by measurement: in the state of the former order the second place belongs to
    /// a named class, and after the migration it belongs to an added zero coordinate. So
    /// the former admission numbers were measured on a different model and cannot be a current
    /// permission.
    ///
    /// Therefore the production entry must DEFER the decision and not execute the target until
    /// a real repeated evaluation, even when in the record itself the admission is marked as passed.
    /// The production admission threshold is not lowered in the process, and the quality evaluation is
    /// not improved by the migration.
    /// </summary>
    [Fact]
    public void WT01_MigratedSnapshotRequiresRequalification()
    {
        // The former scores are negative except for the first: this way an added zero certainly takes
        // second place, while the margin between the best two stays above the choice threshold, and the decision
        // reaches precisely the admission door and is not refused earlier over a small margin.
        double[] negativeScores =
            [0.60, -0.40, -0.30, -0.20, -0.10, -0.50, -0.60, -0.70, -0.80, -0.90, -1.00, -1.10, -1.20, -1.30, -1.40];

        // A record of the former order with a PASSED historical admission: it is precisely the one that the former
        // reader would have let into production.
        var legacy = SnapshotWith(LegacyFifteenLabelNames, negativeScores, gatePassed: true);

        // The former first two places: the best is coordinate zero, the second is a named class.
        var legacyOrder = negativeScores.OrderByDescending(score => score).Take(2).ToArray();
        Assert.Equal(0.60, legacyOrder[0]);
        Assert.Equal(-0.10, legacyOrder[1]);

        // Reading the state: the migration to the current order.
        var model = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(legacy);
        var migrated = model.ToSnapshot();

        // The second place CHANGED: it was taken by an added zero, not by the former named class.
        var migratedOrder = migrated.Biases.OrderByDescending(score => score).Take(2).ToArray();
        Assert.Equal(0.60, migratedOrder[0]);
        Assert.Equal(0.0, migratedOrder[1]);

        // A migrated 17-dimensional state gets a closed admission, and publication is forbidden.
        Assert.False(migrated.GatePassed);
        Assert.False(migrated.PublishAllowed);

        // The reason for the closing is named by a marker from which a human sees what exactly happened.
        Assert.Contains(
            ProjectWikiRequestRoutingTrainableModel.MigratedLabelOrderRequalificationWarning,
            migrated.GateWarnings);

        // The quality evaluation is NOT improved and NOT worsened by the migration: the three observed fractions and
        // the thresholds stayed exactly those that came with the record.
        Assert.Equal(legacy.RouteAccuracy, migrated.RouteAccuracy);
        Assert.Equal(legacy.WrongAnnotationRate, migrated.WrongAnnotationRate);
        Assert.Equal(legacy.AverageConfidence, migrated.AverageConfidence);
        Assert.Equal(
            ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy,
            migrated.MinimumRouteAccuracy);

        // The production entry must defer the decision and not execute the target.
        var production = model.Route("Train system boundary mapper for project evidence.");
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, production.DecisionStatus);
        Assert.False(production.CanStartTargetRunner);

        // The refusal came precisely from the admission door, not from a small margin: this is what proves that
        // the decision reached it.
        Assert.Contains("request_routing_missing_or_failed_eval_gate", production.Warnings);

        // While the choice by itself would have taken place: the internal path of reading answers names it.
        // So the refusal of the production entry is caused by the closed admission, not by the absence
        // of a trained signal.
        var evaluated = model.RouteForEvaluation("Train system boundary mapper for project evidence.");
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.Selected, evaluated.DecisionStatus);
    }

    // ------------------------------------------------------------------
    // 6. The historical candidate does not bypass the current gate
    // ------------------------------------------------------------------

    /// <summary>
    /// The historical measured candidate is the state of arm B of the taxonomy experiment, already written
    /// in the new order of seventeen names. Through the REAL production entry it must
    /// give a deferred decision on every held-out request of the set, and the target training
    /// runner is not called in the process.
    ///
    /// Both real paths are checked: the direct entry of the model and the logical unit of the domain,
    /// to which this snapshot comes in the request.
    /// </summary>
    [Fact]
    public async Task WT01_MeasuredCandidateCannotBypassRuntimeGate()
    {
        // The historical candidate: seventeen label names, no migration is required.
        var candidate = LoadSnapshot("candidate-17-snapshot.json");
        Assert.Equal(ExpectedSeventeenLabelNames, candidate.Labels);

        // It is read without a refusal: the new order is recognised as its own.
        var model = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(candidate);

        // How many requests reached precisely the admission door: this is needed for the assertion below.
        var refusedByEvaluationGate = 0;

        foreach (var row in LoadFixture().Exam)
        {
            // The direct production entry.
            var decision = model.Route(row.Prompt);

            // The decision is deferred, the target is not executed, the recipient is the main orchestrator.
            Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, decision.DecisionStatus);
            Assert.False(
                decision.CanStartTargetRunner,
                $"Исторический кандидат не имеет права запустить цель по запросу «{row.Id}».");
            Assert.Equal("main-orchestrator", decision.TargetUnitId);

            // Precisely a refusal of the admission door is counted, not just any refusal.
            if (decision.Warnings.Contains("request_routing_missing_or_failed_eval_gate"))
                refusedByEvaluationGate++;

            // The logical unit of the domain: the same snapshot comes to it in the request, and it must
            // answer with the same deferred decision.
            var unitResult = await new ProjectWikiRequestRoutingUnit().ExecuteAsync(
                new LogicalUnitRequest<ProjectWikiRequestRoutingInput>(
                    "wt01-measured-candidate-" + row.Id,
                    ProjectWikiRequestRoutingUnit.UnitId,
                    ProjectWikiRequestRoutingUnit.UnitRole,
                    ProjectWikiRequestRoutingUnit.DomainTag,
                    new ProjectWikiRequestRoutingInput(row.Prompt, candidate),
                    new LogicalExecutionFlags(),
                    new Dictionary<string, object>()));

            Assert.True(unitResult.IsSuccess, unitResult.ErrorMessage);
            Assert.Equal(
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                unitResult.Value!.Output.DecisionStatus);
            Assert.False(unitResult.Value.Output.CanStartTargetRunner);
        }

        // At least one request must reach the admission door itself: otherwise the check would prove
        // only a small margin and would say nothing about the gate.
        Assert.True(
            refusedByEvaluationGate > 0,
            "Ни один отложенный запрос не дошёл до двери допуска: проверка не доказывает заслон.");

        // And the admission flag recorded in the state itself stays not passed: nobody
        // sets it by hand here.
        Assert.False(candidate.GatePassed);
    }

    // ------------------------------------------------------------------
    // Assembling the states under test and reading the copies of the evidence
    // ------------------------------------------------------------------

    // A routing state with a given set of labels, given biases and, when
    // needed, given word weights. This assembly sets nothing else: the thresholds are taken
    // from the current policy of the product, so that a refusal does not come for a foreign reason.
    private static ProjectWikiRequestRoutingModelSnapshot SnapshotWith(
        string[] labels,
        double[] biases,
        Dictionary<string, double[]>? tokenWeights = null,
        bool gatePassed = false)
        => new(
            "averaged-token-perceptron-v1",
            labels,
            tokenWeights ?? new Dictionary<string, double[]>(StringComparer.Ordinal),
            biases,
            18,
            tokenWeights?.Count ?? 0,
            4,
            6,
            "wt01-label-order-check",
            1.0,
            1.0,
            0.90,
            false,
            gatePassed,
            ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy,
            ProjectWikiRequestRoutingTrainableModel.MinimumWrongAnnotationRate,
            ProjectWikiRequestRoutingTrainableModel.MinimumAverageConfidence,
            ProjectWikiRequestRoutingTrainableModel.MinimumTopTwoMargin,
            ProjectWikiRequestRoutingTrainableModel.MinimumSelectionConfidence,
            false,
            []);

    // A state with a known winner at the named coordinate and with a passed admission: on
    // it only the DECODING of the winning coordinate's name into its recipient is checked, without
    // depending on whether training converged.
    private static ProjectWikiRequestRoutingTrainableModel DecodingProbe(int winnerIndex)
    {
        // All the coordinates are zero except the winning one: the margin between the best two is certainly above
        // the choice threshold, so the decision reaches the decoding of the name.
        var biases = Zeros(ExpectedSeventeenLabelNames.Length);
        biases[winnerIndex] = 1.0;

        // The admission is attached by a separate action, as the training composition does it.
        return ProjectWikiRequestRoutingTrainableModel
            .FromSnapshot(SnapshotWith(ExpectedSeventeenLabelNames, biases))
            .WithGateEvidence(PassedGateEvidence());
    }

    // A passed held-out evaluation: all three of its numbers hold their thresholds, so the admission
    // door lets the decision through, and exactly the decoding of the name is checked.
    private static ProjectWikiRequestRoutingGateEvidence PassedGateEvidence()
        => new(
            "wt01-decoding-probe-eval",
            4,
            6,
            1.0,
            1.0,
            0.90,
            false,
            true,
            true,
            ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy,
            ProjectWikiRequestRoutingTrainableModel.MinimumWrongAnnotationRate,
            ProjectWikiRequestRoutingTrainableModel.MinimumAverageConfidence,
            ProjectWikiRequestRoutingTrainableModel.MinimumTopTwoMargin,
            ProjectWikiRequestRoutingTrainableModel.MinimumSelectionConfidence,
            []);

    // Training pairs from the rows of the experiment's set. What matters for training is the prompt and the expected label;
    // the remaining fields are filled in meaningfully and take no part in training.
    private static ProjectWikiRequestRoutingDpoPair[] BuildTrainingPairs(FixtureRow[] rows)
        => [.. rows.Select(row => new ProjectWikiRequestRoutingDpoPair(
            row.Id,
            row.Group,
            row.Prompt,
            row.ExpectedRouteKind,
            row.Prompt,
            $"route_kind: {row.ExpectedRouteKind}\ntarget_unit_id: {row.ExpectedTargetUnitId}",
            "[WRONG: wrong_training_unit]\nroute_kind: NotProjectWiki",
            "wrong_training_unit"))];

    // A vector of zeros of the named length.
    private static double[] Zeros(int length) => new double[length];

    // The coordinate number by the NAME of the label: the checks do not write position numbers.
    private static int IndexOfLabel(ProjectWikiRequestRoutingModelSnapshot snapshot, string label)
    {
        var index = Array.IndexOf(snapshot.Labels, label);
        Assert.True(index >= 0, $"В составе меток состояния нет имени «{label}».");
        return index;
    }

    // The vector of the learned weights of a single word. In the current encoder a coordinate name carries the
    // namespace and the length of the word, so the word is looked up by the form of the name, not by its
    // exact spelling: the check does not repeat the product formula of the name.
    private static double[] UnigramWeights(ProjectWikiRequestRoutingModelSnapshot snapshot, string token)
    {
        var matches = snapshot.TokenWeights
            .Where(item => item.Key.StartsWith("u:", StringComparison.Ordinal)
                && item.Key.EndsWith(":" + token, StringComparison.Ordinal))
            .ToArray();

        Assert.Single(matches);
        return matches[0].Value;
    }

    // The number of the largest coordinate of the vector.
    private static int ArgMax(double[] values)
    {
        var best = 0;
        for (var index = 1; index < values.Length; index++)
        {
            if (values[index] > values[best])
                best = index;
        }

        return best;
    }

    // How many non-zero coordinates there are in the state in total: the biases and all the learned words together.
    private static int NonZeroCoordinateCount(ProjectWikiRequestRoutingModelSnapshot snapshot)
        => snapshot.Biases.Count(value => value != 0.0)
            + snapshot.TokenWeights.Values.Sum(weights => weights.Count(value => value != 0.0));

    // ------------------------------------------------------------------
    // Copies of the experiment's evidence
    // ------------------------------------------------------------------

    // The experiment's set from the copy: 4 lessons and 6 held-out requests.
    private static Fixture LoadFixture()
    {
        var fixture = JsonSerializer.Deserialize<Fixture>(File.ReadAllBytes(FixturePath("fixture.json")), JsonOptions);
        Assert.NotNull(fixture);
        Assert.Equal(4, fixture!.Train.Length);
        Assert.Equal(6, fixture.Exam.Length);
        return fixture;
    }

    // A saved state from the copy of the experiment's evidence.
    private static ProjectWikiRequestRoutingModelSnapshot LoadSnapshot(string fileName)
    {
        var snapshot = JsonSerializer.Deserialize<ProjectWikiRequestRoutingModelSnapshot>(
            File.ReadAllBytes(FixturePath(fileName)),
            JsonOptions);
        Assert.NotNull(snapshot);
        return snapshot!;
    }

    // The path to a copy of the evidence. The original directory of the experiment is not read here at all: the checks work
    // with copies, and the original evidence is not edited.
    private static string FixturePath(string fileName)
        => Path.Combine(RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", FixtureId, fileName);

    // The repository root is searched for by the solution file, as in the neighbouring experiment checks.
    private static string RepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("WT01_REPOSITORY_ROOT_NOT_FOUND");
    }

    // Parsing the experiment's set: only the fields that the checks need.
    private sealed record Fixture(string ExperimentId, FixtureRow[] Train, FixtureRow[] Exam);

    private sealed record FixtureRow(
        string Id,
        string Prompt,
        ProjectWikiRequestRouteKind ExpectedRouteKind,
        string ExpectedTargetUnitId,
        string Group);
}
