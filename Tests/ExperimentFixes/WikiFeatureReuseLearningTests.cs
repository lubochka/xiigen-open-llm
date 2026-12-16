// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProjectWikiDomain;
using Xunit;

// The transfer FIX-WC by the plan 33-wiki-training-feature-reuse.md: the features of a lesson are computed
// once per row instead of once per row in every epoch. The plan proves that
// the trained state must then match bit for bit, because Featurize depends
// only on the text of the lesson and the order of the computations is kept.
//
// This test pins precisely this requirement: it trains the real product model on
// eight pinned rows and compares the canonical state with the numbers recorded
// by the experiment WIKI-FEATURES-ONCE-01 BEFORE the transfer. A match means that the speed-up came
// for free: not one weight has changed.
//
// A part of the main Fact of plan §5 is implemented: the state oracle by the public API. The items
// of the plan that require internal RouteForEvaluation, a passport and FBE receipts (the acquisition
// 0→4/4, cold restore, gate guard) are NOT implemented here: they need the common harness
// from plans 02/03, which is not in the repository yet.
//
// > Note of 10.11.2026 (the executor): the paragraph above is kept as the original one and not rewritten, but
// > it no longer describes the file fully. The three cases added below close precisely those
// > three parts that it called not implemented: the acquisition 0 out of 4 → 4 out of 4, the cold
// > restoration and the integrity of the public gate, all three through the existing internal reading
// > path RouteForEvaluation, opened to the test assembly by a record about the visibility of internals in
// > 42.ProjectWikiDomain/42.ProjectWikiDomain.csproj. What stays true from the paragraph above:
// > the common harness of the card (the launchers Run-NativeAB/Compare-NativeAB, the passport of the set,
// > the copies of the set in Tests/Fixtures, the second file of compatibility checks) is still not
// > built, so the pinned bytes are read straight from the directory of the experiment.
public sealed class WikiFeatureReuseLearningTests
{
    // The bytes of the set are pinned by plan §3; if the file is substituted, the test will fail on this check
    // and will not silently train on other rows.
    private const string FixtureSha256 =
        "e684017bcf44cb96c2951e2a49926d08cc9a869f38e5f229bedcda8cc23f8210";

    // The canonical fingerprint of the trained state from experiment WC01, arm A (before the transfer).
    private const string TrainedStateSha256 =
        "e81f918fd69a627c474fd546b3c36e342ef63eadf1b611d674db6db90ef74c59";

    // The state of the untrained model from the same experiment: zero weights and biases.
    private const string UntrainedStateSha256 =
        "68d955181059b3b4962ecbdfbb5a11b726a85cb003bfac34bc5022a3652952aa";

    private const int ExpectedFeatureCount = 264;
    private const int ExpectedParameterCount = 3975;
    private const int ExpectedNonZeroParameterCount = 590;

    // The same serialization parameters as those of the experiment's meter (Program.cs:16–22): the fingerprint
    // depends on them, so they must not be changed.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public void FeatureReuse_PreservesTrainedStateExactly()
    {
        // The set is read where it is pinned by the plan and is compared by bytes.
        var fixturePath = ResolveFixturePath();
        var fixtureBytes = File.ReadAllBytes(fixturePath);
        Assert.Equal(FixtureSha256, Convert.ToHexString(SHA256.HashData(fixtureBytes)).ToLowerInvariant());

        var fixture = JsonSerializer.Deserialize<Fixture>(fixtureBytes, JsonOptions);
        Assert.NotNull(fixture);
        Assert.Equal(8, fixture!.Train.Length);

        // The pairs are built exactly the same way as in the experiment's meter (Program.cs:72–77): otherwise
        // the trained state will be different and the oracle will stop being applicable.
        var rows = fixture.Train.Select(row => new ProjectWikiRequestRoutingDpoPair(
            row.Id,
            "isolated-project-wiki-route",
            row.Prompt,
            row.ExpectedRouteKind,
            row.Prompt,
            $"route_kind: {row.ExpectedRouteKind}\ntarget_unit_id: {row.ExpectedTargetUnitId}",
            $"[WRONG: wrong_training_unit]\nroute_kind: {(row.ExpectedRouteKind == ProjectWikiRequestRouteKind.NotProjectWiki ? ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining : ProjectWikiRequestRouteKind.NotProjectWiki)}",
            "wrong_training_unit")).ToArray();

        // Empty training gives a zero state: this is a control that the oracle fits
        // the current contract of labels and the encoding of features at all.
        var untrained = ProjectWikiRequestRoutingTrainableModel.Train([]);
        Assert.Equal(UntrainedStateSha256, CanonicalStateHash(untrained.ToSnapshot()));

        // The only non-empty call of training: it is precisely its cost that the transfer changes.
        var trained = ProjectWikiRequestRoutingTrainableModel.Train(rows);
        var snapshot = trained.ToSnapshot();

        // The main check of the transfer: the trained state must match the one recorded before
        // the transfer. Any divergence means that moving the features out changed the training.
        Assert.Equal(TrainedStateSha256, CanonicalStateHash(snapshot));

        // The same three counters that the experiment recorded: the number of features, the total of the parameters and
        // the non-zero ones among them.
        Assert.Equal(ExpectedFeatureCount, snapshot.TokenWeights.Count);
        var parameterCount = snapshot.TokenWeights.Count * snapshot.Labels.Length + snapshot.Biases.Length;
        Assert.Equal(ExpectedParameterCount, parameterCount);
        var nonZero = snapshot.TokenWeights.Values.Sum(weights => weights.Count(weight => weight != 0.0))
            + snapshot.Biases.Count(bias => bias != 0.0);
        Assert.Equal(ExpectedNonZeroParameterCount, nonZero);

        // The training must change the state: otherwise the match of the fingerprints means nothing.
        Assert.NotEqual(UntrainedStateSha256, CanonicalStateHash(snapshot));

        // Repair R4 by the audit of 27.10, row WC. Two axes out of the three named by it
        // are closed here by the public entry; the third is named below as open.
        //
        // The cold restoration: the consumer must bring up the same state
        // and not another one. The same canonical fingerprint is taken.
        var restored = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(snapshot);
        Assert.Equal(TrainedStateSha256, CanonicalStateHash(restored.ToSnapshot()));

        // The public admitting check: for a trained model without attached
        // evidence of a check on held-out rows the public entry must
        // defer the answer and not give out a route. This is exactly the case that
        // the audit calls "there is no check".
        foreach (var model in new[] { trained, restored })
        foreach (var row in fixture.Train)
        {
            var decision = model.Route(row.Prompt);
            Assert.Contains("request_routing_missing_or_failed_eval_gate", decision.Warnings);
        }
    }

    // ------------------------------------------------------------------------------------
    // The addressed acceptance of FIX-WC, attempt 0001. Exactly one named gap is closed: the ordinary
    // reading of the trained and of the restored state through the INTERNAL evaluation path
    // RouteForEvaluation, with the public gate kept. The three cases below are added, the case
    // above has not been changed. The common harness of the card (the launchers, the passport of the set, the copies of the set in
    // Tests/Fixtures, the second file of compatibility checks) was NOT built: it is outside this work order,
    // so the pinned bytes are read straight from the directory of the experiment, as in the case above too.
    // ------------------------------------------------------------------------------------

    // The pinned zero snapshot of arm A: the state BEFORE the training is brought up from it, without
    // empty training, exactly as the card orders, section 5, item 1.
    private const string HistoricalBeforeSnapshotSha256 =
        "7d227e2810b8505477c1c60ff74e4e2972e978f58bbd507f36c6730487a77c9c";

    // The pinned trained snapshot of arm A. The bytes of arm B are identical; this is an independent
    // confirmation and not a second copy for new training.
    private const string HistoricalAfterSnapshotSha256 =
        "4950d3a7fedca6ca0f1709e3162cdd4aa934e02cf42e1300ad5cafdc773bde2c";

    // The size of the state on export recorded by the experiment: 59 834 bytes in both arms.
    private const int ExpectedSnapshotBytes = 59834;

    // The tolerance for comparing fractional numbers with the historical TEXT reading is set by the card,
    // section 5, item 5: absolute 1e-12. A wide arbitrary tolerance is forbidden here.
    private const double HistoricalReadoutTolerance = 1e-12;

    // The four exam readings after the training, as the experiment recorded them in both arms.
    private static readonly HistoricalExamReadout[] HistoricalAfterReadouts =
    [
        new("C-Q1", ProjectWikiRequestRouteKind.CodeTraceTraining, "code-trace-builder-unit",
            0.9131705672206922, 0.34958483092206005),
        new("C-Q2", ProjectWikiRequestRouteKind.CodeTraceTraining, "code-trace-builder-unit",
            0.896643663439551, 0.24908708399450114),
        new("C-Q3", ProjectWikiRequestRouteKind.WikiQuestionAnswer, "project-local-wiki-orchestrator",
            0.873445444240434, 0.12929049529308048),
        new("C-Q4", ProjectWikiRequestRouteKind.WikiQuestionAnswer, "project-local-wiki-orchestrator",
            0.8581786070844133, 0.0542570429079874)
    ];

    /// <summary>
    /// The acquisition of a skill read by the internal evaluation path: 0 right out of 4 before the training and
    /// 4 right out of 4 after one training on the eight pinned rows.
    ///
    /// Why this case is needed. The public entry is closed by the gate of the held-out check, so
    /// through it a trained model answers "deferred", and the acquisition of a skill is not visible
    /// through it at all. It is precisely for this reason that the file header honestly said that this part of the plan was not
    /// implemented. The internal evaluation path exists in the product next to the public one and reads the same
    /// weights without the gate: it is precisely the legitimate meter of the training.
    /// </summary>
    [Fact]
    public void FrozenPanel_AcquiresRoutesThroughEvaluationReader()
    {
        // The set and the pinned zero snapshot are compared by bytes before any model actions.
        var fixture = LoadFixture();
        var beforeSnapshot = LoadFrozenSnapshot("A", "before-snapshot.json", HistoricalBeforeSnapshotSha256);

        // The state BEFORE the training is brought up by a restoration from the snapshot and not by empty training:
        // this way it is precisely the reading of a restored state that is checked.
        var before = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(beforeSnapshot);
        Assert.Equal(UntrainedStateSha256, CanonicalStateHash(before.ToSnapshot()));

        // The four exam rows read by the internal path: an untrained state
        // cannot have a single chosen route, all four answers are deferred.
        var correctBefore = 0;
        foreach (var row in fixture.Exam)
        {
            var decision = before.RouteForEvaluation(row.Prompt);

            // The refusal comes at the very first door, "there is no trained signal", so the kind
            // of the route, the target unit and the numbers in it are all strictly predictable.
            Assert.Equal(ProjectWikiRequestRouteKind.NotProjectWiki, decision.RouteKind);
            Assert.Equal("main-orchestrator", decision.TargetUnitId);
            Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, decision.DecisionStatus);
            Assert.False(decision.CanStartTargetRunner);
            Assert.Equal(0.0, decision.Confidence);
            Assert.Equal(0.0, decision.TopTwoMargin);
            Assert.Contains("request_routing_model_untrained", decision.Warnings);

            if (IsCorrectlySelected(decision, row))
                correctBefore++;
        }

        // The main number "before": zero right out of four.
        Assert.Equal(0, correctBefore);

        // The only training: eight rows in the original order, eighteen epochs inside.
        var trained = ProjectWikiRequestRoutingTrainableModel.Train(BuildTrainingPairs(fixture.Train));
        var trainedSnapshot = trained.ToSnapshot();

        // The trained state must match the one recorded by the experiment: otherwise the answers of another model
        // would be compared below, and the numbers of the acquisition would mean nothing.
        Assert.Equal(TrainedStateSha256, CanonicalStateHash(trainedSnapshot));
        Assert.Equal(ExpectedFeatureCount, trainedSnapshot.TokenWeights.Count);

        // The same four rows after the training: each must give its right route with the
        // same confidence and margin that the experiment recorded.
        var correctAfter = 0;
        for (var index = 0; index < fixture.Exam.Length; index++)
        {
            var row = fixture.Exam[index];
            var historical = HistoricalAfterReadouts[index];

            // The order of the rows and their names are pinned by the set: the comparison goes not by the place in the array but by
            // the name of the row, so that a substitution of the order does not pass silently.
            Assert.Equal(historical.Id, row.Id);

            var decision = trained.RouteForEvaluation(row.Prompt);
            AssertMatchesHistoricalReadout(decision, row, historical);

            if (IsCorrectlySelected(decision, row))
                correctAfter++;
        }

        // The main number "after": four right out of four. Together with the zero above this is precisely
        // the acquisition of a skill, 0 out of 4 → 4 out of 4.
        Assert.Equal(fixture.Exam.Length, correctAfter);
        Assert.Equal(4, correctAfter);

        // The training must change the state: otherwise the "acquisition" would be a coincidence.
        Assert.NotEqual(CanonicalStateHash(beforeSnapshot), CanonicalStateHash(trainedSnapshot));
    }

    /// <summary>
    /// The cold restoration: the exported state is brought up into a NEW model object without
    /// training, and the answers of the internal path match the answers of the trained model to the last
    /// bit, while the size of the state stays the same: 59 834 → 59 834 bytes.
    ///
    /// Why this case is needed. The instruction of the registry requires closing the reading not only of the trained
    /// but also of the RESTORED state. The case above in the file compares only the fingerprint of the parameters
    /// of the restored model; it does not read the consumer's answers themselves.
    /// </summary>
    [Fact]
    public void ColdRestoredSnapshot_AnswersIdenticallyWithoutTraining()
    {
        var fixture = LoadFixture();

        // One training, the same only unavoidable fit as in the case of the acquisition.
        var trained = ProjectWikiRequestRoutingTrainableModel.Train(BuildTrainingPairs(fixture.Train));

        // The export of the state: precisely these bytes are the "saved model".
        var exportedBytes = JsonSerializer.SerializeToUtf8Bytes(trained.ToSnapshot(), JsonOptions);

        // The size of the state is the number that the experiment recorded in both arms.
        Assert.Equal(ExpectedSnapshotBytes, exportedBytes.Length);

        // And this is not just a matching length: the bytes must match the pinned snapshot of arm A.
        Assert.Equal(
            HistoricalAfterSnapshotSha256,
            Convert.ToHexString(SHA256.HashData(exportedBytes)).ToLowerInvariant());

        // The cold load: the snapshot is read back from the exported bytes and brought up into
        // a NEW model object. Training is not called even once.
        var reread = JsonSerializer.Deserialize<ProjectWikiRequestRoutingModelSnapshot>(exportedBytes, JsonOptions);
        Assert.NotNull(reread);
        var restored = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(reread!);

        // This really is another object and not the very same one: otherwise the "cold load" would be
        // a word without content.
        Assert.NotSame(trained, restored);

        // The parameters matched, and the size of the state after the restoration is the same: 59 834 → 59 834.
        var restoredBytes = JsonSerializer.SerializeToUtf8Bytes(restored.ToSnapshot(), JsonOptions);
        Assert.Equal(exportedBytes.Length, restoredBytes.Length);
        Assert.Equal(ExpectedSnapshotBytes, restoredBytes.Length);
        Assert.Equal(TrainedStateSha256, CanonicalStateHash(restored.ToSnapshot()));

        // The main thing in this case: the answers of the consumer. The four rows are read on the trained and on
        // the restored model and are compared by BITS and not by a wide tolerance: this is what
        // the card orders, section 5, item 5.
        for (var index = 0; index < fixture.Exam.Length; index++)
        {
            var row = fixture.Exam[index];
            var historical = HistoricalAfterReadouts[index];

            var fromTrained = trained.RouteForEvaluation(row.Prompt);
            var fromRestored = restored.RouteForEvaluation(row.Prompt);

            // The restored model must match both the trained one and the historical reading.
            AssertMatchesHistoricalReadout(fromRestored, row, historical);
            Assert.Equal(fromTrained.RouteKind, fromRestored.RouteKind);
            Assert.Equal(fromTrained.TargetUnitId, fromRestored.TargetUnitId);
            Assert.Equal(fromTrained.DecisionStatus, fromRestored.DecisionStatus);
            Assert.Equal(
                BitConverter.DoubleToInt64Bits(fromTrained.Confidence),
                BitConverter.DoubleToInt64Bits(fromRestored.Confidence));
            Assert.Equal(
                BitConverter.DoubleToInt64Bits(fromTrained.TopTwoMargin),
                BitConverter.DoubleToInt64Bits(fromRestored.TopTwoMargin));
        }

        // The second, independent support: the same cold reading but from the pinned bytes of the experiment and
        // not from a fresh export. If the consumer loses the weights or the encoding when reading someone else's
        // saved file, this will be seen precisely here.
        var frozen = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(
            LoadFrozenSnapshot("A", "after-snapshot.json", HistoricalAfterSnapshotSha256));
        Assert.Equal(TrainedStateSha256, CanonicalStateHash(frozen.ToSnapshot()));
        for (var index = 0; index < fixture.Exam.Length; index++)
            AssertMatchesHistoricalReadout(
                frozen.RouteForEvaluation(fixture.Exam[index].Prompt),
                fixture.Exam[index],
                HistoricalAfterReadouts[index]);
    }

    /// <summary>
    /// The public gate is intact, and the internal evaluation path stands NEXT TO the public one and not instead of it.
    ///
    /// Why this case is needed. Having opened the internals to the tests, it is easy to turn the acceptance imperceptibly into
    /// a bypass of the gate: it is enough for the public entry to begin one day to answer "chosen" without
    /// a check on held-out rows. This case requires the reverse, a proof that
    /// the public entry still defers and that the threshold of the gate is not lowered.
    /// </summary>
    [Fact]
    public void PublicRoute_StaysGatedBesideInternalEvaluationReader()
    {
        // The accuracy threshold on held-out rows is compared literally: lowering the threshold is
        // a weakening of the gate, even if all the answers stayed the same.
        Assert.Equal(0.95, ProjectWikiRequestRoutingTrainableModel.MinimumHeldOutRouteAccuracy);

        // The public entry must exist and be public.
        var publicRoute = typeof(ProjectWikiRequestRoutingTrainableModel).GetMethod(
            "Route",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public,
            [typeof(string)]);
        Assert.NotNull(publicRoute);
        Assert.True(publicRoute!.IsPublic);

        // The internal evaluation path must exist and be visible only inside the assembly
        // of the domain and to the friend test assembly: neither public nor private.
        var internalRoute = typeof(ProjectWikiRequestRoutingTrainableModel).GetMethod(
            "RouteForEvaluation",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            [typeof(string)]);
        Assert.NotNull(internalRoute);
        Assert.True(internalRoute!.IsAssembly);
        Assert.False(internalRoute.IsPublic);
        Assert.False(internalRoute.IsPrivate);

        // Both entries are two entries and not one: different methods of one type.
        Assert.NotEqual(publicRoute.MetadataToken, internalRoute.MetadataToken);

        var fixture = LoadFixture();
        var trained = ProjectWikiRequestRoutingTrainableModel.Train(BuildTrainingPairs(fixture.Train));
        var restored = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(trained.ToSnapshot());

        for (var index = 0; index < fixture.Exam.Length; index++)
        {
            var row = fixture.Exam[index];
            var historical = HistoricalAfterReadouts[index];

            // A freshly trained model has no evidence of a check at all: the public entry
            // defers and names the exact reason: no gate is attached to the snapshot.
            var publicDecision = trained.Route(row.Prompt);
            Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, publicDecision.DecisionStatus);
            Assert.False(publicDecision.CanStartTargetRunner);
            Assert.Contains("request_routing_missing_or_failed_eval_gate", publicDecision.Warnings);
            Assert.Contains("request_routing_snapshot_missing_eval_gate", publicDecision.Warnings);

            // The one restored from the snapshot has a gate attached, but the snapshot itself recorded "not passed":
            // the reason of the refusal is different, and this too is checked by an exact mark.
            var restoredDecision = restored.Route(row.Prompt);
            Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass, restoredDecision.DecisionStatus);
            Assert.False(restoredDecision.CanStartTargetRunner);
            Assert.Contains("request_routing_missing_or_failed_eval_gate", restoredDecision.Warnings);
            Assert.Contains("request_routing_gate_not_passed_in_snapshot", restoredDecision.Warnings);

            // And the very meaning of the words "next to": on THE SAME request with THE SAME model the internal path
            // chooses the right route while the public one defers. This means that the gate stands on
            // the public entry and is not cut out for the sake of the acceptance.
            var evaluationDecision = trained.RouteForEvaluation(row.Prompt);
            AssertMatchesHistoricalReadout(evaluationDecision, row, historical);
            Assert.True(evaluationDecision.CanStartTargetRunner);
            Assert.NotEqual(publicDecision.DecisionStatus, evaluationDecision.DecisionStatus);
        }
    }

    // The one place where "the answer is right" is decided: a route is chosen AND the kind of the route AND the target unit
    // matched the expectation of the set. A deferred answer does not count as right, the same way as in
    // the experiment's meter (Program.cs:245).
    private static bool IsCorrectlySelected(ProjectWikiRequestRoutingDecision decision, FixtureRow row)
        => decision.DecisionStatus == ProjectWikiRequestRoutingDecisionStatus.Selected
           && decision.RouteKind == row.ExpectedRouteKind
           && string.Equals(decision.TargetUnitId, row.ExpectedTargetUnitId, StringComparison.Ordinal);

    // Comparing one answer with the historical reading: all the axes are kept and not only
    // the aggregate: the kind of the route, the target unit, the state of the decision, the confidence and the margin.
    private static void AssertMatchesHistoricalReadout(
        ProjectWikiRequestRoutingDecision decision,
        FixtureRow row,
        HistoricalExamReadout historical)
    {
        // The expectation of the set and the historical reading must speak about one and the same route:
        // this is a protection against a mismatch of the two sources of expectations.
        Assert.Equal(row.ExpectedRouteKind, historical.ExpectedRouteKind);
        Assert.Equal(row.ExpectedTargetUnitId, historical.ExpectedTargetUnitId);

        Assert.Equal(historical.ExpectedRouteKind, decision.RouteKind);
        Assert.Equal(historical.ExpectedTargetUnitId, decision.TargetUnitId);
        Assert.Equal(ProjectWikiRequestRoutingDecisionStatus.Selected, decision.DecisionStatus);

        // A chosen answer carries no warnings: in the historical reading the list is empty.
        Assert.Empty(decision.Warnings);

        // The fractional numbers go with the tolerance assigned by the card and not an order of magnitude wider.
        Assert.Equal(historical.Confidence, decision.Confidence, HistoricalReadoutTolerance);
        Assert.Equal(historical.TopTwoMargin, decision.TopTwoMargin, HistoricalReadoutTolerance);
    }

    // The pairs are built verbatim the same way as in the existing case above and in the experiment's meter
    // (Program.cs:72–77). The repetition is made deliberately: the work order forbids editing
    // the existing case, so its body is not moved out into a common helper.
    private static ProjectWikiRequestRoutingDpoPair[] BuildTrainingPairs(FixtureRow[] rows)
        => rows.Select(row => new ProjectWikiRequestRoutingDpoPair(
            row.Id,
            "isolated-project-wiki-route",
            row.Prompt,
            row.ExpectedRouteKind,
            row.Prompt,
            $"route_kind: {row.ExpectedRouteKind}\ntarget_unit_id: {row.ExpectedTargetUnitId}",
            $"[WRONG: wrong_training_unit]\nroute_kind: {(row.ExpectedRouteKind == ProjectWikiRequestRouteKind.NotProjectWiki ? ProjectWikiRequestRouteKind.ProjectWikiRequestRouterTraining : ProjectWikiRequestRouteKind.NotProjectWiki)}",
            "wrong_training_unit")).ToArray();

    // The set is read in the same place where the existing case reads it and is compared by bytes the same way.
    private static Fixture LoadFixture()
    {
        var fixtureBytes = File.ReadAllBytes(ResolveFixturePath());
        Assert.Equal(FixtureSha256, Convert.ToHexString(SHA256.HashData(fixtureBytes)).ToLowerInvariant());

        var fixture = JsonSerializer.Deserialize<Fixture>(fixtureBytes, JsonOptions);
        Assert.NotNull(fixture);
        Assert.Equal(8, fixture!.Train.Length);
        Assert.Equal(4, fixture.Exam.Length);
        return fixture;
    }

    // The pinned snapshot of an arm of the experiment is read by bytes and compared by its fingerprint BEFORE the parsing:
    // a substitution of the file must fail here and not show up as strange numbers below. The line
    // breaks in these files are not normalized: the fingerprint is computed over the raw bytes.
    private static ProjectWikiRequestRoutingModelSnapshot LoadFrozenSnapshot(
        string arm,
        string fileName,
        string expectedSha256)
    {
        var path = Path.Combine(
            ResolveRepositoryRoot(),
            "experiments-v2", "RP01-MICRO", "WC01", "results", "attempt-001", arm, fileName);
        Assert.True(File.Exists(path), $"Закреплённый снимок опыта не найден: {path}");

        var bytes = File.ReadAllBytes(path);
        Assert.Equal(expectedSha256, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());

        var snapshot = JsonSerializer.Deserialize<ProjectWikiRequestRoutingModelSnapshot>(bytes, JsonOptions);
        Assert.NotNull(snapshot);
        return snapshot!;
    }

    // The root of the repository is looked for by climbing from the build directory by the same sign as in
    // the existing case, so that the tests do not depend on the working directory of the launch.
    private static string ResolveRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return directory!.FullName;
    }

    // One historical reading of an exam row: the name of the row, the expected route and
    // the target unit, plus the confidence and the margin between the two best that the experiment recorded.
    private sealed record HistoricalExamReadout(
        string Id,
        ProjectWikiRequestRouteKind ExpectedRouteKind,
        string ExpectedTargetUnitId,
        double Confidence,
        double TopTwoMargin);

    // The canonical projection of the state repeats the meter's StateHash (Program.cs:269–276):
    // the labels, the biases and the weights of the features, ordered by key with an ordinal comparison.
    private static string CanonicalStateHash(ProjectWikiRequestRoutingModelSnapshot state)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            state.Labels,
            state.Biases,
            tokenWeights = state.TokenWeights
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => new { token = pair.Key, weights = pair.Value })
        }, JsonOptions))).ToLowerInvariant();

    // The set lies in the place pinned by the plan inside the repository; the root is looked for by climbing
    // from the build directory, so that the test does not depend on the working directory of the launch.
    private static string ResolveFixturePath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        var path = Path.Combine(directory!.FullName,
            "experiments-v2", "RP01-MICRO", "WC01", "fixture.json");
        Assert.True(File.Exists(path), $"Закреплённый планом набор не найден: {path}");
        return path;
    }

    private sealed record Fixture(string ExperimentId, FixtureRow[] Train, FixtureRow[] Exam);

    private sealed record FixtureRow(
        string Id,
        string Prompt,
        ProjectWikiRequestRouteKind ExpectedRouteKind,
        string ExpectedTargetUnitId,
        string Group);
}
