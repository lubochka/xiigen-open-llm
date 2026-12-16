// The bridge of experiment 64: how much the check of the frozen base costs when the training
// really goes on. It lives inside the experimental copy of ContinuousLearning and
// uses its own issuing types.
//
// There is one difference from experiment 04: the start is taken trained, the package
// of the common trained state assigned by the analysis, instead of a clean base point. The only factor
// stays the former one: how the bits of the frozen base are compared inside the check
// of permissibility of the preference trainer.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using ModelServer;
using TensorCore.Core;
using TrainableRouter.Training;
using TransformerModel;

namespace ContinuousLearning;

/// <summary>The immutable request of one arm of experiment 60.</summary>
public sealed record Opt01Request(
    string Arm,
    string RepositoryRoot,
    string Host,
    string ArmOutputDirectory,
    string LessonsPath,
    string LessonsSha256,
    string QualifiedStartPath,
    string QualifiedStartSha256,
    string SaltPath);

public static class Opt01Bridge
{
    private const string ExperimentId = "OPT01";

    // The setting and the published base point are the same pins as in experiment 04.
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";

    // The budget of the measured window is assigned by the card before the run: ten updates
    // per run, ten runs, five for each setting.
    private const int MeasuredUpdates = 10;

    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static void Run(Opt01Request request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Arm is not ("A" or "B")) throw new ArgumentException("OPT01_ARM_INVALID");
        if (Directory.Exists(request.ArmOutputDirectory))
            throw new InvalidOperationException("OPT01_ARM_OUTPUT_EXISTS");
        Directory.CreateDirectory(request.ArmOutputDirectory);

        var progress = Path.Combine(request.ArmOutputDirectory, "progress.log");
        void Beat(string message) => File.AppendAllText(progress,
            DateTimeOffset.UtcNow.ToString("HH:mm:ss") + " " + message + Environment.NewLine);

        var utcStart = DateTimeOffset.UtcNow;
        var wholeStart = Stopwatch.GetTimestamp();
        Beat("arm " + request.Arm + " start");

        // Step 1. The lessons are read by the same native parsing as in experiment 04.
        var rows = Require(CodeDocumentationSimulationDpoExperiment.Inspect(
            request.LessonsPath, request.LessonsSha256, 2, SimulationDpoDomain.CodeDocumentation));

        // Step 2. The setting and the vocabulary are by the same pins.
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, request.RepositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null)
            throw new InvalidOperationException("OPT01_CONFIG_UNVERIFIED: " + verified.ErrorCode);
        var options = verified.Value;
        var tokenizer = options.Tokenizer;
        var lora = options.StartRequest.LoraConfig
            ?? throw new InvalidOperationException("OPT01_LORA_CONFIG_MISSING");
        var seeds = options.StartRequest.AdapterSeedAuthority
            ?? throw new InvalidOperationException("OPT01_SEED_AUTHORITY_MISSING");

        // Step 3. The model is built by the base point, then the trained start is laid on top.
        // This way both the model being trained and the reference receive one and the same trained state.
        var startBytes = new FileInfo(request.QualifiedStartPath).Length;
        if (HashFile(request.QualifiedStartPath) != request.QualifiedStartSha256)
            throw new InvalidOperationException("OPT01_QUALIFIED_START_CHANGED");

        LlmModel LoadQualified()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
                options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null)
                throw new InvalidOperationException("OPT01_START_FAILED: " + loaded.ErrorCode);
            var parent = loaded.Value.ParentManifest;
            if (parent is null || parent.WeightsSha256 != B0WeightsSha256 ||
                parent.ManifestSha256 != B0ManifestSha256)
                throw new InvalidOperationException("OPT01_BASE_IDENTITY_MISMATCH");
            var model = loaded.Value.Model;
            using var stream = File.OpenRead(request.QualifiedStartPath);
            var valid = LlmModel.ValidateFullCheckpointArtifact(stream, model.Config,
                new FullCheckpointLoraTopology(lora.Rank, lora.TargetModules), stream.Length, cancellationToken);
            if (!valid.IsSuccess || valid.Value != true)
                throw new InvalidOperationException("OPT01_QUALIFIED_START_INVALID: " + valid.ErrorCode);
            stream.Position = 0;
            model.LoadCheckpoint(stream);
            return model;
        }

        Beat("loading qualified start into policy and reference");
        var policy = LoadQualified();
        var reference = LoadQualified();
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        var startHash = Combined(Snapshot(policy));
        if (startHash != Combined(Snapshot(reference)))
            throw new InvalidOperationException("OPT01_START_DIVERGED");

        // Step 4. Preparing the pairs by the real issuing types.
        var stamp = DateTimeOffset.UtcNow;
        var governance = new TrainingDataGovernanceDecision(true, false,
            new[] { "sha256:" + request.LessonsSha256 });
        var rich = rows.Select(row => new DpoPair(row.Prompt, row.Chosen, row.Rejected,
            "code-documentation", stamp)
        {
            GovernanceDecision = governance,
            ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator),
            RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator)
        }).ToArray();
        _ = Require(TrainingDataGovernanceAdmission.Validate(rich));
        var content = Require(DpoPairTrainingContentAuthority.Project(rich));
        var preferences = rich.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected)
        {
            ChosenAuthorKind = row.ChosenAuthorship!.AuthorKind,
            RejectedAuthorKind = row.RejectedAuthorship!.AuthorKind
        }).ToArray();
        var batches = Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer));

        // Step 5. The "before" panel: it confirms that the trained start really knows the lessons.
        var forwards = 0;
        IReadOnlyList<int> Encode(string text) => tokenizer.Encode(text);
        var beforePanel = Panel(policy, rows, Encode, ref forwards);
        Beat("start panel read");

        // Step 6. The recipient, the profile, the permit and the lease are as in experiment 04.
        var adapters = Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => lora.TargetModules
                .Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
        var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);

        var salt = File.ReadAllBytes(request.SaltPath);
        if (salt.Length != 32) throw new InvalidOperationException("OPT01_AUTHORITY_SALT_INVALID");
        var legal = Require(LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt));
        var live = true;
        var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
            legal.ValidateBatch, () => live, null,
            legal.SealLogicalCapabilityReplay, legal.VerifyLogicalCapabilityReplay,
            legal.SealLogicalCapabilityExecutableManifest,
            legal.VerifyLogicalCapabilityExecutableManifest, legal.ValidateBatch);

        var losses = new List<object>();
        object afterPanelValue;
        object costValue;
        string afterHash;
        int finalStep;

        using var lease = Require(((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireCodeDocumentationTrainingLease(content, ExperimentId + ":" + request.Arm));
        try
        {
            var mutation = Require(lease.IssueDpoTrainerMutationAdmissionCapability());
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(policy.Config, lora, seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, seeds);
            var checkpointRoot = Path.Combine(request.ArmOutputDirectory, "checkpoints");
            Directory.CreateDirectory(checkpointRoot);

            var published = new List<object>();
            var observer = new DpoTrainerPublicationObserver
            {
                ArtifactOwnershipProven = proof =>
                    published.Add(new { proof.Step, proof.Kind, proof.Sha256, proof.Length }),
                PublicationFailed = () => published.Add(new { effect = "RECONCILE_BEFORE_RETRY" })
            };
            var trainer = DpoTrainer.CreateForProjectLora(policy, reference, checkpointRoot,
                mutation, recipient, profile, null, observer,
                step => policy.CaptureRandomState(topology, loraIdentity, step),
                state => policy.RestoreRandomState(state, new(topology, loraIdentity)));

            // Step 7. The measured window. The check of the frozen base is performed at each
            // step inside the trainer: it is precisely its cost that this experiment measures.
            using var process = Process.GetCurrentProcess();
            var cpu0 = process.TotalProcessorTime;
            var gc0 = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
            var alloc0 = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.StartNew();

            for (var index = 0; index < MeasuredUpdates; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var step = index + 1;
                var slot = index % batches.Count;
                var metrics = trainer.StepVector(new[] { batches[slot] }, step);
                losses.Add(new
                {
                    step,
                    pairId = rows[slot].Id,
                    metrics.Loss,
                    metrics.RewardMargin,
                    metrics.ChosenReward,
                    metrics.RejectedReward,
                    metrics.Accuracy
                });
                if (step % 5 == 0) Beat($"update {step}/{MeasuredUpdates} loss={metrics.Loss:F6}");
            }

            watch.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - alloc0;
            process.Refresh();
            costValue = new
            {
                allocated_bytes = allocated,
                elapsed_ms = watch.Elapsed.TotalMilliseconds,
                process_cpu_ms = (process.TotalProcessorTime - cpu0).TotalMilliseconds,
                gc_collections = new[]
                {
                    GC.CollectionCount(0) - gc0[0], GC.CollectionCount(1) - gc0[1], GC.CollectionCount(2) - gc0[2]
                },
                process_peak_working_set_bytes = process.PeakWorkingSet64
            };

            live = false;
            finalStep = trainer.ExportOptimizerState().Step;
            afterHash = Combined(Snapshot(policy));
            afterPanelValue = Panel(policy, rows, Encode, ref forwards);
        }
        finally
        {
            lease.Dispose();
        }

        WriteNew(Path.Combine(request.ArmOutputDirectory, "arm-result.json"), new
        {
            experiment = ExperimentId,
            arm = request.Arm,
            arm_meaning = request.Arm == "A"
                ? "полный переносимый экспорт состояния оптимизатора ради одного номера шага"
                : "чтение проверенных метаданных без копирования накопленных оценок",
            utcStart,
            utcEnd = DateTimeOffset.UtcNow,
            wholeRunSeconds = Stopwatch.GetElapsedTime(wholeStart).TotalSeconds,
            measured_path = "11.DPO/DpoTrainer.cs::ReadOptimizerStepForRandomState -> 04.TrainingLoop/Optimizers/AdamW.cs::ReadPortableMetadata",
            actual_learner = "11.DPO/DpoTrainer.cs::DpoTrainer.StepVector -> project-LoRA AdamW",
            qualified_start = new
            {
                path = request.QualifiedStartPath,
                sha256 = request.QualifiedStartSha256,
                bytes = startBytes,
                note = "назначенный разбором пакет общего обученного состояния; заново не обучается"
            },
            lessons = new
            {
                path = request.LessonsPath,
                sha256 = request.LessonsSha256,
                ids = rows.Select(x => x.Id).ToArray()
            },
            measured_updates = MeasuredUpdates,
            optimizer_step_last = finalStep,
            start_state_sha256 = startHash,
            after_state_sha256 = afterHash,
            state_changed = startHash != afterHash,
            before_panel = beforePanel,
            after_panel = afterPanelValue,
            step_records = losses,
            cost = costValue,
            diagnostic_forwards = forwards,
            generate_calls = 0,
            external_teacher_calls = 0,
            limitations = new[]
            {
                "Измеряется цена одной проверки внутри шага обучения, а не всего обучения",
                "Время и пик памяти шумные по природе; главный показатель — выделенные байты",
                "Двадцать обновлений — малый бюджет: вывод о цене, а не о качестве обучения",
                "Пакет обученного состояния принят по паспорту и проверен панелью, но заново не обучался"
            }
        });
        Beat("ARM_DONE");
    }

    // ── The panel of readings ──────────────────────────────────────────────────

    // A teacher-forced reading over both lessons: how many tokens of the right
    // answer are guessed and how strongly it is preferred to the rejected one.
    private static object Panel(LlmModel model, IReadOnlyList<SimulationDpoInputRow> rows,
        Func<string, IReadOnlyList<int>> encode, ref int forwards)
    {
        var records = new List<object>();
        var totalCorrect = 0;
        foreach (var row in rows)
        {
            var prompt = encode(row.Prompt);
            var chosen = encode(row.Chosen);
            var rejected = encode(row.Rejected);
            var good = Score(model, prompt, chosen);
            var bad = Score(model, prompt, rejected);
            forwards += 2;
            totalCorrect += good.Correct;
            records.Add(new
            {
                lesson_id = row.Id,
                prompt_tokens = prompt.Count,
                response_tokens = chosen.Count,
                correct_tokens = good.Correct,
                denominator = good.Count,
                whole_response_exact = good.Correct == good.Count,
                chosen_nll = -good.MeanLogProbability,
                chosen_mean_gold_rank = good.MeanRank,
                rejected_nll = -bad.MeanLogProbability,
                margin_chosen_over_rejected = good.MeanLogProbability - bad.MeanLogProbability
            });
        }
        return new { correct_tokens_total = totalCorrect, lessons = records };
    }

    private readonly record struct Reading(int Correct, int Count, double MeanLogProbability, double MeanRank);

    private static Reading Score(LlmModel model, IReadOnlyList<int> prompt, IReadOnlyList<int> response)
    {
        var ids = prompt.Concat(response).ToArray();
        var tensor = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
        var logits = model.Forward(tensor, training: false);
        var vocab = model.Config.VocabSize;
        var correct = 0;
        double logProbabilitySum = 0;
        double rankSum = 0;
        for (var k = 0; k < response.Count; k++)
        {
            var offset = (prompt.Count + k - 1) * vocab;
            var gold = response[k];
            var max = double.NegativeInfinity;
            var best = 0;
            for (var i = 0; i < vocab; i++)
                if (logits.Data[offset + i] > max) { max = logits.Data[offset + i]; best = i; }
            double sum = 0;
            for (var i = 0; i < vocab; i++) sum += Math.Exp(logits.Data[offset + i] - max);
            var goldScore = logits.Data[offset + gold];
            logProbabilitySum += goldScore - max - Math.Log(sum);
            var above = 0;
            for (var i = 0; i < vocab; i++) if (logits.Data[offset + i] > goldScore) above++;
            rankSum += above + 1;
            if (best == gold) correct++;
        }
        var count = response.Count;
        return new Reading(correct, count,
            count == 0 ? double.NaN : logProbabilitySum / count,
            count == 0 ? double.NaN : rankSum / count);
    }

    // ── Small helpers ──────────────────────────────────────────────────────────

    private sealed record ParameterState(string Hash, bool IsBase);

    private static Dictionary<string, ParameterState> Snapshot(LlmModel model)
    {
        var bases = model.BaseParameters.ToHashSet(ReferenceEqualityComparer.Instance);
        return model.GetCheckpointParameterEntries().ToDictionary(
            entry => entry.Key,
            entry => new ParameterState(
                Convert.ToHexString(SHA256.HashData(
                    System.Runtime.InteropServices.MemoryMarshal.AsBytes(
                        entry.Parameter.Value.Data.AsSpan()).ToArray())).ToLowerInvariant(),
                bases.Contains(entry.Parameter)),
            StringComparer.Ordinal);
    }

    private static string Combined(Dictionary<string, ParameterState> snapshot)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var key in snapshot.Keys.OrderBy(x => x, StringComparer.Ordinal))
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(key));
            hash.AppendData(Convert.FromHexString(snapshot[key].Hash));
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is not null
            ? result.Value
            : throw new InvalidOperationException("OPT01_REQUIRED_RESULT_FAILED:" + result.ErrorCode);
}
