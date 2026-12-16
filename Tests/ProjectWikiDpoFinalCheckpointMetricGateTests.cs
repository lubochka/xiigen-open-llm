// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using ContinuousLearning;
using DPO.Models;
using ProjectWikiDomain;

/// <summary>
/// The product behaviour under check: the publication threshold of a trained unit judges
/// the model by what it has learned BY THE END of the training and not by its average
/// behaviour in the course of the training.
///
/// Why this is important precisely in two directions. A trajectory that grew
/// has an average BELOW the final state: by the average a fit model would be
/// rejected. A trajectory that degraded has an average ABOVE the final
/// state: by the average an unfit model would be published. The second case
/// is more dangerous: a model that had worsened was being published.
///
/// The boundary of the claim of these tests. What is proven here is the logic of the decision and the meaning
/// of the fields: which number gets into the published fields and which decision
/// the common publication door takes. The end-to-end chain inside the manifest publisher is not checked
/// by a test and is established by reading the code: the check of the authority and of the source
/// stands before the metric threshold and rejects any batch that a test
/// is able to build, so from a test the live publisher does not reach the threshold.
/// This protection must not be weakened for the sake of the test's reach.
/// </summary>
public sealed class ProjectWikiDpoFinalCheckpointMetricGateTests : IDisposable
{
    private readonly string _artifactRoot = Path.Combine(
        Path.GetTempPath(),
        $"project-wiki-final-metrics-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_artifactRoot))
            Directory.Delete(_artifactRoot, recursive: true);
    }

    [Fact]
    public void DegradedTrajectory_PublishesNothing_BecauseFinalCheckpointIsBelowGate()
    {
        // The trajectory went down: it began well and ended badly. Its average
        // stays above the threshold 0.75, that is, the former logic would have let such
        // a model into publication.
        var decliningTrajectory = Trajectory(
            accuracies: [1.00, 0.95, 0.90, 0.60],
            rewardMargins: [0.90, 0.60, 0.30, -0.20],
            losses: [0.10, 0.20, 0.35, 0.80]);
        // The final checkpoint is bad: the share of pairs where the policy moved
        // towards the preferred answer more strongly than the reference fell to 0.40, and
        // the final preference margin became negative.
        var degradedFinalCheckpoint = Metrics(
            loss: 0.80f,
            accuracy: 0.40f,
            rewardMargin: -0.30f);

        var published = ProjectWikiDpoMetricRunner
            .BuildPublishedTrainingMetricsForTesting(
                decliningTrajectory,
                degradedFinalCheckpoint);

        // Two different numbers really diverged, and diverged in the dangerous
        // direction: the average passes the threshold, the final state does not.
        Assert.True(
            published.TrajectoryAverageAccuracy >= 0.75,
            $"Среднее по траектории должно проходить порог, иначе проверка ничего не доказывает; получено {published.TrajectoryAverageAccuracy}.");
        Assert.Equal(0.40, published.FinalAccuracy, 6);
        Assert.Equal(-0.30, published.FinalRewardMargin, 6);

        var gate = ProjectWikiDpoPublicationMetricGate.Evaluate(
            MetricRunResult(published, finalHeldOutAccuracy: 0.90));

        // The publication must be rejected: by the end of the training the model became worse.
        Assert.False(gate.IsSuccess);
        Assert.Equal(
            ProjectWikiDpoPublicationMetricGate.MetricsBelowGateErrorCode,
            gate.ErrorCode);
        Assert.False(ProjectWikiDpoPublicationMetricGate.Allows(
            MetricRunResult(published, finalHeldOutAccuracy: 0.90)));
    }

    [Fact]
    public void GrownTrajectory_IsAllowed_BecauseFinalCheckpointIsAboveGate()
    {
        // The trajectory went up: it began almost from zero and ended well. Its
        // average stays BELOW the threshold, that is, the former logic would have rejected this
        // fit model.
        var risingTrajectory = Trajectory(
            accuracies: [0.10, 0.30, 0.60, 0.80],
            rewardMargins: [-0.60, -0.30, 0.10, 0.40],
            losses: [0.90, 0.70, 0.40, 0.20]);
        // The final checkpoint is good.
        var grownFinalCheckpoint = Metrics(
            loss: 0.15f,
            accuracy: 0.96f,
            rewardMargin: 0.42f);

        var published = ProjectWikiDpoMetricRunner
            .BuildPublishedTrainingMetricsForTesting(
                risingTrajectory,
                grownFinalCheckpoint);

        // The reverse side of the same divergence: by the average this model
        // would fail, by the final state it is fit.
        Assert.True(
            published.TrajectoryAverageAccuracy < 0.75,
            $"Среднее по траектории должно НЕ проходить порог, иначе проверка ничего не доказывает; получено {published.TrajectoryAverageAccuracy}.");
        Assert.True(published.TrajectoryAverageRewardMargin < 0);
        Assert.Equal(0.96, published.FinalAccuracy, 6);

        var candidate = MetricRunResult(published, finalHeldOutAccuracy: 0.90);
        var gate = ProjectWikiDpoPublicationMetricGate.Evaluate(candidate);

        // The publication must be permitted: by the end of the training the model is good.
        Assert.True(gate.IsSuccess, gate.ErrorMessage);
        Assert.True(ProjectWikiDpoPublicationMetricGate.Allows(candidate));
    }

    // The second argument is the historical behaviour of the former two expressions on the same
    // input. It differs from case to case, and this is measured by a run and not assumed:
    // the former pipeline rejected a "not-a-number" correctly, while it let an infinity
    // through, because an infinity is greater than any threshold.
    [Theory]
    [InlineData("конечная точность на обучающем наборе не измерена", false)]
    [InlineData("конечная точность на обучающем наборе бесконечна", true)]
    [InlineData("конечный запас предпочтения не измерен", false)]
    [InlineData("конечная точность на отложенной выборке не измерена", false)]
    public void UnmeasuredFinalMetric_IsRefusedWithAClearReason(
        string caseName,
        bool historicalPipelineFormAlsoAllowedPublication)
    {
        // A healthy base in which exactly one number is corrupted. This way it is visible that
        // the refusal is caused precisely by the unmeasured value and not by something else.
        var healthyTrajectory = Trajectory(
            accuracies: [0.80, 0.85, 0.90, 0.95],
            rewardMargins: [0.20, 0.30, 0.40, 0.50],
            losses: [0.40, 0.30, 0.20, 0.10]);
        var published = ProjectWikiDpoMetricRunner
            .BuildPublishedTrainingMetricsForTesting(
                healthyTrajectory,
                Metrics(loss: 0.10f, accuracy: 0.95f, rewardMargin: 0.50f));
        var finalHeldOutAccuracy = 0.90;
        switch (caseName)
        {
            case "конечная точность на обучающем наборе не измерена":
                published = published with { FinalAccuracy = double.NaN };
                break;
            case "конечная точность на обучающем наборе бесконечна":
                published = published with
                {
                    FinalAccuracy = double.PositiveInfinity
                };
                break;
            case "конечный запас предпочтения не измерен":
                published = published with { FinalRewardMargin = double.NaN };
                break;
            default:
                finalHeldOutAccuracy = double.NaN;
                break;
        }

        var candidate = MetricRunResult(published, finalHeldOutAccuracy);
        var gate = ProjectWikiDpoPublicationMetricGate.Evaluate(candidate);

        // A refusal is mandatory, and the reason must be distinguishable from "did not reach
        // the threshold": a human must see that the number is simply not there.
        Assert.False(gate.IsSuccess);
        Assert.Equal(
            ProjectWikiDpoPublicationMetricGate.MetricsNotMeasuredErrorCode,
            gate.ErrorCode);
        Assert.False(ProjectWikiDpoPublicationMetricGate.Allows(candidate));

        // A comparison with the historical behaviour of the two former places, case by case.
        //
        // The manifest publisher refused on the condition "less than the threshold". A comparison
        // both with a "not-a-number" and with an infinity gives false here, so there was NO refusal
        // in ANY of the four cases: the write of the weights, the write of the manifest, the export
        // and the registration followed. This is the main hole.
        //
        // The training pipeline permitted on the reverse condition "not less than the threshold", and
        // it behaves differently: on a "not-a-number" the comparison is false and it refused
        // correctly, while on an infinity it is TRUE, because an infinity
        // is greater than any threshold, and it let it through too. That is, in the case
        // of an infinity both former places were wrong and not one.
        //
        // The new common rule refuses in all four cases: the right
        // behaviour of the pipeline is kept, and both gaps are closed.
        var historicalPipelineFormAllows =
            candidate.FinalAccuracy >= 0.75 &&
            candidate.FinalRewardMargin > 0 &&
            candidate.HeldOutAccuracy >= 0.75;
        var historicalPublisherFormRefuses =
            candidate.FinalAccuracy < 0.75 ||
            candidate.HeldOutAccuracy < 0.75 ||
            candidate.FinalRewardMargin <= 0;
        Assert.Equal(
            historicalPipelineFormAlsoAllowedPublication,
            historicalPipelineFormAllows);
        Assert.False(historicalPublisherFormRefuses);
    }

    [Fact]
    public async Task LiveRun_MeasuresTrainingSetOnceOnTheFinalCheckpoint_AndKeepsTrajectoryAverageSeparate()
    {
        var observations = new List<ProjectWikiDpoMetricBatchObservation>();
        var runner = new ProjectWikiDpoMetricRunner(
            CreateProjectWikiLegalTeacherAdmissionAuthority(),
            epochCount: 1,
            learningRate: 5e-2f,
            vocabSize: 128,
            contextLen: 16,
            hiddenDim: 16,
            numLayers: 1,
            numHeads: 4,
            numKvHeads: 1,
            ffnHiddenDim: 32,
            deterministicFreshInitialization: true,
            batchObserverForTesting: observations.Add);

        var result = await runner.TrainAndEvaluateAsync(
            "project-wiki-final-metrics-test-unit",
            "project-wiki-final-metrics-test-batch",
            BuildRows("train"),
            BuildRows("heldout"),
            _artifactRoot);

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var run = result.Value!;

        // The measurement of the training set on the final checkpoint really
        // took place: fifty rows, one for each training pair.
        var finalCheckpointEvaluation = observations
            .Where(observation => string.Equals(
                observation.Stage,
                ProjectWikiDpoMetricRunner
                    .FinalTrainingCheckpointEvaluationObservationStage,
                StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(50, finalCheckpointEvaluation.Length);
        // And it goes over the evaluation batches without a permit to mutate the weights: the permit
        // stays only with the training steps, this invariant is not weakened.
        Assert.All(finalCheckpointEvaluation, observation =>
            Assert.Null(observation.Batch.Admission));

        // The existing stages have not moved: there are as many observations as there were
        // before the change.
        Assert.Equal(
            50,
            CountStage(
                observations,
                ProjectWikiDpoMetricRunner.TrainingTokenizationObservationStage));
        Assert.Equal(
            50,
            CountStage(
                observations,
                ProjectWikiDpoMetricRunner.HeldOutTokenizationObservationStage));
        Assert.Equal(
            50,
            CountStage(
                observations,
                ProjectWikiDpoMetricRunner.StepManyTrainingObservationStage));
        Assert.Equal(
            100,
            CountStage(
                observations,
                ProjectWikiDpoMetricRunner
                    .PairDiagnosticEvaluationObservationStage));

        // The averages over the trajectory lie in their own separate fields and equal exactly
        // the weighted average over the training steps.
        var trainedPairCount = Math.Max(
            1,
            run.BatchSummaries.Sum(item => item.PairCount));
        Assert.Equal(
            run.BatchSummaries.Sum(item => item.Accuracy * item.PairCount)
                / trainedPairCount,
            run.TrajectoryAverageAccuracy,
            12);
        Assert.Equal(
            run.BatchSummaries.Sum(item => item.RewardMargin * item.PairCount)
                / trainedPairCount,
            run.TrajectoryAverageRewardMargin,
            12);
        Assert.Equal(
            run.BatchSummaries.Sum(item => item.Loss * item.PairCount)
                / trainedPairCount,
            run.TrajectoryAverageLoss,
            12);

        // The published final numbers are measured and finite: this is precisely what
        // the acceptance condition before the threshold requires.
        Assert.False(double.IsNaN(run.FinalAccuracy));
        Assert.False(double.IsInfinity(run.FinalAccuracy));
        Assert.False(double.IsNaN(run.FinalRewardMargin));
        Assert.False(double.IsInfinity(run.FinalRewardMargin));
        Assert.False(double.IsNaN(run.FinalLoss));
        Assert.False(double.IsInfinity(run.FinalLoss));
    }

    private static int CountStage(
        IEnumerable<ProjectWikiDpoMetricBatchObservation> observations,
        string stage)
        => observations.Count(observation => string.Equals(
            observation.Stage,
            stage,
            StringComparison.Ordinal));

    private static ProjectWikiDpoMetricBatchSummary[] Trajectory(
        double[] accuracies,
        double[] rewardMargins,
        double[] losses)
        => Enumerable
            .Range(0, accuracies.Length)
            .Select(index => new ProjectWikiDpoMetricBatchSummary(
                index + 1,
                $"trajectory-step-{index + 1}-first",
                $"trajectory-step-{index + 1}-last",
                5,
                losses[index],
                accuracies[index],
                rewardMargins[index],
                1.0,
                1.0,
                0.0))
            .ToArray();

    private static DpoMetrics Metrics(
        float loss,
        float accuracy,
        float rewardMargin)
        => new()
        {
            Step = 999,
            Loss = loss,
            UnscaledLoss = loss,
            Accuracy = accuracy,
            RewardMargin = rewardMargin
        };

    private static ProjectWikiDpoMetricRunResult MetricRunResult(
        ProjectWikiDpoMetricPublishedTrainingMetrics published,
        double finalHeldOutAccuracy)
        => new(
            "project-wiki-final-metrics-gate-run",
            "project-wiki-final-metrics-gate-unit",
            "project-wiki-final-metrics-gate-batch",
            "",
            "",
            "",
            1,
            0.01,
            "deterministic_fresh_policy",
            "copied_from_deterministic_fresh_policy",
            0,
            "",
            "",
            50,
            50,
            published.FinalLoss,
            published.FinalAccuracy,
            published.FinalRewardMargin,
            0.10,
            finalHeldOutAccuracy,
            0.40,
            0,
            0,
            1,
            0,
            "",
            [])
        {
            TrajectoryAverageLoss = published.TrajectoryAverageLoss,
            TrajectoryAverageAccuracy = published.TrajectoryAverageAccuracy,
            TrajectoryAverageRewardMargin =
                published.TrajectoryAverageRewardMargin
        };

    private static ProjectWikiDpoMetricPair[] BuildRows(string split)
        => Enumerable
            .Range(1, 50)
            .Select(index => new ProjectWikiDpoMetricPair(
                $"project-wiki-final-metrics-{split}-pair-{index:000}",
                $"wiki {split} prompt {index}",
                $"GOOD_PROJECT_WIKI_SIGNAL CHOSEN_IS_CORRECT split {split} row {index}",
                $"BAD_PROJECT_WIKI_SIGNAL [WRONG: {split}_defect - row {index}] REJECTED_IS_WRONG"))
            .ToArray();

    private static ServerOwnedLegalTrainingTeacherAdmissionAuthority
        CreateProjectWikiLegalTeacherAdmissionAuthority()
    {
        var configuration = ContinuousLearningTp1DpoConfiguration.Create(
            "qwen3.5:9b",
            new string('d', 64),
            new string('c', 64),
            LegalTrainingTeacherAdmissionAuthority.MaxBatchRows,
            $"sha256:{new string('a', 64)}",
            $"sha256:{new string('b', 64)}",
            Enumerable.Range(1, 32)
                .Select(static value => checked((byte)value))
                .ToArray());
        Assert.True(configuration.IsSuccess, configuration.ErrorMessage);

        return ServerOwnedLegalTrainingTeacherAdmissionAuthority
            .IssueFromAdmittedConfiguration(
                configuration.Value!,
                static () => true);
    }
}
