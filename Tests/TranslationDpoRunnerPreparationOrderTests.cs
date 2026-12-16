namespace LlmFromScratch.Tests;

using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using TransformerModel;
using TransformerModel.Config;
using TranslationDomain;
// The coordinator is needed by one gate of the lesson source: the combination of a repository
// initial and a seed continuation is rejected by its check of the options, without a host and
// without training.
using TranslationDomainTools;

/// <summary>
/// Why this file is separate and is not added to the neighbouring set of tests
/// of the runner that trains and evaluates translations.
///
/// The neighbouring file of tests (<c>Tests/TranslationDpoTrainEvaluateRunnerTests.cs</c>)
/// contains about four and a half thousand lines and covers the whole runner:
/// the lawfulness of the provenance of rows, the repository sets of direct
/// preference optimization (DPO, Direct Preference Optimization), the publication of
/// model checkpoints, the recovery of an unfinished publication and the path
/// boundaries. The change that this file checks is narrow: it changes only
/// the ORDER of preparing the material relative to the step that changes the state of the model
/// and adds a record of the actually chosen preparation to the report about the run plus
/// a comparison of this record when continuing from a saved checkpoint.
///
/// Therefore the tests live here: the subject is narrow, and little has to be read and kept in mind
/// when they change. The neighbouring file is deliberately not touched: it is accepted
/// and covers other subjects; when extending the coverage of the same runner,
/// first see both files.
///
/// Zero training: not a single test in this file reaches a training step or
/// accesses a teacher model. Where a seeded low-rank topology
/// (LoRA, Low-Rank Adaptation) is needed, it is created by applying the topology to
/// tiny models: this is seeding a shape and not updating the weights by training.
/// </summary>
public sealed class TranslationDpoRunnerPreparationOrderTests : IDisposable
{
    // The name of the file of the training corpus of translations in the repository: the same source as
    // in the neighbouring tests, so that the subject of the test is not replaced by data of its own.
    private const string SeedFileName = "language-translate-seed-v1.jsonl";

    // The encoding of the evidence and of the temporary files without a byte order mark.
    private static readonly Encoding Utf8NoBom =
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    // A temporary directory of its own for each run: there is no common state between the tests,
    // so the order of their execution does not affect the result.
    private readonly string _tempRoot = Path.Combine(
        Path.GetTempPath(),
        $"translation-dpo-runner-preparation-order-{Guid.NewGuid():N}");

    public TranslationDpoRunnerPreparationOrderTests()
    {
        // The directory is created in advance: the tests write reports and checkpoints
        // into it, and its absence is itself a part of the assertions.
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        // The temporary directory is deleted whole: the project forbids leaving temporary
        // working surfaces behind.
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    /// <summary>
    /// The actual capacity of both sets is measured by the preparation and not
    /// supposed. The contract of the card directly forbids considering that the held-out
    /// material fits along with the training one: it has a condition of its own, answers of its own and
    /// a requirement of its own for the place.
    ///
    /// A fact measured on the standard corpus and recorded by this test:
    /// the training set needs more place than the held-out one. Therefore a refusal
    /// of the held-out set alone is impossible on the standard corpus, and
    /// the test of the order below works on a separate technical negative
    /// input, as the contract provides.
    /// </summary>
    [Fact]
    public void PreparationFit_IsMeasuredForBothSplits_NotAssumed()
    {
        // The handoff of the material is built from the same training corpus as in the product.
        var handoff = BuildHandoffFromSeedCorpus();

        // The smallest window of the model with which the preparation of the training set
        // is successful is measured by trying and not taken from a report or from a guess.
        var minimumTrainWindow = FindMinimumWindow(window =>
            TranslationDpoTrainerBridge.BuildTrainDpoBatches(
                handoff,
                BuildSettings(window)).IsSuccess);

        // The same measurement for the held-out set, by a separate call of the preparation.
        var minimumHeldOutWindow = FindMinimumWindow(window =>
            TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
                handoff,
                BuildSettings(window)).IsSuccess);

        // Both sets must really be prepared: zero means that not a single
        // window of the checked range fitted, that is, the material is lost.
        Assert.True(
            minimumTrainWindow > 0,
            "Обучающий набор не подготовился ни при одном окне проверяемого диапазона.");
        Assert.True(
            minimumHeldOutWindow > 0,
            "Отложенный набор не подготовился ни при одном окне проверяемого диапазона.");

        // Both sets must fit into the standard window of sixty-four: it is precisely this
        // state that the contract calls verified, and the rest rests on it.
        Assert.True(
            minimumTrainWindow <= 64,
            $"Обучающему набору нужно окно {minimumTrainWindow}, а штатное окно равно 64.");
        Assert.True(
            minimumHeldOutWindow <= 64,
            $"Отложенному набору нужно окно {minimumHeldOutWindow}, а штатное окно равно 64.");

        // The measured relation is recorded as a fact of the standard material: if
        // the corpus changes and the held-out one becomes more demanding than the training one,
        // the test will turn red and make one remeasure the capacity and not suppose it.
        Assert.True(
            minimumTrainWindow > minimumHeldOutWindow,
            $"Измерено: обучающему нужно окно {minimumTrainWindow}, отложенному {minimumHeldOutWindow}. " +
            "Соотношение изменилось — ёмкость обоих наборов нужно перемерить.");
    }

    /// <summary>
    /// The preparation of the held-out material stands before the trainer factory: with a window into
    /// which the training set fits and the held-out one does not, the run refuses by
    /// name, while the model factory and the permit to change the model are not involved at all.
    /// A counting seam without a model: the call counters are checked and not metrics.
    /// </summary>
    [Fact]
    public void Run_HeldOutPreparationOverflow_FailsBeforeTrainerFactoryAndBeforeAnyMutation()
    {
        // A technical negative input: a copy of the corpus where one held-out
        // row knowingly does not fit into the window of the model, while all the training ones fit.
        // The contract of the card provides for exactly one such oversized input and
        // says directly that this is not a new training corpus.
        var corpusPath = WriteCorpusWithOversizedHeldOutRow();

        // The prerequisites are checked by the preparation and not supposed: with the standard
        // window the training set must fit and the held-out one must refuse. Otherwise
        // the test would prove the wrong refusal.
        var handoff = BuildHandoffFromCorpus(corpusPath);
        Assert.True(
            TranslationDpoTrainerBridge.BuildTrainDpoBatches(
                handoff,
                BuildSettings()).IsSuccess,
            "Обучающий набор технического входа обязан влезать в штатное окно.");
        Assert.False(
            TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
                handoff,
                BuildSettings()).IsSuccess,
            "Отложенный набор технического входа обязан не влезать в штатное окно.");

        // The counters are precisely the seam: the model is not created, the training does not go.
        var policyFactoryCalls = 0;
        var referenceFactoryCalls = 0;
        var freshLoadFactoryCalls = 0;
        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(_tempRoot, "reports", "held-out-overflow.json");
        var checkpointDirectory = Path.Combine(_tempRoot, "held-out-overflow-checkpoints");

        var result = TranslationDpoTrainEvaluateRunner.Run(
            corpusPath,
            () =>
            {
                policyFactoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            () =>
            {
                referenceFactoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            () =>
            {
                freshLoadFactoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            broker,
            BuildOptions(
                outputPath,
                checkpointDirectory,
                BuildSettings(),
                corpusPath));

        // The refusal is precisely for exceeding the window in the preparation of the full material.
        Assert.False(result.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.PreparationFullMaterialOverflowErrorCode,
            result.ErrorCode);

        // It is precisely the held-out set that refused: the message of the preparation names its
        // split. This tells the order under check from a refusal of the training set.
        Assert.Contains(
            "split=HELDOUT",
            result.ErrorMessage!,
            StringComparison.Ordinal);

        // Not a single model is created: the trainer factory was not called, because
        // the preparation of the held-out material refused earlier than it.
        Assert.Equal(0, policyFactoryCalls);
        Assert.Equal(0, referenceFactoryCalls);
        Assert.Equal(0, freshLoadFactoryCalls);

        // The permit to change the model was not taken: the training was not even begun.
        Assert.Empty(broker.TrainingRunIds);

        // There are no side traces: neither a report nor a checkpoint directory.
        Assert.False(File.Exists(outputPath));
        Assert.False(Directory.Exists(checkpointDirectory));
    }

    /// <summary>
    /// The held-out material is prepared by the same settings object as the training one.
    /// The proof is direct: if the runner assembled a default settings
    /// object of its own for the held-out set, the window would become the standard one, the held-out
    /// material would fit and there would be no refusal at all.
    /// </summary>
    [Fact]
    public void Run_HeldOutPreparation_UsesTheSameSettingsObjectAsTrainSnapshot()
    {
        // The same technical negative input, but the window is chosen knowingly
        // different from the default window. The default window equals sixty-four,
        // the chosen one is one hundred and twenty-eight, and the lengthened held-out
        // row fits into neither of them.
        var corpusPath = WriteCorpusWithOversizedHeldOutRow();
        const int selectedWindow = 128;
        var defaultWindow = new TranslationDpoTokenizationSettings().ContextLength;

        // The prerequisite of the distinction: the chosen window must differ from the default
        // window, otherwise the message of the product would not distinguish the two objects.
        Assert.NotEqual(defaultWindow, selectedWindow);

        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(_tempRoot, "reports", "same-settings-object.json");

        var result = TranslationDpoTrainEvaluateRunner.Run(
            corpusPath,
            () => new LlmModel(BuildTinyConfig()),
            () => new LlmModel(BuildTinyConfig()),
            () => new LlmModel(BuildTinyConfig()),
            broker,
            BuildOptions(
                outputPath,
                Path.Combine(_tempRoot, "same-settings-checkpoints"),
                BuildSettings(selectedWindow),
                corpusPath));

        // There is a refusal, and it is from the held-out set.
        Assert.False(result.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.PreparationFullMaterialOverflowErrorCode,
            result.ErrorCode);
        Assert.Contains(
            "split=HELDOUT",
            result.ErrorMessage!,
            StringComparison.Ordinal);

        // The decisive assertion: the number of available places in the message of the preparation equals
        // the CHOSEN window and not the default window. If the runner assembled
        // a settings object of its own for the held-out set, the default window
        // would stand here, and the test would turn red.
        Assert.Contains(
            $"available={selectedWindow}",
            result.ErrorMessage!,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            $"available={defaultWindow}",
            result.ErrorMessage!,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// A continuation from a saved checkpoint refuses by name when the original report
    /// did not record the actually chosen preparation. The absence of the field permits
    /// attributing the report to the former profile but does not prove the settings and gives no right
    /// to continue.
    /// </summary>
    [Fact]
    public void RunFreshLoadContinueEvaluate_SourceReportWithoutPreparationEvidence_FailsByName()
    {
        // The original report is assembled by hand without a record of the preparation: this is exactly
        // what a report created before this change looks like.
        var sourceReport = BuildSourceReport(preparationEvidence: null);
        var factoryCalls = 0;
        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(_tempRoot, "reports", "missing-preparation.json");
        var continuationDirectory = Path.Combine(_tempRoot, "missing-preparation-continuation");

        var lifecycle = TranslationDpoTrainEvaluateRunner.RunFreshLoadContinueEvaluate(
            GetRepoSeedDataPath(),
            sourceReport,
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            broker,
            BuildLifecycleOptions(outputPath, continuationDirectory));

        // A named refusal and not a clean absence and not a permission to train
        // from zero.
        Assert.False(lifecycle.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .SourceReportPreparationEvidenceRequiredErrorCode,
            lifecycle.ErrorCode);

        // The refusal came before the models, before the permit to change the model and before the artifacts.
        Assert.Equal(0, factoryCalls);
        Assert.Empty(broker.TrainingRunIds);
        Assert.False(File.Exists(outputPath));
        Assert.False(Directory.Exists(continuationDirectory));
    }

    /// <summary>
    /// A continuation refuses by name also when the original report recorded
    /// the preparation but it does not match the one chosen now. The values of the original
    /// report are not replaced by the values of the current launch.
    /// </summary>
    [Fact]
    public void RunFreshLoadContinueEvaluate_SourceReportWithIncompatiblePreparation_FailsByName()
    {
        // The original report recorded the former profile of the representation and another window:
        // the material prepared there was different.
        var sourceReport = BuildSourceReport(
            preparationEvidence: new TranslationDpoPreparationRunEvidence(
                PreparationMaterialVersion: TranslationDpoTextFeaturizer
                    .HalvedWindowPreparationVersion,
                VocabSize: 512,
                ContextLength: 32,
                PreparedTrainPairCount: 12,
                PreparedHeldOutPairCount: 4));
        var factoryCalls = 0;
        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(_tempRoot, "reports", "incompatible-preparation.json");
        var continuationDirectory = Path.Combine(
            _tempRoot,
            "incompatible-preparation-continuation");

        var lifecycle = TranslationDpoTrainEvaluateRunner.RunFreshLoadContinueEvaluate(
            GetRepoSeedDataPath(),
            sourceReport,
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            broker,
            BuildLifecycleOptions(outputPath, continuationDirectory));

        // A named refusal about incompatibility.
        Assert.False(lifecycle.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .SourceReportPreparationEvidenceMismatchErrorCode,
            lifecycle.ErrorCode);

        // The message names both the values of the original report and those chosen now:
        // there is no substitution of the current parameters for the original ones.
        Assert.Contains(
            TranslationDpoTextFeaturizer.HalvedWindowPreparationVersion,
            lifecycle.ErrorMessage!,
            StringComparison.Ordinal);
        Assert.Contains(
            TranslationDpoTextFeaturizer.FullMaterialPreparationVersion,
            lifecycle.ErrorMessage!,
            StringComparison.Ordinal);

        // The refusal came before the models, before the permit to change the model and before the artifacts.
        Assert.Equal(0, factoryCalls);
        Assert.Empty(broker.TrainingRunIds);
        Assert.False(File.Exists(outputPath));
        Assert.False(Directory.Exists(continuationDirectory));
    }

    /// <summary>
    /// A positive control of the same comparison: a compatible original report passes
    /// it. This is proven by the continuation refusing further on and for
    /// another reason (on an unseeded model) and not with the codes of the preparation comparison.
    /// No training happens along the way: the trainer is not created.
    /// </summary>
    [Fact]
    public void RunFreshLoadContinueEvaluate_CompatibleSourceReport_PassesPreparationCheckAndFailsLater()
    {
        // The original report recorded exactly the preparation that is chosen now.
        var sourceReport = BuildSourceReport(
            preparationEvidence: new TranslationDpoPreparationRunEvidence(
                PreparationMaterialVersion: TranslationDpoTextFeaturizer
                    .FullMaterialPreparationVersion,
                VocabSize: BuildSettings().VocabSize,
                ContextLength: BuildSettings().ContextLength,
                PreparedTrainPairCount: 12,
                PreparedHeldOutPairCount: 4));
        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(_tempRoot, "reports", "compatible-preparation.json");
        var continuationDirectory = Path.Combine(
            _tempRoot,
            "compatible-preparation-continuation");

        var lifecycle = TranslationDpoTrainEvaluateRunner.RunFreshLoadContinueEvaluate(
            GetRepoSeedDataPath(),
            sourceReport,
            // A model without a seeded topology: the continuation must refuse already
            // inside the preparation of the models, that is, after the comparison of the preparation.
            () => new LlmModel(BuildTinyConfig()),
            () => new LlmModel(BuildTinyConfig()),
            broker,
            BuildLifecycleOptions(outputPath, continuationDirectory));

        // The comparison of the preparation let the compatible report through: its codes are not here.
        Assert.False(lifecycle.IsSuccess);
        Assert.NotEqual(
            TranslationDpoTrainEvaluateRunner
                .SourceReportPreparationEvidenceRequiredErrorCode,
            lifecycle.ErrorCode);
        Assert.NotEqual(
            TranslationDpoTrainEvaluateRunner
                .SourceReportPreparationEvidenceMismatchErrorCode,
            lifecycle.ErrorCode);

        // The refusal came further along the path, on the seeding of the model's topology.
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .SeededLoraTopologyPreparationFailedErrorCode,
            lifecycle.ErrorCode);

        // There was no training: the artifacts of the continuation are not created.
        Assert.False(File.Exists(outputPath));
        Assert.False(Directory.Exists(continuationDirectory));
    }

    /// <summary>
    /// The original run trained on a sealed set of the repository, while this
    /// life cycle reassembles the training material from a seed file. The continuation
    /// must refuse by name before the trainer factory: a matched preparation
    /// profile does not permit a change of the lesson material.
    /// </summary>
    [Fact]
    public void RunFreshLoadContinueEvaluate_RepositoryOwnedSourceReport_FailsBeforeTrainerFactory()
    {
        // The report is the same as in the neighbouring tests but with the evidence
        // of a sealed repository set switched on: the preparation is compatible here,
        // so it is precisely the rule of the lesson source that must refuse.
        var sourceReport = BuildSourceReport(
            preparationEvidence: BuildCompatiblePreparationEvidence(),
            repositoryOwnedDpoDatasetEvidence:
                BuildRepositoryOwnedDatasetEvidence());
        var factoryCalls = 0;
        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(
            _tempRoot,
            "reports",
            "repository-owned-source.json");
        var continuationDirectory = Path.Combine(
            _tempRoot,
            "repository-owned-source-continuation");

        var lifecycle = TranslationDpoTrainEvaluateRunner.RunFreshLoadContinueEvaluate(
            GetRepoSeedDataPath(),
            sourceReport,
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            broker,
            BuildLifecycleOptions(outputPath, continuationDirectory));

        // A named refusal about the lesson material not being transferable and not a general failure.
        Assert.False(lifecycle.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .SourceReportRepositoryOwnedMaterialNotSeedContinuableErrorCode,
            lifecycle.ErrorCode);

        // The refusal came before the models, before the permit to change the model and before the artifacts:
        // there is no training here at all.
        Assert.Equal(0, factoryCalls);
        Assert.Empty(broker.TrainingRunIds);
        Assert.False(File.Exists(outputPath));
        Assert.False(Directory.Exists(continuationDirectory));
    }

    /// <summary>
    /// The path of the training corpus is the same, while the content at this path changed after the original
    /// run. The former path does not prove the former content,
    /// so the continuation refuses by name before the trainer factory, and the original
    /// report and checkpoint are not overwritten.
    /// </summary>
    [Fact]
    public void RunFreshLoadContinueEvaluate_SeedCorpusContentChangedAtSamePath_FailsBeforeTrainerFactory()
    {
        // A copy of the corpus: the original report records its path and its fingerprint.
        var corpusCopyPath = WriteSeedCorpusCopy();
        var sourceReport = BuildSourceReport(
            preparationEvidence: BuildCompatiblePreparationEvidence(),
            sourceCorpusPath: corpusCopyPath);
        var sourceReportSha256 = sourceReport.SourceCorpusSha256;

        // The content at the same path changes after the original run: exactly the
        // case that the former comparison of the path let through silently.
        ChangeOneTrainRowInCorpusCopy(corpusCopyPath);
        Assert.NotEqual(sourceReportSha256, ComputeSha256(corpusCopyPath));

        var factoryCalls = 0;
        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(
            _tempRoot,
            "reports",
            "changed-seed-content.json");
        var continuationDirectory = Path.Combine(
            _tempRoot,
            "changed-seed-content-continuation");
        var sourceCheckpointPath = sourceReport.CheckpointPath!;
        var sourceCheckpointSha256Before = ComputeSha256(sourceCheckpointPath);

        var lifecycle = TranslationDpoTrainEvaluateRunner.RunFreshLoadContinueEvaluate(
            corpusCopyPath,
            sourceReport,
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            () =>
            {
                factoryCalls++;
                return new LlmModel(BuildTinyConfig());
            },
            broker,
            BuildLifecycleOptions(outputPath, continuationDirectory));

        // A named refusal about a change of the content and not about a mismatch of the path.
        Assert.False(lifecycle.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .SourceCorpusContentChangedSinceSourceReportErrorCode,
            lifecycle.ErrorCode);

        // The message names both fingerprints: the recorded one and the actual one.
        Assert.Contains(
            sourceReportSha256,
            lifecycle.ErrorMessage!,
            StringComparison.Ordinal);
        Assert.Contains(
            ComputeSha256(corpusCopyPath),
            lifecycle.ErrorMessage!,
            StringComparison.Ordinal);

        // A refusal before the models and before the permit to change the model; the original
        // checkpoint is not touched.
        Assert.Equal(0, factoryCalls);
        Assert.Empty(broker.TrainingRunIds);
        Assert.False(File.Exists(outputPath));
        Assert.False(Directory.Exists(continuationDirectory));
        Assert.Equal(
            sourceCheckpointSha256Before,
            ComputeSha256(sourceCheckpointPath));
    }

    /// <summary>
    /// A positive control of the same gate: a former seed report passes it when
    /// the content of the corpus is unchanged. This is proven by
    /// the continuation refusing further on and for another reason (on an unseeded
    /// model) and not with the codes of the lesson source. There is no training here.
    /// </summary>
    [Fact]
    public void RunFreshLoadContinueEvaluate_UnchangedSeedCorpusAndSeedOnlySourceReport_PassesLessonSourceGate()
    {
        // The corpus of the repository did not change, and the report has no evidence of repository
        // ownership: this is a lawful seed route of the continuation.
        var sourceReport = BuildSourceReport(
            preparationEvidence: BuildCompatiblePreparationEvidence());
        var broker = new CountingLeaseBroker(CreateAuthority());
        var outputPath = Path.Combine(
            _tempRoot,
            "reports",
            "seed-only-source.json");
        var continuationDirectory = Path.Combine(
            _tempRoot,
            "seed-only-source-continuation");

        var lifecycle = TranslationDpoTrainEvaluateRunner.RunFreshLoadContinueEvaluate(
            GetRepoSeedDataPath(),
            sourceReport,
            // A model without a seeded topology: the refusal must come later than the gate
            // of the lesson source, that is, inside the preparation of the models.
            () => new LlmModel(BuildTinyConfig()),
            () => new LlmModel(BuildTinyConfig()),
            broker,
            BuildLifecycleOptions(outputPath, continuationDirectory));

        // The gate of the lesson source let this report through: its codes are not here.
        Assert.False(lifecycle.IsSuccess);
        Assert.NotEqual(
            TranslationDpoTrainEvaluateRunner
                .SourceReportRepositoryOwnedMaterialNotSeedContinuableErrorCode,
            lifecycle.ErrorCode);
        Assert.NotEqual(
            TranslationDpoTrainEvaluateRunner
                .SourceCorpusContentChangedSinceSourceReportErrorCode,
            lifecycle.ErrorCode);

        // The refusal came further along the path, on the seeding of the model's topology.
        Assert.Equal(
            TranslationDpoTrainEvaluateRunner
                .SeededLoraTopologyPreparationFailedErrorCode,
            lifecycle.ErrorCode);

        // There was no training: the permit to change the model was not issued, so
        // not a single training call could happen. The tiny models are
        // created along the way (the positive control cannot be proven otherwise), and
        // the training record names this directly.
        Assert.Empty(broker.TrainingRunIds);

        // The artifacts of the continuation are not created.
        Assert.False(File.Exists(outputPath));
        Assert.False(Directory.Exists(continuationDirectory));
    }

    /// <summary>
    /// The coordinator rejects an unsupported combination by name: an initial with
    /// a sealed repository set and a continuation by a life cycle
    /// that knows only a seed file. The check goes by the options check itself,
    /// so neither a host nor models nor training are brought up.
    /// </summary>
    [Fact]
    public void CoordinatorOptions_RepositoryOwnedInitialWithSeedOnlyContinuation_IsRefusedByName()
    {
        // Options with repository ownership switched on and a continuation requested.
        var options = BuildCoordinatorOptions(
            repositoryOwnedInitial: true,
            continuationRequested: true);

        // The whole check of the options is checked and not a separate predicate: otherwise the refusal
        // could exist in the code without standing on the path to the first training.
        var validated = TranslationDpoModelServerCoordinator
            .ValidateOptions(options);

        // A named refusal precisely about the combination and not a general "wrong arguments".
        Assert.False(validated.IsSuccess);
        Assert.Equal(
            TranslationDpoModelServerCoordinator
                .UnsupportedRepositoryOwnedSeedOnlyContinuationErrorCode,
            validated.ErrorCode);
        Assert.NotEqual(
            TranslationDpoModelServerCoordinator.InvalidArgumentsErrorCode,
            validated.ErrorCode);
    }

    /// <summary>
    /// The same gate forbids neither repository ownership by itself nor
    /// a continuation by itself: there is no general ban on a continuation by the repository.
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void CoordinatorOptions_RepositoryOwnedWithoutContinuationAndSeedOnlyContinuation_RemainSupported(
        bool repositoryOwnedInitial,
        bool continuationRequested)
    {
        var options = BuildCoordinatorOptions(
            repositoryOwnedInitial,
            continuationRequested);

        // It is precisely the gate of the combination that is checked here and not the whole check of the options:
        // the boundary of the proof is that it lets a lawful combination through.
        // The full check of the options would reject the case with repository ownership on
        // another ground, an unfit address of the set in this simplified
        // fixture, and that has nothing to do with the lesson source.
        var support = TranslationDpoModelServerCoordinator
            .ValidateRepositoryOwnedContinuationSupport(options);

        // The lawful combinations pass the gate and go further in the ordinary order.
        Assert.True(support.IsSuccess, support.ErrorMessage);
    }

    // A preparation compatible with the one chosen now: it is needed by the tests where
    // the rule of the lesson source must refuse and not the comparison of the preparation.
    private static TranslationDpoPreparationRunEvidence
        BuildCompatiblePreparationEvidence()
        => new(
            PreparationMaterialVersion: TranslationDpoTextFeaturizer
                .FullMaterialPreparationVersion,
            VocabSize: BuildSettings().VocabSize,
            ContextLength: BuildSettings().ContextLength,
            PreparedTrainPairCount: 12,
            PreparedHeldOutPairCount: 4);

    // The evidence of a sealed repository set. The values are truthful by
    // the meaning of the fields and claim no quality: the continuation looks only at
    // the flag of being switched on, and the refusal comes before the manifest is read.
    private static TranslationRepositoryOwnedDpoDatasetRunEvidence
        BuildRepositoryOwnedDatasetEvidence()
        => new(
            Enabled: true,
            ResolutionSource: "opened_existing_sealed_dataset",
            ManifestPath: Path.Combine(
                "training-data",
                "dpo",
                "translation",
                "learning-unit",
                "v0001",
                "manifest.json"),
            ManifestRelativePath: "training-data/dpo/translation/learning-unit/v0001/manifest.json",
            ManifestSha256: new string('0', 64),
            RequestIdentitySha256: new string('1', 64),
            PairCount: 12,
            TrainingPairsReopenedFromDisk: true,
            LegacyTrainingDataArtifactLoaded: false,
            HeldOutEvaluationSource: "explicit_held_out_seed_source",
            Boundary: "test_source_report_repository_owned_dataset_evidence");

    // A copy of the training corpus of the repository: it is needed where the content at the former
    // path changes after the original run. We do not touch the corpus of the repository itself.
    private string WriteSeedCorpusCopy()
    {
        var path = Path.Combine(
            _tempRoot,
            $"corpus-copy-{Guid.NewGuid():N}.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(
            path,
            File.ReadAllText(GetRepoSeedDataPath(), Utf8NoBom),
            Utf8NoBom);
        return path;
    }

    // A change of the content at the same path: in one training row
    // the expected answer is lengthened by repeating a word already present in it.
    // No new knowledge and no foreign text gets in here, and this file does not become
    // a training corpus: the refusal comes before the corpus is read at all.
    private static void ChangeOneTrainRowInCorpusCopy(string corpusPath)
    {
        var lines = File.ReadAllLines(corpusPath, Utf8NoBom)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToArray();
        var rewritten = new List<string>(lines.Length);
        var changedRowWritten = false;

        foreach (var line in lines)
        {
            var row = System.Text.Json.Nodes.JsonNode.Parse(line)!.AsObject();
            var isTrain = string.Equals(
                row["split"]!.GetValue<string>(),
                "train",
                StringComparison.Ordinal);

            // Exactly one training row changes: one change is enough
            // for the fingerprint of the file to stop matching the original report.
            if (isTrain && !changedRowWritten)
            {
                var original = row["chosen_translation"]!.GetValue<string>();
                row["chosen_translation"] =
                    original + " " + original.Split(' ')[0];
                changedRowWritten = true;
            }

            rewritten.Add(row.ToJsonString());
        }

        Assert.True(
            changedRowWritten,
            "В копии учебного корпуса не найдено ни одной обучающей строки для изменения содержимого.");

        File.WriteAllText(
            corpusPath,
            string.Join("\n", rewritten) + "\n",
            Utf8NoBom);
    }

    // The coordinator's options for the gate of the lesson source: the paths differ from each
    // other, as the check of the options requires, there is no training here.
    private TranslationDpoModelServerCoordinatorOptions BuildCoordinatorOptions(
        bool repositoryOwnedInitial,
        bool continuationRequested)
        => new(
            SeedCorpusPath: GetRepoSeedDataPath(),
            OutputPath: Path.Combine(_tempRoot, "coordinator", "initial.json"),
            CheckpointDirectory: Path.Combine(
                _tempRoot,
                "coordinator",
                "initial-checkpoints"),
            TrainingDataArtifactRoot: Path.Combine(
                _tempRoot,
                "coordinator",
                "training-data-artifacts"),
            ContinuationOutputPath: continuationRequested
                ? Path.Combine(_tempRoot, "coordinator", "continuation.json")
                : null,
            ContinuationCheckpointDirectory: continuationRequested
                ? Path.Combine(
                    _tempRoot,
                    "coordinator",
                    "continuation-checkpoints")
                : null,
            RepositoryOwnedDpoDatasetContext: repositoryOwnedInitial
                // The flag of being switched on is the only thing that this gate reads:
                // it stands before the check of the fitness of the context itself, so
                // a refusal about the combination cannot be confused with a refusal about a wrong address.
                ? new TranslationRepositoryOwnedDpoDatasetContext(
                    Enabled: true,
                    Address: null,
                    RequestIdentity: null)
                : null);

    // The smallest window of the model from the checked range with which the given
    // preparation is successful. Zero means that not a single window of the range fitted.
    private static int FindMinimumWindow(Func<int, bool> preparationSucceeds)
    {
        // The lower bound is eight: a smaller window is rejected by the settings check
        // of the bridge itself; the upper one is sixty-four, the standard window of the contract.
        for (var window = 8; window <= 64; window++)
        {
            if (preparationSucceeds(window))
                return window;
        }

        return 0;
    }

    // The handoff of the material is built from the training corpus of the repository by the same
    // builder as in the product.
    private static TranslationDpoTrainingHandoff BuildHandoffFromSeedCorpus()
        => BuildHandoffFromCorpus(GetRepoSeedDataPath());

    // The same assembly of the handoff but from a given corpus file: it is needed so that
    // the prerequisites of the technical negative input are checked by the preparation.
    private static TranslationDpoTrainingHandoff BuildHandoffFromCorpus(
        string corpusPath)
    {
        var corpus = TranslationSeedCorpusLoader.Load(corpusPath);
        var trainBatch = corpus.BuildStructuredBatch(
            "language-translate-seed-v1-train",
            TranslationSeedCorpusSplit.Train);
        return TranslationDpoTrainingHandoffBuilder.BuildSeedCorpusTrainHandoff(
            "language-translate-seed-v1-dpo-handoff",
            corpus,
            trainBatch);
    }

    /// <summary>
    /// A technical negative input: a copy of the training corpus in which one
    /// held-out row has its expected answer lengthened so that the row knowingly does not
    /// fit into any checked window of the model. The training rows are not touched,
    /// so the training set still fits.
    ///
    /// This is not a new training corpus and not a substitution of the given source: the card
    /// directly provides for one oversized input of the preparation as a technical
    /// negative case. The lengthening is a repetition of an already existing word
    /// of the answer, so neither new knowledge nor foreign text gets in here.
    /// </summary>
    private string WriteCorpusWithOversizedHeldOutRow()
    {
        var lines = File.ReadAllLines(GetRepoSeedDataPath(), Utf8NoBom)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToArray();
        var rewritten = new List<string>(lines.Length);
        var oversizedRowWritten = false;

        foreach (var line in lines)
        {
            var row = System.Text.Json.Nodes.JsonNode.Parse(line)!.AsObject();
            var isHeldOut = string.Equals(
                row["split"]!.GetValue<string>(),
                "held_out",
                StringComparison.Ordinal);

            // Exactly one held-out row is lengthened: one oversized input
            // is enough, and the contract asks for precisely one.
            if (isHeldOut && !oversizedRowWritten)
            {
                var original = row["chosen_translation"]!.GetValue<string>();
                var firstWord = original.Split(' ')[0];
                // Two hundred repetitions of one already present word: the required
                // places become knowingly more than any checked window.
                var padding = string.Join(
                    ' ',
                    Enumerable.Repeat(firstWord, 200));
                var lengthened = original + " " + padding;
                row["chosen_translation"] = lengthened;
                // The loader of the corpus requires the expected label of a held-out
                // row to match its expected answer. This condition of the product
                // is observed and not weakened: both fields are lengthened consistently.
                row["expected_label"] = lengthened;
                oversizedRowWritten = true;
            }

            rewritten.Add(row.ToJsonString());
        }

        Assert.True(
            oversizedRowWritten,
            "В учебном корпусе не найдено ни одной отложенной строки для технического отрицательного входа.");

        var path = Path.Combine(
            _tempRoot,
            $"corpus-oversized-held-out-{Guid.NewGuid():N}.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(
            path,
            string.Join("\n", rewritten) + "\n",
            Utf8NoBom);
        return path;
    }

    // The original report for a continuation is assembled by hand: a real report requires
    // a full training run, while there is zero training in this work order. All the fields that
    // the continuation path checks before the comparison of the preparation are filled in truthfully.
    private TranslationDpoTrainEvaluateRunReport BuildSourceReport(
        TranslationDpoPreparationRunEvidence? preparationEvidence,
        // The path of the training corpus of the original run. By default it is the corpus
        // of the repository; a separate path is needed by the test in which the content at
        // the former path changes after the original run.
        string? sourceCorpusPath = null,
        // The evidence of a sealed repository set. An empty value is
        // the former seed route, this is precisely how the neighbouring tests are assembled.
        TranslationRepositoryOwnedDpoDatasetRunEvidence?
            repositoryOwnedDpoDatasetEvidence = null)
    {
        // The corpus of the original run is chosen once: both the path and the fingerprint in
        // the report must point to one and the same file.
        var corpusPath = sourceCorpusPath ?? GetRepoSeedDataPath();
        // A real checkpoint file is needed: the continuation path compares its
        // presence and its fingerprint with the report.
        var checkpointDirectory = Path.Combine(
            _tempRoot,
            "source-checkpoints-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(checkpointDirectory);
        var checkpointPath = Path.Combine(
            checkpointDirectory,
            DpoTrainer.BuildPolicyCheckpointFileName(1));
        File.WriteAllText(
            checkpointPath,
            "translation-dpo-source-policy-checkpoint-placeholder\n",
            Utf8NoBom);

        // The evidence of reproducibility and of the seeded topology is created by the same
        // server context that the continuation options will receive.
        var context = BuildReproducibilityContext();
        var reproducibilityEvidence =
            DpoTrainingReproducibilityEvidence.CreateCurrent(context);
        var topologyEvidence = DpoTrainingSeededLoraTopologyPreparer
            .ApplyFreshSeededTriple(
                new LlmModel(BuildTinyConfig()),
                new LlmModel(BuildTinyConfig()),
                new LlmModel(BuildTinyConfig()),
                context);

        return new TranslationDpoTrainEvaluateRunReport(
            Pipeline: TranslationDpoTrainEvaluateRunner.Pipeline,
            ReportPath: Path.Combine(_tempRoot, "reports", "source-report.json"),
            SourceCorpusPath: corpusPath,
            SourceCorpusSha256: ComputeSha256(corpusPath),
            SourceCorpusRowCount: 16,
            TrainSourceRowCount: 12,
            HeldOutSourceRowCount: 4,
            TrainingDataArtifactEvidence: BuildNeutralArtifactEvidence(),
            HandoffId: "language-translate-seed-v1-dpo-handoff",
            SourceBatchId: "language-translate-seed-v1-train",
            TrainStep: 1,
            HeldOutEvaluationStep: 2,
            TrainPairCount: 12,
            HeldOutCount: 4,
            HeldOutExcludedFromTrainingCount: 4,
            TrainExcludedFromHeldOutEvaluationCount: 12,
            TrainMetrics: new TranslationDpoMetricsSnapshot(1, 0f, 0f, 0f, 0f, 0f),
            HeldOutMetrics: new TranslationDpoMetricsSnapshot(2, 0f, 0f, 0f, 0f, 0f),
            TrainerMetricsPath: null,
            TrainerMetricsWritten: false,
            CheckpointPath: checkpointPath,
            CheckpointWritten: true,
            TrainedPairIds: [],
            HeldOutEvaluationPairIds: [],
            ExcludedTrainPairIds: [],
            CapabilityIds: [],
            Directions: [],
            LegalProvenanceValidated: true,
            ClosedTeacherRejected: true,
            HeldOutRowsPassedToStepMany: false,
            TrainRowsUsedForHeldOutEvaluation: false,
            SemanticQualityClaimed: false,
            SemanticQualityReadinessClaimed: false,
            SemanticQualityReadinessClosedReason:
                TranslationDpoTrainEvaluateRunner.SemanticQualityReadinessClosedReason,
            TrainerCallPath: TranslationDpoTrainerBridge.TrainerCallPath,
            EvaluationCallPath: TranslationDpoTrainerBridge.TrainerCallPath)
        {
            ReproducibilityEvidence = reproducibilityEvidence,
            SeededLoraTopologyEvidence = topologyEvidence,
            PolicyCheckpointSha256 = ComputeSha256(checkpointPath),
            PreparationEvidence = preparationEvidence,
            // An empty value leaves the report a former seed report; a switched-on
            // evidence means that the original lesson lived in a sealed
            // set of the repository.
            RepositoryOwnedDpoDatasetEvidence = repositoryOwnedDpoDatasetEvidence
        };
    }

    // The continuation path does not check the proof of the training data artifact before
    // the comparison of the preparation, so here are neutral values without false claims.
    private static TranslationDpoTrainingDataArtifactEvidence
        BuildNeutralArtifactEvidence()
        => new(
            ArtifactRoot: string.Empty,
            ManifestPath: string.Empty,
            ManifestRepoPath: string.Empty,
            CorpusPath: GetRepoSeedDataPath(),
            CorpusSha256: ComputeSha256(GetRepoSeedDataPath()),
            CorpusRowsCount: 12,
            ManifestTrainingPairsCount: 12,
            LegalCommonDpoManifestValidated: false,
            CommonTrainReady: false,
            DpoTrainReady: false,
            SourceCategory: "synthetic_self_authored",
            DataClass: "dpo_pair",
            StorageScope: "test_temp",
            PrivacyScope: "project_internal",
            ProvenanceRef: "test-source-report",
            SplitPolicy: "seed_corpus_train_held_out",
            SourceDisjointGroup: "language_translate",
            LicenseOrProjectInternalRef: "project_internal_self_authored",
            LegalVerdict: "ACCEPT");

    // The options of the main run: the directory of the training data artifacts is created from
    // the same corpus as in the neighbouring tests.
    private TranslationDpoTrainEvaluateRunnerOptions BuildOptions(
        string outputPath,
        string checkpointDirectory,
        TranslationDpoTokenizationSettings tokenizationSettings,
        string? corpusPath = null)
        => new(
            OutputPath: outputPath,
            CheckpointDirectory: checkpointDirectory,
            // The training data artifact is built from the same corpus that the
            // run goes by: the runner compares the artifact with the training rows of the corpus.
            TrainingDataArtifactRoot: CreateTrainingDataArtifactRoot(corpusPath),
            TrainStep: 1,
            HeldOutEvaluationStep: 2,
            TokenizationSettings: tokenizationSettings,
            ReproducibilityContext: BuildReproducibilityContext());

    // The options of the continuation: the steps differ, as the check of the paths requires.
    private TranslationDpoCheckpointLifecycleRunnerOptions BuildLifecycleOptions(
        string outputPath,
        string continuationCheckpointDirectory)
        => new(
            OutputPath: outputPath,
            ContinuationCheckpointDirectory: continuationCheckpointDirectory,
            FreshLoadEvaluationStep: 3,
            ContinueTrainStep: 4,
            PostContinueEvaluationStep: 5,
            TokenizationSettings: BuildSettings(),
            ReproducibilityContext: BuildReproducibilityContext());

    // The directory of the training data artifacts is built from the training corpus by the same
    // store as in the product; there is no training here, only an export of rows.
    private string CreateTrainingDataArtifactRoot(string? corpusPath = null)
    {
        var root = Path.Combine(
            _tempRoot,
            "training-data-artifacts",
            Guid.NewGuid().ToString("N"));
        var corpus = TranslationSeedCorpusLoader.Load(
            corpusPath ?? GetRepoSeedDataPath());
        var export = TranslationTrainingDataArtifactStore.ExportTrainReadyPairsAsync(
                root,
                corpus.ToTrainReadyPairs(TranslationSeedCorpusSplit.Train),
                DateTimeOffset.Parse("2026-06-02T00:00:00Z"))
            .GetAwaiter()
            .GetResult();

        Assert.True(export.IsSuccess, export.ErrorMessage);
        return root;
    }

    // The preparation settings: the vocabulary as in the neighbouring tests, the window of the model is the
    // parameter by which the tests measure the actual capacity.
    private static TranslationDpoTokenizationSettings BuildSettings(
        int contextLength = 64)
        => new(VocabSize: 512, ContextLength: contextLength);

    // A tiny configuration of the model: the role of the model in these tests is only
    // to prove whether it was created, so the sizes are minimal.
    private static ModelConfig BuildTinyConfig()
        => new()
        {
            VocabSize = 512,
            ContextLen = 64,
            HiddenDim = 16,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 32
        };

    // The server context of reproducibility: the same values as in the neighbouring
    // tests, so that the evidence of the original report and of the options match.
    private static DpoTrainingReproducibilityContext BuildReproducibilityContext()
        => DpoTrainingReproducibilityContext.CreateCurrent(
            123456789UL,
            new string('e', 64),
            new DpoTrainingSeededLoraTopology(2, 4f, 0f, ["q_proj", "v_proj"]),
            "translation.policy",
            "translation.reference",
            "translation.fresh-load");

    // The server authority of training admission: it also serves as the lease broker.
    private static ServerOwnedLegalTrainingTeacherAdmissionAuthority CreateAuthority()
    {
        var configuration = ContinuousLearningTp1DpoConfiguration.Create(
            "qwen3.5:9b",
            new string('d', 64),
            new string('c', 64),
            16,
            $"sha256:{new string('a', 64)}",
            $"sha256:{new string('b', 64)}",
            Enumerable.Range(1, 32)
                .Select(static value => (byte)value)
                .ToArray()).Value!;
        return ServerOwnedLegalTrainingTeacherAdmissionAuthority
            .IssueFromAdmittedConfiguration(
                configuration,
                () => true);
    }

    // The fingerprint of a file: in the same way as the product does it, otherwise the comparison of the report with
    // the checkpoint file would not agree.
    private static string ComputeSha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    // The path of the training corpus in the repository.
    private static string GetRepoSeedDataPath()
        => Path.Combine(GetRepoRoot(), "27.TranslationDomain", "SeedData", SeedFileName);

    // The root of the repository is looked for by the solution file upwards from the build directory.
    private static string GetRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln")))
                return directory.FullName;

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root with LlmFromScratch.sln was not found above the test base directory.");
    }

    /// <summary>
    /// A lease broker with a counter: it is needed only to prove whether the
    /// permit to change the model was taken. It adds no admission logic of its own and passes
    /// everything to the real server authority.
    /// </summary>
    private sealed class CountingLeaseBroker(
        IServerOwnedDpoTrainingLeaseBroker inner)
        : IServerOwnedDpoTrainingLeaseBroker
    {
        // The list of the permits taken: an empty list means that the training did not begin.
        public List<string> TrainingRunIds { get; } = [];

        public OperationResult<ServerOwnedLegalTrainingTeacherAdmissionLease>
            AcquireTranslationTrainingLease(
                DpoTrainingContentBatch trainingContent,
                string trainingRunId)
        {
            TrainingRunIds.Add(trainingRunId);
            return inner.AcquireTranslationTrainingLease(
                trainingContent,
                trainingRunId);
        }
    }
}
