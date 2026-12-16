namespace LlmFromScratch.Tests;

using System.Globalization;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using TransformerModel;
using TransformerModel.Config;
using TensorCore.Core;
using TranslationDomain;

public sealed class TranslationDpoTrainerBridgeTests : IDisposable
{
    private const string SeedFileName = "language-translate-seed-v1.jsonl";
    private readonly string _checkpointDir = Path.Combine(Path.GetTempPath(), $"translation-dpo-bridge-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_checkpointDir))
            Directory.Delete(_checkpointDir, recursive: true);
    }

    [Fact]
    public void BuildTrainDpoBatches_ConvertsTrainPairsToDpoBatchAndExcludesHeldOut()
    {
        var handoff = BuildHandoff();

        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(handoff, BuildSettings());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(handoff.TrainingPairs.Count, result.Value!.TrainPairCount);
        Assert.Equal(handoff.HeldOutEvaluationRows.Count, result.Value.HeldOutExcludedCount);
        Assert.Equal(handoff.TrainingPairs.Count, result.Value.Batches.Count);
        Assert.DoesNotContain(result.Value.Records, record =>
            result.Value.HeldOutEvaluationPairIds.Contains(record.PairId, StringComparer.Ordinal));
        Assert.All(result.Value.Records, record =>
        {
            var source = Assert.Single(
                handoff.TrainingPairs,
                candidate => candidate.PairId == record.PairId);
            Assert.IsType<DpoBatch>(record.Batch);
            Assert.Same(source.Admission, record.Batch.Admission);
            Assert.NotNull(record.Batch.Admission);
            Assert.Equal(new[] { 1, BuildSettings().ContextLength }, record.Batch.ChosenIds.Shape.Dimensions);
            Assert.Equal(new[] { 1, BuildSettings().ContextLength }, record.Batch.RejectedIds.Shape.Dimensions);
            Assert.Contains(record.Direction, result.Value.Directions);
            Assert.Contains(record.CapabilityId, result.Value.CapabilityIds);
            Assert.True(record.Batch.ChosenMask.Data.Count(value => value == 1f) >= 4);
            Assert.True(record.Batch.RejectedMask.Data.Count(value => value == 1f) >= 4);
        });
        Assert.Contains("do not pass held-out rows", result.Value.NextEvaluationBoundary, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildTrainDpoBatches_UsesActualPromptChosenRejectedTextNotConstants()
    {
        var handoff = BuildHandoff();
        var baseline = TranslationDpoTrainerBridge.BuildTrainDpoBatches(handoff, BuildSettings()).Value!;
        var first = handoff.TrainingPairs[0];
        var changedHandoff = WithFirstTrainingChosen(
            handoff,
            first.TrainerPair.Chosen + " bridge-unique-token");

        var changed = TranslationDpoTrainerBridge.BuildTrainDpoBatches(changedHandoff, BuildSettings()).Value!;
        var baselineRecord = baseline.Records.Single(record => record.PairId == first.PairId);
        var changedRecord = changed.Records.Single(record => record.PairId == first.PairId);

        Assert.NotEqual(baselineRecord.ChosenTextFingerprint, changedRecord.ChosenTextFingerprint);
        Assert.False(baselineRecord.ChosenTokenIds.SequenceEqual(changedRecord.ChosenTokenIds));
        Assert.Equal(baselineRecord.RejectedTextFingerprint, changedRecord.RejectedTextFingerprint);
        Assert.True(changedRecord.ChosenTokenIds.All(id => id >= 0 && id < BuildSettings().VocabSize));
    }

    [Fact]
    public void BuildTrainDpoBatches_IgnoresUnadmittedInputWhenBuildingTrainingTokens()
    {
        var handoff = BuildHandoff();
        var baseline = TranslationDpoTrainerBridge.BuildTrainDpoBatches(handoff, BuildSettings()).Value!;
        var first = handoff.TrainingPairs[0];
        var inputOnlyMutation = first with
        {
            Input = first.Input + " unadmitted-input-token"
        };

        var changed = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff with { TrainingPairs = [inputOnlyMutation, .. handoff.TrainingPairs.Skip(1)] },
            BuildSettings());

        Assert.True(changed.IsSuccess, changed.ErrorMessage);
        var baselineRecord = baseline.Records.Single(record => record.PairId == first.PairId);
        var changedRecord = changed.Value!.Records.Single(record => record.PairId == first.PairId);

        Assert.Equal(baselineRecord.PromptFingerprint, changedRecord.PromptFingerprint);
        Assert.Equal(baselineRecord.ChosenTextFingerprint, changedRecord.ChosenTextFingerprint);
        Assert.Equal(baselineRecord.RejectedTextFingerprint, changedRecord.RejectedTextFingerprint);
        Assert.Equal(baselineRecord.ChosenTokenIds, changedRecord.ChosenTokenIds);
        Assert.Equal(baselineRecord.RejectedTokenIds, changedRecord.RejectedTokenIds);
    }

    [Fact]
    public void BuildTrainDpoBatches_UsesAdmittedReplacementPromptWithoutStaleSeedInputTokens()
    {
        var corpus = LoadCorpus();
        var sourceRow = corpus.TrainRows[0];
        var trainReadyPairs = corpus.ToTrainReadyPairs(TranslationSeedCorpusSplit.Train);
        var sourcePair = trainReadyPairs[0];
        var replacement = sourcePair with
        {
            Prompt = sourcePair.Prompt + " Keep the admitted artifact wording.",
            ASide = "Admitted replacement source text with unique artifact wording.",
            Chosen = "The admitted replacement keeps the project wording.",
            Rejected = "The stale seed version drops the project wording. [WRONG: stale_seed_guard - project wording dropped]"
        };
        var replacements = trainReadyPairs
            .Select(pair => pair.Id == replacement.Id ? replacement : pair)
            .ToArray();
        var handoff = BuildHandoff(corpus, replacements);
        var baseline = TranslationDpoTrainerBridge.BuildTrainDpoBatches(handoff, BuildSettings()).Value!;
        var record = Assert.Single(handoff.TrainingPairs, pair => pair.PairId == replacement.Id);
        var staleSeedInputMutation = record with
        {
            Input = sourceRow.InputText + " stale-seed-token-that-must-not-train"
        };

        var changed = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff with { TrainingPairs = [staleSeedInputMutation, .. handoff.TrainingPairs.Skip(1)] },
            BuildSettings());

        Assert.True(changed.IsSuccess, changed.ErrorMessage);
        var baselineRecord = baseline.Records.Single(candidate => candidate.PairId == replacement.Id);
        var changedRecord = changed.Value!.Records.Single(candidate => candidate.PairId == replacement.Id);

        Assert.Equal(sourceRow.InputText, record.Input);
        Assert.NotEqual(record.Input, replacement.ASide);
        Assert.Contains(replacement.ASide, baselineRecord.SourcePair.Prompt, StringComparison.Ordinal);
        Assert.Equal(baselineRecord.PromptFingerprint, changedRecord.PromptFingerprint);
        Assert.Equal(baselineRecord.ChosenTokenIds, changedRecord.ChosenTokenIds);
        Assert.Equal(baselineRecord.RejectedTokenIds, changedRecord.RejectedTokenIds);
    }

    [Fact]
    public void BuildTrainDpoBatches_StripsReservedDiagnosticsBeforeTokenizationAndKeepsRawAuditText()
    {
        var handoff = BuildHandoff();
        var naturalRejected = "The demo ends at nine while keeping [ordinary bracket note] visible.";
        var sameNaturalFirstDiagnostics =
            $"{naturalRejected} [PHRASE: демо начинается => demo starts] [WRONG: diagnostic_a - first audit reason]";
        var sameNaturalSecondDiagnostics =
            $"{naturalRejected} [PHRASE: другой текст => other text] [WRONG: diagnostic_b - second audit reason]";
        var differentNaturalSameDiagnostics =
            "The demo starts at nine while keeping [ordinary bracket note] visible. [WRONG: diagnostic_a - first audit reason]";

        var firstDiagnostics = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            WithFirstTrainingRejected(handoff, sameNaturalFirstDiagnostics),
            BuildSettings()).Value!.Records[0];
        var secondDiagnostics = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            WithFirstTrainingRejected(handoff, sameNaturalSecondDiagnostics),
            BuildSettings()).Value!.Records[0];
        var differentNatural = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            WithFirstTrainingRejected(handoff, differentNaturalSameDiagnostics),
            BuildSettings()).Value!.Records[0];

        Assert.Equal(sameNaturalFirstDiagnostics, firstDiagnostics.SourcePair.Rejected);
        Assert.Equal(sameNaturalSecondDiagnostics, secondDiagnostics.SourcePair.Rejected);
        Assert.Equal(firstDiagnostics.RejectedTextFingerprint, secondDiagnostics.RejectedTextFingerprint);
        Assert.Equal(firstDiagnostics.RejectedTokenIds, secondDiagnostics.RejectedTokenIds);
        Assert.NotEqual(firstDiagnostics.RejectedTextFingerprint, differentNatural.RejectedTextFingerprint);
        Assert.NotEqual(firstDiagnostics.RejectedTokenIds, differentNatural.RejectedTokenIds);
    }

    [Fact]
    public void BuildTrainDpoBatches_StripsAgreementDiagnosticsBeforeTokenizationAndKeepsRawAuditText()
    {
        var handoff = BuildHandoff();
        var naturalRejected = "The demo ends at nine while keeping the sentence content visible.";
        var firstAgreement =
            $"{naturalRejected} [AGREEMENT: демо => demo] [AGREEMENT: начинается => starts]";
        var secondAgreement =
            $"{naturalRejected} [agreement: встреча => meeting] [AGREEMENT: завтра => tomorrow]";
        var invalidAgreementA =
            $"{naturalRejected} [AGREEMENT: this has no arrow A]";
        var invalidAgreementB =
            $"{naturalRejected} [AGREEMENT: this has no arrow B]";

        var firstRecord = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingRejected(handoff, firstAgreement));
        var secondRecord = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingRejected(handoff, secondAgreement));
        var invalidAgreementFirst = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingRejected(handoff, invalidAgreementA));
        var invalidAgreementSecond = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingRejected(handoff, invalidAgreementB));

        Assert.Equal(firstAgreement, firstRecord.SourcePair.Rejected);
        Assert.Equal(secondAgreement, secondRecord.SourcePair.Rejected);
        Assert.Equal(firstRecord.RejectedTextFingerprint, secondRecord.RejectedTextFingerprint);
        Assert.Equal(firstRecord.RejectedTokenIds, secondRecord.RejectedTokenIds);
        Assert.NotEqual(invalidAgreementFirst.RejectedTextFingerprint, invalidAgreementSecond.RejectedTextFingerprint);
    }

    [Fact]
    public void BuildTrainDpoBatches_StripsChosenDiagnosticsAndPreservesOrdinaryBracketText()
    {
        var handoff = BuildHandoff();
        var naturalChosen = "The demo starts at nine with [ordinary bracket note] visible and [WRONG: unclosed text";
        var firstDiagnostic =
            $"{naturalChosen} [WRONG: chosen_a - first audit reason] [PHRASE: начало => start] [AGREEMENT: демо => demo]";
        var secondDiagnostic =
            $"{naturalChosen} [wrong: chosen_b - second audit reason] [phrase: другой => other] [agreement: встреча => meeting]";
        var invalidPhraseA =
            $"{naturalChosen} [PHRASE: this has no arrow A]";
        var invalidPhraseB =
            $"{naturalChosen} [PHRASE: this has no arrow B]";

        var firstRecord = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingChosen(handoff, firstDiagnostic));
        var secondRecord = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingChosen(handoff, secondDiagnostic));
        var invalidPhraseFirst = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingChosen(handoff, invalidPhraseA));
        var invalidPhraseSecond = FirstPreparedRecordWithFittingWindow(
            WithFirstTrainingChosen(handoff, invalidPhraseB));

        Assert.Equal(firstDiagnostic, firstRecord.SourcePair.Chosen);
        Assert.Equal(secondDiagnostic, secondRecord.SourcePair.Chosen);
        Assert.Equal(firstRecord.ChosenTextFingerprint, secondRecord.ChosenTextFingerprint);
        Assert.Equal(firstRecord.ChosenTokenIds, secondRecord.ChosenTokenIds);
        Assert.NotEqual(invalidPhraseFirst.ChosenTextFingerprint, invalidPhraseSecond.ChosenTextFingerprint);
    }

    [Fact]
    public void BuildHeldOutEvaluationDpoBatches_StripsReservedDiagnosticsBeforeEvaluationAndKeepsRawAuditText()
    {
        var handoff = BuildHandoff();
        var heldOut = handoff.HeldOutEvaluationRows[0];
        var naturalRejected = "The client rejected the large pilot today.";
        var firstDiagnostics = heldOut with
        {
            RejectedResponse = $"{naturalRejected} [AGREEMENT: client => client]",
            RejectionMarker = "heldout_diagnostic_a",
            RejectionReason = "first held-out audit reason"
        };
        var secondDiagnostics = heldOut with
        {
            RejectedResponse = $"{naturalRejected} [AGREEMENT: pilot => pilot]",
            RejectionMarker = "heldout_diagnostic_b",
            RejectionReason = "second held-out audit reason"
        };

        var firstRecord = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
            handoff with { HeldOutEvaluationRows = [firstDiagnostics, .. handoff.HeldOutEvaluationRows.Skip(1)] },
            BuildSettings()).Value!.Records[0];
        var secondRecord = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
            handoff with { HeldOutEvaluationRows = [secondDiagnostics, .. handoff.HeldOutEvaluationRows.Skip(1)] },
            BuildSettings()).Value!.Records[0];

        Assert.Contains(naturalRejected, firstRecord.SourcePair.Rejected, StringComparison.Ordinal);
        Assert.Contains("[AGREEMENT: client => client]", firstRecord.SourcePair.Rejected, StringComparison.Ordinal);
        Assert.Contains("[AGREEMENT: pilot => pilot]", secondRecord.SourcePair.Rejected, StringComparison.Ordinal);
        Assert.Contains("[WRONG: heldout_diagnostic_a", firstRecord.SourcePair.Rejected, StringComparison.Ordinal);
        Assert.Contains("[WRONG: heldout_diagnostic_b", secondRecord.SourcePair.Rejected, StringComparison.Ordinal);
        Assert.Equal(firstRecord.RejectedTextFingerprint, secondRecord.RejectedTextFingerprint);
        Assert.Equal(firstRecord.RejectedTokenIds, secondRecord.RejectedTokenIds);
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsDiagnosticsOnlyRejectedTextBeforeTraining()
    {
        var handoff = BuildHandoff();
        var diagnosticsOnly =
            "[PHRASE: демо начинается => demo starts]\n[WRONG: diagnostic_only - no rejected translation remains]";

        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            WithFirstTrainingRejected(handoff, diagnosticsOnly),
            BuildSettings());

        Assert.False(result.IsSuccess);
        Assert.Equal("TRAIN_REJECTED_TEXT_EMPTY_AFTER_DIAGNOSTIC_STRIP", result.ErrorCode);
    }

    [Fact]
    public void BuildHeldOutEvaluationDpoBatches_RejectsDiagnosticsOnlyRejectedTextBeforeEvaluation()
    {
        var handoff = BuildHandoff();
        var heldOut = handoff.HeldOutEvaluationRows[0] with
        {
            RejectedResponse = "[PHRASE: демо начинается => demo starts]",
            RejectionMarker = "diagnostic_only",
            RejectionReason = "no rejected translation remains"
        };

        var result = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
            handoff with { HeldOutEvaluationRows = [heldOut, .. handoff.HeldOutEvaluationRows.Skip(1)] },
            BuildSettings());

        Assert.False(result.IsSuccess);
        Assert.Equal("HELDOUT_REJECTED_TEXT_EMPTY_AFTER_DIAGNOSTIC_STRIP", result.ErrorCode);
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsDiagnosticsOnlyChosenTextBeforeTraining()
    {
        var handoff = BuildHandoff();
        var diagnosticsOnly =
            "[WRONG: chosen_diagnostic_only - no accepted translation remains]\n[PHRASE: демо начинается => demo starts]";

        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            WithFirstTrainingChosen(handoff, diagnosticsOnly),
            BuildSettings());

        Assert.False(result.IsSuccess);
        Assert.Equal("TRAIN_CHOSEN_TEXT_EMPTY_AFTER_DIAGNOSTIC_STRIP", result.ErrorCode);
    }

    [Fact]
    public void BuildHeldOutEvaluationDpoBatches_ConvertsHeldOutRowsToEvaluationBatchesAndExcludesTrain()
    {
        var handoff = BuildHandoff();
        var trainIds = handoff.TrainingPairs.Select(row => row.PairId).ToHashSet(StringComparer.Ordinal);

        var result = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(handoff, BuildSettings());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(handoff.HeldOutEvaluationRows.Count, result.Value!.HeldOutEvaluationCount);
        Assert.Equal(handoff.TrainingPairs.Count, result.Value.TrainExcludedCount);
        Assert.Equal(handoff.HeldOutEvaluationRows.Count, result.Value.Batches.Count);
        Assert.Equal(
            handoff.TrainingPairs.Select(row => row.PairId).OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            result.Value.ExcludedTrainPairIds);
        Assert.DoesNotContain(result.Value.Records, record => trainIds.Contains(record.PairId));
        Assert.All(result.Value.Records, record =>
        {
            var row = Assert.Single(handoff.HeldOutEvaluationRows, candidate => candidate.PairId == record.PairId);
            Assert.IsType<DpoBatch>(record.Batch);
            Assert.Null(record.Batch.Admission);
            Assert.Equal(row.ExpectedResponse, record.SourcePair.Chosen);
            Assert.Contains(row.RejectedResponse, record.SourcePair.Rejected, StringComparison.Ordinal);
            Assert.Contains("[WRONG:", record.SourcePair.Rejected, StringComparison.Ordinal);
            Assert.Equal(new[] { 1, BuildSettings().ContextLength }, record.Batch.ChosenIds.Shape.Dimensions);
            Assert.Equal(new[] { 1, BuildSettings().ContextLength }, record.Batch.RejectedIds.Shape.Dimensions);
            Assert.Contains(record.Direction, result.Value.Directions);
            Assert.Contains(record.CapabilityId, result.Value.CapabilityIds);
            Assert.True(record.Batch.ChosenMask.Data.Count(value => value == 1f) >= 4);
            Assert.True(record.Batch.RejectedMask.Data.Count(value => value == 1f) >= 4);
        });
        Assert.Contains("EvaluateMany", result.Value.EvaluationBoundary, StringComparison.Ordinal);
        Assert.Contains("train rows stay excluded", result.Value.EvaluationBoundary, StringComparison.Ordinal);
    }

    [Fact]
    public void TrainWithStepMany_CallsRealTrainerAndReturnsMetricsBoundary()
    {
        var handoff = BuildHandoff();
        using var admitted = BuildAdmittedTrainer(handoff);
        var trainer = admitted.Trainer;

#pragma warning disable CS0618
        var result = TranslationDpoTrainerBridge.TrainWithStepMany(
            handoff,
            admitted.MutationSnapshot,
            trainer,
            step: 3);
#pragma warning restore CS0618

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(TranslationDpoTrainerBridge.TrainerCallPath, result.Value!.TrainerCallPath);
        Assert.Equal(3, result.Value.Step);
        Assert.Equal(3, result.Value.TrainerMetrics.Step);
        Assert.Equal(handoff.TrainingPairs.Count, result.Value.TrainPairCount);
        Assert.Equal(handoff.HeldOutEvaluationRows.Count, result.Value.HeldOutExcludedCount);
        Assert.False(float.IsNaN(result.Value.TrainerMetrics.Loss));
        Assert.False(float.IsInfinity(result.Value.TrainerMetrics.Loss));
        Assert.True(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000003.json")));
        Assert.True(File.Exists(Path.Combine(_checkpointDir, DpoTrainer.BuildPolicyCheckpointFileName(3))));
    }

    [Fact]
    public void EvaluateHeldOutWithEvaluateMany_CallsRealTrainerAndReturnsMetricsWithoutSemanticQualityClaim()
    {
        var handoff = BuildHandoff();
        var trainer = new DpoTrainer(
            new LlmModel(BuildTinyConfig()),
            new LlmModel(BuildTinyConfig()),
            _checkpointDir);

        var result = TranslationDpoTrainerBridge.EvaluateHeldOutWithEvaluateMany(
            handoff,
            trainer,
            step: 9,
            settings: BuildSettings());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(TranslationDpoTrainerBridge.EvaluationCallPath, result.Value!.TrainerCallPath);
        Assert.Equal(9, result.Value.Step);
        Assert.Equal(9, result.Value.EvaluationMetrics.Step);
        Assert.Equal(handoff.HeldOutEvaluationRows.Count, result.Value.HeldOutEvaluationCount);
        Assert.Equal(handoff.TrainingPairs.Count, result.Value.TrainExcludedCount);
        Assert.False(result.Value.SemanticQualityClaimed);
        Assert.Contains("do not claim semantic quality readiness", result.Value.SemanticQualityBoundary, StringComparison.Ordinal);
        Assert.False(float.IsNaN(result.Value.EvaluationMetrics.Loss));
        Assert.False(float.IsInfinity(result.Value.EvaluationMetrics.Loss));
        Assert.False(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000009.json")));
        Assert.False(File.Exists(Path.Combine(_checkpointDir, DpoTrainer.BuildPolicyCheckpointFileName(9))));
    }

    [Fact]
    public void EvaluateHeldOutWithEvaluateMany_OnPreparedBatches_UsesPreparedMaterialWithoutPreparingItAgain()
    {
        var handoff = BuildHandoff();
        // The held-out material is encoded EXACTLY ONCE here, before the evaluation.
        var prepared = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
            handoff,
            BuildSettings()).Value!;
        var trainer = new DpoTrainer(
            new LlmModel(BuildTinyConfig()),
            new LlmModel(BuildTinyConfig()),
            _checkpointDir);

        var result = TranslationDpoTrainerBridge.EvaluateHeldOutWithEvaluateMany(
            prepared,
            trainer,
            step: 11);
        var viaHandoff = TranslationDpoTrainerBridge.EvaluateHeldOutWithEvaluateMany(
            handoff,
            trainer,
            step: 11,
            settings: BuildSettings());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        // The outcome is assembled from the passed record and not from a new preparation: the lists are
        // the very same instances that the preparation above returned. If
        // the overload had reassembled the material, these would be other instances.
        Assert.Same(prepared.ExcludedTrainPairIds, result.Value!.ExcludedTrainPairIds);
        Assert.Same(prepared.CapabilityIds, result.Value.CapabilityIds);
        Assert.Same(prepared.Directions, result.Value.Directions);
        // The counters and the names of the evaluated rows are also from the passed record.
        Assert.Equal(prepared.HeldOutEvaluationCount, result.Value.HeldOutEvaluationCount);
        Assert.Equal(prepared.TrainExcludedCount, result.Value.TrainExcludedCount);
        Assert.Equal(
            prepared.Records
                .Select(record => record.PairId)
                .Order(StringComparer.Ordinal)
                .ToArray(),
            result.Value.HeldOutEvaluationPairIds);
        // The boundaries of the evaluation have not changed: the same path of the trainer call, the same step
        // and the same absence of a claim about semantic quality.
        Assert.Equal(TranslationDpoTrainerBridge.EvaluationCallPath, result.Value.TrainerCallPath);
        Assert.Equal(11, result.Value.Step);
        Assert.Equal(11, result.Value.EvaluationMetrics.Step);
        Assert.False(result.Value.SemanticQualityClaimed);
        Assert.Contains(
            "do not claim semantic quality readiness",
            result.Value.SemanticQualityBoundary,
            StringComparison.Ordinal);
        // The former overload with the preparation inside gives the same outcome on the same
        // material: the delegation did not change its behaviour.
        Assert.True(viaHandoff.IsSuccess, viaHandoff.ErrorMessage);
        Assert.Equal(viaHandoff.Value!.HeldOutEvaluationPairIds, result.Value.HeldOutEvaluationPairIds);
        Assert.Equal(viaHandoff.Value.ExcludedTrainPairIds, result.Value.ExcludedTrainPairIds);
        Assert.Equal(viaHandoff.Value.HeldOutEvaluationCount, result.Value.HeldOutEvaluationCount);
        Assert.Equal(viaHandoff.Value.TrainExcludedCount, result.Value.TrainExcludedCount);

        // The preconditions of the new overload: without a trainer, the same named refusal
        // as in the former one; without ready material, a named refusal of its own.
        var withoutTrainer = TranslationDpoTrainerBridge.EvaluateHeldOutWithEvaluateMany(
            prepared,
            trainer: null!,
            step: 11);
        var withoutPrepared = TranslationDpoTrainerBridge.EvaluateHeldOutWithEvaluateMany(
            (TranslationDpoEvaluationBatchBuildResult)null!,
            trainer,
            step: 11);

        Assert.False(withoutTrainer.IsSuccess);
        Assert.Equal("DPO_TRAINER_REQUIRED", withoutTrainer.ErrorCode);
        Assert.False(withoutPrepared.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.PreparedHeldOutEvaluationBatchesRequiredErrorCode,
            withoutPrepared.ErrorCode);
        // The evaluation does not mutate the state of the model: there are no checkpoints of step 11.
        Assert.False(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000011.json")));
        Assert.False(File.Exists(Path.Combine(
            _checkpointDir,
            DpoTrainer.BuildPolicyCheckpointFileName(11))));
    }

    [Fact]
    public void TrainThenEvaluate_DoesNotPassHeldOutRowsToStepManyOrTrainRowsToEvaluation()
    {
        var handoff = BuildHandoff();
        using var admitted = BuildAdmittedTrainer(handoff);
        var trainer = admitted.Trainer;

#pragma warning disable CS0618
        var train = TranslationDpoTrainerBridge.TrainWithStepMany(
            handoff,
            admitted.MutationSnapshot,
            trainer,
            step: 3);
#pragma warning restore CS0618
        var eval = TranslationDpoTrainerBridge.EvaluateHeldOutWithEvaluateMany(
            handoff,
            trainer,
            step: 4,
            settings: BuildSettings());

        Assert.True(train.IsSuccess, train.ErrorMessage);
        Assert.True(eval.IsSuccess, eval.ErrorMessage);
        Assert.Empty(train.Value!.TrainedPairIds.Intersect(eval.Value!.HeldOutEvaluationPairIds, StringComparer.Ordinal));
        Assert.Empty(eval.Value.HeldOutEvaluationPairIds.Intersect(eval.Value.ExcludedTrainPairIds, StringComparer.Ordinal));
        Assert.True(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000003.json")));
        Assert.True(File.Exists(Path.Combine(_checkpointDir, DpoTrainer.BuildPolicyCheckpointFileName(3))));
        Assert.False(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000004.json")));
        Assert.False(File.Exists(Path.Combine(_checkpointDir, DpoTrainer.BuildPolicyCheckpointFileName(4))));
    }

    [Fact]
    public void TrainWithStepMany_DoesNotPassHeldOutRowsToTrainer()
    {
        var handoff = BuildHandoff();
        var batchResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(handoff, BuildSettings()).Value!;
        var heldOutIds = handoff.HeldOutEvaluationRows.Select(row => row.PairId).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(12, batchResult.TrainPairCount);
        Assert.Equal(4, batchResult.HeldOutExcludedCount);
        Assert.DoesNotContain(batchResult.Records, record => heldOutIds.Contains(record.PairId));
        Assert.All(handoff.HeldOutEvaluationRows, row =>
            Assert.Contains(row.PairId, batchResult.HeldOutEvaluationPairIds));
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsPairMutationAfterAdmissionBeforeTokenization()
    {
        var handoff = BuildHandoff();
        var first = handoff.TrainingPairs[0];
        var mutatedFirst = first with
        {
            TrainerPair = first.TrainerPair with
            {
                Rejected = first.TrainerPair.Rejected + " admission-mutation"
            },
            RejectedResponse = first.RejectedResponse + " admission-mutation"
        };

        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff with { TrainingPairs = [mutatedFirst, .. handoff.TrainingPairs.Skip(1)] },
            BuildSettings());

        Assert.False(result.IsSuccess);
        Assert.Equal("DPO_PAIR_ADMISSION_CONTENT_MISMATCH", result.ErrorCode);
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsMissingWrongIssuerAndWrongSideAuthors()
    {
        var handoff = BuildHandoff();
        var first = handoff.TrainingPairs[0];
        var cases = new[]
        {
            (
                Record: first with { Admission = null },
                ErrorCode: DpoTrainerPairAdmission.MissingErrorCode
            ),
            (
                Record: first with
                {
                    Admission = DpoTrainerPairCustoms.CreateAdmitted(
                        first.TrainerPair.Prompt,
                        first.TrainerPair.Chosen,
                        first.TrainerPair.Rejected,
                        DpoPairSideAuthorKind.User,
                        DpoPairSideAuthorKind.User,
                        "unexpected-translation-issuer").Admission
                },
                ErrorCode: "DPO_PAIR_ADMISSION_ISSUER_MISMATCH"
            ),
            (
                Record: first with
                {
                    Admission = DpoTrainerPairCustoms.CreateAdmitted(
                        first.TrainerPair.Prompt,
                        first.TrainerPair.Chosen,
                        first.TrainerPair.Rejected,
                        DpoPairSideAuthorKind.LocalModel,
                        DpoPairSideAuthorKind.User,
                        nameof(TranslationDpoTrainingHandoffBuilder)).Admission
                },
                ErrorCode: "DPO_PAIR_ADMISSION_TRANSLATION_AUTHOR_MISMATCH"
            )
        };

        foreach (var testCase in cases)
        {
            var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
                handoff with { TrainingPairs = [testCase.Record, .. handoff.TrainingPairs.Skip(1)] },
                BuildSettings());

            Assert.False(result.IsSuccess);
            Assert.Equal(testCase.ErrorCode, result.ErrorCode);
        }
    }

    [Fact]
    public void TextFeaturizerBuildRecord_RejectsDirectTrainingRecordWithIllegalProvenance()
    {
        var handoff = BuildHandoff();
        var first = handoff.TrainingPairs[0];
        var featurizer = new TranslationDpoTextFeaturizer(BuildSettings());
        var cases = new (TranslationDpoTrainingHandoffRecord Record, string ErrorCode)[]
        {
            (
                first with { SourceCategory = "external_teacher" },
                "ILLEGAL_SOURCE_OR_LICENSE"
            ),
            (
                first with
                {
                    TeacherProvenance = first.TeacherProvenance with
                    {
                        SourceType = "external_teacher"
                    }
                },
                "ILLEGAL_TEACHER_PROVENANCE"
            ),
            (
                first with
                {
                    TeacherProvenance = first.TeacherProvenance with
                    {
                        ExternalApiUsed = true
                    }
                },
                "ILLEGAL_TEACHER_PROVENANCE"
            ),
            (
                first with
                {
                    TeacherProvenance = first.TeacherProvenance with
                    {
                        ClosedProprietaryTeacherUsed = true
                    }
                },
                "ILLEGAL_TEACHER_PROVENANCE"
            )
        };

        foreach (var testCase in cases)
        {
            var result = featurizer.BuildRecord(testCase.Record);

            Assert.False(result.IsSuccess);
            Assert.Equal(testCase.ErrorCode, result.ErrorCode);
        }
    }

    [Fact]
    public void BuildMutationBatchSnapshot_BindsEveryAdmittedRowToExactFinalTensors()
    {
        var handoff = BuildHandoff();

        var result = TranslationDpoTrainerBridge.BuildMutationBatchSnapshot(
            handoff,
            BuildSettings());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var snapshot = result.Value!;
        Assert.Equal(snapshot.BatchBuild.Batches.Count, snapshot.TrainingContent.Rows.Count);
        for (var ordinal = 0; ordinal < snapshot.BatchBuild.Batches.Count; ordinal++)
        {
            var batch = snapshot.BatchBuild.Batches[ordinal];
            var record = snapshot.BatchBuild.Records[ordinal];
            var admitted = snapshot.TrainingContent.Rows[ordinal];
            Assert.Same(batch, record.Batch);
            Assert.Equal(SerializeTensorBits("chosen_ids", batch.ChosenIds), admitted.Prompt);
            Assert.Equal(SerializeTensorBits("chosen_mask", batch.ChosenMask), admitted.Chosen);
            Assert.Equal(
                string.Concat(
                    SerializeTensorBits("rejected_ids", batch.RejectedIds),
                    "\n",
                    SerializeTensorBits("rejected_mask", batch.RejectedMask)),
                admitted.Rejected);
            Assert.StartsWith(
                "translation-dpo-final-token-tensors-v2\n",
                admitted.Context,
                StringComparison.Ordinal);
            Assert.Contains($"ordinal={ordinal}", admitted.Context, StringComparison.Ordinal);
            Assert.Contains(record.PairId, admitted.Context, StringComparison.Ordinal);
            Assert.Contains(record.LearningUnitId, admitted.Context, StringComparison.Ordinal);
            Assert.Contains(record.CapabilityId, admitted.Context, StringComparison.Ordinal);
            Assert.Contains(record.Direction, admitted.Context, StringComparison.Ordinal);
            Assert.Contains(record.SourceLanguage, admitted.Context, StringComparison.Ordinal);
            Assert.Contains(record.TargetLanguage, admitted.Context, StringComparison.Ordinal);
            Assert.Contains("vocab_size=512", admitted.Context, StringComparison.Ordinal);
            Assert.Contains("context_len=64", admitted.Context, StringComparison.Ordinal);
            Assert.DoesNotContain("project-wiki", admitted.Context, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void BuildMutationBatchSnapshot_DigestChangesWithTokenizationOrFinalTensorInput()
    {
        var handoff = BuildHandoff();
        var baseline = TranslationDpoTrainerBridge.BuildMutationBatchSnapshot(
            handoff,
            BuildSettings()).Value!;
        var changedSettings = TranslationDpoTrainerBridge.BuildMutationBatchSnapshot(
            handoff,
            new TranslationDpoTokenizationSettings(512, 63)).Value!;
        var changedChosen = string.Concat(
            "tensor-change ",
            handoff.TrainingPairs[0].ChosenResponse);
        var changedFirst = handoff.TrainingPairs[0] with
        {
            ChosenResponse = changedChosen,
            TrainerPair = handoff.TrainingPairs[0].TrainerPair with
            {
                Chosen = changedChosen
            }
        };
        var changedHandoff = handoff with
        {
            TrainingPairs = [ReadmitTrainingRecord(changedFirst), .. handoff.TrainingPairs.Skip(1)]
        };
        var changedInput = TranslationDpoTrainerBridge.BuildMutationBatchSnapshot(
            changedHandoff,
            BuildSettings()).Value!;

        Assert.NotEqual(baseline.TrainingContent.Sha256, changedSettings.TrainingContent.Sha256);
        Assert.NotEqual(baseline.TrainingContent.Sha256, changedInput.TrainingContent.Sha256);
        Assert.NotEqual(
            baseline.TrainingContent.Rows[0].Prompt,
            changedInput.TrainingContent.Rows[0].Prompt);
    }

    [Fact]
    public void TrainWithStepMany_RevokedAfterTrainerConstructionMapsAdmissionAndWritesNoArtifacts()
    {
        var handoff = BuildHandoff();
        using var admitted = BuildAdmittedTrainer(handoff);
        admitted.RevokeLease();

#pragma warning disable CS0618
        var result = TranslationDpoTrainerBridge.TrainWithStepMany(
            handoff,
            admitted.MutationSnapshot,
            admitted.Trainer,
            step: 17);
#pragma warning restore CS0618

        Assert.False(result.IsSuccess);
        Assert.Equal(
            ServerOwnedLegalTrainingTeacherAdmissionAuthority.AdmissionRevokedErrorCode,
            result.ErrorCode);
        Assert.False(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000017.json")));
        Assert.False(File.Exists(Path.Combine(
            _checkpointDir,
            DpoTrainer.BuildPolicyCheckpointFileName(17))));
    }

    [Fact]
    public void TrainWithStepMany_ChangedFrozenTensorFailsIntegrityBeforeMutation()
    {
        var handoff = BuildHandoff();
        using var admitted = BuildAdmittedTrainer(handoff);
        admitted.MutationSnapshot.BatchBuild.Batches[0].ChosenIds.Data[0] += 1f;

#pragma warning disable CS0618
        var result = TranslationDpoTrainerBridge.TrainWithStepMany(
            handoff,
            admitted.MutationSnapshot,
            admitted.Trainer,
            step: 18);
#pragma warning restore CS0618

        Assert.False(result.IsSuccess);
        Assert.Equal("DPO_TRAINING_SNAPSHOT_INTEGRITY_FAILED", result.ErrorCode);
        Assert.False(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000018.json")));
        Assert.False(File.Exists(Path.Combine(
            _checkpointDir,
            DpoTrainer.BuildPolicyCheckpointFileName(18))));
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsEmptyHandoffBeforeTraining()
    {
        var empty = BuildHandoff() with { TrainingPairs = [] };

        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(empty, BuildSettings());

        Assert.False(result.IsSuccess);
        Assert.Equal("HANDOFF_EMPTY", result.ErrorCode);
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsHeldOutLeakageBeforeTraining()
    {
        var handoff = BuildHandoff();
        var leakedHeldOut = handoff.HeldOutEvaluationRows[0];
        var leakedTrainRecord = handoff.TrainingPairs[0] with
        {
            PairId = leakedHeldOut.PairId,
            Input = leakedHeldOut.Input
        };
        var leakedHandoff = handoff with
        {
            TrainingPairs = [leakedTrainRecord, .. handoff.TrainingPairs.Skip(1)]
        };

        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(leakedHandoff, BuildSettings());

        Assert.False(result.IsSuccess);
        Assert.Equal("HELDOUT_LEAKAGE", result.ErrorCode);
    }

    [Fact]
    public void BuildHeldOutEvaluationDpoBatches_RejectsTrainRowsSuppliedAsHeldOut()
    {
        var handoff = BuildHandoff();
        var trainAsHeldOut = BuildHeldOutFromTrain(handoff.TrainingPairs[0]);
        var leakedHandoff = handoff with { HeldOutEvaluationRows = [trainAsHeldOut] };

        var result = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(leakedHandoff, BuildSettings());

        Assert.False(result.IsSuccess);
        Assert.Equal("HELDOUT_LEAKAGE", result.ErrorCode);
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsClosedTeacherAndSemanticQualityClaims()
    {
        var handoff = BuildHandoff();
        var closedTeacher = handoff.TrainingPairs[0] with
        {
            TeacherProvenance = handoff.TrainingPairs[0].TeacherProvenance with
            {
                ClosedProprietaryTeacherUsed = true
            }
        };
        var semanticClaim = handoff.TrainingPairs[0] with { SemanticQualityClaimed = true };

        var closedResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff with { TrainingPairs = [closedTeacher, .. handoff.TrainingPairs.Skip(1)] },
            BuildSettings());
        var semanticResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff with { TrainingPairs = [semanticClaim, .. handoff.TrainingPairs.Skip(1)] },
            BuildSettings());

        Assert.False(closedResult.IsSuccess);
        Assert.Equal("ILLEGAL_TEACHER_PROVENANCE", closedResult.ErrorCode);
        Assert.False(semanticResult.IsSuccess);
        Assert.Equal("SEMANTIC_QUALITY_CLAIMED", semanticResult.ErrorCode);
    }

    [Fact]
    public void BuildHeldOutEvaluationDpoBatches_RejectsIllegalProvenanceSemanticClaimAndEmptyText()
    {
        var handoff = BuildHandoff();
        var heldOut = handoff.HeldOutEvaluationRows[0];
        var cases = new[]
        {
            (
                Row: heldOut with { SourceCategory = "external_teacher" },
                ErrorCode: "ILLEGAL_SOURCE_OR_LICENSE"
            ),
            (
                Row: heldOut with
                {
                    TeacherProvenance = heldOut.TeacherProvenance with
                    {
                        SourceType = "external_teacher"
                    }
                },
                ErrorCode: "ILLEGAL_TEACHER_PROVENANCE"
            ),
            (
                Row: heldOut with
                {
                    TeacherProvenance = heldOut.TeacherProvenance with
                    {
                        ClosedProprietaryTeacherUsed = true
                    }
                },
                ErrorCode: "ILLEGAL_TEACHER_PROVENANCE"
            ),
            (
                Row: heldOut with { SemanticQualityClaimed = true },
                ErrorCode: "SEMANTIC_QUALITY_CLAIMED"
            ),
            (
                Row: heldOut with { ExpectedResponse = "" },
                ErrorCode: "HELDOUT_RECORD_TEXT_REQUIRED"
            ),
            (
                Row: heldOut with { RejectedResponse = "" },
                ErrorCode: "HELDOUT_RECORD_TEXT_REQUIRED"
            )
        };

        foreach (var testCase in cases)
        {
            var result = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
                handoff with { HeldOutEvaluationRows = [testCase.Row, .. handoff.HeldOutEvaluationRows.Skip(1)] },
                BuildSettings());

            Assert.False(result.IsSuccess);
            Assert.Equal(testCase.ErrorCode, result.ErrorCode);
        }
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsIllegalSourceAndEmptyText()
    {
        var handoff = BuildHandoff();
        var illegalSource = handoff.TrainingPairs[0] with { SourceCategory = "external_teacher" };
        var emptyChosen = handoff.TrainingPairs[0] with
        {
            TrainerPair = handoff.TrainingPairs[0].TrainerPair with { Chosen = "" }
        };

        var illegalResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff with { TrainingPairs = [illegalSource, .. handoff.TrainingPairs.Skip(1)] },
            BuildSettings());
        var emptyTextResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff with { TrainingPairs = [emptyChosen, .. handoff.TrainingPairs.Skip(1)] },
            BuildSettings());

        Assert.False(illegalResult.IsSuccess);
        Assert.Equal("ILLEGAL_SOURCE_OR_LICENSE", illegalResult.ErrorCode);
        Assert.False(emptyTextResult.IsSuccess);
        Assert.Equal("TRAIN_RECORD_TEXT_REQUIRED", emptyTextResult.ErrorCode);
    }

    [Fact]
    public void BuildTrainDpoBatches_RejectsIndistinguishableEffectivePairBeforeTrainerFactory()
    {
        // A construction from the owner's contract: with a vocabulary of 512 the words "table" and
        // "response" receive one and the same number, so the different raw text
        // of the sides turns into one and the same training material.
        var collidingHandoff = WithFirstTrainingRejected(
            WithFirstTrainingChosen(BuildHandoff(), "Read the table."),
            "Read the response.");
        var collidingPair = collidingHandoff.TrainingPairs[0];
        var featurized = new TranslationDpoTextFeaturizer(BuildSettings())
            .BuildRecord(collidingPair);

        var trainResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            collidingHandoff,
            BuildSettings());
        var snapshotResult = TranslationDpoTrainerBridge.BuildMutationBatchSnapshot(
            collidingHandoff,
            BuildSettings());

        // First we show the defect itself on the actual sides: the preparation gives
        // identical identifiers, an identical length and identical masks, although
        // the fingerprints of the raw text are different, so checks by the raw text are blind.
        Assert.True(featurized.IsSuccess, featurized.ErrorMessage);
        Assert.Equal(
            featurized.Value!.ChosenTokenIds,
            featurized.Value.RejectedTokenIds);
        Assert.Equal(
            featurized.Value.ChosenTokenIds.Count,
            featurized.Value.RejectedTokenIds.Count);
        Assert.Equal(
            featurized.Value.Batch.ChosenMask.Data,
            featurized.Value.Batch.RejectedMask.Data);
        Assert.NotEqual(
            featurized.Value.ChosenTextFingerprint,
            featurized.Value.RejectedTextFingerprint);

        // Such a row must receive a named refusal with its PairId.
        Assert.False(trainResult.IsSuccess);
        Assert.Equal(
            "TRAIN_EFFECTIVE_PAIR_INDISTINGUISHABLE_AFTER_PREPARATION",
            trainResult.ErrorCode);
        Assert.Contains(collidingPair.PairId, trainResult.ErrorMessage!, StringComparison.Ordinal);

        // The refusal must stop the path before the trainer factory and before the mutation of the state:
        // the snapshot for the mutation is not built and carries the same named code.
        Assert.False(snapshotResult.IsSuccess);
        Assert.Equal(
            "TRAIN_EFFECTIVE_PAIR_INDISTINGUISHABLE_AFTER_PREPARATION",
            snapshotResult.ErrorCode);

        // A control against an excessive refusal: explicitly different sides stay
        // admitted, and their effective identifiers really diverge.
        var distinguishableHandoff = WithFirstTrainingRejected(
            WithFirstTrainingChosen(BuildHandoff(), "Read the table."),
            "Read the chair.");
        var controlResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            distinguishableHandoff,
            BuildSettings());

        Assert.True(
            controlResult.IsSuccess,
            $"expected: control pair admitted (IsSuccess=true, no refusal); actual: IsSuccess={controlResult.IsSuccess}, ErrorCode={controlResult.ErrorCode}, ErrorMessage={controlResult.ErrorMessage}");
        var controlRecord = controlResult.Value!.Records[0];
        Assert.NotEqual(controlRecord.ChosenTokenIds, controlRecord.RejectedTokenIds);
        Assert.Equal(distinguishableHandoff.TrainingPairs.Count, controlResult.Value.TrainPairCount);
    }

    [Fact]
    public void BuildTrainDpoBatches_KeepsWholeSourceAndBothAnswersWithOneSharedConditionForTwoSeedRows()
    {
        var handoff = BuildHandoff();
        // A wide window is the reference "the whole material": nothing is cut off in it,
        // so the preparation in the real window of the product is compared with it.
        var wideReference = new TranslationDpoTextFeaturizer(BuildWideReferenceSettings());

        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(handoff, BuildSettings());

        Assert.True(result.IsSuccess, result.ErrorMessage);
        var preparedConditions = new List<IReadOnlyList<int>>();
        foreach (var pairId in new[] { FirstSeedTrainPairId, SecondSeedTrainPairId })
        {
            var row = handoff.TrainingPairs.Single(pair => pair.PairId == pairId);
            var prepared = result.Value!.Records.Single(record => record.PairId == pairId);
            var reference = wideReference.BuildRecord(row).Value!;
            var preparedCondition = TakePreparedCondition(prepared.ChosenTokenIds);
            var referenceCondition = TakePreparedCondition(reference.ChosenTokenIds);

            // The original phrase is intact: the condition in the product's window has the same length and
            // the same identifiers as the reference without cutting.
            Assert.Equal(referenceCondition.Count, preparedCondition.Count);
            Assert.Equal(reference.ChosenTokenIds, prepared.ChosenTokenIds);
            // Both answers are intact: both sides match the reference in full.
            Assert.Equal(reference.RejectedTokenIds, prepared.RejectedTokenIds);
            // Inside the pair the condition is common: the sides match up to the separator.
            Assert.Equal(preparedCondition, TakePreparedCondition(prepared.RejectedTokenIds));

            // A control of the former behaviour: the historical profile on the same window
            // still cuts the condition off, that is, the profiles are really different.
            var halvedWindow = new TranslationDpoTextFeaturizer(BuildHalvedWindowSettings())
                .BuildRecord(row).Value!;
            Assert.True(
                TakePreparedCondition(halvedWindow.ChosenTokenIds).Count < preparedCondition.Count,
                $"expected: historical profile keeps fewer condition tokens than {preparedCondition.Count}; actual: {TakePreparedCondition(halvedWindow.ChosenTokenIds).Count}");
            preparedConditions.Add(preparedCondition);
        }

        // Different original phrases stay a different prepared condition.
        Assert.NotEqual(preparedConditions[0], preparedConditions[1]);
        Assert.NotEqual(
            result.Value!.Records.Single(record => record.PairId == FirstSeedTrainPairId).PromptFingerprint,
            result.Value.Records.Single(record => record.PairId == SecondSeedTrainPairId).PromptFingerprint);
    }

    [Fact]
    public void Preparation_RefusesOversizedMaterialBeforeFactoryWithPairIdSplitRequiredAndAvailable()
    {
        var handoff = BuildHandoff();
        var row = handoff.TrainingPairs.Single(pair => pair.PairId == FirstSeedTrainPairId);
        var reference = new TranslationDpoTextFeaturizer(BuildWideReferenceSettings())
            .BuildRecord(row).Value!;
        // We count how many places the full material needs by the reference without cutting.
        var expectedRequired = Math.Max(
            reference.ChosenTokenIds.Count,
            reference.RejectedTokenIds.Count);
        // A knowingly small window: the full material of a seed row does not fit into it.
        var tooSmallWindow = new TranslationDpoTokenizationSettings(
            VocabSize: 512,
            ContextLength: 16);

        var direct = new TranslationDpoTextFeaturizer(tooSmallWindow).BuildRecord(row);
        var trainResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(handoff, tooSmallWindow);
        var snapshotResult = TranslationDpoTrainerBridge.BuildMutationBatchSnapshot(handoff, tooSmallWindow);

        // The refusal is named and names the row, its split and both numbers.
        Assert.False(direct.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.PreparationFullMaterialOverflowErrorCode,
            direct.ErrorCode);
        Assert.Contains($"PairId='{row.PairId}'", direct.ErrorMessage!, StringComparison.Ordinal);
        Assert.Contains("split=TRAIN", direct.ErrorMessage!, StringComparison.Ordinal);
        Assert.Contains($"required={expectedRequired}", direct.ErrorMessage!, StringComparison.Ordinal);
        Assert.Contains("available=16", direct.ErrorMessage!, StringComparison.Ordinal);
        // The same refusal stops the path before the trainer factory and before the mutation.
        Assert.False(trainResult.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.PreparationFullMaterialOverflowErrorCode,
            trainResult.ErrorCode);
        Assert.False(snapshotResult.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.PreparationFullMaterialOverflowErrorCode,
            snapshotResult.ErrorCode);
    }

    [Fact]
    public void BuildHeldOutEvaluationDpoBatches_AppliesSameFullMaterialContractAndAllowsEqualAnswersThatFit()
    {
        var handoff = BuildHandoff();
        var heldOut = handoff.HeldOutEvaluationRows[0];
        // A control row with identical answers: after the diagnostics are stripped
        // both sides become one and the same text.
        var equalAnswers = heldOut with { RejectedResponse = heldOut.ExpectedResponse };
        var equalAnswersHandoff = handoff with
        {
            HeldOutEvaluationRows = [equalAnswers, .. handoff.HeldOutEvaluationRows.Skip(1)]
        };
        var reference = new TranslationDpoTextFeaturizer(BuildWideReferenceSettings())
            .BuildRecord(equalAnswers).Value!;

        var fitting = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
            equalAnswersHandoff,
            BuildSettings());
        var oversized = TranslationDpoTrainerBridge.BuildHeldOutEvaluationDpoBatches(
            handoff,
            new TranslationDpoTokenizationSettings(VocabSize: 512, ContextLength: 16));
        // The same pair of answers loses the preference lesson on the training path and must
        // receive the former refusal about the difference of the sides.
        var equalAnswersOnTrainPath = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            WithFirstTrainingRejected(handoff, handoff.TrainingPairs[0].TrainerPair.Chosen),
            BuildSettings());

        // The evaluation material is intact and identical answers are admitted when the material fits.
        Assert.True(fitting.IsSuccess, fitting.ErrorMessage);
        var prepared = fitting.Value!.Records.Single(record => record.PairId == heldOut.PairId);
        Assert.Equal(reference.ChosenTokenIds, prepared.ChosenTokenIds);
        Assert.Equal(reference.RejectedTokenIds, prepared.RejectedTokenIds);
        Assert.Equal(prepared.ChosenTokenIds, prepared.RejectedTokenIds);
        // The same completeness contract acts on the evaluation too: a small window is a refusal.
        Assert.False(oversized.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.PreparationFullMaterialOverflowErrorCode,
            oversized.ErrorCode);
        Assert.Contains("split=HELDOUT", oversized.ErrorMessage!, StringComparison.Ordinal);
        // But the training does not accept such a pair: the former control is not weakened.
        Assert.False(equalAnswersOnTrainPath.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.IndistinguishableEffectivePairErrorCode,
            equalAnswersOnTrainPath.ErrorCode);
    }

    [Fact]
    public void BuildTrainDpoBatches_StillRefusesEqualAnswersAtRaisedCoordinatorFixtureShape()
    {
        // The shape of the raised fixture of the server coordinator: a vocabulary of 256, a window of 64.
        // Raising the window from 16 to 64 must not weaken the protection of the difference of the answers,
        // so it is checked exactly on this shape.
        var coordinatorFixtureShape = new TranslationDpoTokenizationSettings(
            VocabSize: 256,
            ContextLength: 64);
        var handoff = BuildHandoff();
        var equalAnswers = WithFirstTrainingRejected(
            handoff,
            handoff.TrainingPairs[0].TrainerPair.Chosen);

        var equalAnswersResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            equalAnswers,
            coordinatorFixtureShape);
        var intactResult = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff,
            coordinatorFixtureShape);

        // The sides that matched still receive the former named refusal.
        Assert.False(equalAnswersResult.IsSuccess);
        Assert.Equal(
            TranslationDpoTrainerBridge.IndistinguishableEffectivePairErrorCode,
            equalAnswersResult.ErrorCode);
        // A control against an excessive refusal: real seed rows pass on the same
        // shape, that is, the protection fires exactly where it must.
        Assert.True(intactResult.IsSuccess, intactResult.ErrorMessage);
        Assert.Equal(handoff.TrainingPairs.Count, intactResult.Value!.TrainPairCount);
    }

    [Fact]
    public void TrainWithStepMany_MatchingChosenWinsTrainsOneFixturePairAndOtherJudgmentsRefuseBeforeTrain()
    {
        var handoff = BuildHandoff();
        var chosenSource = handoff.TrainingPairs[0];
        // This second fixture pair is the refusal case, so its supplied judgment is removed.
        var missingJudgment = handoff.TrainingPairs[1] with { FinalPairJudgment = null };
        Assert.Equal(
            TranslationDpoFinalPairJudgmentVerdict.ChosenWins,
            chosenSource.FinalPairJudgment!.Verdict);
        Assert.Equal(chosenSource.TrainerPair.Prompt, chosenSource.FinalPairJudgment.Prompt);
        Assert.Equal(chosenSource.TrainerPair.Chosen, chosenSource.FinalPairJudgment.Chosen);
        Assert.Equal(chosenSource.TrainerPair.Rejected, chosenSource.FinalPairJudgment.Rejected);
        Assert.NotNull(chosenSource.Admission);
        Assert.NotEqual(chosenSource.PairId, missingJudgment.PairId);

        var judged = chosenSource with
        {
            FinalPairJudgment = TranslationDpoFinalPairJudgment.ForFinalTexts(
                chosenSource.TrainerPair.Prompt,
                chosenSource.TrainerPair.Chosen,
                chosenSource.TrainerPair.Rejected,
                TranslationDpoFinalPairJudgmentVerdict.ChosenWins,
                chosenSource.Admission.ContentFingerprintSha256)
        };
        Assert.Equal(chosenSource.TrainerPair.Prompt, judged.TrainerPair.Prompt);
        Assert.Equal(chosenSource.TrainerPair.Chosen, judged.TrainerPair.Chosen);
        Assert.Equal(chosenSource.TrainerPair.Rejected, judged.TrainerPair.Rejected);
        Assert.Equal(chosenSource.Admission.ChosenAuthor, judged.Admission!.ChosenAuthor);
        Assert.Equal(chosenSource.Admission.RejectedAuthor, judged.Admission.RejectedAuthor);
        Assert.Equal(
            chosenSource.Admission.ContentFingerprintSha256,
            judged.Admission.ContentFingerprintSha256);
        Assert.Equal(DpoPairSideAuthorKind.User, judged.Admission.ChosenAuthor);
        Assert.Equal(DpoPairSideAuthorKind.User, judged.Admission.RejectedAuthor);

        var admittedHandoff = handoff with { TrainingPairs = [judged] };
        using var admitted = BuildAdmittedTrainer(admittedHandoff);
        const int admittedStep = 31;
#pragma warning disable CS0618
        var trained = TranslationDpoTrainerBridge.TrainWithStepMany(
            admittedHandoff,
            admitted.MutationSnapshot,
            admitted.Trainer,
            admittedStep);
#pragma warning restore CS0618

        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        Assert.Equal(1, trained.Value!.TrainPairCount);
        Assert.Equal(1, trained.Value.TrainedPairIds.Count);
        Assert.Equal(judged.PairId, Assert.Single(trained.Value.TrainedPairIds));
        Assert.DoesNotContain(missingJudgment.PairId, trained.Value.TrainedPairIds);
        Assert.True(File.Exists(Path.Combine(_checkpointDir, "dpo_step_000031.json")));
        Assert.True(File.Exists(Path.Combine(
            _checkpointDir,
            DpoTrainer.BuildPolicyCheckpointFileName(admittedStep))));

        var fingerprintOnly = TranslationDpoTrainerBridge.ValidateTrainingRecord(
            chosenSource with
            {
                FinalPairJudgment = TranslationDpoFinalPairJudgment.ForContentFingerprint(
                    chosenSource.Admission.ContentFingerprintSha256,
                    TranslationDpoFinalPairJudgmentVerdict.ChosenWins)
            });
        Assert.True(fingerprintOnly.IsSuccess, fingerprintOnly.ErrorMessage);

        var trainer = new DpoTrainer(
            new LlmModel(BuildTinyConfig()),
            new LlmModel(BuildTinyConfig()),
            _checkpointDir);
        AssertRefusesBeforeTrain(
            missingJudgment,
            TranslationDpoFinalPairJudgment.MissingErrorCode,
            32,
            trainer);
        AssertRefusesBeforeTrain(
            WithJudgment(
                chosenSource,
                TranslationDpoFinalPairJudgment.ForFinalTexts(
                    chosenSource.TrainerPair.Prompt,
                    chosenSource.TrainerPair.Chosen,
                    chosenSource.TrainerPair.Rejected,
                    TranslationDpoFinalPairJudgmentVerdict.Tie,
                    chosenSource.Admission.ContentFingerprintSha256)),
            TranslationDpoFinalPairJudgment.TieErrorCode,
            33,
            trainer);
        AssertRefusesBeforeTrain(
            WithJudgment(
                chosenSource,
                TranslationDpoFinalPairJudgment.ForFinalTexts(
                    chosenSource.TrainerPair.Prompt,
                    chosenSource.TrainerPair.Chosen,
                    chosenSource.TrainerPair.Rejected,
                    TranslationDpoFinalPairJudgmentVerdict.BothBad,
                    chosenSource.Admission.ContentFingerprintSha256)),
            TranslationDpoFinalPairJudgment.BothBadErrorCode,
            34,
            trainer);
        AssertRefusesBeforeTrain(
            WithJudgment(
                chosenSource,
                TranslationDpoFinalPairJudgment.ForFinalTexts(
                    chosenSource.TrainerPair.Prompt,
                    chosenSource.TrainerPair.Chosen,
                    chosenSource.TrainerPair.Rejected,
                    TranslationDpoFinalPairJudgmentVerdict.Unjudgeable,
                    chosenSource.Admission.ContentFingerprintSha256)),
            TranslationDpoFinalPairJudgment.UnjudgeableErrorCode,
            35,
            trainer);
        AssertRefusesBeforeTrain(
            WithJudgment(
                chosenSource,
                TranslationDpoFinalPairJudgment.ForFinalTexts(
                    chosenSource.TrainerPair.Prompt,
                    chosenSource.TrainerPair.Chosen + " different-judgment-text",
                    chosenSource.TrainerPair.Rejected,
                    TranslationDpoFinalPairJudgmentVerdict.ChosenWins,
                    chosenSource.Admission.ContentFingerprintSha256)),
            TranslationDpoFinalPairJudgment.TextMismatchErrorCode,
            36,
            trainer);
        AssertRefusesBeforeTrain(
            WithJudgment(
                chosenSource,
                TranslationDpoFinalPairJudgment.ForContentFingerprint(
                    chosenSource.Admission.ContentFingerprintSha256 + "x",
                    TranslationDpoFinalPairJudgmentVerdict.ChosenWins)),
            TranslationDpoFinalPairJudgment.TextMismatchErrorCode,
            37,
            trainer);
        var licenseOnly = TranslationDpoFinalPairJudgment.FromLicenseAcceptedOnly(
            licenseAccepted: true);
        Assert.True(licenseOnly.LicenseAccepted);
        Assert.Null(licenseOnly.Verdict);
        AssertRefusesBeforeTrain(
            WithJudgment(chosenSource, licenseOnly),
            TranslationDpoFinalPairJudgment.LicenseAcceptedIsNotVerdictErrorCode,
            38,
            trainer);

        void AssertRefusesBeforeTrain(
            TranslationDpoTrainingHandoffRecord record,
            string errorCode,
            int step,
            DpoTrainer refusalTrainer)
        {
            var refusedHandoff = handoff with { TrainingPairs = [record] };
#pragma warning disable CS0618
            var refused = TranslationDpoTrainerBridge.TrainWithStepMany(
                refusedHandoff,
                refusalTrainer,
                step,
                BuildSettings());
#pragma warning restore CS0618

            Assert.False(refused.IsSuccess);
            Assert.Equal(errorCode, refused.ErrorCode);
            Assert.Null(refused.Value);
            Assert.False(File.Exists(Path.Combine(
                _checkpointDir,
                $"dpo_step_{step:000000}.json")));
            Assert.False(File.Exists(Path.Combine(
                _checkpointDir,
                DpoTrainer.BuildPolicyCheckpointFileName(step))));
        }
    }

    private static TranslationDpoTrainingHandoffRecord WithJudgment(
        TranslationDpoTrainingHandoffRecord record,
        TranslationDpoFinalPairJudgment judgment)
        => record with { FinalPairJudgment = judgment };

    // The identifiers of two seed rows on which the safety of the lesson's original
    // task is checked.
    private const string FirstSeedTrainPairId = "SeedCorpus-LanguageTranslate-v1-train-001";
    private const string SecondSeedTrainPairId = "SeedCorpus-LanguageTranslate-v1-train-005";

    // The separator of the condition and the answer inside a prepared side. The hash numbers
    // of words begin from four, so this value cannot be a word.
    private const int ConditionSeparatorTokenId = 2;

    // The condition of a prepared side: everything between the beginning of the sequence and
    // the separator, that is, exactly what the model sees as the task.
    private static IReadOnlyList<int> TakePreparedCondition(IReadOnlyList<int> tokenIds)
    {
        var separatorIndex = tokenIds.ToList().IndexOf(ConditionSeparatorTokenId);
        return tokenIds.Skip(1).Take(separatorIndex - 1).ToArray();
    }

    // The reference window for the comparison: wide enough for not a single profile
    // to cut anything off, so it shows the whole material.
    private static TranslationDpoTokenizationSettings BuildWideReferenceSettings()
        => new(VocabSize: 512, ContextLength: 512);

    // The window for the tests of stripping the service diagnostics. Their subject is that the teacher's
    // tags do not change the material of the model; the size of the window there was an accidental detail
    // of the fixture, while the substituted English text is longer than the seed one and the full
    // material needs up to 75 places. Therefore the window is raised to one that fits, the profile
    // stays the new one, and the subject of the test itself does not change.
    private static TranslationDpoTokenizationSettings BuildFittingWindowSettings()
        => new(VocabSize: 512, ContextLength: 128);

    // The first prepared row with a window that fits. A refusal of the preparation is visible
    // at once as text and not as a crash on a null reference in the next line.
    private static TranslationDpoBatchRecord FirstPreparedRecordWithFittingWindow(
        TranslationDpoTrainingHandoff handoff)
    {
        var result = TranslationDpoTrainerBridge.BuildTrainDpoBatches(
            handoff,
            BuildFittingWindowSettings());
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!.Records[0];
    }

    // The historical profile of splitting the window in half on the real window of the product.
    private static TranslationDpoTokenizationSettings BuildHalvedWindowSettings()
        => new(
            VocabSize: 512,
            ContextLength: 64,
            PreparationMaterialVersion:
                TranslationDpoTextFeaturizer.HalvedWindowPreparationVersion);

    private static TranslationDpoTrainingHandoff BuildHandoff(
        TranslationSeedCorpus? corpus = null,
        IReadOnlyList<TranslationTrainReadyPair>? validatedTrainingDataArtifactPairs = null)
    {
        var sourceCorpus = corpus ?? LoadCorpus();
        var trainBatch = sourceCorpus.BuildStructuredBatch(
            "language-translate-seed-v1-train",
            TranslationSeedCorpusSplit.Train);
        var built = TranslationDpoTrainingHandoffBuilder.BuildSeedCorpusTrainHandoff(
            "language-translate-seed-v1-dpo-handoff",
            sourceCorpus,
            trainBatch,
            validatedTrainingDataArtifactPairs);
        // Each pair in this fixture is one the class already trains. Name its exact final texts.
        return built with
        {
            TrainingPairs = built.TrainingPairs.Select(WithMatchingChosenWins).ToArray()
        };
    }

    private static TranslationSeedCorpus LoadCorpus()
        => TranslationSeedCorpusLoader.Load(GetRepoSeedDataPath());

    private static TranslationDpoTrainingHandoff WithFirstTrainingRejected(
        TranslationDpoTrainingHandoff handoff,
        string rejected)
    {
        var first = handoff.TrainingPairs[0];
        var changedFirst = first with
        {
            TrainerPair = first.TrainerPair with { Rejected = rejected },
            RejectedResponse = rejected
        };
        return handoff with { TrainingPairs = [ReadmitTrainingRecord(changedFirst), .. handoff.TrainingPairs.Skip(1)] };
    }

    private static TranslationDpoTrainingHandoff WithFirstTrainingChosen(
        TranslationDpoTrainingHandoff handoff,
        string chosen)
    {
        var first = handoff.TrainingPairs[0];
        var changedFirst = first with
        {
            TrainerPair = first.TrainerPair with { Chosen = chosen },
            ChosenResponse = chosen
        };
        return handoff with { TrainingPairs = [ReadmitTrainingRecord(changedFirst), .. handoff.TrainingPairs.Skip(1)] };
    }

    private static TranslationDpoTrainingHandoffRecord ReadmitTrainingRecord(
        TranslationDpoTrainingHandoffRecord record)
    {
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            record.TrainerPair.Prompt,
            record.TrainerPair.Chosen,
            record.TrainerPair.Rejected,
            DpoPairSideAuthorKind.User,
            DpoPairSideAuthorKind.User,
            nameof(TranslationDpoTrainingHandoffBuilder));

        // The test mutants that change the raw pair for the sake of checking the tokenization
        // must receive a new passport; otherwise this is already a check of the protection against mutation.
        // The new passport's exact texts also need a matching chosen-wins judgment.
        return WithMatchingChosenWins(record with
        {
            TrainerPair = admitted.Pair,
            Admission = admitted.Admission
        });
    }

    // Chosen-wins for the record's current final Prompt, Chosen, and Rejected.
    // The digest stays the admission fingerprint already stored on that record.
    private static TranslationDpoTrainingHandoffRecord WithMatchingChosenWins(
        TranslationDpoTrainingHandoffRecord record)
        => record with
        {
            FinalPairJudgment = TranslationDpoFinalPairJudgment.ForFinalTexts(
                record.TrainerPair.Prompt,
                record.TrainerPair.Chosen,
                record.TrainerPair.Rejected,
                TranslationDpoFinalPairJudgmentVerdict.ChosenWins,
                record.Admission?.ContentFingerprintSha256)
        };

    private static TranslationDpoTokenizationSettings BuildSettings()
        => new(VocabSize: 512, ContextLength: 64);

    private static TranslationDpoHeldOutEvaluationRecord BuildHeldOutFromTrain(
        TranslationDpoTrainingHandoffRecord record)
        => new(
            PairId: record.PairId,
            LearningUnitId: record.LearningUnitId,
            CapabilityId: record.CapabilityId,
            Direction: record.Direction,
            SourceLanguage: record.SourceLanguage,
            TargetLanguage: record.TargetLanguage,
            Prompt: record.Prompt,
            Input: record.Input,
            ExpectedResponse: record.ChosenResponse,
            RejectedResponse: record.RejectedResponse,
            RejectionReason: record.RejectionReason,
            RejectionMarker: record.RejectionMarker,
            SourceCategory: record.SourceCategory,
            License: record.License,
            TeacherProvenance: record.TeacherProvenance,
            SemanticQualityClaimed: record.SemanticQualityClaimed);

    private static ModelConfig BuildTinyConfig()
        => new()
        {
            VocabSize = BuildSettings().VocabSize,
            ContextLen = BuildSettings().ContextLength,
            HiddenDim = 16,
            NumLayers = 1,
            NumHeads = 4,
            NumKvHeads = 2,
            FfnHiddenDim = 32
        };

    private AdmittedTrainerFixture BuildAdmittedTrainer(
        TranslationDpoTrainingHandoff handoff)
    {
        var mutationSnapshot = TranslationDpoTrainerBridge
            .BuildMutationBatchSnapshot(handoff, BuildSettings()).Value!;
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
        var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority
            .IssueFromAdmittedConfiguration(configuration, static () => true);
        var lease = ((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireTranslationTrainingLease(
                mutationSnapshot.TrainingContent,
                "translation-bridge-test")
            .Value!;
        var capability = lease.IssueDpoTrainerMutationAdmissionCapability()
            .Value!;
        return new AdmittedTrainerFixture(
            new DpoTrainer(
                new LlmModel(BuildTinyConfig()),
                new LlmModel(BuildTinyConfig()),
                _checkpointDir,
                capability),
            lease,
            mutationSnapshot);
    }

    private sealed class AdmittedTrainerFixture(
        DpoTrainer trainer,
        ServerOwnedLegalTrainingTeacherAdmissionLease lease,
        TranslationDpoMutationBatchSnapshot mutationSnapshot) : IDisposable
    {
        internal DpoTrainer Trainer { get; } = trainer;

        internal TranslationDpoMutationBatchSnapshot MutationSnapshot { get; } =
            mutationSnapshot;

        internal void RevokeLease() => lease.Dispose();

        public void Dispose() => lease.Dispose();
    }

    private static string SerializeTensorBits(string name, Tensor tensor)
    {
        var builder = new System.Text.StringBuilder(
            name.Length + 64 + tensor.Data.Length * 8);
        builder.Append(name);
        builder.Append(";f32;shape=");
        for (var index = 0; index < tensor.Shape.Dimensions.Length; index++)
        {
            if (index > 0)
                builder.Append(',');
            builder.Append(tensor.Shape.Dimensions[index]
                .ToString(CultureInfo.InvariantCulture));
        }
        builder.Append(";bits=");
        foreach (var value in tensor.Data)
        {
            builder.Append(BitConverter.SingleToInt32Bits(value)
                .ToString("x8", CultureInfo.InvariantCulture));
        }
        return builder.ToString();
    }

    private static string GetRepoSeedDataPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "27.TranslationDomain",
                "SeedData",
                SeedFileName);
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "27.TranslationDomain", "SeedData", SeedFileName);
    }
}
