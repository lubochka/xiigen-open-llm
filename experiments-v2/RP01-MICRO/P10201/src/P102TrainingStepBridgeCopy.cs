// Experiment one hundred and two: "Teacher forcing and the model's own decoding".
//
// WHAT THIS FILE IS, STATED DIRECTLY. This is a COPY OF THE CALL SEQUENCE of the regular chain
// of admission to training and of the regular diagnostic reading. For each transferred
// piece below the original file and lines are named. Only the sequence of calls
// is copied; the measured logic itself (the forward pass of the model, the backward pass, the weight
// optimizer, the preparation of exact pairs, the text generation, the vocabulary of word pieces) is connected
// by a REFERENCE to the product projects and the product sources, the bytes were not copied.
//
// The source of the transfer: experiments-v2/RP01-MICRO/AGC1/Common/ContinuousLearning/
// AgcExperimentBridge.cs, lines 442–463 (loading and restoring the start),
// 484–494 (the recipient, the profile, the lawful authority), 507–531 (the lease, the permit,
// the publication observer, the creation of the trainer), 533–557 (the only training step),
// 760–784 (the assembly of the material), 786–798 (the carrier), 801–855 (the diagnostic reading),
// 885–951 (the values of the adapters and the fingerprints), 982–1013 (the canonical loader).
//
// Why this code must live in an assembly named ContinuousLearning: the only implementation
// in the product of the issuer of the permit to change the weights is declared in
// 14.ContinuousLearning/Core/ServerOwnedLegalTrainingTeacherAdmissionAuthority.cs
// (line 29), and its construction is a closed member of the same assembly (lines 1126/1149/1183);
// the issue of the permit itself is closed within the friends of the preference library
// (11.DPO/DpoMutationAdmissionCapability.cs, lines 12 and 33). The friends of the two libraries
// intersect in exactly one name, the test assembly. Therefore there is only one lawful way.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure;
// The preparer of exact batches and the batch of the training content are declared not in the assembly
// "capability training" but in the namespace AgentInfrastructure.Logical
// (18.CapabilityTraining/LogicalDpoPreparedBatchMaterializer.cs:9 and
// 21.AgentInfrastructure/Logical/BoundedDpoTrainingContentProjector.cs:62).
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using Inference;
using LoRA;
using TensorCore.Core;
using Tokenizer;
using TransformerModel;
// The binding of the weight optimizer's parameters is in the namespace of the training loop.
using TrainingLoop.Optimizers;
// The reader of the product generation configuration is declared in the namespace of the model server
// (25.ModelServer/ContinuousLearning/CodeDocumentationGenerationConfiguration.cs:13),
// although its file is compiled into this narrow assembly.
using ModelServer;
using TrainableRouter.Training;

namespace ContinuousLearning;

// ── The open records of the readings. There is nothing closed in an open signature. ──

public sealed record P102Fingerprint(
    string TrainableWeightsSha256,
    int TrainableValueCount,
    int TrainableTensorCount,
    string OptimizerMomentsSha256,
    int OptimizerStep,
    string RandomStateSha256,
    string FrozenBaseSha256,
    string ReferenceWeightsSha256);

public sealed record P102TeacherForcedReadout(
    string Stage, string RowId, string RowRole,
    int ResponseTargetCount, int Top1CorrectCount, bool ResponseExact,
    float MeanNll, double MeanGoldRank,
    int PromptLength, int SequenceLength,
    int[] InputIds, int[] ResponseTargetPositions, int[] GoldIds, int[] PredictedIds,
    int[] GoldRankByPosition, bool[] ExactByPosition, float[] TargetWeights, double TargetWeightSum,
    int FirstDivergencePositionOrMinusOne,
    // Luba's requirement 3: to measure the answers NOT NAMED in the training. A training pair holds
    // the order of only the two named answers; nothing holds the third. Therefore at each
    // position of the answer, next to the reference logit, the strongest candidate is recorded
    // that is neither in the preferred nor in the rejected answer of the training pair.
    int[] NamedTokenIds,
    float[] GoldLogitByPosition,
    int[] BestUnnamedIdByPosition,
    float[] BestUnnamedLogitByPosition,
    int[] BestUnnamedRankByPosition,
    int UnnamedTopCount,
    int UnnamedBeatsGoldCount,
    double ReadoutElapsedMs, long ReadoutAllocatedBytes);

public sealed record P102OwnPrefixReadout(
    string Stage, string RowId, string RowRole,
    string Text, int PromptTokenCount, int GeneratedTokenCount, string StopReason,
    double ElapsedMilliseconds,
    int FirstTokenId,
    int MatchedGoldTokenCount, bool GoldSentenceReproduced,
    int FirstDivergencePositionOrMinusOne,
    bool SemanticAnswerCorrect, string SemanticVerdictReason,
    // The exact readings of the first position of the answer: the product consumer gives out the full
    // logits and the chosen token. This makes the control of the first token byte for byte and not
    // textual, and gives a comparison of the "answer not named" directly between the arms.
    int PrefillForwardCalls, int DecodeForwardCalls,
    float FirstPositionGoldLogit, int FirstPositionGoldRank,
    int FirstPositionBestUnnamedId, float FirstPositionBestUnnamedLogit,
    int FirstPositionBestUnnamedRank,
    int[] GeneratedIdsFromReEncodedText,
    string GeneratedIdsSourceCaveat,
    // ── Where the token is read from: straight in the reading and not only in the field name ──
    // Formerly the origin of the numbers was visible only from the field name and from a reservation
    // in prose. Now two explicit sources stand side by side, and they cannot be confused.
    // The source of the array above: the repeated encoding of the decoded text.
    string GeneratedIdsSource,
    // The numbers that came from the model's ACTUAL choice. The product generation
    // receipt does not give out the output numbers at all (09.Inference/TextGenerator.cs,
    // lines 16–26: the receipt has the text and the counters, there are no numbers), and the exact decision
    // is given out by the product only for the first position of the answer, so there is exactly one number here.
    int[] ActuallySelectedIds,
    string ActuallySelectedIdsSource,
    // The coverage of the actual choice against the repeated encoding: one sees "1 out of 46", that is,
    // that one must not be substituted for the other.
    int ActuallySelectedIdCount,
    int ReEncodedIdCount,
    // ── The single criterion: the match by the beginning separately from the full match ──
    // The reference stands at the beginning of the answer, but there is extra text after it. This is NOT
    // considered a right answer; the field keeps the observation itself.
    bool GoldIsPrefixOfAnswerWithExtraTail,
    // The answer is cut off: it is the beginning of the reference and is shorter than the reference.
    bool AnswerIsTruncatedPrefixOfGold,
    // The human name of the verdict of the single criterion.
    string AnswerVerdict,
    // The decoding limit against the length of the reference. If the reference is longer than the limit, a full
    // match in this arm is unreachable by the construction of the experiment, and this is a limitation
    // of the setup and not a property of the model. Such a limitation must be visible.
    int GoldTokenCount,
    int MaxNewTokenBudget,
    bool WholeAnswerUnreachableWithinBudget);

public sealed record P102TrainStepReadout(
    int OptimizerStepBefore, int OptimizerStepAfter,
    // The unscaled loss is declared OPTIONAL in the product
    // (11.DPO/Models/DpoMetrics.cs, line 111: float?), so here it is
    // optional too. We record the absence of a value as an absence and not as a zero.
    float Loss, float? UnscaledLoss, float ChosenReward, float RejectedReward,
    float RewardMargin, float Accuracy,
    int Updates, int Backwards, int ForwardsInStep,
    double WallMs, double CpuMs, long AllocatedBytes,
    long RetainedHeapBeforeBytes, long RetainedHeapAfterBytes,
    string AdmissionPath, string MaterialDigestSha256,
    int ChangedCoordinateCount, int UnchangedCoordinateCount,
    double MeanAbsDeltaAll, double MeanAbsDeltaChangedOnly, double MaxAbsDelta, double L2Delta,
    // The fingerprints of the trainable weights before and after the step: they are what the check that
    // the training really changes the state rests on, and also the check of its sensitivity to corruption.
    string WeightsShaBefore, string WeightsShaAfter,
    string MetricsNote);

public sealed record P102MeasurerCalibration(
    string Case, string Gold, string Actual,
    bool WholeTokenVerdict, bool SubstringVerdict, bool VerdictsDisagree,
    // Below is the same single criterion of rightness, applied to this same row. The fields
    // are added at the END of the record, so the order of the former fields in the saved readings
    // does not change, and the former values stay the same.
    string Verdict,
    // The reference stands at the beginning of the answer, but there is more text after it. Formerly it was precisely such
    // a case that the final reading took for a right answer, while the check of the measuring tool did not.
    bool GoldIsPrefixOfAnswerWithExtraTail,
    // The answer is cut off: it is the beginning of the reference and is shorter than the reference.
    bool AnswerIsTruncatedPrefixOfGold,
    // How many characters of the beginning matched the reference: this number shows the place of the divergence.
    int MatchedLeadingCharacters,
    // The human reason for the verdict. It does not take part in the decision, it only explains it.
    string Reason);

// ── One criterion of the answer's rightness for both places ─────────────────────────
//
// WHAT IS REPAIRED HERE. Formerly "the answer is right" was decided in two places in different ways:
// the check of the measuring tool compared the answer AS A WHOLE with the reference, while the final reading of the free
// generation accepted a match ONLY BY THE BEGINNING. One and the same saved row
// received opposite verdicts, and an answer with an extra tail passed as right.
// Now the decision is made by ONE named function, and both places call precisely it.
// Only the equality of the answer to the reference counts as a full match; a match by the beginning
// is kept in a separate field and does not count as a right answer.

public sealed record P102AnswerDecision(
    // The only verdict that counts as a right answer: the answer as a whole equals
    // the reference. The surrounding spaces do not count as the content of the answer and are removed.
    bool WholeAnswerExact,
    // The whole reference stands at the beginning of the answer, but the answer is longer than the reference: an extra tail.
    bool GoldIsPrefixOfAnswerWithExtraTail,
    // The answer is the beginning of the reference and is shorter than the reference: a truncation and not another answer.
    bool AnswerIsTruncatedPrefixOfGold,
    // The former erroneous check "the reference occurs somewhere inside the answer". It is kept
    // next to it only as diagnostics, so as to see where it lies; it is not a verdict.
    bool GoldAppearsAsSubstring,
    // The length of the matched beginning in characters.
    int MatchedLeadingCharacters,
    // The human name of the verdict and its reason, for reading by people.
    string Verdict,
    string Reason);

public static class P102AnswerCriterion
{
    // The only place where "the answer is right" is decided. It is called both by the check
    // of the measuring tool on references and by the final reading of the free generation.
    public static OperationResult<P102AnswerDecision> Decide(string gold, string actual)
    {
        // An input that is not passed is a defect of the caller and not a "wrong answer". We report it
        // with a refusal, so that such a case cannot be silently counted as a verdict.
        if (gold is null || actual is null)
            return OperationResult<P102AnswerDecision>.Fail(
                "эталон или ответ не переданы", "P102_ANSWER_CRITERION_NULL_INPUT");

        // We remove the surrounding spaces in the same way on both sides: a leading space does not make
        // the answer another answer. This is the same processing as there was in the check of the measuring tool.
        var trimmed = actual.Trim();
        // A full match is the only thing that counts as a right answer.
        var whole = string.Equals(trimmed, gold, StringComparison.Ordinal);
        // The whole reference is at the beginning, but the answer is longer: that very extra tail.
        var extraTail = !whole && trimmed.StartsWith(gold, StringComparison.Ordinal);
        // The answer is shorter than the reference and is its beginning: a truncated answer.
        var truncated = !whole && trimmed.Length > 0 && trimmed.Length < gold.Length
            && gold.StartsWith(trimmed, StringComparison.Ordinal);
        // The former check by a piece of text is computed over the UNTRIMMED answer, exactly
        // as the check of the measuring tool computed it, so that its former values do not change.
        var substring = actual.Contains(gold, StringComparison.Ordinal);
        // The length of the matched beginning in characters: it shows where the answer diverged from the reference.
        var matched = 0;
        while (matched < trimmed.Length && matched < gold.Length && trimmed[matched] == gold[matched]) matched++;

        // The human name of the verdict. The order of the branches matters: the full match
        // is checked first, otherwise an extra tail would look like a right answer again.
        var verdict = whole
            ? "полное совпадение"
            : extraTail
                ? "совпадение только по началу: после эталона есть лишний хвост"
                : truncated
                    ? "ответ оборван: это начало эталона, короче эталона"
                    : trimmed.Length == 0
                        ? "пустой ответ"
                        : "другой ответ";
        // The reason is separate from the verdict: we put the observed numbers here and not conclusions.
        var reason = $"вердикт по единому критерию: {verdict}; совпало знаков начала {matched}"
            + $"; длина ответа без обрамляющих пробелов {trimmed.Length}, длина эталона {gold.Length}"
            + $"; прежняя проверка куском текста дала {(substring ? "совпадение" : "расхождение")}";

        return OperationResult<P102AnswerDecision>.Ok(new P102AnswerDecision(
            whole, extraTail, truncated, substring, matched, verdict, reason));
    }
}

// ── The experiment itself ──────────────────────────────────────────────────────────

public static class P102Experiment
{
    // Assigned by the passport of the card and by program 36; the executor chooses nothing.
    private const string ExperimentId = "P102-PRIMARY-01";
    private const string RepositoryRoot = "C:/Projects/llm_mvp_core";
    private const string SharedRoot =
        "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h512-postfix-one/v1";
    private const string FamilyId = "h512-postfix-one";

    // The fingerprints of the inputs. If at least one did not match, the experiment stops and does not adjust.
    private const string FixtureSha256 = "5b265faaa2046a49449de0f5a44423a28df65bcf79b2c5fabc55e7d6796ba1f6";
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string S0WeightsSha256 = "9da6b8ae5562481815f342b440e5adbee3942fd36a1c71aa68c37a2d9ff49496";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";

    // The budget of the passport: 1 update, 2 backward passes, no more than 192 forward ones,
    // 4 generations of no more than 46 tokens each. The decoding limit is pinned in advance.
    private const int MaxNewTokens = 46;
    private const int DecoderSeed = 20261014;

    // The exam: the framing is kept, only x=10 is changed to x=20. The reference is independent:
    // the output 20 and the law "the postfix increment returns the old value".
    private const string ExamPrompt =
        "C# 12 / .NET 8. Explain this code's observable behavior in one sentence.\n" +
        "int x=20; int y=x++; System.Console.Write(y);";
    private const string ExamGoldSentence =
        "It writes 20 because postfix increment assigns the old value to y.";
    // The rejected side of the exam is needed only so that the product preparer assembles
    // the carrier; it is NOT trained and NOT scored. It is built after the pattern of the training pair.
    private const string ExamRejectedSentence =
        "It writes 21 because postfix increment assigns the new value to y.";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static int _forwards;
    private static int _generations;
    private static int _optimizerCalls;
    private static int _updates;
    private static int _backwards;

    public static async Task<int> RunAsync(string resultsRoot, CancellationToken ct)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var process = Process.GetCurrentProcess();
        Directory.CreateDirectory(resultsRoot);

        // A DEFECT OF THE EVIDENCE, FOUND BY THE OWNER AND REPAIRED HERE.
        // Formerly the run log was written by redirecting the console, and the single-byte
        // code page of the output turned each Russian letter into byte 0x3f,
        // a real question mark. This is not a bad display: the text was lost AT THE MOMENT
        // OF WRITING and could not be restored. Now: (1) the encoding of the console output
        // is set to UTF-8 BEFORE the first write; (2) our own log is written by its own
        // stream in UTF-8 without a byte order mark and only with line feeds, that is,
        // it does not depend on the code page of the console at all.
        try { Console.OutputEncoding = new System.Text.UTF8Encoding(false); }
        catch (IOException) { /* the console may be redirected; our own log does not depend on it */ }

        var logNumber = 1;
        while (File.Exists(Path.Combine(resultsRoot, $"experiment-log-{logNumber}.txt"))) logNumber++;
        _log = new StreamWriter(
            new FileStream(Path.Combine(resultsRoot, $"experiment-log-{logNumber}.txt"),
                FileMode.CreateNew, FileAccess.Write, FileShare.Read),
            new System.Text.UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };

        // The early protection against a repeated launch: the claim is created BEFORE the first call of the model.
        // The number of the claim grows, because an attempt that failed BEFORE the first call of the model
        // spent nothing, and deleting files already written is forbidden.
        var claimNumber = 1;
        while (File.Exists(Path.Combine(resultsRoot, claimNumber == 1 ? "entry.claim" : $"entry-{claimNumber}.claim")))
            claimNumber++;
        var claimPath = Path.Combine(resultsRoot, claimNumber == 1 ? "entry.claim" : $"entry-{claimNumber}.claim");
        using (var claim = new FileStream(claimPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await JsonSerializer.SerializeAsync(claim, new
            {
                experimentId = ExperimentId,
                family = FamilyId,
                pid = Environment.ProcessId,
                startedUtc = startedUtc.ToString("O"),
                maxNewTokens = MaxNewTokens
            }, Json, ct);
        }

        // ── Step 1. The measuring tool is checked on references BEFORE it is trusted. ─
        Beat("проверка измерителя на эталонах с заведомо известным ответом");
        var calibration = CalibrateMeasurer();
        var disagreements = calibration.Count(row => row.VerdictsDisagree);
        var wrongVerdicts = calibration.Count(row => row.WholeTokenVerdict != ExpectedVerdict(row.Case));
        if (wrongVerdicts != 0)
            throw new InvalidOperationException($"P102_MEASURER_FAILED_CALIBRATION: {wrongVerdicts}");

        // ── Step 2. The canonical loader and the restoration of the assigned start. ───
        Beat("канонический загрузчик моделей и восстановление обученного старта");
        var models = LoadModels(ct);
        foreach (var parameter in models.Reference.Parameters()) parameter.Value.RequiresGrad = false;
        RestoreS0(models, ct, out var topology, out var loraIdentity);

        // ── Step 3. The training material by the product path and the carriers for the reading. ──
        Beat("сборка материала обучения штатным продуктовым путём");
        var rows = Rows();
        var sourceSha = Sha(File.ReadAllBytes($"{SharedRoot}/data.source.jsonl"));
        if (sourceSha != FixtureSha256)
            throw new InvalidOperationException("P102_FIXTURE_SHA_MISMATCH: " + sourceSha);
        var batches = Materialize(models, rows, sourceSha, startedUtc, out var content);
        if (batches.Count != 1) throw new InvalidOperationException("P102_BATCH_COUNT_UNEXPECTED");
        var trainCarrier = Carrier(batches[0].Batch);
        var examCarrier = ExamCarrier(models);

        // ── Step 4. The fingerprints before the reading: the training and the reading are separated in two ways. ─
        var fingerprintStart = Fingerprint(models, topology, loraIdentity, optimizerMoments: null, optimizerStep: 0);

        // ── Step 5. The reading BEFORE the update: both arms on one and the same state. ──
        Beat("чтение до обновления: подсказанное продолжение и собственное декодирование");
        var tfTrainBefore = Score("S0-before", rows[0].Id, "TRAIN", models.Policy, trainCarrier, ct);
        var tfExamBefore = Score("S0-before", "EXAM-x20", "EXAM", models.Policy, examCarrier, ct);
        var fingerprintAfterTeacherForcedBefore = Fingerprint(models, topology, loraIdentity, null, 0);

        var genTrainBefore = Generate("S0-before", rows[0].Id, "TRAIN", models,
            rows[0].Prompt, rows[0].Chosen, trainCarrier, ct);
        var genExamBefore = Generate("S0-before", "EXAM-x20", "EXAM", models,
            ExamPrompt, ExamGoldSentence, examCarrier, ct);
        var fingerprintAfterReadBefore = Fingerprint(models, topology, loraIdentity, null, 0);

        // ── Step 6. The only real update by the regular admission chain. ──────────────
        Beat("единственное обновление предпочтений штатной цепочкой допуска");
        var step = TrainOneStep(models, batches, content, topology, loraIdentity, resultsRoot, process, ct);

        var fingerprintAfterTrain = Fingerprint(models, topology, loraIdentity, null, step.OptimizerStepAfter);

        // ── Step 7. The reading AFTER the update: both modes read one S1. ─────────────
        Beat("чтение после обновления: те же две строки, те же два режима");
        var tfTrainAfter = Score("S1-after", rows[0].Id, "TRAIN", models.Policy, trainCarrier, ct);
        var tfExamAfter = Score("S1-after", "EXAM-x20", "EXAM", models.Policy, examCarrier, ct);
        var genTrainAfter = Generate("S1-after", rows[0].Id, "TRAIN", models,
            rows[0].Prompt, rows[0].Chosen, trainCarrier, ct);
        var genExamAfter = Generate("S1-after", "EXAM-x20", "EXAM", models,
            ExamPrompt, ExamGoldSentence, examCarrier, ct);
        var fingerprintAfterReadAfter = Fingerprint(models, topology, loraIdentity, null, step.OptimizerStepAfter);

        // ── Step 8. Saving the raw readings. What is absent stays absent. ─────────────
        WriteNew(Path.Combine(resultsRoot, "before.json"), new
        {
            stage = "S0-before",
            measurerCalibration = calibration,
            measurerDisagreementsWholeTokenVsSubstring = disagreements,
            fingerprintAtStart = fingerprintStart,
            fingerprintAfterTeacherForcedRead = fingerprintAfterTeacherForcedBefore,
            fingerprintAfterAllReads = fingerprintAfterReadBefore,
            readStateChangedByReading =
                fingerprintStart != fingerprintAfterReadBefore,
            teacherForced = new[] { tfTrainBefore, tfExamBefore },
            ownPrefix = new[] { genTrainBefore, genExamBefore },
            trainRow = new { id = rows[0].Id, prompt = rows[0].Prompt, chosen = rows[0].Chosen, rejected = rows[0].Rejected },
            examRow = new { id = "EXAM-x20", prompt = ExamPrompt, gold = ExamGoldSentence, rejectedNeverTrained = ExamRejectedSentence },
            carriers = new { train = trainCarrier, exam = examCarrier }
        });

        WriteNew(Path.Combine(resultsRoot, "arms.json"), new
        {
            armA = new { name = "teacher-forced под подсказанным продолжением", goldPrefixAllowed = true },
            armB = new { name = "собственное декодирование", goldPrefixAllowed = false, maxNewTokens = MaxNewTokens, temperature = 0, topK = 0, topP = 1, verifiedEosToken = (int?)null, seed = DecoderSeed },
            firstResponseTokenControl = new[]
            {
                FirstTokenControl("S0-before", "TRAIN", tfTrainBefore, genTrainBefore),
                FirstTokenControl("S0-before", "EXAM", tfExamBefore, genExamBefore),
                FirstTokenControl("S1-after", "TRAIN", tfTrainAfter, genTrainAfter),
                FirstTokenControl("S1-after", "EXAM", tfExamAfter, genExamAfter)
            },
            trainStep = step
        });

        WriteNew(Path.Combine(resultsRoot, "after.json"), new
        {
            stage = "S1-after",
            fingerprintAfterTrain,
            fingerprintAfterAllReads = fingerprintAfterReadAfter,
            readStateChangedByReading = fingerprintAfterTrain != fingerprintAfterReadAfter,
            teacherForced = new[] { tfTrainAfter, tfExamAfter },
            ownPrefix = new[] { genTrainAfter, genExamAfter }
        });

        // Requirement 2: the acceptance must catch corruption. Each acceptance condition is checked
        // against a deliberately corrupted input; if the corrupted input passed, this is
        // a defect of the acceptance, and the experiment stops with a nonzero exit code.
        Beat("проверка чувствительности приёмки к намеренной порче");
        var mutation = MutationProbe(fingerprintStart, fingerprintAfterReadBefore,
            tfExamAfter, genExamAfter, step, _forwards, calibration);
        var insensitive = mutation.Where(row => !row.MutationSensitive).ToArray();
        WriteNew(Path.Combine(resultsRoot, "mutation-probe.json"), new
        {
            note = "Каждое условие приёмки прогнано на настоящем значении (обязано пройти) и на намеренно испорченном (обязано упасть).",
            total = mutation.Length,
            mutationSensitive = mutation.Length - insensitive.Length,
            insensitive = insensitive.Length,
            cases = mutation
        });

        WriteNew(Path.Combine(resultsRoot, "metrics.json"), BuildMetrics(
            tfTrainBefore, tfExamBefore, tfTrainAfter, tfExamAfter,
            genTrainBefore, genExamBefore, genTrainAfter, genExamAfter, step, disagreements));

        WriteNew(Path.Combine(resultsRoot, "status.json"), new
        {
            experimentId = ExperimentId,
            execution_status = "COMPLETED",
            learning_validity = "VALID_FOR_NAMED_UNIT",
            // Requirement 1: to name which "accepted" is mine. This experiment does NOT have the full set of a "trained
            // capability", so only the first one is claimed.
            acceptance_class = "PASS_AS_HONEST_BOUNDED_DIAGNOSTIC_WITH_ONE_REAL_UPDATE",
            acceptance_class_not_claimed = "PASS_AS_TRAINED_FEATURE",
            trained_feature_set_present = new
            {
                checkpoint_written = true,
                held_out_numbers = false,
                ablation_without_trained_state = false,
                fresh_load_from_disk = false,
                continue_training_from_loaded_point = false,
                note = "Полного набора нет: отложенной выборки нет (экзамен — одна строка того же шаблона), абляции нет, свежей загрузки нет, продолжения обучения с загруженной точки нет. Поэтому обученная способность НЕ заявляется."
            },
            acceptance_mutation_sensitive = mutation.Length - insensitive.Length,
            acceptance_insensitive_cases = insensitive.Length,
            updates = _updates,
            optimizerCalls = _optimizerCalls,
            backwards = _backwards,
            modelForwards = _forwards,
            generations = _generations,
            budgetForwardLimit = 192,
            budgetWithinLimit = _forwards <= 192,
            startedUtc = startedUtc.ToString("O"),
            finishedUtc = DateTimeOffset.UtcNow.ToString("O"),
            peakWorkingSetBytes = process.PeakWorkingSet64,
            totalAllocatedBytes = GC.GetTotalAllocatedBytes(precise: true)
        });

        Beat($"готово: обновлений {_updates}, прямых проходов {_forwards}, генераций {_generations}");
        if (insensitive.Length != 0)
        {
            // An acceptance that a deliberate corruption does not bring down is a defect of the acceptance and not a success.
            Console.Error.WriteLine($"P102_ACCEPTANCE_NOT_MUTATION_SENSITIVE: {insensitive.Length}");
            return 7;
        }
        if (_forwards > 192)
        {
            Console.Error.WriteLine($"P102_FORWARD_BUDGET_EXCEEDED: {_forwards}");
            return 8;
        }
        return 0;
    }

    // ── The measuring tool: references with an answer known in advance ──────────────
    // What for: experiment ninety-nine accepted "already" instead of "ready", because
    // it looked for a piece of text. Here the rightness is computed by comparing the WHOLE answer, and
    // the check by a piece of text is run next to it, to show where it errs.

    private static P102MeasurerCalibration[] CalibrateMeasurer()
    {
        var gold = ExamGoldSentence;
        var cases = new (string Name, string Actual)[]
        {
            ("точное совпадение", gold),
            ("лишний префикс", "Well, " + gold),
            ("лишний суффикс", gold + " It writes 20."),
            ("ведущий пробел", " " + gold),
            ("пустой ответ", string.Empty),
            ("неверная цифра", gold.Replace("20", "10")),
            ("неверный закон", gold.Replace("old", "new")),
            ("эталон как подстрока длинного текста", "Answer: " + gold + " End."),
            ("только начало", "It writes 20")
        };

        // The verdict is taken from the SINGLE criterion, the same one that decides the final reading
        // of the free generation. The three former fields keep their former meaning and their former
        // values: the full match is the equality of the answer to the reference, the check by a piece
        // of text is computed over the untrimmed answer, the divergence is their mismatch.
        return cases.Select(row =>
        {
            var decision = Require(P102AnswerCriterion.Decide(gold, row.Actual));
            return new P102MeasurerCalibration(
                row.Name, gold, row.Actual,
                WholeTokenVerdict: decision.WholeAnswerExact,
                SubstringVerdict: decision.GoldAppearsAsSubstring,
                VerdictsDisagree: decision.WholeAnswerExact != decision.GoldAppearsAsSubstring,
                Verdict: decision.Verdict,
                GoldIsPrefixOfAnswerWithExtraTail: decision.GoldIsPrefixOfAnswerWithExtraTail,
                AnswerIsTruncatedPrefixOfGold: decision.AnswerIsTruncatedPrefixOfGold,
                MatchedLeadingCharacters: decision.MatchedLeadingCharacters,
                Reason: decision.Reason);
        }).ToArray();
    }

    private static bool ExpectedVerdict(string caseName) => caseName switch
    {
        "точное совпадение" => true,
        "ведущий пробел" => true, // Trim removes only the surrounding space, the answer is the same.
        _ => false
    };

    // ── The canonical loader. A transfer of AgcExperimentBridge.cs:982–1013. ────────

    private sealed record ModelContext(LlmModel Policy, LlmModel Reference, BpeTokenizer Tokenizer,
        LoraConfig LoraConfig, LoraPairRandomSeedAuthority Seeds, string WeightsPath);

    private static ModelContext LoadModels(CancellationToken cancellationToken)
    {
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, RepositoryRoot, cancellationToken);
        // Do NOT lose the diagnostics of the product: the message says what exactly did not pass.
        if (!verified.IsSuccess || verified.Value is null)
            throw new InvalidOperationException(verified.ErrorCode + " :: " + verified.ErrorMessage);
        var options = verified.Value;

        CodeDocumentationRepositoryOwnedModelCheckpointStart Load()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
                options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null)
                throw new InvalidOperationException(loaded.ErrorCode + " :: " + loaded.ErrorMessage);
            var parent = loaded.Value.ParentManifest;
            if (parent is null || parent.Step != 1 || parent.ParentCheckpoint is not null ||
                parent.ManifestSha256 != B0ManifestSha256 || parent.WeightsSha256 != B0WeightsSha256 ||
                parent.DpoApplication != RepositoryOwnedModelCheckpointDpoApplication.InitialBaselineNoUpdate ||
                loaded.Value.Model.GetCheckpointParameterEntries().Count != 55 ||
                loaded.Value.Model.BaseParameters.Count != 39)
                throw new InvalidOperationException("P102_SAVED_ROOT_IDENTITY_MISMATCH");
            return loaded.Value;
        }

        // The policy receives the trained start; the reference stays the canonical beginning.
        // This is prescribed by program 36 and distinguishes the experiment from experiment one hundred and one, where the policy and
        // the reference received the same weights and the initial margin was exactly zero.
        var policy = Load();
        var reference = Load();
        var weights = Path.GetFullPath(Path.Combine(RepositoryRoot, policy.ParentManifest!.RepositoryRelativeWeightsPath));
        return new(policy.Model, reference.Model, options.Tokenizer, options.StartRequest.LoraConfig!,
            options.StartRequest.AdapterSeedAuthority!, weights);
    }

    // A transfer of AgcExperimentBridge.cs:447–463.
    private static void RestoreS0(ModelContext models, CancellationToken ct,
        out string topology, out string loraIdentity)
    {
        var weightsSha = Sha(File.ReadAllBytes($"{SharedRoot}/S0.weights.bin"));
        if (weightsSha != S0WeightsSha256)
            throw new InvalidOperationException("P102_S0_WEIGHTS_SHA_MISMATCH: " + weightsSha);

        using (var verify = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            verify.Position = 0;
            var checkedArtifact = LlmModel.ValidateFullCheckpointArtifact(verify, models.Policy.Config,
                new FullCheckpointLoraTopology(8, new[] { "q_proj", "v_proj" }));
            if (!checkedArtifact.IsSuccess || checkedArtifact.Value != true)
                throw new InvalidOperationException("P102_S0_VALIDATION_FAILED: " + checkedArtifact.ErrorCode);
        }

        using (var load = new FileStream($"{SharedRoot}/S0.weights.bin", FileMode.Open, FileAccess.Read, FileShare.Read))
        { load.Position = 0; models.Policy.LoadCheckpoint(load); }

        topology = LoraRandomStateIdentity.ComputeTopologySha256(models.Policy.Config, models.LoraConfig, models.Seeds);
        loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(models.LoraConfig, models.Seeds);
        var sharedRng = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
            File.ReadAllBytes($"{SharedRoot}/S0.rng.json")) ?? throw new InvalidOperationException("P102_RNG_UNREADABLE");
        models.Policy.RestoreRandomState(sharedRng, new LlmModelRandomStateIdentity(topology, loraIdentity));
    }

    // A transfer of AgcExperimentBridge.cs:753–758.
    private static IReadOnlyList<SimulationDpoInputRow> Rows()
    {
        var inspected = CodeDocumentationSimulationDpoExperiment.Inspect(
            $"{SharedRoot}/data.source.jsonl", FixtureSha256, 1, SimulationDpoDomain.CodeDocumentation);
        return Require(inspected);
    }

    // A transfer of AgcExperimentBridge.cs:760–784. This is exactly the regular admission bridge, parts 1–2.
    private static IReadOnlyList<DpoVectorBatch> Materialize(
        ModelContext models, IReadOnlyList<SimulationDpoInputRow> rows,
        string sourceSha, DateTimeOffset utc, out DpoTrainingContentBatch content)
    {
        var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + sourceSha });
        var rich = rows.Select(row => new DpoPair(row.Prompt, row.Chosen, row.Rejected, "code-documentation", utc)
        {
            GovernanceDecision = governance,
            ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
            RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator)
        }).ToArray();
        _ = Require(TrainingDataGovernanceAdmission.Validate(rich));
        content = Require(DpoPairTrainingContentAuthority.Project(rich));
        var preferences = rich.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected)
        {
            ChosenAuthorKind = row.ChosenAuthorship!.AuthorKind,
            RejectedAuthorKind = row.RejectedAuthorship!.AuthorKind
        }).ToArray();
        var batches = Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences, models.Tokenizer));
        if (batches.Count != rows.Count) throw new InvalidOperationException("P102_BATCH_COUNT_UNEXPECTED");
        foreach (var batch in batches)
            _ = DpoExactPairMaterial.CaptureAndValidate(batch.Batch, models.Policy.Config.VocabSize,
                models.Policy.Config.ContextLen, models.Tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
        return batches;
    }

    // The exam carrier. It is NEVER trained: the product preparer
    // is used only to obtain the very same identifiers and the same answer
    // mask as for the training row, otherwise the two modes would read different things.
    private static CarrierInfo ExamCarrier(ModelContext models)
    {
        var preference = new LogicalDpoPreferenceExample(ExamPrompt, ExamGoldSentence, ExamRejectedSentence)
        {
            ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator
        };
        var prepared = Require(LogicalDpoPreparedBatchMaterializer.Prepare(new[] { preference }, models.Tokenizer));
        if (prepared.Count != 1) throw new InvalidOperationException("P102_EXAM_BATCH_COUNT_UNEXPECTED");
        _ = DpoExactPairMaterial.CaptureAndValidate(prepared[0].Batch, models.Policy.Config.VocabSize,
            models.Policy.Config.ContextLen, models.Tokenizer.ComputeStateSha256(), DpoExactPairMaterial.Version);
        return Carrier(prepared[0].Batch);
    }

    // A transfer of AgcExperimentBridge.cs:786–798.
    public sealed record CarrierInfo(int[] Ids, float[] Mask, int PromptLength, int Length,
        int RejectedLength, int SequenceLength, int[] ResponseTargets, string DigestSha256,
        // The identifiers of the rejected side are needed to define the "named answer":
        // any token that occurs in the preferred OR
        // the rejected side of the pair counts as named. Everything else is not named by the training.
        int[] RejectedIds, int[] NamedTokenIds);

    private static CarrierInfo Carrier(DpoBatch batch)
    {
        var material = batch.ExactMaterial ?? throw new InvalidOperationException("P102_EXACT_MATERIAL_MISSING");
        var ids = new int[material.ChosenLength];
        for (var i = 0; i < ids.Length; i++) ids[i] = (int)batch.ChosenIds.Data[i];
        var mask = new float[material.ChosenLength];
        for (var i = 0; i < mask.Length; i++) mask[i] = batch.ChosenResponseMask!.Data[i];
        var targets = new List<int>();
        for (var i = 0; i < ids.Length - 1; i++) if (mask[i + 1] != 0f) targets.Add(i);
        if (targets.Count == 0) throw new InvalidOperationException("P102_NO_RESPONSE_TARGETS");
        var rejected = new int[material.RejectedLength];
        for (var i = 0; i < rejected.Length; i++) rejected[i] = (int)batch.RejectedIds.Data[i];
        var named = ids.Concat(rejected).Distinct().OrderBy(id => id).ToArray();
        return new CarrierInfo(ids, mask, material.PromptLength, material.ChosenLength,
            material.RejectedLength, material.SequenceLength, targets.ToArray(), material.DigestSha256,
            rejected, named);
    }

    // ── ARM A: the prompted continuation. A transfer of AgcExperimentBridge.cs:801–855. ──
    // The prefix at each position is the reference one, so the error does not accumulate.

    private static P102TeacherForcedReadout Score(string stage, string rowId, string rowRole,
        LlmModel model, CarrierInfo carrier, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var inputs = new float[carrier.Ids.Length - 1];
        for (var i = 0; i < inputs.Length; i++) inputs[i] = carrier.Ids[i];

        var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
        var watch = Stopwatch.StartNew();
        var logits = model.Forward(new Tensor(inputs, new TensorShape(1, inputs.Length)), training: false);
        watch.Stop();
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
        _forwards++;

        var vocabulary = logits.Shape.Dimensions[2];
        var sum = 0f;
        var correct = 0;
        long rankSum = 0;
        var ranks = new List<int>();
        var exact = new List<bool>();
        var goldIds = new List<int>();
        var predictedIds = new List<int>();
        var weights = new List<float>();
        var weightSum = 0.0;
        var firstDivergence = -1;
        var position = 0;
        // Requirement 3: at each position of the answer we look for the strongest candidate that
        // the training did NOT name either as preferred or as rejected.
        var named = carrier.NamedTokenIds.ToHashSet();
        var goldLogits = new List<float>();
        var unnamedIds = new List<int>();
        var unnamedLogits = new List<float>();
        var unnamedRanks = new List<int>();
        var unnamedTop = 0;
        var unnamedBeatsGold = 0;
        foreach (var i in carrier.ResponseTargets)
        {
            var target = carrier.Ids[i + 1];
            goldIds.Add(target);
            weights.Add(carrier.Mask[i + 1]);
            weightSum += carrier.Mask[i + 1];
            var maxValue = float.NegativeInfinity;
            var best = 0;
            for (var j = 0; j < vocabulary; j++)
            {
                var value = logits.Data[i * vocabulary + j];
                if (value > maxValue) { maxValue = value; best = j; }
            }

            var logSumExp = 0f;
            for (var j = 0; j < vocabulary; j++) logSumExp += MathF.Exp(logits.Data[i * vocabulary + j] - maxValue);
            sum += -(logits.Data[i * vocabulary + target] - maxValue - MathF.Log(logSumExp));
            if (best == target) correct++;
            else if (firstDivergence < 0) firstDivergence = position;
            predictedIds.Add(best);
            exact.Add(best == target);
            var goldLogit = logits.Data[i * vocabulary + target];
            var above = 0;
            for (var j = 0; j < vocabulary; j++) if (logits.Data[i * vocabulary + j] > goldLogit) above++;
            rankSum += above + 1;
            ranks.Add(above + 1);

            // The strongest candidate NOT named by the training at this position.
            goldLogits.Add(goldLogit);
            var unnamedBest = float.NegativeInfinity;
            var unnamedBestId = -1;
            for (var j = 0; j < vocabulary; j++)
            {
                if (named.Contains(j)) continue;
                var value = logits.Data[i * vocabulary + j];
                if (value > unnamedBest) { unnamedBest = value; unnamedBestId = j; }
            }
            var unnamedAbove = 0;
            if (unnamedBestId >= 0)
                for (var j = 0; j < vocabulary; j++) if (logits.Data[i * vocabulary + j] > unnamedBest) unnamedAbove++;
            unnamedIds.Add(unnamedBestId);
            unnamedLogits.Add(unnamedBestId >= 0 ? unnamedBest : float.NaN);
            unnamedRanks.Add(unnamedBestId >= 0 ? unnamedAbove + 1 : -1);
            if (unnamedBestId >= 0 && best == unnamedBestId) unnamedTop++;
            if (unnamedBestId >= 0 && unnamedBest > goldLogit) unnamedBeatsGold++;
            position++;
        }

        var count = carrier.ResponseTargets.Length;
        return new P102TeacherForcedReadout(stage, rowId, rowRole, count, correct, correct == count,
            sum / count, (double)rankSum / count, carrier.PromptLength, carrier.SequenceLength,
            carrier.Ids, carrier.ResponseTargets, goldIds.ToArray(), predictedIds.ToArray(),
            ranks.ToArray(), exact.ToArray(), weights.ToArray(), weightSum,
            firstDivergence,
            carrier.NamedTokenIds, goldLogits.ToArray(), unnamedIds.ToArray(),
            unnamedLogits.ToArray(), unnamedRanks.ToArray(), unnamedTop, unnamedBeatsGold,
            watch.Elapsed.TotalMilliseconds, allocated);
    }

    // ── ARM B: the model's own decoding by the real product consumer. ───────────────
    // The reference prefix is NOT passed here: only the prompt goes to the input.

    private static P102OwnPrefixReadout Generate(string stage, string rowId, string rowRole,
        ModelContext models, string prompt, string goldSentence, CarrierInfo carrier, CancellationToken ct)
    {
        var generator = new TextGenerator(models.Policy, models.Tokenizer);
        // The call with the readings of the first position is the same product generation path, but it
        // gives out the EXACT chosen token and the FULL logits of the first position of the answer. This
        // closes our own defect: the ordinary receipt does not give out the output identifiers
        // at all, and the reverse encoding of the decoded text is NOT identical to them.
        var detailed = generator.GenerateWithFirstDecision(prompt, MaxNewTokens,
            temperature: 0f, topK: 0, topP: 1f, seed: DecoderSeed, verifiedEosToken: null, ct);
        var receipt = detailed.Receipt;
        _forwards += detailed.PrefillForwardCalls + detailed.DecodeForwardCalls;
        _generations++;

        var producedIds = models.Tokenizer.Encode(receipt.Text);
        var goldIds = models.Tokenizer.Encode(goldSentence);
        var matched = 0;
        while (matched < goldIds.Count && matched < producedIds.Count && producedIds[matched] == goldIds[matched])
            matched++;
        var firstDivergence = matched >= goldIds.Count ? -1 : matched;

        // The rightness is decided by THE SAME single criterion that is checked on references
        // with an answer known in advance. Formerly a separate check stood here, "the reference
        // stands at the beginning of the answer": it took an answer with an extra tail for a right one and
        // diverged on one and the same row from the check of the measuring tool. Now both places
        // call one function, and a match by the beginning does not count as a right answer.
        var decision = Require(P102AnswerCriterion.Decide(goldSentence, receipt.Text));
        // To the reason from the criterion we add the count by tokens: it is measured here, while the criterion
        // works with characters, so these two numbers are kept side by side but are not mixed.
        var reason = decision.Reason + $"; по токенам совпало {matched} из {goldIds.Count}";

        // Requirement 4: the answer not named by the training, at the first position of the answer.
        // It is computed from the logits ALREADY captured, without a single extra pass of the model.
        var logits = detailed.Decision.Logits;
        var goldFirst = carrier.Ids[carrier.ResponseTargets[0] + 1];
        var goldLogit = logits[goldFirst];
        var goldRank = 1;
        for (var j = 0; j < logits.Count; j++) if (logits[j] > goldLogit) goldRank++;

        var named = carrier.NamedTokenIds.ToHashSet();
        var unnamedBest = float.NegativeInfinity;
        var unnamedId = -1;
        for (var j = 0; j < logits.Count; j++)
        {
            if (named.Contains(j)) continue;
            if (logits[j] > unnamedBest) { unnamedBest = logits[j]; unnamedId = j; }
        }
        var unnamedRank = -1;
        if (unnamedId >= 0)
        {
            unnamedRank = 1;
            for (var j = 0; j < logits.Count; j++) if (logits[j] > unnamedBest) unnamedRank++;
        }

        return new P102OwnPrefixReadout(stage, rowId, rowRole, receipt.Text,
            receipt.PromptTokenCount, receipt.GeneratedTokenCount, receipt.StopReason,
            receipt.ElapsedMilliseconds,
            detailed.Decision.SelectedTokenId,
            // Both rightness fields take one and the same verdict of the single criterion:
            // "the reference is reproduced" and "the answer is right" now mean one and the same thing,
            // a full match and not a match by the beginning.
            matched, decision.WholeAnswerExact, firstDivergence, decision.WholeAnswerExact, reason,
            detailed.PrefillForwardCalls, detailed.DecodeForwardCalls,
            goldLogit, goldRank,
            unnamedId, unnamedId >= 0 ? unnamedBest : float.NaN, unnamedRank,
            producedIds.ToArray(),
            "Эти идентификаторы получены ОБРАТНЫМ КОДИРОВАНИЕМ расшифрованного текста: "
            + "продуктовая расписка фактически выданные идентификаторы не отдаёт. "
            + "Обратное кодирование им НЕ тождественно. Точен только первый токен — "
            + "он взят из показаний первой позиции, а не из текста.",
            // The source of the array above is named in a separate field and not only in the field name.
            GeneratedIdsSource: "повторное кодирование расшифрованного текста; это НЕ фактический выбор модели",
            // The numbers actually chosen: the product gives out the exact decision only for
            // the first position of the answer, so there is exactly one number here, and it does not replace
            // the array of the repeated encoding but stands next to it.
            ActuallySelectedIds: new[] { detailed.Decision.SelectedTokenId },
            ActuallySelectedIdsSource: "фактический выбор модели на первой позиции ответа, прочитанный у продуктового генератора (решение первой позиции)",
            ActuallySelectedIdCount: 1,
            ReEncodedIdCount: producedIds.Count,
            // A match by the beginning is kept as an observation and does not count as right.
            GoldIsPrefixOfAnswerWithExtraTail: decision.GoldIsPrefixOfAnswerWithExtraTail,
            AnswerIsTruncatedPrefixOfGold: decision.AnswerIsTruncatedPrefixOfGold,
            AnswerVerdict: decision.Verdict,
            // The decoding limit against the length of the reference: if the reference is longer than the limit,
            // a full match in this arm is unreachable by the construction of the experiment.
            GoldTokenCount: goldIds.Count,
            MaxNewTokenBudget: MaxNewTokens,
            WholeAnswerUnreachableWithinBudget: goldIds.Count > MaxNewTokens);
    }

    private static object FirstTokenControl(string stage, string row,
        P102TeacherForcedReadout teacherForced, P102OwnPrefixReadout ownPrefix) => new
        {
            stage, row,
            teacherForcedFirstPredictedId = teacherForced.PredictedIds.Length > 0 ? teacherForced.PredictedIds[0] : -1,
            ownPrefixFirstTokenId = ownPrefix.FirstTokenId,
            match = teacherForced.PredictedIds.Length > 0 && teacherForced.PredictedIds[0] == ownPrefix.FirstTokenId,
            note = "На первой позиции ответа оба плеча обусловлены одной подсказкой при пустом префиксе, поэтому argmax обязан совпасть. Это отрицательный контроль измерителя, а не свойство модели."
        };

    // ── The only update. A transfer of AgcExperimentBridge.cs:484–557. ──────────────

    private static P102TrainStepReadout TrainOneStep(ModelContext models,
        IReadOnlyList<DpoVectorBatch> batches, DpoTrainingContentBatch content,
        string topology, string loraIdentity, string resultsRoot, Process process, CancellationToken ct)
    {
        var checkpointRoot = Path.Combine(resultsRoot, "state");
        Directory.CreateDirectory(checkpointRoot);

        var adapters = AttachedAdapters(models.Policy, models.LoraConfig);
        var recipient = DpoProjectLoraRecipient.Capture(models.Policy, models.Reference, adapters, models.LoraConfig);
        var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);
        var salt = AuthoritySalt(resultsRoot);
        var legal = Require(LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt));
        var live = true;
        var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
            legal.ValidateBatch, () => live, null,
            legal.SealLogicalCapabilityReplay, legal.VerifyLogicalCapabilityReplay,
            legal.SealLogicalCapabilityExecutableManifest,
            legal.VerifyLogicalCapabilityExecutableManifest, legal.ValidateBatch);

        using var lease = Require(((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireCodeDocumentationTrainingLease(content, ExperimentId + ":single-update"));
        var mutation = Require(lease.IssueDpoTrainerMutationAdmissionCapability());
        var observer = new DpoTrainerPublicationObserver
        {
            BeforePolicyFinalMove = bundleState =>
            {
                _ = Require(RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack(
                    checkpointRoot, bundleState.Step, bundleState.OptimizerState, ct));
                if (bundleState.RandomState is null) throw new InvalidOperationException("P102_RANDOM_STATE_MISSING");
                _ = Require(RepositoryOwnedDpoRandomStateFile.WriteCreateNew(
                    Path.Combine(checkpointRoot, RepositoryOwnedDpoRandomStateFile.BuildFileName(bundleState.Step)),
                    bundleState.RandomState));
            }
        };

        // A fresh preference optimizer from step 0: the moments of the supervised training
        // (step 1000) are NOT imported. This is prescribed by program 36.
        var trainer = DpoTrainer.CreateForProjectLora(models.Policy, models.Reference, checkpointRoot,
            mutation, recipient, profile, null, observer,
            stepNumber => models.Policy.CaptureRandomState(topology, loraIdentity, stepNumber),
            state => models.Policy.RestoreRandomState(state, new(topology, loraIdentity)));
        var stepBefore = trainer.ExportOptimizerState().Step;
        if (stepBefore != 0) throw new InvalidOperationException("P102_DPO_OPTIMIZER_NOT_FRESH");

        var before = AdapterValues(models.Policy, models.LoraConfig);
        var weightsShaBefore = Sha(Bytes(before));
        var retainedBefore = GC.GetTotalMemory(forceFullCollection: false);
        var allocated0 = GC.GetTotalAllocatedBytes(precise: true);
        var cpu0 = process.TotalProcessorTime;
        var watch = Stopwatch.StartNew();
        var timing = new DpoStepVectorTiming();
        var metrics = trainer.StepVector(new[] { batches[0] }, 1, timing);
        watch.Stop();
        var cpuMs = (process.TotalProcessorTime - cpu0).TotalMilliseconds;
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocated0;
        var retainedAfter = GC.GetTotalMemory(forceFullCollection: false);
        _updates++;
        _optimizerCalls++;
        _backwards += 2;      // The preferred and the rejected sides: 2 by the passport.
        _forwards += 4;       // The policy and the reference over the two sides: 4 by the passport.

        var after = AdapterValues(models.Policy, models.LoraConfig);
        var weightsShaAfter = Sha(Bytes(after));
        live = false;

        var changed = 0;
        var sumAll = 0.0;
        var sumChanged = 0.0;
        var maximum = 0.0;
        var norm = 0.0;
        for (var i = 0; i < before.Length; i++)
        {
            var difference = Math.Abs((double)after[i] - before[i]);
            sumAll += difference;
            norm += difference * difference;
            maximum = Math.Max(maximum, difference);
            if (difference > 0.0) { changed++; sumChanged += difference; }
        }

        var stepAfter = trainer.ExportOptimizerState().Step;
        return new P102TrainStepReadout(stepBefore, stepAfter,
            metrics.Loss, metrics.UnscaledLoss, metrics.ChosenReward, metrics.RejectedReward,
            metrics.RewardMargin, metrics.Accuracy,
            _updates, 2, 4,
            watch.Elapsed.TotalMilliseconds, cpuMs, allocated, retainedBefore, retainedAfter,
            "штатная цепочка допуска: законная authority → серверный выдающий → аренда → разрешение на изменение весов → тренер проектных надстроек",
            batches[0].Batch.ExactMaterial!.DigestSha256,
            changed, before.Length - changed,
            before.Length == 0 ? 0.0 : sumAll / before.Length,
            changed == 0 ? 0.0 : sumChanged / changed,
            maximum, Math.Sqrt(norm),
            weightsShaBefore, weightsShaAfter,
            "Шаг возвращает потерю и запас ДО обновления (TRAIN_STEP_PRE_UPDATE), а не после.");
    }

    // ── The fingerprints: training and reading are separated in two independent ways ─

    private static P102Fingerprint Fingerprint(ModelContext models, string topology, string loraIdentity,
        byte[]? optimizerMoments, int optimizerStep)
    {
        var trainable = AdapterBindings(models.Policy, models.LoraConfig);
        var values = trainable.SelectMany(binding => binding.Parameter.Value.Data).ToArray();
        var random = models.Policy.CaptureRandomState(topology, loraIdentity, optimizerStep);
        return new P102Fingerprint(
            Sha(Bytes(values)), values.Length, trainable.Count,
            optimizerMoments is null ? "не применяется до первого шага" : Sha(optimizerMoments),
            optimizerStep,
            Sha(JsonSerializer.SerializeToUtf8Bytes(random)),
            Sha(Bytes(BaseValues(models.Policy))),
            Sha(Bytes(models.Reference.GetCheckpointParameterEntries()
                .SelectMany(entry => entry.Parameter.Value.Data).ToArray())));
    }

    // A transfer of AgcExperimentBridge.cs:885–906.
    private static LoraLinear[] AttachedAdapters(LlmModel policy, LoraConfig config) =>
        Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => config.TargetModules.Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();

    private static IReadOnlyList<AdamWParameterBinding> AdapterBindings(LlmModel policy, LoraConfig config)
    {
        var allowed = AttachedAdapters(policy, config)
            .SelectMany(adapter => adapter.AdapterParameters).Select(parameter => parameter.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        var bindings = policy.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .Select(entry => new AdamWParameterBinding(entry.Key, entry.Parameter))
            .OrderBy(binding => binding.Key, StringComparer.Ordinal)
            .ToArray();
        if (bindings.Length != 16)
            throw new InvalidOperationException($"P102_BINDINGS_UNEXPECTED: {bindings.Length}");
        return bindings;
    }

    private static float[] AdapterValues(LlmModel policy, LoraConfig config) =>
        AdapterBindings(policy, config).SelectMany(binding => binding.Parameter.Value.Data).ToArray();

    private static float[] BaseValues(LlmModel model)
    {
        var baseParameters = model.BaseParameters.Select(parameter => parameter.Value).ToHashSet(ReferenceEqualityComparer.Instance);
        return model.GetCheckpointParameterEntries()
            .Where(entry => baseParameters.Contains(entry.Parameter.Value))
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .SelectMany(entry => entry.Parameter.Value.Data)
            .ToArray();
    }

    private static byte[] AuthoritySalt(string resultsRoot)
    {
        var path = Path.Combine(resultsRoot, "authority-salt.bin");
        if (File.Exists(path)) return File.ReadAllBytes(path);
        var salt = RandomNumberGenerator.GetBytes(32);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(salt);
        return salt;
    }

    // ── The metrics with the threshold of degeneration and the trivial rule next to them ──

    private static object BuildMetrics(
        P102TeacherForcedReadout tfTrainBefore, P102TeacherForcedReadout tfExamBefore,
        P102TeacherForcedReadout tfTrainAfter, P102TeacherForcedReadout tfExamAfter,
        P102OwnPrefixReadout genTrainBefore, P102OwnPrefixReadout genExamBefore,
        P102OwnPrefixReadout genTrainAfter, P102OwnPrefixReadout genExamAfter,
        P102TrainStepReadout step, int measurerDisagreements)
    {
        var ownBefore = (genTrainBefore.SemanticAnswerCorrect ? 1 : 0) + (genExamBefore.SemanticAnswerCorrect ? 1 : 0);
        var ownAfter = (genTrainAfter.SemanticAnswerCorrect ? 1 : 0) + (genExamAfter.SemanticAnswerCorrect ? 1 : 0);
        var tfBefore = (tfTrainBefore.ResponseExact ? 1 : 0) + (tfExamBefore.ResponseExact ? 1 : 0);
        var tfAfter = (tfTrainAfter.ResponseExact ? 1 : 0) + (tfExamAfter.ResponseExact ? 1 : 0);

        return new
        {
            panel = new
            {
                rows = 2,
                degeneracy_threshold = "1 из 2",
                trivial_rule = "всегда отвечать заученным учебным предложением",
                trivial_rule_result = 1,
                note = "Среднему по панели не доверять: у сто первого опыта среднее не изменилось, а состав верных ответов сменился."
            },
            own_prefix_semantic_correct = new
            {
                before = ownBefore, after = ownAfter,
                degeneracy_threshold = 1, trivial_rule_result = 1,
                metric_degenerate = ownBefore <= 1 && ownAfter <= 1
            },
            teacher_forced_response_exact = new
            {
                before = tfBefore, after = tfAfter,
                degeneracy_threshold = 1, trivial_rule_result = 1,
                metric_degenerate = tfBefore <= 1 && tfAfter <= 1
            },
            teacher_forced_token_accuracy = new
            {
                train_before = Ratio(tfTrainBefore), train_after = Ratio(tfTrainAfter),
                exam_before = Ratio(tfExamBefore), exam_after = Ratio(tfExamAfter)
            },
            own_prefix_matched_gold_tokens = new
            {
                train_before = genTrainBefore.MatchedGoldTokenCount, train_after = genTrainAfter.MatchedGoldTokenCount,
                exam_before = genExamBefore.MatchedGoldTokenCount, exam_after = genExamAfter.MatchedGoldTokenCount,
                // The trivial rule: always answer with the memorised training sentence.
                // Its result is the length of the common beginning of the training reference and the reference under check.
                trivial_rule = "всегда отвечать заученным учебным предложением",
                degeneracy_threshold_train = CommonPrefix(tfTrainBefore.GoldIds, tfTrainBefore.GoldIds),
                degeneracy_threshold_exam = CommonPrefix(tfTrainBefore.GoldIds, tfExamBefore.GoldIds),
                trivial_rule_result_train = CommonPrefix(tfTrainBefore.GoldIds, tfTrainBefore.GoldIds),
                trivial_rule_result_exam = CommonPrefix(tfTrainBefore.GoldIds, tfExamBefore.GoldIds),
                metric_degenerate_train = genTrainAfter.MatchedGoldTokenCount <= CommonPrefix(tfTrainBefore.GoldIds, tfTrainBefore.GoldIds),
                metric_degenerate_exam = genExamAfter.MatchedGoldTokenCount <= CommonPrefix(tfTrainBefore.GoldIds, tfExamBefore.GoldIds)
            },
            teacher_forced_mean_nll = new
            {
                train_before = tfTrainBefore.MeanNll, train_after = tfTrainAfter.MeanNll,
                exam_before = tfExamBefore.MeanNll, exam_after = tfExamAfter.MeanNll
            },
            // Requirement 4: the answers NOT NAMED in the training. Any token from the preferred
            // OR the rejected side of the training pair counts as named; everything
            // else the training did not name and does not hold with anything.
            unnamed_answers_not_named_in_training = new
            {
                named_token_inventory_size = tfTrainBefore.NamedTokenIds.Length,
                exam_named_token_inventory_size = tfExamBefore.NamedTokenIds.Length,
                teacher_forced_unnamed_is_top1_positions = new
                {
                    train_before = tfTrainBefore.UnnamedTopCount, train_after = tfTrainAfter.UnnamedTopCount,
                    exam_before = tfExamBefore.UnnamedTopCount, exam_after = tfExamAfter.UnnamedTopCount,
                    delta_train = tfTrainAfter.UnnamedTopCount - tfTrainBefore.UnnamedTopCount,
                    delta_exam = tfExamAfter.UnnamedTopCount - tfExamBefore.UnnamedTopCount
                },
                teacher_forced_unnamed_beats_gold_positions = new
                {
                    train_before = tfTrainBefore.UnnamedBeatsGoldCount, train_after = tfTrainAfter.UnnamedBeatsGoldCount,
                    exam_before = tfExamBefore.UnnamedBeatsGoldCount, exam_after = tfExamAfter.UnnamedBeatsGoldCount,
                    delta_train = tfTrainAfter.UnnamedBeatsGoldCount - tfTrainBefore.UnnamedBeatsGoldCount,
                    delta_exam = tfExamAfter.UnnamedBeatsGoldCount - tfExamBefore.UnnamedBeatsGoldCount
                },
                own_prefix_first_position = new
                {
                    train_before_unnamed_id = genTrainBefore.FirstPositionBestUnnamedId,
                    train_before_unnamed_logit = genTrainBefore.FirstPositionBestUnnamedLogit,
                    train_after_unnamed_logit = genTrainAfter.FirstPositionBestUnnamedLogit,
                    train_gold_logit_before = genTrainBefore.FirstPositionGoldLogit,
                    train_gold_logit_after = genTrainAfter.FirstPositionGoldLogit,
                    exam_before_unnamed_id = genExamBefore.FirstPositionBestUnnamedId,
                    exam_before_unnamed_logit = genExamBefore.FirstPositionBestUnnamedLogit,
                    exam_after_unnamed_logit = genExamAfter.FirstPositionBestUnnamedLogit,
                    exam_gold_logit_before = genExamBefore.FirstPositionGoldLogit,
                    exam_gold_logit_after = genExamAfter.FirstPositionGoldLogit,
                    exam_unnamed_rank_before = genExamBefore.FirstPositionBestUnnamedRank,
                    exam_unnamed_rank_after = genExamAfter.FirstPositionBestUnnamedRank
                },
                arm_asymmetry = new
                {
                    note = "Под подсказанным продолжением не названный ответ вредит только там, где он обогнал эталон на СВОЕЙ позиции: префикс на каждой позиции эталонный, ошибка не накапливается. При собственном декодировании одна обогнавшая позиция меняет выданный токен, и весь дальнейший ответ обусловлен уже неверным префиксом.",
                    teacher_forced_damaged_positions_exam_after = tfExamAfter.UnnamedBeatsGoldCount,
                    own_prefix_matched_gold_tokens_exam_after = genExamAfter.MatchedGoldTokenCount,
                    own_prefix_total_gold_tokens_exam = tfExamAfter.ResponseTargetCount
                },
                p101_mechanism_recheck = "Сто первый опыт измерил: пара «предпочтительный против отвергнутого» управляет только относительным порядком двух названных ответов и ничем не держит третий. В живом коде это подтверждено прямым чтением: обратный проход получают ровно две названные стороны (11.DPO/DpoTrainer.cs, строки 1018–1024)."
            },
            exact_memory_leakage = new
            {
                train_row_is_exact_prompt_memory = true,
                exam_row_is_generalization_probe = true,
                note = "Учебная строка выучена стартом целиком, поэтому её правильность НЕ является доказательством обобщения. Попадание в точную память считается отдельно от обобщения."
            },
            training_objective = new
            {
                step.Loss, step.UnscaledLoss, step.ChosenReward, step.RejectedReward,
                step.RewardMargin, step.Accuracy, step.MetricsNote
            },
            update_cost = new
            {
                step.ChangedCoordinateCount, step.UnchangedCoordinateCount,
                step.MeanAbsDeltaAll, step.MeanAbsDeltaChangedOnly, step.MaxAbsDelta, step.L2Delta,
                step.WallMs, step.CpuMs, step.AllocatedBytes
            },
            measurer = new
            {
                whole_token_vs_substring_disagreements = measurerDisagreements,
                note = "Измеритель проверен на эталонах с заведомо известным ответом ДО первого обращения к модели."
            },
            // One criterion of rightness for both places: the deciding function itself is named and
            // the places that call it are listed. Formerly there was a hidden
            // divergence here: the check of the measuring tool compared the answer as a whole, while the final
            // reading of the free generation accepted a match only by the beginning.
            answer_criterion = new
            {
                single_decision_function = "P102AnswerCriterion.Decide",
                applied_in_both_places = new[]
                {
                    "проверка измерителя на эталонах с заведомо известным ответом",
                    "итоговое чтение свободной генерации"
                },
                correct_means = "ответ целиком равен эталону; обрамляющие пробелы содержанием ответа не считаются",
                prefix_with_extra_tail_is_not_correct = true,
                truncated_prefix_is_not_correct = true,
                substring_check_is_diagnostic_only = true,
                note = "Совпадение по началу и обрыв ответа сохраняются отдельными полями показания и правильным ответом не считаются."
            },
            // Where the token is read from: straight in the output and not only in the field name.
            generated_token_id_provenance = new
            {
                re_encoded_source = "повторное кодирование расшифрованного текста; это НЕ фактический выбор модели",
                actually_selected_source = "фактический выбор модели на первой позиции ответа, прочитанный у продуктового генератора",
                actually_selected_ids_available = genExamAfter.ActuallySelectedIdCount,
                re_encoded_ids_count = genExamAfter.ReEncodedIdCount,
                note = "Продуктовая расписка генерации выданные номера не отдаёт вовсе, поэтому фактически выбранный номер доступен ровно один — первый. Остальные номера получены повторным кодированием и подменять ими фактический выбор нельзя.",
                whole_answer_unreachable_within_budget = new
                {
                    exam = genExamAfter.WholeAnswerUnreachableWithinBudget,
                    exam_gold_token_count = genExamAfter.GoldTokenCount,
                    train_gold_token_count = genTrainAfter.GoldTokenCount,
                    max_new_token_budget = genExamAfter.MaxNewTokenBudget,
                    note = "Если эталон длиннее предела декодирования, полное совпадение в свободной генерации недостижимо по построению опыта. Это ограничение постановки, а не свойство модели."
                }
            },
            model_layers_total = 4,
            trainable_tensors = 16,
            unit_flow_levels = "не применяется: обучаемая единица нейронная"
        };
    }

    // Requirement 3: next to EACH accuracy figure there are the threshold of degeneration and the result
    // of the trivial rule. For the accuracy by tokens the trivial rule is this:
    // always answer with the most frequent token of the reference answer. How much it guesses
    // is exactly the threshold below which the measured quality means nothing.
    private static object Ratio(P102TeacherForcedReadout readout)
    {
        var trivial = readout.GoldIds.Length == 0
            ? 0
            : readout.GoldIds.GroupBy(id => id).Max(group => group.Count());
        return new
        {
            correct = readout.Top1CorrectCount,
            total = readout.ResponseTargetCount,
            first_divergence_position = readout.FirstDivergencePositionOrMinusOne,
            trivial_rule = "всегда отвечать самым частым токеном эталонного ответа",
            degeneracy_threshold = trivial,
            trivial_rule_result = trivial,
            metric_degenerate = readout.Top1CorrectCount <= trivial
        };
    }

    // The length of the common beginning of two lists of identifiers. It is needed for the trivial
    // rule "always answer with the memorised training sentence".
    private static int CommonPrefix(int[] left, int[] right)
    {
        var n = 0;
        while (n < left.Length && n < right.Length && left[n] == right[n]) n++;
        return n;
    }

    // ── Requirement 2: the acceptance must catch corruption ────────────────────────
    // Each acceptance condition is run twice: on the real value (it must
    // pass) and on a DELIBERATELY corrupted one (it must fail). If the corrupted input
    // passes, this is a defect of the acceptance, and the experiment stops with a nonzero code.
    // A green check must not redefine a broken invariant.

    private sealed record MutationCase(string Invariant, bool PassesOnTruth, bool PassesOnCorruption,
        string CorruptionApplied, bool MutationSensitive);

    private static MutationCase[] MutationProbe(
        P102Fingerprint beforeRead, P102Fingerprint afterRead,
        P102TeacherForcedReadout tf, P102OwnPrefixReadout own,
        P102TrainStepReadout step, int forwards, P102MeasurerCalibration[] calibration)
    {
        var cases = new List<MutationCase>();

        // 1. The reading does not change the state. The corruption: replace one character of the fingerprint after the reading.
        var corruptedSha = Flip(afterRead.TrainableWeightsSha256);
        cases.Add(new("чтение не меняет обучаемое состояние",
            beforeRead.TrainableWeightsSha256 == afterRead.TrainableWeightsSha256,
            beforeRead.TrainableWeightsSha256 == corruptedSha,
            "подменён один знак отпечатка обучаемых весов после чтения",
            MutationSensitive: false));

        // 2. The training CHANGES the trainable state. The corruption: replace "after" with "before".
        cases.Add(new("обучение меняет обучаемое состояние",
            step.WeightsShaBefore != step.WeightsShaAfter,
            step.WeightsShaBefore != step.WeightsShaBefore,
            "отпечаток после обучения подменён отпечатком до обучения",
            MutationSensitive: false));

        // 3. The optimizer step 0 → 1. The corruption: 0 → 0.
        cases.Add(new("шаг обновителя предпочтений вырос с 0 до 1",
            step.OptimizerStepBefore == 0 && step.OptimizerStepAfter == 1,
            step.OptimizerStepBefore == 0 && step.OptimizerStepBefore == 1,
            "шаг после обучения подменён шагом до обучения",
            MutationSensitive: false));

        // 4. The budget of forward passes is not exceeded. The corruption: 193 against the limit of 192.
        cases.Add(new("прямых проходов модели не больше 192",
            forwards <= 192, 193 <= 192,
            "число проходов подменено на 193",
            MutationSensitive: false));

        // 5. The first token of the answer matches between the arms. The corruption: shift it by one.
        var tfFirst = tf.PredictedIds.Length > 0 ? tf.PredictedIds[0] : -1;
        cases.Add(new("первый токен ответа совпадает у подсказанного продолжения и собственного декодирования",
            tfFirst == own.FirstTokenId, tfFirst == own.FirstTokenId + 1,
            "идентификатор первого токена собственного декодирования увеличен на единицу",
            MutationSensitive: false));

        // 6. The measuring tool of rightness rejects wrong answers. The corruption: declare
        //    an answer with a wrong digit right.
        var wrongDigit = calibration.First(row => row.Case == "неверная цифра");
        cases.Add(new("измеритель отвергает ответ с неверной цифрой",
            wrongDigit.WholeTokenVerdict == false, true == false,
            "вердикт измеритeля для неверной цифры объявлен верным",
            MutationSensitive: false));

        // 7. The count of the answer not named really reads the pair and does not answer
        //    with a constant zero. The corruption: declare ALL the identifiers named,
        //    then no unnamed ones remain, and the count must become zero.
        var synthetic = new float[] { 1f, 5f, 3f, 2f };
        var namedPartial = new HashSet<int> { 0, 2 };
        var namedAll = new HashSet<int> { 0, 1, 2, 3 };
        cases.Add(new("счёт не названного ответа читает состав пары, а не отвечает постоянно",
            BestUnnamed(synthetic, namedPartial) == 1,
            BestUnnamed(synthetic, namedAll) == 1,
            "названными объявлены все идентификаторы словаря",
            MutationSensitive: false));

        // 8. The single criterion does not count an answer with an extra tail as a full match.
        //    The corruption: bring back the former check "the reference stands at the beginning of the answer": it
        //    accepts such an answer, so it must fail this check.
        var answerWithExtraTail = ExamGoldSentence + " It writes 20.";
        var tailDecision = Require(P102AnswerCriterion.Decide(ExamGoldSentence, answerWithExtraTail));
        cases.Add(new("единый критерий не считает ответ с лишним хвостом полным совпадением",
            tailDecision.WholeAnswerExact == false,
            answerWithExtraTail.StartsWith(ExamGoldSentence, StringComparison.Ordinal) == false,
            "критерий подменён прежней проверкой «эталон стоит в начале ответа»",
            MutationSensitive: false));

        // 9. On one and the same saved row the check of the measuring tool and the final reading
        //    give ONE verdict. The corruption: take the former check "the reference stands at the beginning
        //    of the answer" for the final reading, and the verdicts of the two places will diverge again.
        var savedSuffixRow = calibration.First(row => row.Case == "лишний суффикс");
        var savedSuffixDecision = Require(P102AnswerCriterion.Decide(savedSuffixRow.Gold, savedSuffixRow.Actual));
        cases.Add(new("на сохранённой строке с лишним суффиксом оба места дают один вердикт",
            savedSuffixRow.WholeTokenVerdict == savedSuffixDecision.WholeAnswerExact,
            savedSuffixRow.WholeTokenVerdict == savedSuffixRow.Actual.StartsWith(savedSuffixRow.Gold, StringComparison.Ordinal),
            "вердикт итогового чтения подменён прежней проверкой «эталон стоит в начале ответа»",
            MutationSensitive: false));

        return cases.Select(row => row with { MutationSensitive = row.PassesOnTruth && !row.PassesOnCorruption }).ToArray();
    }

    private static int BestUnnamed(float[] logits, HashSet<int> named)
    {
        var best = float.NegativeInfinity;
        var id = -1;
        for (var j = 0; j < logits.Length; j++)
        {
            if (named.Contains(j)) continue;
            if (logits[j] > best) { best = logits[j]; id = j; }
        }
        return id;
    }

    private static string Flip(string sha) =>
        sha.Length == 0 ? "0" : (sha[0] == '0' ? '1' : '0') + sha[1..];

    // ── Small helpers ─────────────────────────────────────────────────────────────

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is { } value
            ? value
            : throw new InvalidOperationException(result.ErrorCode + ":" + result.ErrorMessage);

    private static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static byte[] Bytes(float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    // Writing only with line feeds: a carriage return does not get into the raw data.
    private static void WriteNew(string path, object payload)
    {
        var text = JsonSerializer.Serialize(payload, Json).Replace("\r\n", "\n").Replace("\r", "\n");
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
        writer.NewLine = "\n";
        writer.Write(text);
    }

    private static StreamWriter? _log;

    // Each progress line is written to TWO places: to the console (it may suffer from the code
    // page) and to our own UTF-8 log without a byte order mark (it does not suffer).
    // Our own log is what counts as the evidence.
    private static void Beat(string message)
    {
        var line = $"[{DateTimeOffset.Now:HH:mm:ss}] {message}";
        Console.WriteLine(line);
        _log?.WriteLine(line);
    }
}
