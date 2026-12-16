// The bridge of the corrected setup of experiment 43 (node SC02). It lives inside the experimental copy of ContinuousLearning and
// uses its real issuing types. It does not call main of the former
// tools: the composition is repeated by the steps of the card, and the only difference
// between the arms lies in the copies of DpoTrainer and DpoExactPairMaterial.
//
// What every phase does:
//   prepare: restore the donor into both arms, take the panel of readings and
//               measure the gradient without a single update of the weights;
//   calibrate: arm A only, two hundred real steps on a set of length 64;
//   compare: arm A refuses by capacity on the set of length 65,
//               arm B makes two hundred real steps on it.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TransformerModel;
using TrainingLoop;
using TrainingLoop.Optimizers;
using TransformerModel.Config;

namespace ContinuousLearning;

/// <summary>The immutable request of one phase of one arm of experiment SC01.</summary>
public sealed record Sc02Request(
    string Phase,
    string Arm,
    string Root,
    string Host,
    string SourcePin,
    string FixturePath,
    string FixtureSha256,
    string DonorPath,
    string DonorSha256,
    string SaltPath);

public static class Sc02ExperimentBridge
{
    private const string ExperimentId = "SC02";
    private const string DonorStateHash = "db44f1a437653299b345dc83c85523aad1ba1c55d3285865fe92501e5e78e386";
    private const double DonorTrainNllMean = 4.766696420187372;
    private const int DonorTrainAnchorCorrect = 3;
    private const int DonorTrainAnchorDenominator = 40;
    // The acquisition section: supervised training on the right text until the last
    // token of both rows is guessed. The limit is finite and set in advance.
    private const int AcquireCeiling = 2000;
    private const int AcquireCheckEvery = 25;
    private const float AcquireLearningRate = 1e-3f;

    private const int CalibrateUpdates = 200;
    private const int CompareUpdates = 200;

    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    // Rows only for taking readings: they are not trained and nothing is chosen by them.
    private static readonly (string Id, string Role, string File, string Body, int Denominator)[] ReadoutRows =
    {
        ("heldout-three", "EXAM", "Three.cs", "static int Three()=>3;", 22),
        ("heldout-four", "EXAM", "Four.cs", "static int Four()=>4;", 21),
        ("control-branch", "CONTROL", "Pos.cs", "static bool Pos(int n)=>n>0;", 28)
    };

    /// <summary>The counter of paid model calls: it also checks the budget of the phase.</summary>
    private sealed class Cost
    {
        internal int Forward;
        internal int Backward;
        internal int OptimizerUpdates;
        internal int Generate;
        internal int ExternalTeacherCalls;
    }

    public static void Run(Sc02Request request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Arm is not ("A" or "B")) throw new ArgumentException("SC02_ARM_INVALID");
        if (request.Phase is not ("prepare" or "calibrate" or "compare"))
            throw new ArgumentException("SC02_PHASE_INVALID");
        if (request.Phase == "calibrate" && request.Arm != "A")
            throw new ArgumentException("SC02_CALIBRATE_IS_ARM_A_ONLY");

        // The directory of the arm is already created by the controller; the bridge requires its claim and does not
        // repeat the donor check "the directory exists, so refuse".
        var armDirectory = Path.Combine(request.Root, request.Phase, request.Arm);
        if (!Directory.Exists(armDirectory)) throw new InvalidOperationException("SC02_ARM_DIRECTORY_MISSING");
        if (!File.Exists(Path.Combine(armDirectory, "training.claim")))
            throw new InvalidOperationException("SC02_TRAINING_CLAIM_MISSING");
        var resultPath = Path.Combine(armDirectory, "arm-result.json");
        if (File.Exists(resultPath)) throw new InvalidOperationException("SC02_ARM_RESULT_EXISTS");

        var utcStart = DateTimeOffset.UtcNow;
        var wholeStart = Stopwatch.GetTimestamp();
        var cost = new Cost();
        object? result = null;
        string? error = null;

        try
        {
            result = Execute(request, armDirectory, cost, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            error = exception is DpoMutationAdmissionException admission
                ? admission.ErrorCode
                : exception.GetType().Name + ":" + exception.Message;
        }

        WriteNew(resultPath, new
        {
            experiment = ExperimentId,
            request.Phase,
            request.Arm,
            request.SourcePin,
            utcStart,
            utcEnd = DateTimeOffset.UtcNow,
            wholeRunSeconds = Stopwatch.GetElapsedTime(wholeStart).TotalSeconds,
            status = error is null ? "COMPLETED" : "FAILED_PRESERVE_EVIDENCE",
            error,
            cost = new
            {
                forward = cost.Forward,
                backward = cost.Backward,
                optimizer_updates = cost.OptimizerUpdates,
                generate = cost.Generate,
                external_teacher_calls = cost.ExternalTeacherCalls
            },
            result
        });

        if (error is not null) throw new InvalidOperationException("SC02_PHASE_FAILED:" + error);
    }

    private static object Execute(Sc02Request request, string armDirectory, Cost cost,
        CancellationToken cancellationToken)
    {
        // Step 1. The literal data: four keys, two different identifiers, exact bytes.
        var rows = ReadFixture(request.FixturePath, request.FixtureSha256);

        // Step 2. The donor and the independent trained/reference models.
        var context = LoadModels(request, cancellationToken);
        var donorStateHash = StateHash(context.Policy);
        if (donorStateHash != StateHash(context.Reference))
            throw new InvalidOperationException("SC02_POLICY_REFERENCE_STATE_DIVERGED");
        if (ReferenceEquals(context.Policy, context.Reference))
            throw new InvalidOperationException("SC02_POLICY_REFERENCE_SHARED_OBJECT");
        if (donorStateHash != DonorStateHash)
            throw new InvalidOperationException("RESTORE_COMPATIBILITY_NOT_ESTABLISHED");

        // Step 3. Preparing the pairs by the real issuing types, without an invented teacher.
        var prepared = PrepareBatches(rows, request, context);

        // Step 3.5. The common acquisition section. Supervised training on the right text
        // of both pairs until the last token of both rows is guessed. The trained
        // model and the reference pass it identically, otherwise the preference training would start
        // from different states. There are no preference updates here.
        var acquisition = Acquire(context, prepared, cost);
        foreach (var parameter in context.Reference.Parameters()) parameter.Value.RequiresGrad = false;
        var qualifiedStateHash = StateHash(context.Policy);
        if (qualifiedStateHash != StateHash(context.Reference))
            throw new InvalidOperationException("SC02_ACQUISITION_DIVERGED");

        // Step 4. The recipient and the execution profile by the adapters really installed.
        var beforePolicy = Snapshot(context.Policy);
        var beforeReference = Snapshot(context.Reference);
        var adapters = Enumerable.Range(0, context.Policy.Blocks.Count)
            .SelectMany(block => context.Lora.TargetModules
                .Select(target => (LoraLinear)context.Policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        var recipient = DpoProjectLoraRecipient.Capture(context.Policy, context.Reference, adapters, context.Lora);
        var profile = DpoExecutionProfile.Capture(prepared.Batches[0].Batch, recipient.Bindings);

        // Step 5. A real salt, a real permission, a real lease.
        var salt = File.ReadAllBytes(request.SaltPath);
        if (salt.Length != 32) throw new InvalidOperationException("SC02_AUTHORITY_SALT_INVALID");
        var legal = Require(LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt));
        var live = true;
        var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
            legal.ValidateBatch, () => live, null,
            legal.SealLogicalCapabilityReplay, legal.VerifyLogicalCapabilityReplay,
            legal.SealLogicalCapabilityExecutableManifest,
            legal.VerifyLogicalCapabilityExecutableManifest, legal.ValidateBatch);

        var trainingRunId = ExperimentId + ":" + request.Phase + ":" + request.Arm;
        object? beforePanel = null;
        object? afterPanel = null;
        object? probes = null;
        object? refusals = null;
        var stepRecords = new List<object>();
        object readback;
        object stateReport;
        string checkpointRoot;

        using var lease = Require(((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireCodeDocumentationTrainingLease(prepared.Content, trainingRunId));
        try
        {
            var mutation = Require(lease.IssueDpoTrainerMutationAdmissionCapability());
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(context.Config, context.Lora, context.Seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(context.Lora, context.Seeds);
            checkpointRoot = Path.Combine(armDirectory, "checkpoints");
            Directory.CreateDirectory(checkpointRoot);

            var artifacts = new List<object>();
            var observer = new DpoTrainerPublicationObserver
            {
                ArtifactOwnershipProven = proof =>
                    artifacts.Add(new { proof.Step, proof.Kind, proof.Path, proof.Sha256, proof.Length }),
                BeforePolicyFinalMove = bundle =>
                {
                    var saved = Require(RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack(
                        checkpointRoot, bundle.Step, bundle.OptimizerState, cancellationToken));
                    if (bundle.RandomState is null) throw new InvalidOperationException("SC02_RANDOM_STATE_MISSING");
                    var random = Require(RepositoryOwnedDpoRandomStateFile.WriteCreateNew(
                        Path.Combine(checkpointRoot, RepositoryOwnedDpoRandomStateFile.BuildFileName(bundle.Step)),
                        bundle.RandomState));
                    WriteNew(Path.Combine(checkpointRoot, $"state-D6-{bundle.Step:D6}.json"), new
                    {
                        bundle.Step,
                        saved.OptimizerStateSha256,
                        saved.OptimizerStateByteLength,
                        randomStateSha256 = random.Sha256,
                        randomStateByteLength = random.ByteLength,
                        bundle.TrialWeightsSha256,
                        bundle.TrialWeightsByteLength,
                        executionProfile = profile,
                        experimentalExecutionIdentity = ExperimentalIdentity(request.Arm)
                    });
                },
                PublicationFailed = () => artifacts.Add(new { effect = "RECONCILE_BEFORE_RETRY" })
            };

            var trainer = DpoTrainer.CreateForProjectLora(context.Policy, context.Reference, checkpointRoot,
                mutation, recipient, profile, null, observer,
                step => context.Policy.CaptureRandomState(topology, loraIdentity, step),
                state => context.Policy.RestoreRandomState(state, new(topology, loraIdentity)));

            if (trainer.ExportOptimizerState().Step != 0)
                throw new InvalidOperationException("SC02_DPO_OPTIMIZER_NOT_FRESH");

            // Step 6. The "before" panel: seven inference passes on one and the same model.
            beforePanel = Panel(context, prepared, cost);

            if (request.Phase == "prepare")
            {
                // The measurement of the gradient: exactly two checks, zero updates.
                probes = prepared.Batches.Select((batch, index) =>
                {
                    var probe = trainer.Sc01ProbeExactGradient(batch);
                    cost.Forward += 4;
                    cost.Backward += 2;
                    return DescribeProbe(rows[index].Id, probe);
                }).ToArray();

                var afterProbeState = StateHash(context.Policy);
                if (afterProbeState != donorStateHash)
                    throw new InvalidOperationException("SC02_PROBE_MUTATED_WEIGHTS");
                if (trainer.ExportOptimizerState().Step != 0)
                    throw new InvalidOperationException("SC02_PROBE_MOVED_OPTIMIZER_STEP");
            }
            else
            {
                // Real training: one pair per step, the pairs alternate.
                var updates = request.Phase == "calibrate" ? CalibrateUpdates : CompareUpdates;
                for (var index = 0; index < updates; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var step = index + 1;
                    if (trainer.ExportOptimizerState().Step != step - 1)
                        throw new InvalidOperationException("SC02_UPDATE_BUDGET_EXCEEDED");
                    var slot = index % prepared.Batches.Count;
                    var metrics = trainer.StepVector(new[] { prepared.Batches[slot] }, step);
                    cost.Forward += 4;
                    cost.Backward += 2;
                    cost.OptimizerUpdates += 1;
                    if (step == 1 || step == updates || step % 20 == 0)
                        stepRecords.Add(new
                        {
                            step,
                            pairId = rows[slot].Id,
                            metrics.Loss,
                            metrics.RewardMargin,
                            metrics.ChosenReward,
                            metrics.RejectedReward,
                            metrics.Accuracy,
                            optimizerAfter = trainer.ExportOptimizerState().Step
                        });
                }
            }

            // Step 7. The "after" panel only where the state could change.
            afterPanel = request.Phase == "prepare" ? null : Panel(context, prepared, cost);

            live = false;
            var afterPolicy = Snapshot(context.Policy);
            var afterReference = Snapshot(context.Reference);
            var finalStep = trainer.ExportOptimizerState().Step;

            stateReport = new
            {
                donor_state_sha256 = donorStateHash,
                qualified_start_sha256 = qualifiedStateHash,
                policy_before_sha256 = Combined(beforePolicy),
                policy_after_sha256 = Combined(afterPolicy),
                reference_before_sha256 = Combined(beforeReference),
                reference_after_sha256 = Combined(afterReference),
                reference_unchanged = Combined(beforeReference) == Combined(afterReference),
                changed_adapter_arrays = beforePolicy.Count(x => !x.Value.IsBase && x.Value.Hash != afterPolicy[x.Key].Hash),
                changed_base_arrays = beforePolicy.Count(x => x.Value.IsBase && x.Value.Hash != afterPolicy[x.Key].Hash),
                base_bitwise_frozen = beforePolicy.Count(x => x.Value.IsBase && x.Value.Hash != afterPolicy[x.Key].Hash) == 0,
                optimizer_step_first = 0,
                optimizer_step_last = finalStep
            };

            readback = finalStep == 0
                ? new { performed = false, reason = "0 обновлений: нового чекпойнта нет" }
                : ReadbackFinal(context, checkpointRoot, finalStep, topology, loraIdentity,
                    trainer, afterPolicy, cancellationToken);

            return new
            {
                phase = request.Phase,
                arm = request.Arm,
                experimental_execution_identity = ExperimentalIdentity(request.Arm),
                factor = request.Arm == "A"
                    ? "исходный полный вход длины T и проверка вместимости T<=ContextLen"
                    : "вход длины T-1 при тех же целях длины T и проверке вместимости T-1<=ContextLen",
                source_pin = request.SourcePin,
                measured_path = "11.DPO/Models/DpoExactPairMaterial.cs::Validate + 11.DPO/DpoTrainer.cs::BatchLogProbs/ForwardPolicyBatchLogProbs/ComputeTargetLogProbs/BackwardLogProbs",
                actual_learner = "11.DPO/DpoTrainer.cs::DpoTrainer.StepVector -> project-LoRA AdamW",
                dataset = new
                {
                    path = request.FixturePath,
                    sha256 = request.FixtureSha256,
                    pairIds = rows.Select(x => x.Id).ToArray(),
                    materials = prepared.Materials
                },
                optimizer_settings = trainer.OptimizerSettings,
                acquisition,
                qualified_start_sha256 = qualifiedStateHash,
                before_panel = beforePanel,
                after_panel = afterPanel,
                gradient_probes = probes,
                capacity_refusals = refusals,
                step_records = stepRecords,
                state = stateReport,
                readback,
                artifacts,
                tokenizer_state_sha256 = context.TokenizerStateSha256,
                limitations = new[]
                {
                    "Один процесс на плечо и фиксированный порядок: время, процессорное время и пик памяти остаются наблюдениями без доказанной причинности",
                    "Свободная генерация не вызывается; способность писать код здесь не измеряется",
                    "Панель teacher-forced: совпадение ответа не означает самостоятельную генерацию"
                }
            };
        }
        finally
        {
            live = false;
        }
    }

    // ── Data ──────────────────────────────────────────────────────────────────

    private sealed record FixtureRow(string Id, string Prompt, string Chosen, string Rejected);

    /// <summary>Reading two literal rows: exactly four keys, two different
    /// identifiers, the preferred and the rejected answers differ.</summary>
    private static FixtureRow[] ReadFixture(string path, string expectedSha256)
    {
        var bytes = File.ReadAllBytes(path);
        var actual = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        if (actual != expectedSha256) throw new InvalidOperationException("SC02_FIXTURE_SHA256_MISMATCH");
        var lines = Encoding.UTF8.GetString(bytes).Split('\n')
            .Where(line => line.Length > 0).ToArray();
        if (lines.Length != 2) throw new InvalidOperationException("SC02_FIXTURE_ROW_COUNT_INVALID");

        var rows = new List<FixtureRow>(2);
        foreach (var line in lines)
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 4)
                throw new InvalidOperationException("SC02_FIXTURE_KEY_COUNT_INVALID");
            var row = new FixtureRow(
                root.GetProperty("id").GetString()!,
                root.GetProperty("prompt").GetString()!,
                root.GetProperty("chosen").GetString()!,
                root.GetProperty("rejected").GetString()!);
            if (row.Id.Length == 0 || row.Prompt.Length == 0 ||
                StringComparer.Ordinal.Equals(row.Chosen, row.Rejected))
                throw new InvalidOperationException("SC02_FIXTURE_ROW_INVALID");
            rows.Add(row);
        }
        if (StringComparer.Ordinal.Equals(rows[0].Id, rows[1].Id))
            throw new InvalidOperationException("SC02_FIXTURE_IDS_NOT_UNIQUE");
        return rows.ToArray();
    }

    // ── Models ────────────────────────────────────────────────────────────────

    private sealed record ModelContext(
        ModelConfig Config,
        LoraConfig Lora,
        LoraPairRandomSeedAuthority Seeds,
        LlmModel Policy,
        LlmModel Reference,
        BpeTokenizer Tokenizer,
        string TokenizerStateSha256);

    /// <summary>Independent trained and reference models: the adapters are installed before
    /// the donor is loaded, because the saved checkpoint contains them too.</summary>
    // ── The common acquisition section ────────────────────────────────────────

    // Supervised training on the right text of both pairs. The last token is among the targets
    // of this step, so exactly here the model can learn it, unlike the
    // preference step, where the last target does not survive until the loss.
    //
    // The stop is early: as soon as the last token of both rows is guessed. The number of steps
    // is determined on the trained model, then exactly as many are performed on the reference.
    // Their start is one and the same, the order of the rows is one and the same, so the states must
    // match; this is checked by a fingerprint right after the return.
    private static object Acquire(ModelContext context, PreparedData prepared, Cost cost)
    {
        var trace = new List<object>();
        var sequences = prepared.ChosenIds;

        TrainingConfig Config() => new()
        {
            BatchSize = 1,
            SeqLen = context.Config.ContextLen,
            WarmupSteps = 0,
            TotalSteps = AcquireCeiling,
            MaxLr = AcquireLearningRate,
            MinLr = AcquireLearningRate,
            GradClipNorm = 1f,
            GradAccumSteps = 1,
            WeightDecay = 0f
        };

        var policyTrainer = new Trainer(Config());
        var policyOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);

        var firstLoss = float.NaN;
        var lastLoss = float.NaN;
        var used = 0;
        var qualifiedAt = -1;

        for (var step = 0; step < AcquireCeiling; step++)
        {
            var ids = sequences[step % sequences.Length];
            lastLoss = policyTrainer.TrainSupervisedNextTokenStep(context.Policy, policyOptimizer, ids, 1f);
            if (step == 0) firstLoss = lastLoss;
            cost.Forward += 1;
            cost.Backward += 1;
            used = step + 1;

            if (used % AcquireCheckEvery != 0) continue;

            var correct = sequences.Count(x => TerminalTop1(context.Policy, x, cost));
            trace.Add(new { update = used, loss = lastLoss, terminal_exact = correct, denominator = sequences.Length });
            if (correct == sequences.Length) { qualifiedAt = used; break; }
        }

        // The reference passes exactly the same steps in the same order.
        var referenceTrainer = new Trainer(Config());
        var referenceOptimizer = new AdamW(0.9f, 0.95f, 0f, 1e-8f);
        for (var step = 0; step < used; step++)
        {
            var ids = sequences[step % sequences.Length];
            referenceTrainer.TrainSupervisedNextTokenStep(context.Reference, referenceOptimizer, ids, 1f);
            cost.Forward += 1;
            cost.Backward += 1;
        }

        return new
        {
            purpose = "общий квалифицирующий старт: последний знак ответа должен угадываться до шага предпочтений",
            learner = "04.TrainingLoop/Trainer.cs::TrainSupervisedNextTokenStep",
            ceiling = AcquireCeiling,
            check_every = AcquireCheckEvery,
            learning_rate = AcquireLearningRate,
            updates_used = used,
            qualified_at_update = qualifiedAt,
            qualified = qualifiedAt > 0,
            first_loss = firstLoss,
            last_loss = lastLoss,
            applied_to_reference_as_well = true,
            trace
        };
    }

    // Whether the last token of the row is guessed: it is predicted by the position before it.
    private static bool TerminalTop1(LlmModel model, int[] ids, Cost cost)
    {
        var tensor = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
        var logits = model.Forward(tensor, training: false);
        cost.Forward += 1;
        var vocab = model.Config.VocabSize;
        var offset = (ids.Length - 2) * vocab;
        var gold = ids[^1];
        var best = 0;
        var max = double.NegativeInfinity;
        for (var index = 0; index < vocab; index++)
            if (logits.Data[offset + index] > max) { max = logits.Data[offset + index]; best = index; }
        return best == gold;
    }

    private static ModelContext LoadModels(Sc02Request request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var donor = File.ReadAllBytes(request.DonorPath);
        if (donor.Length != 43500) throw new InvalidOperationException("DONOR_PAYLOAD_UNAVAILABLE_OR_MISMATCH");
        if (Convert.ToHexString(SHA256.HashData(donor)).ToLowerInvariant() != request.DonorSha256)
            throw new InvalidOperationException("DONOR_PAYLOAD_UNAVAILABLE_OR_MISMATCH");

        var config = new ModelConfig
        {
            VocabSize = 256, ContextLen = 64, HiddenDim = 16, NumLayers = 1,
            NumHeads = 2, NumKvHeads = 1, FfnHiddenDim = 32,
            RopeTheta = 10000f, RmsNormEps = 1e-5f
        };
        var lora = new LoraConfig { Rank = 2, Alpha = 4f, Dropout = 0f, TargetModules = ["q_proj", "v_proj"] };
        var seeds = new LoraPairRandomSeedAuthority(20261020UL, "restore-minimal-set", "restore-minimal-set");

        LlmModel Create()
        {
            LlmModel model;
            using (Initializers.UseDeterministicSeed(777UL)) model = new LlmModel(config);
            LoraApplicator.ApplySeeded(model, lora, 20261020UL, "restore-minimal-set");
            model.LoadCheckpoint(request.DonorPath);
            return model;
        }

        var policy = Create();
        var reference = Create();
        // The reference is frozen entirely; the base of the trained model is frozen too.
        // The freezing of the reference is moved into Execute: it is placed after the common
        // acquisition section, otherwise the reference would not receive the learned last token.

        // A vocabulary of 256 byte tokens and zero merges: this is the final
        // point of the donor, there is no repeated training of the model here.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(string.Empty, 256);
        if (tokenizer.VocabSize != 256) throw new InvalidOperationException("SC02_TOKENIZER_VOCAB_INVALID");

        return new ModelContext(config, lora, seeds, policy, reference, tokenizer,
            tokenizer.ComputeStateSha256());
    }

    // ── Preparing the pairs ───────────────────────────────────────────────────

    private sealed record PreparedData(
        IReadOnlyList<DpoVectorBatch> Batches,
        DpoTrainingContentBatch Content,
        object[] Materials,
        int[][] ChosenIds,
        int[][] RejectedIds,
        int[] PromptLengths);

    private static PreparedData PrepareBatches(FixtureRow[] rows, Sc02Request request, ModelContext context)
    {
        var stamp = DateTimeOffset.Parse("2026-10-20T00:00:00Z");
        var governance = new TrainingDataGovernanceDecision(true, false,
            new[] { "sha256:" + request.FixtureSha256 });
        var rich = rows.Select(row => new DpoPair(row.Prompt, row.Chosen, row.Rejected, "code-documentation", stamp)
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
        var batches = Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences, context.Tokenizer));
        if (batches.Count != rows.Length) throw new InvalidOperationException("SC02_BATCH_COUNT_MISMATCH");

        var materials = new List<object>();
        var chosenIds = new List<int[]>();
        var rejectedIds = new List<int[]>();
        var promptLengths = new List<int>();
        for (var index = 0; index < batches.Count; index++)
        {
            var batch = batches[index].Batch;
            var material = batch.ExactMaterial
                ?? throw new InvalidOperationException("SC02_EXACT_MATERIAL_MISSING");
            chosenIds.Add(batch.ChosenIds.Data.Select(x => (int)x).ToArray());
            rejectedIds.Add(batch.RejectedIds.Data.Select(x => (int)x).ToArray());
            promptLengths.Add(material.PromptLength);
            var differing = FirstDifference(chosenIds[index], rejectedIds[index]);
            materials.Add(new
            {
                id = rows[index].Id,
                material.DigestSha256,
                material.PromptLength,
                material.SequenceLength,
                chosenResponseTokens = material.ChosenLength - material.PromptLength,
                rejectedResponseTokens = material.RejectedLength - material.PromptLength,
                differingTargetIndex = differing,
                fullValidityMaskOnes = batch.ChosenMask.Data.Count(x => x == 1f),
                responseMaskOnes = batch.ChosenResponseMask!.Data.Count(x => x == 1f)
            });
        }
        return new PreparedData(batches, content, materials.ToArray(),
            chosenIds.ToArray(), rejectedIds.ToArray(), promptLengths.ToArray());
    }

    private static int FirstDifference(int[] left, int[] right)
    {
        var shared = Math.Min(left.Length, right.Length);
        for (var index = 0; index < shared; index++)
            if (left[index] != right[index]) return index;
        return left.Length == right.Length ? -1 : shared;
    }

    // ── The panel of readings ──────────────────────────────────────────────────

    /// <summary>Seven inference passes: the preferred and the rejected answers of both
    /// training rows plus three rows for reading only.</summary>
    private static object Panel(ModelContext context, PreparedData prepared, Cost cost)
    {
        var rows = new List<PanelRow>();
        for (var index = 0; index < prepared.ChosenIds.Length; index++)
        {
            var promptLength = prepared.PromptLengths[index];
            var chosen = prepared.ChosenIds[index];
            var rejected = prepared.RejectedIds[index];
            var terminalGold = chosen[^1];
            var terminalOther = rejected[^1];
            rows.Add(ScoreRow(context, $"train-{index}-chosen", "TRAIN_CHOSEN", chosen, promptLength,
                terminalGold, terminalOther, cost));
            rows.Add(ScoreRow(context, $"train-{index}-rejected", "TRAIN_REJECTED", rejected, promptLength,
                terminalOther, terminalGold, cost));
        }
        foreach (var readout in ReadoutRows)
        {
            var prompt = "// file: " + readout.File + "\n";
            var ids = context.Tokenizer.Encode(prompt + readout.Body).ToArray();
            var promptLength = context.Tokenizer.Encode(prompt).Count;
            if (ids.Length - promptLength != readout.Denominator)
                throw new InvalidOperationException("SC02_READOUT_DENOMINATOR_MISMATCH:" + readout.Id);
            rows.Add(ScoreRow(context, readout.Id, readout.Role, ids, promptLength, ids[^1], -1, cost));
        }
        return new
        {
            forwards = rows.Count,
            rows,
            train_terminal_exact = rows.Where(IsTrainChosen).Count(TerminalExact),
            train_whole_response_exact = rows.Where(IsTrainChosen).Count(WholeExact)
        };
    }

    private static bool IsTrainChosen(PanelRow row) => row.Role == "TRAIN_CHOSEN";

    private static bool TerminalExact(PanelRow row) => row.TerminalAllVocabTop1Correct;

    private static bool WholeExact(PanelRow row) => row.WholeResponseExact;

    private sealed record PanelRow(
        string Id,
        string Role,
        int SequenceLength,
        int PromptLength,
        int ResponseDenominator,
        int AnchorDenominator,
        int AnchorCorrect,
        double ResponseNllMean,
        double ResponseGoldMeanRank,
        int ResponseTop1Correct,
        bool WholeResponseExact,
        int TerminalTargetIndex,
        int TerminalGoldId,
        int TerminalOtherId,
        double TerminalNll,
        double TerminalGoldProbability,
        double? TerminalOtherProbability,
        int TerminalGoldRank,
        bool TerminalAllVocabTop1Correct,
        bool TerminalTwoCandidateCorrect,
        bool TerminalTwoCandidateTie);

    /// <summary>A diagnostic evaluation with a shifted input: the model receives
    /// ids[0..T-2], the targets are read from the full sequence. It is the same in all
    /// arms and does not change the training.</summary>
    private static PanelRow ScoreRow(ModelContext context, string id, string role, int[] ids,
        int promptLength, int terminalGold, int terminalOther, Cost cost)
    {
        var targets = ids.Length - 1;
        var vocab = context.Policy.Config.VocabSize;
        var input = new Tensor(ids.Take(targets).Select(x => (float)x).ToArray(), new TensorShape(1, targets));
        var logits = context.Policy.Forward(input, training: false).Data;
        cost.Forward += 1;

        double responseSum = 0;
        long responseRankSum = 0;
        var responseCount = 0;
        var responseCorrect = 0;
        var anchorCorrect = 0;
        var anchorDenominator = 0;
        double terminalNll = 0, terminalGoldProbability = 0;
        double? terminalOtherProbability = null;
        var terminalRank = 0;
        var terminalTop1 = false;

        for (var position = 0; position < targets; position++)
        {
            var start = position * vocab;
            var gold = ids[position + 1];
            var best = 0;
            for (var candidate = 1; candidate < vocab; candidate++)
                if (logits[start + candidate] > logits[start + best]) best = candidate;
            double maximum = logits[start + best], expSum = 0;
            for (var candidate = 0; candidate < vocab; candidate++)
                expSum += Math.Exp(logits[start + candidate] - maximum);
            var logSumExp = maximum + Math.Log(expSum);
            var loss = logSumExp - logits[start + gold];
            if (!double.IsFinite(loss)) throw new InvalidOperationException("SC02_NONFINITE_SCORE:" + id);
            var above = 0;
            for (var candidate = 0; candidate < vocab; candidate++)
                if (logits[start + candidate] > logits[start + gold]) above++;

            if (position + 1 >= promptLength)
            {
                responseSum += loss;
                responseCount++;
                responseRankSum += above + 1;
                if (best == gold) responseCorrect++;
                if (anchorDenominator < 20)
                {
                    anchorDenominator++;
                    if (best == gold) anchorCorrect++;
                }
            }
            if (position == targets - 1)
            {
                terminalNll = loss;
                terminalGoldProbability = Math.Exp(logits[start + gold] - logSumExp);
                terminalOtherProbability = terminalOther >= 0
                    ? Math.Exp(logits[start + terminalOther] - logSumExp)
                    : null;
                terminalRank = above + 1;
                terminalTop1 = best == gold;
            }
        }

        var goldLogit = logits[(targets - 1) * vocab + terminalGold];
        var otherLogit = terminalOther >= 0 ? logits[(targets - 1) * vocab + terminalOther] : float.NaN;
        return new PanelRow(
            id, role, ids.Length, promptLength, responseCount,
            anchorDenominator, anchorCorrect,
            responseSum / responseCount,
            (double)responseRankSum / responseCount,
            responseCorrect,
            responseCount > 0 && responseCorrect == responseCount,
            ids.Length - 1, terminalGold, terminalOther,
            terminalNll, terminalGoldProbability, terminalOtherProbability,
            terminalRank, terminalTop1,
            terminalOther >= 0 && goldLogit > otherLogit,
            terminalOther >= 0 && goldLogit == otherLogit);
    }

    // ── Measuring the gradient ────────────────────────────────────────────────

    private static object DescribeProbe(string pairId, DpoTrainer.Sc01GradientProbe probe)
        => new
        {
            pairId,
            probe.ReferenceChosenLogProbability,
            probe.ReferenceRejectedLogProbability,
            probe.PolicyChosenLogProbability,
            probe.PolicyRejectedLogProbability,
            probe.Margin,
            probe.Loss,
            probe.Derivative,
            probe.ChosenScoredRows,
            probe.RejectedScoredRows,
            probe.ChosenLastTargetId,
            probe.RejectedLastTargetId,
            probe.ChosenLastRowGradientNorm,
            probe.RejectedLastRowGradientNorm,
            adapterGradients = probe.AdapterGradients.ToDictionary(
                entry => entry.Key,
                entry => entry.Value,
                StringComparer.Ordinal)
        };

    // ── Checking what was saved ───────────────────────────────────────────────

    private static object ReadbackFinal(ModelContext context, string checkpointRoot, int finalStep,
        string topology, string loraIdentity, DpoTrainer trainer,
        Dictionary<string, ParameterState> afterPolicy, CancellationToken cancellationToken)
    {
        var checkpoint = Path.Combine(checkpointRoot, DpoTrainer.BuildPolicyCheckpointFileName(finalStep));
        using var stream = File.OpenRead(checkpoint);
        _ = Require(LlmModel.ValidateFullCheckpointArtifact(stream, context.Policy.Config,
            new FullCheckpointLoraTopology(context.Lora.Rank, context.Lora.TargetModules),
            stream.Length, cancellationToken));
        stream.Position = 0;
        LlmModel fresh;
        using (Initializers.UseDeterministicSeed(777UL)) fresh = new LlmModel(context.Config);
        LoraApplicator.ApplySeeded(fresh, context.Lora, 20261020UL, "restore-minimal-set");
        fresh.LoadCheckpoint(stream);
        var optimizer = Require(RepositoryOwnedDpoOptimizerStateFile.OpenExisting(
            checkpointRoot, finalStep, cancellationToken: cancellationToken));
        var randomPath = Path.Combine(checkpointRoot, RepositoryOwnedDpoRandomStateFile.BuildFileName(finalStep));
        var random = Require(RepositoryOwnedDpoRandomStateFile.OpenAndValidate(randomPath,
            HashFile(randomPath), new FileInfo(randomPath).Length, finalStep, topology, loraIdentity));
        fresh.RestoreRandomState(random, new(topology, loraIdentity));
        return new
        {
            performed = true,
            optimizerStep = optimizer.State.Step,
            optimizerSlots = optimizer.State.Entries.Select(x => x.Key).ToArray(),
            optimizerEqualLive = optimizer.State.ToBytes().SequenceEqual(trainer.ExportOptimizerState().ToBytes()),
            freshWeightsEqualLive = Combined(Snapshot(fresh)) == Combined(afterPolicy),
            randomStateReopened = true
        };
    }

    // ── Common helpers ────────────────────────────────────────────────────────

    private static string ExperimentalIdentity(string arm)
        => arm == "A" ? "SC01-full-input-v1" : "SC01-shifted-input-v1";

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
            hash.AppendData(Encoding.UTF8.GetBytes(key));
            hash.AppendData(Convert.FromHexString(snapshot[key].Hash));
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>The fingerprint of the model state taken the same way as the donor took it.</summary>
    private static string StateHash(LlmModel model)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            foreach (var entry in model.GetCheckpointParameterEntries()
                .OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                writer.Write(entry.Key);
                writer.Write(entry.Parameter.Value.Data.Length);
                foreach (var value in entry.Parameter.Value.Data)
                    writer.Write(BitConverter.SingleToInt32Bits(value));
            }
        return Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant();
    }

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is { } value
            ? value
            : throw new InvalidOperationException(result.ErrorCode + ":" + result.ErrorMessage);

    /// <summary>Writing the evidence at once in the form fit for the repository:
    /// UTF-8 without a byte order mark and with the Unix line ending.</summary>
    private static void WriteNew(string path, object payload)
    {
        var text = JsonSerializer.Serialize(payload, Json).Replace("\r\n", "\n");
        var bytes = Encoding.UTF8.GetBytes(text);
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}
