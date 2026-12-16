namespace TranslationDomain;

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using DPO.Models;

public sealed record TranslationDpoTrainingHandoff(
    string HandoffId,
    string DomainTag,
    string MachineId,
    string SourceBatchId,
    string ExistingDpoPairContract,
    string ExistingTrainerInputContract,
    bool ProducesTensorDpoBatches,
    string NextRealTrainerConnectionGap,
    IReadOnlyList<TranslationDpoTrainingHandoffRecord> TrainingPairs,
    IReadOnlyList<TranslationDpoHeldOutEvaluationRecord> HeldOutEvaluationRows)
{
    public bool SemanticQualityClaimed =>
        TrainingPairs.Any(pair => pair.SemanticQualityClaimed) ||
        HeldOutEvaluationRows.Any(row => row.SemanticQualityClaimed);
}

public sealed record TranslationDpoTrainingHandoffRecord(
    string PairId,
    string LearningUnitId,
    string CapabilityId,
    string Direction,
    string SourceLanguage,
    string TargetLanguage,
    string Prompt,
    string Input,
    string ChosenResponse,
    string RejectedResponse,
    string RejectionReason,
    string RejectionMarker,
    string PairFamily,
    string SourceCategory,
    string License,
    TranslationSeedTeacherProvenance TeacherProvenance,
    bool SemanticQualityClaimed,
    DpoPair TrainerPair)
{
    public DpoTrainerPairAdmission? Admission { get; init; }

    // The passport is empty on the old seed path: these rows remain human-authored
    // User/User. On the repository-owned path, this holds the same legal
    // passport saved alongside the DPO pair in the repository.
    public TranslationRepositoryOwnedDpoPairPassport? RepositoryOwnedPassport
    {
        get;
        init;
    }

    // Supplied judgment of the final trainer Prompt, Chosen, and Rejected.
    // It is not training text, and licenseAccepted is not copied into it.
    public TranslationDpoFinalPairJudgment? FinalPairJudgment { get; init; }
}

// The verdict is data supplied with a final pair. It does not call a model or a teacher.
public enum TranslationDpoFinalPairJudgmentVerdict
{
    // The supplied judgment says the chosen side wins for the named final pair.
    ChosenWins = 1,

    // The supplied judgment says the two sides are tied.
    Tie = 2,

    // The supplied judgment says both sides are bad.
    BothBad = 3,

    // The supplied judgment says this pair cannot be judged.
    Unjudgeable = 4
}

/// <summary>
/// Explicit judgment of one final Prompt, Chosen, and Rejected. The three texts,
/// or their existing admission fingerprint, name the pair. The verdict is not
/// training text and is not inferred from licenseAccepted.
/// </summary>
public sealed record TranslationDpoFinalPairJudgment
{
    // Missing judgment refuses before Train. The row is not given a forced preference.
    public const string MissingErrorCode = "DPO_PAIR_JUDGMENT_MISSING";

    // The judgment names different text, or a different existing content fingerprint.
    public const string TextMismatchErrorCode = "DPO_PAIR_JUDGMENT_TEXT_MISMATCH";

    // licenseAccepted is a governance flag, not a preference verdict.
    public const string LicenseAcceptedIsNotVerdictErrorCode =
        "DPO_PAIR_JUDGMENT_LICENSE_ACCEPTED_IS_NOT_A_VERDICT";

    // TIE stays a tie and is not rewritten into chosen-wins.
    public const string TieErrorCode = "DPO_PAIR_JUDGMENT_TIE";

    // BOTH_BAD stays both-bad and is not rewritten into chosen-wins.
    public const string BothBadErrorCode = "DPO_PAIR_JUDGMENT_BOTH_BAD";

    // UNJUDGEABLE stays unjudgeable and is not rewritten into chosen-wins.
    public const string UnjudgeableErrorCode = "DPO_PAIR_JUDGMENT_UNJUDGEABLE";

    // Any other stored verdict is refused rather than treated as chosen-wins.
    public const string UnsupportedVerdictErrorCode =
        "DPO_PAIR_JUDGMENT_VERDICT_UNSUPPORTED";

    private TranslationDpoFinalPairJudgment(
        string? prompt,
        string? chosen,
        string? rejected,
        string? contentFingerprintSha256,
        TranslationDpoFinalPairJudgmentVerdict? verdict,
        bool inferredOnlyFromLicenseAccepted,
        bool? licenseAccepted)
    {
        // Keep the supplied prompt as the name of the judged text, not as a new training string.
        Prompt = prompt;
        // Keep the supplied chosen text as the name of the judged preferred side.
        Chosen = chosen;
        // Keep the supplied rejected text as the name of the judged other side.
        Rejected = rejected;
        // Keep a supplied fingerprint only as an identity of the existing final digest.
        ContentFingerprintSha256 = contentFingerprintSha256;
        // Keep the supplied verdict unchanged. TIE, BOTH_BAD, and UNJUDGEABLE stay themselves.
        Verdict = verdict;
        // Remember when the caller had only licenseAccepted, so admission can refuse that source.
        InferredOnlyFromLicenseAccepted = inferredOnlyFromLicenseAccepted;
        // Keep the flag as data. Admission does not read it as a preference verdict.
        LicenseAccepted = licenseAccepted;
    }

    // The prompt this judgment claims to have scored. Null means the texts were not named.
    public string? Prompt { get; }

    // The chosen side this judgment claims to have scored.
    public string? Chosen { get; }

    // The rejected side this judgment claims to have scored.
    public string? Rejected { get; }

    // The existing admission fingerprint this judgment claims, when the caller names the pair that way.
    public string? ContentFingerprintSha256 { get; }

    // The supplied verdict. Null means no preference decision was supplied.
    public TranslationDpoFinalPairJudgmentVerdict? Verdict { get; }

    // True only for a judgment built from licenseAccepted and from nothing else.
    public bool InferredOnlyFromLicenseAccepted { get; }

    // The license flag when the caller tried to use it as a judgment. It is not a verdict.
    public bool? LicenseAccepted { get; }

    // Store a judgment that names the final texts and, when supplied, their existing fingerprint.
    public static TranslationDpoFinalPairJudgment ForFinalTexts(
        string? prompt,
        string? chosen,
        string? rejected,
        TranslationDpoFinalPairJudgmentVerdict verdict,
        string? contentFingerprintSha256 = null)
    {
        // This stores the caller's names and verdict. It does not decide that the chosen side wins.
        return new TranslationDpoFinalPairJudgment(
            prompt,
            chosen,
            rejected,
            contentFingerprintSha256,
            verdict,
            inferredOnlyFromLicenseAccepted: false,
            licenseAccepted: null);
    }

    // Store a judgment that names the pair only by the existing content fingerprint.
    public static TranslationDpoFinalPairJudgment ForContentFingerprint(
        string? contentFingerprintSha256,
        TranslationDpoFinalPairJudgmentVerdict verdict)
    {
        // No training text is created. The fingerprint is the only identity stored with the verdict.
        return new TranslationDpoFinalPairJudgment(
            prompt: null,
            chosen: null,
            rejected: null,
            contentFingerprintSha256,
            verdict,
            inferredOnlyFromLicenseAccepted: false,
            licenseAccepted: null);
    }

    // Store the marker that licenseAccepted was used as if it were a preference judgment.
    public static TranslationDpoFinalPairJudgment FromLicenseAcceptedOnly(
        bool licenseAccepted)
    {
        // No texts, fingerprint, or chosen-wins verdict are invented from that flag.
        return new TranslationDpoFinalPairJudgment(
            prompt: null,
            chosen: null,
            rejected: null,
            contentFingerprintSha256: null,
            verdict: null,
            inferredOnlyFromLicenseAccepted: true,
            licenseAccepted);
    }
}

// Identification of one final pair: these values are handed to the judgment source
// so that it answers about exactly these three texts and the already computed admission fingerprint.
public sealed record TranslationDpoFinalPairJudgmentRequest(
    // Name of the training row by which a later rejection names the concrete pair.
    string PairId,
    // The final trainer prompt for this pair, without any rewriting.
    string Prompt,
    // The final chosen side of the same pair.
    string Chosen,
    // The final rejected side of the same pair.
    string Rejected,
    // The already computed admission fingerprint: the second allowed way to name the pair.
    string AdmissionContentFingerprintSha256);

// Source of an already existing judgment about the final pair. The training handoff builder
// only carries its answer across: it derives no verdict itself, calls no teacher and never reads licenseAccepted.
public delegate TranslationDpoFinalPairJudgment? TranslationDpoFinalPairJudgmentSource(
    TranslationDpoFinalPairJudgmentRequest request);

/// <summary>
/// Repository passport for a translation DPO pair. The trainer bridge needs it:
/// the minimal DPO.Models.DpoPair carries only three strings, while side authorship,
/// the open teacher, and the admission decision must reach the final check.
/// </summary>
public sealed record TranslationRepositoryOwnedDpoPairPassport(
    string Domain,
    ContinuousLearning.TrainingTeacherProvenance TeacherProvenance,
    ContinuousLearning.TrainingDataGovernanceDecision GovernanceDecision,
    ContinuousLearning.DpoPairSideAuthorship ChosenAuthorship,
    ContinuousLearning.DpoPairSideAuthorship RejectedAuthorship);

public sealed record TranslationDpoHeldOutEvaluationRecord(
    string PairId,
    string LearningUnitId,
    string CapabilityId,
    string Direction,
    string SourceLanguage,
    string TargetLanguage,
    string Prompt,
    string Input,
    string ExpectedResponse,
    string RejectedResponse,
    string RejectionReason,
    string RejectionMarker,
    string SourceCategory,
    string License,
    TranslationSeedTeacherProvenance TeacherProvenance,
    bool SemanticQualityClaimed);

public static partial class TranslationDpoTrainingHandoffBuilder
{
    public const string ExistingDpoPairContractName = "DPO.Models.DpoPair";
    public const string ExistingTrainerInputContractName = "DPO.Models.DpoBatch";
    public const string RealTrainerConnectionGap =
        "Text preference pairs are mapped to DPO.Models.DpoPair here; TranslationDpoTrainerBridge now tokenizes them into DPO.Models.DpoBatch and calls DPO.DpoTrainer.StepMany without adding held-out rows.";

    private const string SelfAuthoredCategory = "synthetic_self_authored";
    private const string InternalLicense = "project_internal_self_authored";
    private const string NoTeacherValue = "none";

    public static TranslationDpoTrainingHandoff BuildSeedCorpusTrainHandoff(
        string handoffId,
        TranslationSeedCorpus corpus,
        TranslationLearningBatch trainBatch,
        IReadOnlyList<TranslationTrainReadyPair>? validatedTrainingDataArtifactPairs = null,
        // Optional last argument: the judgment source for the final pair.
        // Empty means the judgment is not carried across and no existing caller changes.
        TranslationDpoFinalPairJudgmentSource? finalPairJudgmentSource = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(handoffId);
        ArgumentNullException.ThrowIfNull(corpus);
        ArgumentNullException.ThrowIfNull(trainBatch);

        if (corpus.TrainRows.Count == 0)
            throw new InvalidOperationException("Translation DPO handoff requires at least one train row.");

        if (trainBatch.Examples.Any(example => example.HeldOut))
            throw new InvalidOperationException("Translation DPO handoff rejects held-out examples before trainer handoff creation.");

        EnsureTrainBatchMatchesSeedTrainRows(corpus, trainBatch);
        var artifactPairsById = BuildArtifactPairIndex(corpus, validatedTrainingDataArtifactPairs);

        var trainingPairs = corpus.TrainRows
            .Select(row => BuildTrainingRecord(
                row,
                artifactPairsById is null ? null : artifactPairsById[row.SeedId],
                // Pass the judgment source through to the seed row producer unchanged.
                finalPairJudgmentSource))
            .ToArray();
        var heldOutRows = corpus.HeldOutRows
            .Select(BuildHeldOutRecord)
            .ToArray();

        return new TranslationDpoTrainingHandoff(
            HandoffId: handoffId.Trim(),
            DomainTag: TranslationMachine.DomainTag,
            MachineId: TranslationMachine.MachineId,
            SourceBatchId: trainBatch.BatchId,
            ExistingDpoPairContract: ExistingDpoPairContractName,
            ExistingTrainerInputContract: ExistingTrainerInputContractName,
            ProducesTensorDpoBatches: false,
            NextRealTrainerConnectionGap: RealTrainerConnectionGap,
            TrainingPairs: trainingPairs,
            HeldOutEvaluationRows: heldOutRows);
    }

    public static TranslationDpoTrainingHandoff BuildRepositoryOwnedDpoTrainHandoff(
        string handoffId,
        string sourceBatchId,
        IReadOnlyList<ContinuousLearning.DpoPair> repositoryOwnedTrainingPairs,
        IReadOnlyList<TranslationSeedCorpusRow> heldOutRows,
        // Optional last argument: the judgment source for the final pair.
        // Empty means the judgment is not carried across and no existing caller changes.
        TranslationDpoFinalPairJudgmentSource? finalPairJudgmentSource = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(handoffId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceBatchId);
        ArgumentNullException.ThrowIfNull(repositoryOwnedTrainingPairs);
        ArgumentNullException.ThrowIfNull(heldOutRows);

        if (repositoryOwnedTrainingPairs.Count == 0)
            throw new InvalidOperationException(
                "Translation DPO repository-owned handoff requires at least one sealed training pair.");

        if (heldOutRows.Count == 0)
            throw new InvalidOperationException(
                "Translation DPO repository-owned handoff requires an explicit held-out seed source because common DpoPair rows do not carry held-out expected labels.");

        var trainingPairs = repositoryOwnedTrainingPairs
            // Pass the judgment source through to the retained-set row producer.
            .Select(pair => BuildRepositoryOwnedTrainingRecord(
                pair,
                finalPairJudgmentSource))
            .ToArray();
        var heldOutEvaluationRows = heldOutRows
            .Select(BuildHeldOutRecord)
            .ToArray();

        return new TranslationDpoTrainingHandoff(
            HandoffId: handoffId.Trim(),
            DomainTag: TranslationMachine.DomainTag,
            MachineId: TranslationMachine.MachineId,
            SourceBatchId: sourceBatchId.Trim(),
            ExistingDpoPairContract: ExistingDpoPairContractName,
            ExistingTrainerInputContract: ExistingTrainerInputContractName,
            ProducesTensorDpoBatches: false,
            NextRealTrainerConnectionGap: RealTrainerConnectionGap,
            TrainingPairs: trainingPairs,
            HeldOutEvaluationRows: heldOutEvaluationRows);
    }

    private static IReadOnlyDictionary<string, TranslationTrainReadyPair>? BuildArtifactPairIndex(
        TranslationSeedCorpus corpus,
        IReadOnlyList<TranslationTrainReadyPair>? validatedTrainingDataArtifactPairs)
    {
        if (validatedTrainingDataArtifactPairs is null)
            return null;

        var byId = new Dictionary<string, TranslationTrainReadyPair>(StringComparer.Ordinal);
        foreach (var pair in validatedTrainingDataArtifactPairs)
        {
            if (!byId.TryAdd(pair.Id, pair))
                throw new InvalidOperationException(
                    $"Translation DPO handoff received duplicate artifact train pair id '{pair.Id}'.");
        }

        var trainIds = corpus.TrainRows
            .Select(row => row.SeedId)
            .ToHashSet(StringComparer.Ordinal);
        var missingTrainIds = trainIds
            .Where(id => !byId.ContainsKey(id))
            .Order(StringComparer.Ordinal)
            .ToArray();
        var extraArtifactIds = byId.Keys
            .Where(id => !trainIds.Contains(id))
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (missingTrainIds.Length > 0 || extraArtifactIds.Length > 0)
            throw new InvalidOperationException(
                "Translation DPO handoff requires artifact train pair ids to match seed train rows exactly.");

        return byId;
    }

    private static void EnsureTrainBatchMatchesSeedTrainRows(
        TranslationSeedCorpus corpus,
        TranslationLearningBatch trainBatch)
    {
        var trainIds = corpus.TrainRows
            .Select(row => row.SeedId)
            .ToHashSet(StringComparer.Ordinal);
        var heldOutIds = corpus.HeldOutRows
            .Select(row => row.SeedId)
            .ToHashSet(StringComparer.Ordinal);
        var batchSourceIds = trainBatch.SourceIds.ToHashSet(StringComparer.Ordinal);

        var leakedHeldOutIds = batchSourceIds
            .Where(heldOutIds.Contains)
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (leakedHeldOutIds.Length > 0)
            throw new InvalidOperationException(
                $"Translation DPO handoff rejects held-out source ids in the train batch: {string.Join(", ", leakedHeldOutIds)}.");

        var missingTrainIds = trainIds
            .Where(id => !batchSourceIds.Contains(id))
            .Order(StringComparer.Ordinal)
            .ToArray();
        var extraBatchIds = batchSourceIds
            .Where(id => !trainIds.Contains(id))
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (missingTrainIds.Length > 0 || extraBatchIds.Length > 0)
            throw new InvalidOperationException(
                "Translation DPO handoff requires train batch SourceIds to match seed train rows exactly.");
    }

    private static TranslationDpoTrainingHandoffRecord BuildTrainingRecord(
        TranslationSeedCorpusRow row,
        TranslationTrainReadyPair? validatedTrainingDataArtifactPair = null,
        // Judgment source for the final pair; empty means "no judgment".
        TranslationDpoFinalPairJudgmentSource? finalPairJudgmentSource = null)
    {
        var rowAuthor = ValidateLegalHandoffRow(row, TranslationSeedCorpusSplit.Train);

        var dpoPair = TranslationSeedCorpusLoader.ToDpoPair(row);
        var trainReady = validatedTrainingDataArtifactPair ?? TranslationSeedCorpusLoader.ToTrainReadyPair(row);
        var trainerPrompt = BuildTrainerPrompt(trainReady);
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            trainerPrompt,
            trainReady.Chosen,
            trainReady.Rejected,
            rowAuthor,
            rowAuthor,
            nameof(TranslationDpoTrainingHandoffBuilder));

        return new TranslationDpoTrainingHandoffRecord(
            PairId: row.SeedId,
            LearningUnitId: LearningUnitIdFor(row),
            CapabilityId: CapabilityIdFor(row),
            Direction: row.Direction,
            SourceLanguage: row.SourceLanguage,
            TargetLanguage: row.TargetLanguage,
            Prompt: trainReady.Prompt,
            Input: row.InputText,
            ChosenResponse: validatedTrainingDataArtifactPair?.Chosen ?? row.ChosenTranslation,
            RejectedResponse: validatedTrainingDataArtifactPair?.Rejected ?? row.RejectedTranslation,
            RejectionReason: dpoPair.RejectedReason,
            RejectionMarker: dpoPair.WrongMarker,
            PairFamily: trainReady.PairFamily,
            SourceCategory: row.SourceCategory,
            License: row.License,
            TeacherProvenance: row.TeacherProvenance,
            SemanticQualityClaimed: false,
            TrainerPair: admitted.Pair)
        {
            Admission = admitted.Admission,
            // Carry the judgment about this final pair into the already existing carrier field.
            FinalPairJudgment = ResolveFinalPairJudgment(
                finalPairJudgmentSource,
                row.SeedId,
                admitted)
        };
    }

    private static TranslationDpoTrainingHandoffRecord BuildRepositoryOwnedTrainingRecord(
        ContinuousLearning.DpoPair pair,
        // Judgment source for the final pair; empty means "no judgment".
        TranslationDpoFinalPairJudgmentSource? finalPairJudgmentSource = null)
    {
        ArgumentNullException.ThrowIfNull(pair);
        var prompt = ParseRepositoryOwnedTrainingPrompt(pair.Prompt);
        var direction = TranslationSeedCorpusLoader.ToDirectionCode(
            prompt.SourceLanguage,
            prompt.TargetLanguage);
        if (!Enum.TryParse<TranslationDirection>(
                direction,
                ignoreCase: false,
                out var parsedDirection))
        {
            throw new InvalidOperationException(
                $"Repository-owned translation DPO pair has unsupported direction '{direction}'.");
        }

        var pairId = ComputeRepositoryOwnedPairId(pair);
        var passport = BuildRepositoryOwnedPassport(pair);
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            pair.Prompt,
            pair.Chosen,
            pair.Rejected,
            passport.ChosenAuthorship.AuthorKind,
            passport.RejectedAuthorship.AuthorKind,
            nameof(TranslationDpoTrainingHandoffBuilder));

        return new TranslationDpoTrainingHandoffRecord(
            PairId: pairId,
            LearningUnitId: TranslationUnitIds.ExecutorFor(parsedDirection),
            CapabilityId: $"{TranslationMachine.MachineId}:{TranslationRoutingFlow.FlowId}:{direction}",
            Direction: direction,
            SourceLanguage: prompt.SourceLanguage,
            TargetLanguage: prompt.TargetLanguage,
            Prompt: prompt.Instruction,
            Input: prompt.Input,
            ChosenResponse: pair.Chosen,
            RejectedResponse: pair.Rejected,
            RejectionReason: ExtractRepositoryOwnedRejectionReason(pair.Rejected),
            RejectionMarker: ExtractRepositoryOwnedRejectionMarker(pair.Rejected),
            PairFamily: "repository-owned-dpo-training-pair-v1",
            SourceCategory: SelfAuthoredCategory,
            License: InternalLicense,
            TeacherProvenance: ToRepositoryOwnedTranslationProvenance(
                pairId,
                passport.TeacherProvenance),
            SemanticQualityClaimed: false,
            TrainerPair: admitted.Pair)
        {
            Admission = admitted.Admission,
            RepositoryOwnedPassport = passport,
            // Carry the judgment about this final pair into the already existing carrier field.
            FinalPairJudgment = ResolveFinalPairJudgment(
                finalPairJudgmentSource,
                pairId,
                admitted)
        };
    }

    // Asks the source for a judgment about exactly this final pair and decides nothing itself.
    private static TranslationDpoFinalPairJudgment? ResolveFinalPairJudgment(
        TranslationDpoFinalPairJudgmentSource? finalPairJudgmentSource,
        string pairId,
        AdmittedDpoPair admitted)
    {
        // No source - the judgment is not carried across, and the bridge downstream will reject this row.
        if (finalPairJudgmentSource is null)
            return null;

        // Name the pair by its final trainer texts and the already computed admission fingerprint.
        var request = new TranslationDpoFinalPairJudgmentRequest(
            pairId,
            admitted.Pair.Prompt,
            admitted.Pair.Chosen,
            admitted.Pair.Rejected,
            admitted.Admission.ContentFingerprintSha256);

        // Return the source's answer unchanged; a missing answer stays missing.
        return finalPairJudgmentSource(request);
    }

    private static TranslationRepositoryOwnedDpoPairPassport
        BuildRepositoryOwnedPassport(ContinuousLearning.DpoPair pair)
    {
        if (string.IsNullOrWhiteSpace(pair.Domain) ||
            pair.TeacherProvenance is null ||
            pair.GovernanceDecision is null ||
            pair.ChosenAuthorship is null ||
            pair.RejectedAuthorship is null)
        {
            throw new InvalidOperationException(
                "Repository-owned translation DPO pair requires domain, teacher provenance, governance and per-side authorship.");
        }

        var governance = ContinuousLearning.TrainingDataGovernanceAdmission
            .Validate([pair]);
        if (!governance.IsSuccess)
        {
            throw new InvalidOperationException(
                "Repository-owned translation DPO pair governance is not admissible.");
        }

        var rebound = ContinuousLearning.DpoPairTrainingContentAuthority
            .Bind(pair);
        if (!rebound.IsSuccess || rebound.Value is null ||
            !Equals(rebound.Value.TeacherProvenance, pair.TeacherProvenance) ||
            !Equals(rebound.Value.ChosenAuthorship, pair.ChosenAuthorship) ||
            !Equals(rebound.Value.RejectedAuthorship, pair.RejectedAuthorship))
        {
            throw new InvalidOperationException(
                "Repository-owned translation DPO pair passport does not match the stored training content.");
        }

        return new TranslationRepositoryOwnedDpoPairPassport(
            pair.Domain,
            pair.TeacherProvenance,
            pair.GovernanceDecision,
            pair.ChosenAuthorship,
            pair.RejectedAuthorship);
    }

    private static TranslationSeedTeacherProvenance
        ToRepositoryOwnedTranslationProvenance(
            string pairId,
            ContinuousLearning.TrainingTeacherProvenance provenance)
    {
        var provider = provenance.HostingProvider?.ToString() ?? NoTeacherValue;
        var model = string.IsNullOrWhiteSpace(provenance.ModelId)
            ? NoTeacherValue
            : provenance.ModelId;

        // The old TranslationSeedTeacherProvenance remains a readable presentation.
        // No facts are invented: provider/model/API/closed flags come from
        // the shared TeacherProvenance already bound to the saved DPO pair.
        return new TranslationSeedTeacherProvenance(
            SourceType: provenance.SourceKind.ToString(),
            Author: $"repository-owned-open-teacher:{provenance.RequestId}",
            ModelProvider: provider,
            ModelName: model,
            ExternalApiUsed: provenance.AccessMode is not
                ContinuousLearning.TrainingTeacherAccessMode
                    .LocalHostedOpenWeight,
            ClosedProprietaryTeacherUsed: provenance.ClosedProprietaryModel,
            ProvenanceNote:
                $"Training text reopened from sealed repository-owned DPO pair {pairId}; open teacher {model} supplied the preferred side and held-out labels stay from the explicit seed source.");
    }

    private static TranslationDpoHeldOutEvaluationRecord BuildHeldOutRecord(TranslationSeedCorpusRow row)
    {
        ValidateLegalHandoffRow(row, TranslationSeedCorpusSplit.HeldOut);

        var dpoPair = TranslationSeedCorpusLoader.ToDpoPair(row);
        return new TranslationDpoHeldOutEvaluationRecord(
            PairId: row.SeedId,
            LearningUnitId: LearningUnitIdFor(row),
            CapabilityId: CapabilityIdFor(row),
            Direction: row.Direction,
            SourceLanguage: row.SourceLanguage,
            TargetLanguage: row.TargetLanguage,
            Prompt: $"Translate from {row.SourceLanguage} to {row.TargetLanguage}.",
            Input: row.InputText,
            ExpectedResponse: row.ExpectedLabel ?? row.ChosenTranslation,
            RejectedResponse: row.RejectedTranslation,
            RejectionReason: dpoPair.RejectedReason,
            RejectionMarker: dpoPair.WrongMarker,
            SourceCategory: row.SourceCategory,
            License: row.License,
            TeacherProvenance: row.TeacherProvenance,
            SemanticQualityClaimed: false);
    }

    private static string BuildTrainerPrompt(TranslationTrainReadyPair pair)
        => $"{pair.Prompt}\nInput: {pair.ASide}";

    private static RepositoryOwnedTrainingPrompt ParseRepositoryOwnedTrainingPrompt(
        string trainerPrompt)
    {
        if (string.IsNullOrWhiteSpace(trainerPrompt))
            throw new InvalidOperationException(
                "Repository-owned translation DPO pair requires a trainer prompt.");

        var normalized = trainerPrompt.Replace("\r\n", "\n");
        var split = normalized.Split(["\nInput: "], 2, StringSplitOptions.None);
        if (split.Length != 2 ||
            string.IsNullOrWhiteSpace(split[0]) ||
            string.IsNullOrWhiteSpace(split[1]))
        {
            throw new InvalidOperationException(
                "Repository-owned translation DPO pair prompt must be '<instruction>\\nInput: <source text>'.");
        }

        var match = TranslationPromptRegex().Match(split[0].Trim());
        if (!match.Success)
            throw new InvalidOperationException(
                "Repository-owned translation DPO pair prompt must name source and target languages.");

        return new RepositoryOwnedTrainingPrompt(
            split[0].Trim(),
            match.Groups["source"].Value.Trim().ToLowerInvariant(),
            match.Groups["target"].Value.Trim().ToLowerInvariant(),
            split[1].Trim());
    }

    private static string ComputeRepositoryOwnedPairId(
        ContinuousLearning.DpoPair pair)
        => ComputeSha256(string.Join(
            "\n",
            "translation-repository-owned-dpo-pair-v1",
            pair.Domain,
            pair.Prompt,
            pair.Chosen,
            pair.Rejected));

    private static string ExtractRepositoryOwnedRejectionMarker(string rejected)
    {
        var match = WrongDiagnosticRegex().Match(rejected ?? string.Empty);
        return match.Success
            ? match.Groups["marker"].Value.Trim()
            : "repository_owned_dpo_rejected";
    }

    private static string ExtractRepositoryOwnedRejectionReason(string rejected)
    {
        var match = WrongDiagnosticRegex().Match(rejected ?? string.Empty);
        return match.Success
            ? match.Groups["reason"].Value.Trim()
            : "repository-owned DPO rejected response";
    }

    private static string ComputeSha256(string value)
        => Convert
            .ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();

    private static DpoPairSideAuthorKind ValidateLegalHandoffRow(
        TranslationSeedCorpusRow row,
        TranslationSeedCorpusSplit expectedSplit)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.Split != expectedSplit)
            throw new InvalidOperationException(
                $"Translation DPO handoff expected {expectedSplit} row but got {row.Split} for '{row.SeedId}'.");

        Require(row.SeedId, nameof(row.SeedId));
        Require(row.SourceLanguage, nameof(row.SourceLanguage));
        Require(row.TargetLanguage, nameof(row.TargetLanguage));
        Require(row.InputText, nameof(row.InputText));
        Require(row.ChosenTranslation, nameof(row.ChosenTranslation));
        Require(row.RejectedTranslation, nameof(row.RejectedTranslation));

        if (string.IsNullOrWhiteSpace(row.RejectedReason) && string.IsNullOrWhiteSpace(row.WrongMarker))
            throw new InvalidOperationException(
                $"Translation DPO handoff row '{row.SeedId}' requires a rejection reason or wrong marker.");

        if (!string.Equals(row.SourceCategory, SelfAuthoredCategory, StringComparison.Ordinal) ||
            !string.Equals(row.License, InternalLicense, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Translation DPO handoff row '{row.SeedId}' has illegal source category or license.");

        var provenance = row.TeacherProvenance;
        if (provenance is null ||
            string.IsNullOrWhiteSpace(provenance.Author) ||
            !string.Equals(provenance.SourceType, SelfAuthoredCategory, StringComparison.Ordinal) ||
            !string.Equals(provenance.ModelProvider, NoTeacherValue, StringComparison.Ordinal) ||
            !string.Equals(provenance.ModelName, NoTeacherValue, StringComparison.Ordinal) ||
            provenance.ExternalApiUsed ||
            provenance.ClosedProprietaryTeacherUsed)
            throw new InvalidOperationException(
                $"Translation DPO handoff row '{row.SeedId}' must be self-authored with a named author and must not use an external API or closed proprietary teacher.");

        if (row.SemanticQualityClaimed)
            throw new InvalidOperationException(
                $"Translation DPO handoff row '{row.SeedId}' must keep semantic_quality_claimed=false.");

        if (expectedSplit == TranslationSeedCorpusSplit.HeldOut)
            Require(row.ExpectedLabel, nameof(row.ExpectedLabel));

        // User authorship appears only after the complete row passport; an unknown
        // or external source fails above rather than receiving a convenient default.
        return DpoPairSideAuthorKind.User;
    }

    private static string LearningUnitIdFor(TranslationSeedCorpusRow row)
    {
        if (!Enum.TryParse<TranslationDirection>(row.Direction, ignoreCase: false, out var direction))
            throw new InvalidOperationException(
                $"Translation DPO handoff row '{row.SeedId}' has unsupported direction '{row.Direction}'.");

        return TranslationUnitIds.ExecutorFor(direction);
    }

    private static string CapabilityIdFor(TranslationSeedCorpusRow row)
        => $"{TranslationMachine.MachineId}:{TranslationRoutingFlow.FlowId}:{row.Direction}";

    private static void Require(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"Translation DPO handoff requires non-empty {fieldName}.");
    }

    private sealed record RepositoryOwnedTrainingPrompt(
        string Instruction,
        string SourceLanguage,
        string TargetLanguage,
        string Input);

    [GeneratedRegex(
        @"^Translate from (?<source>[A-Za-z]{2,12}) to (?<target>[A-Za-z]{2,12})\.$",
        RegexOptions.CultureInvariant)]
    private static partial Regex TranslationPromptRegex();

    [GeneratedRegex(
        @"\[WRONG:\s*(?<marker>[a-zA-Z0-9_\-]+)\s*-\s*(?<reason>[^\]]+)\]",
        RegexOptions.CultureInvariant)]
    private static partial Regex WrongDiagnosticRegex();
}
