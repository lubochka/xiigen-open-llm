// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Acceptance of transfer Q59: separating the coordinate names of a single word and of a pair of neighbouring words in
// the trainable request router of the project wiki.
//
// What is checked in substance. The router decides to which handler a request is given, and
// relies on learned weights that lie under coordinate names. While the name of a single word and the name
// of a pair of words were built the same way, the word `load_customer` and the pair `load`+`customer` were written into one
// address and shared one weight: the training put two different meanings into one quantity and could
// never tell them apart again.
//
// Why a test of the new behaviour alone is not enough, and this is the main thing in this file. It was not possible to repair only
// the building of the names: every ALREADY saved state has old addresses. If the
// old branch had moved by even one step, every trained saved state would have begun to route
// differently in silence, and not one existing test would have turned red by itself, because
// not one of them compares the decisions of a restored state with their former values.
// Therefore the second test below compares the decisions on a pinned saved state of the OLD
// format with numbers taken on the code BEFORE this transfer, and these numbers stand here as immutable
// constants.
//
// Where the constants of the old branch come from. They were taken by a one-time capture on the branch tip
// `2d5b44cd7eb`, that is, on the product code BEFORE the change, on the pinned donor
// `experiments-v2/RP01-MICRO/WK01/results/attempt-001/A/after-snapshot.json`
// (9737 bytes, the fingerprint `427f89669a21c368ab886455b2961b36103dad8889dc97df91b386e260507bd0`).
// The numbers taken are saved in the evidence journal
// `artifacts/fbe/FIX-WK/q59-feature-key-isolation/steps/01-baseline-legacy-readout-before-transfer.json`.
// An independent confirmation of their correctness: three of them matched verbatim the numbers
// pinned in the transfer card as the historical measurement of arm A, to the last digit.
//
// What this file does NOT check and cannot confirm. It measures neither time, nor memory, nor
// the size of the saved state: the cost numbers written in the card were accepted by the project owner
// on 22 November 2026, are not a gate and were not measured anew here. It does not require a growth of accuracy:
// the card says directly that a growth of accuracy is not mandatory. It does not prove the quality
// of the router on this small panel and does not give the right to open the public gate.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;
using ProjectWikiDomain;

public sealed class WikiFeatureKeyIsolationTests
{
    // The pinned donor of the old format: a real saved state of the former training.
    // It has no encoder version field at all: it is precisely this that makes it a fit donor for
    // the test of the old branch.
    private const string LegacyDonorRelativePath =
        "experiments-v2/RP01-MICRO/WK01/results/attempt-001/A/after-snapshot.json";

    private const int LegacyDonorBytes = 9737;

    private const string LegacyDonorSha256 =
        "427f89669a21c368ab886455b2961b36103dad8889dc97df91b386e260507bd0";

    // The name of the coordinate in which a word and a pair of words formerly collided.
    private const string CollidingJoinedKey = "load_customer";

    // The same two features with the new encoder: different names, different addresses.
    private const string IdentifierUnigramKey = "u:13:load_customer";
    private const string WordPairBigramKey = "b:4:load:8:customer";

    /// <summary>
    /// THE EXPECTATIONS OF THE OLD BRANCH, taken on the code BEFORE the transfer. Do not change them without a new capture on
    /// the code before the transfer: these numbers are the only thing that distinguishes "the old branch is indistinguishable" from
    /// mere words. Each row is one request of the panel: the decision of the internal reading of answers, its
    /// confidence and the margin between the two best routes, then the decision of the public entry.
    /// </summary>
    private static readonly LegacyReadoutExpectation[] LegacyReadoutExpectations =
    [
        new("K-Q1", "Train code trace using source calls from load_customer.",
            ProjectWikiRequestRouteKind.CodeTraceTraining,
            ProjectWikiRequestRoutingDecisionStatus.Selected,
            "code-trace-builder-unit",
            0.8928919562236168,
            0.2285504344496469,
            true),
        new("K-Q2", "Answer the wiki question about which components load customer records.",
            ProjectWikiRequestRouteKind.NotProjectWiki,
            ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
            "main-orchestrator",
            0.27118300165101483,
            0.011068693944939381,
            false),
        new("K-Q3", "Learn source call edges in save_order for code trace training.",
            ProjectWikiRequestRouteKind.CodeTraceTraining,
            ProjectWikiRequestRoutingDecisionStatus.Selected,
            "code-trace-builder-unit",
            0.8864178709995946,
            0.1945286586393164,
            true),
        new("K-Q4", "Use project wiki evidence to answer how components save order records.",
            ProjectWikiRequestRouteKind.CodeTraceTraining,
            ProjectWikiRequestRoutingDecisionStatus.Selected,
            "code-trace-builder-unit",
            0.8622675323525363,
            0.07481917147269898,
            true),
        new("K-Q5", "Train code trace on source call edges.",
            ProjectWikiRequestRouteKind.CodeTraceTraining,
            ProjectWikiRequestRoutingDecisionStatus.Selected,
            "code-trace-builder-unit",
            0.8939313600470958,
            0.23417419115948374,
            true),
        new("K-Q6", "Answer the project wiki question about service ownership.",
            ProjectWikiRequestRouteKind.NotProjectWiki,
            ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
            "main-orchestrator",
            0.17730454192763587,
            0.0072369200786790155,
            false)
    ];

    /// <summary>
    /// The proof of the new behaviour through an ordinary caller: training from a clean
    /// state separates a single word and a pair of neighbouring words into DIFFERENT coordinates.
    ///
    /// Why precisely the collision `load_customer`. The training row K-T1 contains the single word
    /// `load_customer`, and the row K-T2 contains the neighbouring pair `load`+`customer`. Before this transfer both
    /// features received one name, `load_customer`, and were added into one weight. The test looks at
    /// the result of the real training path, the named coordinates of the saved state.
    /// </summary>
    [Fact]
    public void TrainedModel_SeparatesIdentifierAndWordPairCoordinates()
    {
        // Training from a clean state on the four training rows of the panel: the ordinary
        // public entry, without substitutions and without a prepared state.
        var model = ProjectWikiRequestRoutingTrainableModel.Train(BuildFrozenTrainingRows());
        var snapshot = model.ToSnapshot();

        // New training must mark its state with the new encoder: by this mark
        // a future reader will learn under which names these weights lie.
        Assert.Equal(
            ProjectWikiRequestRoutingTrainableModel.NamespacedLengthFeatureKeyCodecVersion,
            snapshot.FeatureKeyCodecVersion);

        // The main assertion: both features are present, and each has its OWN name.
        Assert.True(
            snapshot.TokenWeights.ContainsKey(IdentifierUnigramKey),
            $"Ожидалась координата одиночного слова '{IdentifierUnigramKey}'. Фактические имена: " +
            string.Join(", ", snapshot.TokenWeights.Keys.OrderBy(key => key, StringComparer.Ordinal)));
        Assert.True(
            snapshot.TokenWeights.ContainsKey(WordPairBigramKey),
            $"Ожидалась координата пары слов '{WordPairBigramKey}'. Фактические имена: " +
            string.Join(", ", snapshot.TokenWeights.Keys.OrderBy(key => key, StringComparer.Ordinal)));

        // The former merged name must not be in the new state: it is precisely what the collision
        // was. Its absence is precisely the removed defect.
        Assert.False(
            snapshot.TokenWeights.ContainsKey(CollidingJoinedKey),
            $"Слитое имя координаты '{CollidingJoinedKey}' осталось в новом состоянии: " +
            "столкновение одиночного слова и пары слов не устранено.");

        // Two names are two DIFFERENT addresses and not two views of one: the weight vectors must be
        // separate objects, otherwise an edit of one would imperceptibly move the other.
        Assert.NotSame(
            snapshot.TokenWeights[IdentifierUnigramKey],
            snapshot.TokenWeights[WordPairBigramKey]);

        // The independence of the addresses is also visible from the number of coordinates: the old state has 38 of them on the same
        // training rows, because two features shared one name; after the separation
        // there are 39. This is the same number that the transfer card pinned for arm B.
        Assert.Equal(39, snapshot.TokenWeights.Count);
    }

    /// <summary>
    /// THE MAIN test of this transfer: the old branch is indistinguishable from the former code.
    ///
    /// A saved state without the version field is restored by the old branch and gives THE SAME
    /// scores and THE SAME decisions that the code before the transfer gave. The comparison goes with the constants above,
    /// taken on the code BEFORE the change, and not with numbers obtained on the new code: otherwise an error in
    /// the encoder itself would give an equally wrong expectation and an equally green test.
    /// </summary>
    [Fact]
    public void LegacySnapshotWithoutCodecVersion_PreservesPreTransferReadout()
    {
        var donorBytes = File.ReadAllBytes(ResolveLegacyDonorPath());

        // The donor is pinned by its bytes and fingerprint: if it is substituted, the numbers below stop being
        // expectations precisely for it, and the test must say this directly and not stay silent.
        Assert.Equal(LegacyDonorBytes, donorBytes.Length);
        Assert.Equal(
            LegacyDonorSha256,
            Convert.ToHexString(SHA256.HashData(donorBytes)).ToLowerInvariant());

        var snapshot = JsonSerializer.Deserialize<ProjectWikiRequestRoutingModelSnapshot>(
            donorBytes,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(snapshot);

        // This state has no version field at all: this is what makes it a real donor of the old
        // branch and not a state to which a version was added by hand.
        Assert.Null(snapshot!.FeatureKeyCodecVersion);

        // It is precisely the merged coordinate that is present in the state: the very address where formerly
        // a word and a pair of words were added together. It is impossible to split it into two weights, so
        // the only honest reading is by the old branch.
        Assert.True(snapshot.TokenWeights.ContainsKey(CollidingJoinedKey));
        Assert.False(snapshot.TokenWeights.ContainsKey(IdentifierUnigramKey));
        Assert.False(snapshot.TokenWeights.ContainsKey(WordPairBigramKey));

        var model = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(snapshot);

        foreach (var expectation in LegacyReadoutExpectations)
        {
            // The internal reading of answers: it is precisely what shows the learned choice that is not covered
            // by the public gate.
            var evaluation = model.RouteForEvaluation(expectation.Prompt);

            Assert.Equal(expectation.RouteKind, evaluation.RouteKind);
            Assert.Equal(expectation.Status, evaluation.DecisionStatus);
            Assert.Equal(expectation.TargetUnitId, evaluation.TargetUnitId);
            Assert.Equal(expectation.CanStartTargetRunner, evaluation.CanStartTargetRunner);

            // The scores are compared as the numbers themselves and not with a tolerance: the old branch must
            // repeat the former code exactly. Any shift here means that every
            // trained saved state has begun to route differently.
            Assert.Equal(expectation.Confidence, evaluation.Confidence);
            Assert.Equal(expectation.TopTwoMargin, evaluation.TopTwoMargin);

            // The public entry remains without the right to launch a recipient: this state has not passed the gate
            // of the held-out check, and the transfer of the encoder does not change this.
            var publicRoute = model.Route(expectation.Prompt);
            Assert.Equal(ProjectWikiRequestRouteKind.NotProjectWiki, publicRoute.RouteKind);
            Assert.Equal(
                ProjectWikiRequestRoutingDecisionStatus.NeedsSecondPass,
                publicRoute.DecisionStatus);
            Assert.False(publicRoute.CanStartTargetRunner);
        }
    }

    /// <summary>
    /// The refusal on an unrecognised encoder version comes BEFORE a route is read.
    ///
    /// An empty string is deliberately checked separately from an unfamiliar name: a field that is present but
    /// empty is a sign of a corrupted record and not a sign of an old state, and falling
    /// back to any branch is forbidden here. An absent field is a separate legitimate
    /// case, and it is checked on the real old donor in the test above.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("namespaced-length-v3")]
    [InlineData("legacy-joined-v2")]
    [InlineData("LEGACY-JOINED-V1")]
    public void UnrecognizedCodecVersion_IsRejectedBeforeRouteReadout(string unrecognizedVersion)
    {
        // A real state is taken, trained by the ordinary entry, and is corrupted in exactly one field:
        // this way the test speaks precisely about the version and not about unfit weights.
        var trained = ProjectWikiRequestRoutingTrainableModel
            .Train(BuildFrozenTrainingRows())
            .ToSnapshot();
        var damaged = trained with { FeatureKeyCodecVersion = unrecognizedVersion };

        // The refusal comes from the restoration itself: no model arises at all, so it is physically impossible to read
        // even one route by this state. This is precisely "before a route is read"
        // and not a check of the order of lines inside the reading.
        var refusal = Assert.Throws<InvalidDataException>(
            () => ProjectWikiRequestRoutingTrainableModel.FromSnapshot(damaged));

        // The reason of the refusal names both the unfit name itself and both recognised ones: a human who
        // sees this in the log will not have to look for the permissible values in the code.
        Assert.Contains(unrecognizedVersion, refusal.Message, StringComparison.Ordinal);
        Assert.Contains(
            ProjectWikiRequestRoutingTrainableModel.LegacyJoinedFeatureKeyCodecVersion,
            refusal.Message,
            StringComparison.Ordinal);
        Assert.Contains(
            ProjectWikiRequestRoutingTrainableModel.NamespacedLengthFeatureKeyCodecVersion,
            refusal.Message,
            StringComparison.Ordinal);

        // The original state is not touched: the refusal "fixes" nothing and does no additional training.
        Assert.Equal(
            ProjectWikiRequestRoutingTrainableModel.NamespacedLengthFeatureKeyCodecVersion,
            trained.FeatureKeyCodecVersion);
    }

    /// <summary>
    /// The encoder is not lost at any step of the saving path, and the restored state
    /// is read with the same decisions, without repeated training.
    ///
    /// Why this test is separate. On the working path the training composition calls
    /// `WithGateEvidence(...).ToSnapshot(...)`, that is, between the training and the file there is a step
    /// that creates a NEW model. If the encoder were not carried over there, the saved file would declare
    /// the old branch with the new coordinate names, and every future reader would stop
    /// finding the weights: silently, with a confident but foreign answer.
    /// </summary>
    [Fact]
    public void TrainedCodecVersion_SurvivesGateEvidenceAndJsonRoundTrip()
    {
        var model = ProjectWikiRequestRoutingTrainableModel.Train(BuildFrozenTrainingRows());

        // The decisions of the trained model are remembered before the saving, to be compared with the decisions
        // of the restored one: the answers themselves are compared and not only the text of the file.
        var decisionsBeforeSave = LegacyReadoutExpectations
            .Select(expectation => model.RouteForEvaluation(expectation.Prompt))
            .ToArray();

        // The step of attaching the gate evidence: it is precisely the one that stands on the working path of saving.
        // The evidence taken is the very one that a saving without a passed gate puts.
        var withGate = model.WithGateEvidence(model.ToSnapshot().ToGateEvidence());
        var savedSnapshot = withGate.ToSnapshot();

        Assert.Equal(
            ProjectWikiRequestRoutingTrainableModel.NamespacedLengthFeatureKeyCodecVersion,
            savedSnapshot.FeatureKeyCodecVersion);

        // A full round trip through the text of the file with the same settings with which the publisher
        // of the training result writes.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var restoredSnapshot = JsonSerializer.Deserialize<ProjectWikiRequestRoutingModelSnapshot>(
            JsonSerializer.Serialize(savedSnapshot, options),
            options);
        Assert.NotNull(restoredSnapshot);
        Assert.Equal(
            ProjectWikiRequestRoutingTrainableModel.NamespacedLengthFeatureKeyCodecVersion,
            restoredSnapshot!.FeatureKeyCodecVersion);

        // The names of the coordinates reached the file as they are, separated.
        Assert.True(restoredSnapshot.TokenWeights.ContainsKey(IdentifierUnigramKey));
        Assert.True(restoredSnapshot.TokenWeights.ContainsKey(WordPairBigramKey));
        Assert.False(restoredSnapshot.TokenWeights.ContainsKey(CollidingJoinedKey));

        var restoredModel = ProjectWikiRequestRoutingTrainableModel.FromSnapshot(restoredSnapshot);

        for (var index = 0; index < LegacyReadoutExpectations.Length; index++)
        {
            // The restored state answers with the same as the trained one did: the weights are found
            // under the same names. Not a single call of training happens on the load.
            var restoredDecision = restoredModel.RouteForEvaluation(LegacyReadoutExpectations[index].Prompt);
            Assert.Equal(decisionsBeforeSave[index].RouteKind, restoredDecision.RouteKind);
            Assert.Equal(decisionsBeforeSave[index].DecisionStatus, restoredDecision.DecisionStatus);
            Assert.Equal(decisionsBeforeSave[index].Confidence, restoredDecision.Confidence);
            Assert.Equal(decisionsBeforeSave[index].TopTwoMargin, restoredDecision.TopTwoMargin);
        }

        // The public gate has stayed closed: training on four rows does not give the right
        // to launch a recipient, and the transfer of the encoder does not change this.
        Assert.False(savedSnapshot.GatePassed);
        Assert.False(savedSnapshot.SemanticQualityClaimed);
        Assert.False(savedSnapshot.PublishAllowed);
    }

    /// <summary>
    /// The four training rows of the panel in a fixed order, assembled by the same contract of a preference
    /// pair as in the original experiment. The order of the rows matters: the training goes over them
    /// sequentially, and a permutation would change the weights.
    /// </summary>
    private static ProjectWikiRequestRoutingDpoPair[] BuildFrozenTrainingRows()
        =>
        [
            BuildTrainingRow(
                "K-T1",
                "Train the code trace builder on calls inside load_customer.",
                ProjectWikiRequestRouteKind.CodeTraceTraining,
                "code-trace-builder-unit"),
            BuildTrainingRow(
                "K-T2",
                "Answer the project wiki question about how services load customer records.",
                ProjectWikiRequestRouteKind.WikiQuestionAnswer,
                "project-local-wiki-orchestrator"),
            BuildTrainingRow(
                "K-T3",
                "Train the code trace builder on calls inside save_order.",
                ProjectWikiRequestRouteKind.CodeTraceTraining,
                "code-trace-builder-unit"),
            BuildTrainingRow(
                "K-T4",
                "Answer the project wiki question about how services save order records.",
                ProjectWikiRequestRouteKind.WikiQuestionAnswer,
                "project-local-wiki-orchestrator")
        ];

    // One training row: the chosen answer names the kind of the route and the recipient, the rejected one
    // is marked as a wrong training recipient. The line break here is one line feed
    // character, as in the original experiment.
    private static ProjectWikiRequestRoutingDpoPair BuildTrainingRow(
        string pairId,
        string prompt,
        ProjectWikiRequestRouteKind expectedRouteKind,
        string targetUnitId)
        => new(
            pairId,
            "isolated-project-wiki-route",
            prompt,
            expectedRouteKind,
            prompt,
            $"route_kind: {expectedRouteKind}\ntarget_unit_id: {targetUnitId}",
            "[WRONG: wrong_training_unit]\nroute_kind: NotProjectWiki",
            "wrong_training_unit");

    // The path to the pinned donor is built from the root of the repository, so as not to depend on the place
    // from which the test is launched.
    private static string ResolveLegacyDonorPath()
        => Path.Combine(
            FindRepositoryRoot(),
            LegacyDonorRelativePath.Replace('/', Path.DirectorySeparatorChar));

    // It climbs from the build folder to the root of the repository. The same technique as in the neighbouring tests
    // of this folder.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("WIKI_FEATURE_KEY_ISOLATION_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }

    // One expectation of the old branch: a request of the panel and everything that the code before the transfer answered on it.
    private sealed record LegacyReadoutExpectation(
        string Id,
        string Prompt,
        ProjectWikiRequestRouteKind RouteKind,
        ProjectWikiRequestRoutingDecisionStatus Status,
        string TargetUnitId,
        double Confidence,
        double TopTwoMargin,
        bool CanStartTargetRunner);
}
