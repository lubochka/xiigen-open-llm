// The bridge of a training repetition of the panel of a saved state over the four factors 04-07.
//
// How it differs from the historical panel PNL0407: that one only read nine
// saved states and made zero training steps. Here every arm
// starts from a pinned trained state, performs the assigned number
// of real steps of the preference trainer and takes the readings before and after.
//
// One factor per arm. A is the original branch of the factor, B is the optimized one.
// The training pairs, the reference and the meter of the arms are the same; only
// the compiled copy of the factor differs.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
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

/// <summary>An immutable request of one arm of a training repetition of the panel.</summary>
public sealed record Pnl0407L2Request(
    string Factor,
    string FactorMeaning,
    string Arm,
    string ArmMeaning,
    string RepositoryRoot,
    string Host,
    string ArmOutputDirectory,
    string LessonsPath,
    string LessonsSha256,
    int ExpectedLessonRows,
    string QualifiedStartPath,
    string QualifiedStartSha256,
    int AssignedUpdates,
    string SaltPath,
    string? HeldOutPath,
    string? HeldOutSha256);

public static class Pnl0407L2Bridge
{
    // The name of the experiment: an own one and not a renamed historical panel.
    private const string ExperimentId = "SAVED-STATE-PANEL-LEARNED-02";

    // The setting and the published base point are the same pins as in all four experiments.
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40";
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911";
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d";

    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { WriteIndented = true };

    // The counter of the forward passes of the meter: it grows only in Score and nowhere else.
    private static int _diagnosticForwards;

    /// <summary>One arm: the readings before, the assigned training steps, the readings after.</summary>
    public static void Run(Pnl0407L2Request request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        // An arm is accepted only as A or B: the factor has no other value.
        if (request.Arm is not ("A" or "B")) throw new ArgumentException("P126_ARM_INVALID");
        // The assigned number of steps must be positive: a zero Train is not accepted.
        if (request.AssignedUpdates <= 0) throw new ArgumentException("P126_ASSIGNED_UPDATES_INVALID");
        // A ready directory of an arm is not overwritten: the former evidence is kept.
        if (Directory.Exists(request.ArmOutputDirectory))
            throw new InvalidOperationException("P126_ARM_OUTPUT_EXISTS");
        Directory.CreateDirectory(request.ArmOutputDirectory);

        // A heartbeat: the visible progress of the arm in case of a long work.
        var progress = Path.Combine(request.ArmOutputDirectory, "progress.log");
        void Beat(string message) => File.AppendAllText(progress,
            DateTimeOffset.UtcNow.ToString("HH:mm:ss") + " " + message + Environment.NewLine);

        var utcStart = DateTimeOffset.UtcNow;
        var wholeStart = Stopwatch.GetTimestamp();
        using var self = Process.GetCurrentProcess();
        Beat($"factor {request.Factor} arm {request.Arm} start pid={self.Id}");

        // Step 1. The lessons are read by the same native parse as in the original experiments.
        // The fingerprint is checked inside Inspect: a replacement of rows is detected before training.
        var rows = Require(CodeDocumentationSimulationDpoExperiment.Inspect(
            request.LessonsPath, request.LessonsSha256, request.ExpectedLessonRows,
            SimulationDpoDomain.CodeDocumentation));

        // Step 2. The setting and the vocabulary are taken by a pinned fingerprint and not chosen.
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, request.RepositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null)
            throw new InvalidOperationException("P126_CONFIG_UNVERIFIED: " + verified.ErrorCode);
        var options = verified.Value;
        var tokenizer = options.Tokenizer;
        var lora = options.StartRequest.LoraConfig
            ?? throw new InvalidOperationException("P126_LORA_CONFIG_MISSING");
        var seeds = options.StartRequest.AdapterSeedAuthority
            ?? throw new InvalidOperationException("P126_SEED_AUTHORITY_MISSING");

        // Step 3. The pinned trained start is checked by the fingerprint before the loading.
        var startBytes = new FileInfo(request.QualifiedStartPath).Length;
        var startFileHash = HashFile(request.QualifiedStartPath);
        if (startFileHash != request.QualifiedStartSha256)
            throw new InvalidOperationException("P126_QUALIFIED_START_CHANGED");

        // The loading of the trained start: first the base point, then the trained weights on top.
        // So both the trained model and the frozen reference receive one and the same state.
        LlmModel LoadQualified()
        {
            var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
                options.StartRequest, cancellationToken);
            if (!loaded.IsSuccess || loaded.Value is null)
                throw new InvalidOperationException("P126_START_FAILED: " + loaded.ErrorCode);
            var parent = loaded.Value.ParentManifest;
            // The identity of the base point is compared with the pin of the card and not taken on trust.
            if (parent is null || parent.WeightsSha256 != B0WeightsSha256 ||
                parent.ManifestSha256 != B0ManifestSha256)
                throw new InvalidOperationException("P126_BASE_IDENTITY_MISMATCH");
            var model = loaded.Value.Model;
            using var stream = File.OpenRead(request.QualifiedStartPath);
            var valid = LlmModel.ValidateFullCheckpointArtifact(stream, model.Config,
                new FullCheckpointLoraTopology(lora.Rank, lora.TargetModules), stream.Length, cancellationToken);
            if (!valid.IsSuccess || valid.Value != true)
                throw new InvalidOperationException("P126_QUALIFIED_START_INVALID: " + valid.ErrorCode);
            stream.Position = 0;
            model.LoadCheckpoint(stream);
            return model;
        }

        Beat("loading qualified start into policy and frozen reference");
        var policy = LoadQualified();
        var reference = LoadQualified();
        // The reference is frozen: after a step it does not change.
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;
        var beforeNamed = Snapshot(policy);
        var startHash = Combined(beforeNamed);
        // Both arms of one pair must begin with the same bytes.
        if (startHash != Combined(Snapshot(reference)))
            throw new InvalidOperationException("P126_START_DIVERGED");

        IReadOnlyList<int> Encode(string text) => tokenizer.Encode(text);

        // Step 4. The readings BEFORE the intervention on the assigned own lessons.
        var forwardsAtPanelStart = _diagnosticForwards;
        var beforePanel = Panel(policy, rows, Encode);
        Beat("before panel read");

        // The held-out check of the generalization is taken BEFORE the steps too: without this the influence
        // of exactly the assigned steps on the held-out rows cannot be measured. A technical
        // repair of the second run; the data, the factor, the panel, the budget and the threshold are untouched.
        object? heldOutBefore = null;
        var heldOutForwardsBefore = 0;
        if (request.HeldOutPath is not null && request.HeldOutSha256 is not null)
        {
            var atBefore = _diagnosticForwards;
            heldOutBefore = HeldOutProbe(policy, request.HeldOutPath, request.HeldOutSha256, Encode, rows);
            heldOutForwardsBefore = _diagnosticForwards - atBefore;
            Beat($"held-out probe BEFORE updates done, extra forwards={heldOutForwardsBefore}");
        }

        // The qualification of the start: on its TRAIN answers the trained start must
        // show a nonzero acquisition. Zero everywhere means that the training aim is not closed.
        var qualifiedLessons = beforePanel.Lessons.Count(x => x.CorrectTokens > 0);
        var exactLessons = beforePanel.Lessons.Count(x => x.WholeResponseExact);
        var qualificationStatus = qualifiedLessons > 0 ? "START_QUALIFIED" : "START_QUALIFICATION_FAILED";

        // Step 5. The threshold of degeneration: what a constant answer would give.
        // It is counted without a single call of the model; the candidates are taken only from
        // the reference admissible answers of the lessons themselves, not a single one from an answer of the model.
        var forwardsBeforeCeiling = _diagnosticForwards;
        var ceiling = ConstantAnswerCeiling(rows, Encode);
        var forwardsAfterCeiling = _diagnosticForwards;
        if (forwardsAfterCeiling != forwardsBeforeCeiling)
            throw new InvalidOperationException("P126_CEILING_USED_MODEL_CALLS");

        if (qualificationStatus == "START_QUALIFICATION_FAILED")
        {
            // A qualification that did not pass is saved as an unfinished training aim
            // and not as a success 0 -> 0. The training is not started in this case.
            WriteNew(Path.Combine(request.ArmOutputDirectory, "arm-result.json"), new
            {
                experiment = ExperimentId,
                factor = request.Factor,
                arm = request.Arm,
                terminal_status = "START_QUALIFICATION_FAILED",
                qualified_lessons = qualifiedLessons,
                before_panel = beforePanel,
                constant_answer_ceiling = ceiling,
                note = "Назначенный старт не показал усвоения на своих уроках; обучение не запускалось."
            });
            Beat("START_QUALIFICATION_FAILED");
            return;
        }

        // Step 6. The recipient, the profile, the permission and the lease, by an own experimental name.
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
        // The materialization goes by the checked vocabulary; a mismatch of the length will be detected here.
        var batches = Require(LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer));

        var adapters = Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => lora.TargetModules
                .Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, lora);
        var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);

        // The salt of the permission is an own one for this experiment; foreign salts and claims are not copied.
        var salt = File.ReadAllBytes(request.SaltPath);
        if (salt.Length != 32) throw new InvalidOperationException("P126_AUTHORITY_SALT_INVALID");
        var legal = Require(LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt));
        var live = true;
        var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue(
            legal.ValidateBatch, () => live, null,
            legal.SealLogicalCapabilityReplay, legal.VerifyLogicalCapabilityReplay,
            legal.SealLogicalCapabilityExecutableManifest,
            legal.VerifyLogicalCapabilityExecutableManifest, legal.ValidateBatch);

        var stepRecords = new List<object>();
        var published = new List<object>();
        object costValue;
        object optimizerBefore;
        object optimizerAfter;
        string rngBefore;
        string rngAfter;
        string afterHash;
        int finalStep;
        PanelReading afterPanel;
        Dictionary<string, ParameterState> afterNamed;

        using var lease = Require(((IServerOwnedDpoTrainingLeaseBroker)authority)
            .AcquireCodeDocumentationTrainingLease(content, ExperimentId + ":" + request.Factor + ":" + request.Arm));
        try
        {
            var mutation = Require(lease.IssueDpoTrainerMutationAdmissionCapability());
            var topology = LoraRandomStateIdentity.ComputeTopologySha256(policy.Config, lora, seeds);
            var loraIdentity = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, seeds);
            var checkpointRoot = Path.Combine(request.ArmOutputDirectory, "checkpoints");
            Directory.CreateDirectory(checkpointRoot);

            // The observer records the standard publication inside a step of the trainer.
            var observer = new DpoTrainerPublicationObserver
            {
                ArtifactOwnershipProven = proof =>
                    published.Add(new { step = proof.Step, kind = proof.Kind, sha256 = proof.Sha256, length = proof.Length }),
                PublicationFailed = () => published.Add(new { effect = "RECONCILE_BEFORE_RETRY" })
            };
            var trainer = DpoTrainer.CreateForProjectLora(policy, reference, checkpointRoot,
                mutation, recipient, profile, null, observer,
                step => policy.CaptureRandomState(topology, loraIdentity, step),
                state => policy.RestoreRandomState(state, new(topology, loraIdentity)));

            // The full named state of the optimizer and of the source of randomness BEFORE the steps.
            var optStateBefore = trainer.ExportOptimizerState();
            optimizerBefore = DescribeOptimizer(optStateBefore, optStateBefore.Step);
            rngBefore = HashText(JsonSerializer.Serialize(
                policy.CaptureRandomState(topology, loraIdentity, optStateBefore.Step), Json));

            // Step 7. The measured window. It covers the full call of a trainer step,
            // including the standard publication inside it. The meter and the panels are outside the window.
            var cpu0 = self.TotalProcessorTime;
            var gc0 = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
            var alloc0 = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.StartNew();

            for (var index = 0; index < request.AssignedUpdates; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var step = index + 1;
                // One pair per step, in the order of the file of lessons: as assigned by the program.
                var slot = index % batches.Count;
                var metrics = trainer.StepVector(new[] { batches[slot] }, step);
                stepRecords.Add(new
                {
                    step,
                    pair_id = rows[slot].Id,
                    loss = metrics.Loss,
                    reward_margin = metrics.RewardMargin,
                    chosen_reward = metrics.ChosenReward,
                    rejected_reward = metrics.RejectedReward,
                    accuracy = metrics.Accuracy
                });
                Beat($"update {step}/{request.AssignedUpdates} loss={metrics.Loss:F6} margin={metrics.RewardMargin:F6}");
            }

            watch.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - alloc0;
            self.Refresh();
            costValue = new
            {
                allocated_bytes = allocated,
                elapsed_ms = watch.Elapsed.TotalMilliseconds,
                process_cpu_ms = (self.TotalProcessorTime - cpu0).TotalMilliseconds,
                gc_collections = new[]
                {
                    GC.CollectionCount(0) - gc0[0], GC.CollectionCount(1) - gc0[1], GC.CollectionCount(2) - gc0[2]
                },
                process_peak_working_set_bytes = self.PeakWorkingSet64,
                window_includes_internal_publication = true,
                window_excludes_panel_and_observer_export = true
            };

            live = false;
            var optStateAfter = trainer.ExportOptimizerState();
            finalStep = optStateAfter.Step;
            optimizerAfter = DescribeOptimizer(optStateAfter, finalStep);
            rngAfter = HashText(JsonSerializer.Serialize(
                policy.CaptureRandomState(topology, loraIdentity, optStateAfter.Step), Json));

            // The readings AFTER are taken at once, without restoring the original state.
            afterNamed = Snapshot(policy);
            afterHash = Combined(afterNamed);
            afterPanel = Panel(policy, rows, Encode);
        }
        finally
        {
            lease.Dispose();
        }
        Beat("after panel read");

        // Step 8. A held-out check of the generalization AFTER the steps, by a separate item of expense.
        object? heldOut = null;
        var heldOutForwardsAfter = 0;
        if (request.HeldOutPath is not null && request.HeldOutSha256 is not null)
        {
            var at = _diagnosticForwards;
            heldOut = HeldOutProbe(policy, request.HeldOutPath, request.HeldOutSha256, Encode, rows);
            heldOutForwardsAfter = _diagnosticForwards - at;
            Beat($"held-out probe AFTER updates done, extra forwards={heldOutForwardsAfter}");
        }
        var heldOutForwards = heldOutForwardsBefore + heldOutForwardsAfter;

        // Which named weights exactly changed, by the name and not by a number.
        var changed = afterNamed.Where(x => beforeNamed[x.Key].Hash != x.Value.Hash)
            .Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();

        // The state files actually saved, by the real list of the directory.
        var checkpointDir = Path.Combine(request.ArmOutputDirectory, "checkpoints");
        var savedFiles = Directory.Exists(checkpointDir)
            ? Directory.GetFiles(checkpointDir).OrderBy(x => x, StringComparer.Ordinal)
                .Select(path => (object)new
                {
                    file = Path.GetFileName(path),
                    bytes = new FileInfo(path).Length,
                    sha256 = HashFile(path)
                }).ToArray()
            : Array.Empty<object>();

        var panelForwards = _diagnosticForwards - forwardsAtPanelStart - heldOutForwards;

        WriteNew(Path.Combine(request.ArmOutputDirectory, "arm-result.json"), new
        {
            experiment = ExperimentId,
            factor = request.Factor,
            factor_meaning = request.FactorMeaning,
            arm = request.Arm,
            arm_meaning = request.ArmMeaning,
            terminal_status = "ARM_COMPLETED",
            process_id = self.Id,
            utcStart,
            utcEnd = DateTimeOffset.UtcNow,
            wholeRunSeconds = Stopwatch.GetElapsedTime(wholeStart).TotalSeconds,
            actual_learner = "DpoTrainer.StepVector -> project-LoRA AdamW (native)",
            measured_window = "full StepVector call including its internal publication",
            qualified_start = new
            {
                path = request.QualifiedStartPath,
                sha256 = startFileHash,
                bytes = startBytes,
                note = "закреплённый обученный старт; заново не обучается, в эталон и в политику загружен один и тот же"
            },
            base_point_identity = new { weights_sha256 = B0WeightsSha256, manifest_sha256 = B0ManifestSha256 },
            lessons = new
            {
                path = request.LessonsPath,
                sha256 = request.LessonsSha256,
                count = rows.Count,
                ids = rows.Select(x => x.Id).ToArray()
            },
            start_qualification = new
            {
                status = qualificationStatus,
                lessons_with_nonzero_acquisition = qualifiedLessons,
                lessons_whole_exact = exactLessons
            },
            constant_answer_ceiling = ceiling,
            state_before = new
            {
                combined_sha256 = startHash,
                parameter_count = beforeNamed.Count,
                optimizer = optimizerBefore,
                rng_state_sha256 = rngBefore,
                named_parameters = beforeNamed.ToDictionary(x => x.Key,
                    x => (object)new { sha256 = x.Value.Hash, is_base = x.Value.IsBase }, StringComparer.Ordinal)
            },
            updates = new
            {
                assigned = request.AssignedUpdates,
                completed = stepRecords.Count,
                pair_presentations = stepRecords.Count,
                optimizer_step_last = finalStep,
                records = stepRecords
            },
            state_after = new
            {
                combined_sha256 = afterHash,
                parameter_count = afterNamed.Count,
                optimizer = optimizerAfter,
                rng_state_sha256 = rngAfter,
                named_parameters = afterNamed.ToDictionary(x => x.Key,
                    x => (object)new { sha256 = x.Value.Hash, is_base = x.Value.IsBase }, StringComparer.Ordinal)
            },
            state_changed = startHash != afterHash,
            changed_parameter_names = changed,
            changed_parameter_count = changed.Length,
            before_panel = beforePanel,
            after_panel = afterPanel,
            publication_proofs = published,
            saved_checkpoints = savedFiles,
            cost = costValue,
            counters = new
            {
                diagnostic_forwards_measured = panelForwards,
                heldout_probe_forwards_measured = heldOutForwards,
                heldout_probe_forwards_before_updates = heldOutForwardsBefore,
                heldout_probe_forwards_after_updates = heldOutForwardsAfter,
                training_and_reference_forwards_expected_by_contract = request.AssignedUpdates * 4,
                backwards_expected_by_contract = request.AssignedUpdates * 2,
                forward_backward_counts_are_derived_not_instrumented = true,
                generate_calls = 0,
                sft_bootstrap_calls = 0,
                external_teacher_calls = 0
            },
            heldout_probe_before_updates = heldOutBefore,
            heldout_probe = heldOut,
            limitations = new[]
            {
                "Показания снимаются с подсказкой учителем; свободная генерация не проверяется и не заявляется",
                "Назначено малое число шагов: вывод о цене и о сохранении ответа, не о качестве обучения в целом",
                "Числа прямых и обратных проходов обучателя выведены из договора, а не измерены приборно",
                "Отложенная проверка обобщения считается отдельной статьёй расхода, вне назначенного программой потолка"
            }
        });
        Beat("ARM_DONE");
    }

    /// <summary>A fresh loading of the saved state in a separate process without training.</summary>
    public static void VerifyRestore(string repositoryRoot, string checkpointPath, string lessonsPath,
        string lessonsSha256, int expectedRows, string outputPath, CancellationToken cancellationToken)
    {
        using var self = Process.GetCurrentProcess();
        // The lessons are read by the same parse: the expected one is built independently of the checked one.
        var rows = Require(CodeDocumentationSimulationDpoExperiment.Inspect(
            lessonsPath, lessonsSha256, expectedRows, SimulationDpoDomain.CodeDocumentation));
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, repositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null)
            throw new InvalidOperationException("P126_RESTORE_CONFIG_UNVERIFIED: " + verified.ErrorCode);
        var options = verified.Value;
        var lora = options.StartRequest.LoraConfig
            ?? throw new InvalidOperationException("P126_RESTORE_LORA_MISSING");

        // A new instance: the base point, then the saved state of the arm.
        var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
            options.StartRequest, cancellationToken);
        if (!loaded.IsSuccess || loaded.Value is null)
            throw new InvalidOperationException("P126_RESTORE_START_FAILED: " + loaded.ErrorCode);
        var model = loaded.Value.Model;
        string validationNote;
        using (var stream = File.OpenRead(checkpointPath))
        {
            var valid = LlmModel.ValidateFullCheckpointArtifact(stream, model.Config,
                new FullCheckpointLoraTopology(lora.Rank, lora.TargetModules), stream.Length, cancellationToken);
            validationNote = valid.IsSuccess && valid.Value == true
                ? "FULL_CHECKPOINT_ARTIFACT_VALID"
                : "VALIDATION_REFUSED:" + valid.ErrorCode;
            if (!valid.IsSuccess || valid.Value != true)
                throw new InvalidOperationException("P126_RESTORE_ARTIFACT_INVALID: " + valid.ErrorCode);
            stream.Position = 0;
            model.LoadCheckpoint(stream);
        }

        // Zero trainings in the reader: not a single optimizer step is called here.
        IReadOnlyList<int> Encode(string text) => options.Tokenizer.Encode(text);
        var panel = Panel(model, rows, Encode);

        WriteNew(outputPath, new
        {
            experiment = ExperimentId,
            mode = "FRESH_LOAD_IN_SEPARATE_PROCESS",
            process_id = self.Id,
            utc = DateTimeOffset.UtcNow,
            checkpoint = new { path = checkpointPath, sha256 = HashFile(checkpointPath), bytes = new FileInfo(checkpointPath).Length },
            artifact_validation = validationNote,
            trainings_executed_in_this_reader = 0,
            optimizer_steps_executed_in_this_reader = 0,
            lessons = new { path = lessonsPath, sha256 = lessonsSha256, ids = rows.Select(x => x.Id).ToArray() },
            panel,
            note = "Ответы принадлежат новому загруженному экземпляру; живой объект после обучения подписан отдельно."
        });
    }

    /// <summary>The readings of the untrained base point: zero training steps.</summary>
    public static void UntrainedBaseline(string repositoryRoot, string lessonsPath, string lessonsSha256,
        int expectedRows, string? heldOutPath, string? heldOutSha256, string outputPath,
        CancellationToken cancellationToken)
    {
        using var self = Process.GetCurrentProcess();
        var rows = Require(CodeDocumentationSimulationDpoExperiment.Inspect(
            lessonsPath, lessonsSha256, expectedRows, SimulationDpoDomain.CodeDocumentation));
        var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch
        {
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true",
            "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256,
            _ => null
        }, repositoryRoot, cancellationToken);
        if (!verified.IsSuccess || verified.Value is null)
            throw new InvalidOperationException("P126_BASELINE_CONFIG_UNVERIFIED: " + verified.ErrorCode);
        var options = verified.Value;

        // The base point without an overlay of the trained start: this is the untrained arm.
        var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart(
            options.StartRequest, cancellationToken);
        if (!loaded.IsSuccess || loaded.Value is null)
            throw new InvalidOperationException("P126_BASELINE_START_FAILED: " + loaded.ErrorCode);
        var parent = loaded.Value.ParentManifest;
        if (parent is null || parent.WeightsSha256 != B0WeightsSha256)
            throw new InvalidOperationException("P126_BASELINE_IDENTITY_MISMATCH");
        var model = loaded.Value.Model;

        IReadOnlyList<int> Encode(string text) => options.Tokenizer.Encode(text);
        var panel = Panel(model, rows, Encode);
        object? heldOut = null;
        if (heldOutPath is not null && heldOutSha256 is not null)
            heldOut = HeldOutProbe(model, heldOutPath, heldOutSha256, Encode, rows);

        WriteNew(outputPath, new
        {
            experiment = ExperimentId,
            mode = "UNTRAINED_BASE_POINT_ZERO_UPDATES",
            process_id = self.Id,
            utc = DateTimeOffset.UtcNow,
            base_point = new { weights_sha256 = parent.WeightsSha256, manifest_sha256 = parent.ManifestSha256 },
            dpo_updates_executed = 0,
            qualified_start_loaded = false,
            lessons = new { path = lessonsPath, sha256 = lessonsSha256, ids = rows.Select(x => x.Id).ToArray() },
            panel,
            heldout_probe = heldOut,
            note = "Необученное плечо для стадии память-против-обобщения: строки, которые и оно отвечает верно, обобщения не доказывают."
        });
    }

    // ── The panel of readings ──────────────────────────────────────────────────

    /// <summary>One row of readings over one lesson.</summary>
    public sealed record LessonReading(
        string LessonId, int PromptTokens, int ResponseTokens, int CorrectTokens, int Denominator,
        bool WholeResponseExact, double ChosenNll, double ChosenMeanGoldRank, double RejectedNll,
        double MarginChosenOverRejected);

    /// <summary>The readings over all lessons of one state.</summary>
    public sealed record PanelReading(int CorrectTokensTotal, int DenominatorTotal, int WholeExactCount,
        IReadOnlyList<LessonReading> Lessons, object ConfidenceSeparation);

    // A teacher-forced reading: how many characters of the right answer are guessed and
    // how much the right answer is preferred to the rejected one.
    private static PanelReading Panel(LlmModel model, IReadOnlyList<SimulationDpoInputRow> rows,
        Func<string, IReadOnlyList<int>> encode)
    {
        var records = new List<LessonReading>();
        foreach (var row in rows)
        {
            var prompt = encode(row.Prompt);
            var chosen = encode(row.Chosen);
            var rejected = encode(row.Rejected);
            var good = Score(model, prompt, chosen);
            var bad = Score(model, prompt, rejected);
            records.Add(new LessonReading(
                row.Id, prompt.Count, chosen.Count, good.Correct, good.Count,
                good.Correct == good.Count, -good.MeanLogProbability, good.MeanRank,
                -bad.MeanLogProbability, good.MeanLogProbability - bad.MeanLogProbability));
        }
        // Whether the confidence separates the right from the wrong is a question with a number and not a belief.
        var separation = ConfidenceSeparation(records);
        return new PanelReading(records.Sum(x => x.CorrectTokens), records.Sum(x => x.Denominator),
            records.Count(x => x.WholeResponseExact), records, separation);
    }

    // The confidence is not a threshold of trust: we check whether it tells right and wrong answers apart.
    private static object ConfidenceSeparation(IReadOnlyList<LessonReading> records)
    {
        var right = records.Where(x => x.WholeResponseExact).ToArray();
        var wrong = records.Where(x => !x.WholeResponseExact).ToArray();
        if (right.Length == 0 || wrong.Length == 0)
            return new
            {
                separable = (bool?)null,
                reason = "в этом состоянии нет одновременно верных и неверных ответов, разделение не измеримо",
                exact_count = right.Length,
                not_exact_count = wrong.Length,
                min_confidence_among_exact = right.Length == 0 ? (double?)null : right.Min(x => -x.ChosenNll),
                max_confidence_among_not_exact = wrong.Length == 0 ? (double?)null : wrong.Max(x => -x.ChosenNll)
            };
        var worstRight = right.Min(x => -x.ChosenNll);
        var bestWrong = wrong.Max(x => -x.ChosenNll);
        return new
        {
            separable = worstRight > bestWrong,
            gap = worstRight - bestWrong,
            exact_count = right.Length,
            not_exact_count = wrong.Length,
            min_confidence_among_exact = worstRight,
            max_confidence_among_not_exact = bestWrong,
            reason = "положительный разрыв означает, что уверенность отделила верные ответы от неверных на этом наборе"
        };
    }

    private readonly record struct Reading(int Correct, int Count, double MeanLogProbability, double MeanRank);

    // The only place where the model is called by the meter; the counter grows here.
    private static Reading Score(LlmModel model, IReadOnlyList<int> prompt, IReadOnlyList<int> response)
    {
        var ids = prompt.Concat(response).ToArray();
        var tensor = new Tensor(ids.Select(x => (float)x).ToArray(), new TensorShape(1, ids.Length));
        var logits = model.Forward(tensor, training: false);
        _diagnosticForwards++;
        var vocab = model.Config.VocabSize;
        var correct = 0;
        double logProbabilitySum = 0;
        double rankSum = 0;
        for (var k = 0; k < response.Count; k++)
        {
            // The shift of the position is the same as in the original panel: the prediction of the k-th character of the answer.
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

    // ── The threshold of degeneration ──────────────────────────────────────────────────────

    // What a constant answer would give on all lessons. Not a single call of the model:
    // only a comparison of the characters of the reference strings with each other.
    private static object ConstantAnswerCeiling(IReadOnlyList<SimulationDpoInputRow> rows,
        Func<string, IReadOnlyList<int>> encode)
    {
        // The candidates come only from the reference admissible answers of the lessons, the accepted and the rejected ones.
        var candidates = new List<(string Source, string Text)>();
        foreach (var row in rows)
        {
            candidates.Add(("chosen:" + row.Id, row.Chosen));
            candidates.Add(("rejected:" + row.Id, row.Rejected));
        }
        var gold = rows.Select(r => encode(r.Chosen)).ToArray();
        var denominator = gold.Sum(x => x.Count);
        var results = new List<object>();
        foreach (var (source, text) in candidates.DistinctBy(x => x.Text))
        {
            var constant = encode(text);
            var correct = 0;
            var exact = 0;
            for (var r = 0; r < gold.Length; r++)
            {
                var g = gold[r];
                var hits = 0;
                // A match by positions: so many characters a constant answer would guess.
                for (var k = 0; k < g.Count && k < constant.Count; k++) if (constant[k] == g[k]) hits++;
                correct += hits;
                if (constant.Count == g.Count && hits == g.Count) exact++;
            }
            results.Add(new
            {
                candidate_source = source,
                candidate_sha256 = HashText(text),
                candidate_tokens = constant.Count,
                whole_exact_hits = exact,
                correct_token_total = correct,
                denominator_total = denominator,
                share_of_denominator = denominator == 0 ? 0d : (double)correct / denominator
            });
        }
        var best = results.Cast<dynamic>().Max(x => (int)x.correct_token_total);
        return new
        {
            model_calls_used = 0,
            candidates_taken_from = "только эталонные принятые и отвергнутые ответы самих уроков",
            no_candidate_from_model_output = true,
            lessons = rows.Count,
            denominator_total = denominator,
            best_constant_correct_token_total = best,
            best_constant_whole_exact = results.Cast<dynamic>().Max(x => (int)x.whole_exact_hits),
            candidates = results
        };
    }

    // ── A memory against a generalization ───────────────────────────────────────────────

    // Held-out rows of the same law that are not in the training of this experiment.
    private static object HeldOutProbe(LlmModel model, string path, string expectedSha256,
        Func<string, IReadOnlyList<int>> encode, IReadOnlyList<SimulationDpoInputRow> trained)
    {
        var actual = HashFile(path);
        if (actual != expectedSha256) throw new InvalidOperationException("P126_HELDOUT_CHANGED");
        var trainedIds = trained.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        var trainedPrompts = trained.Select(x => x.Prompt).ToHashSet(StringComparer.Ordinal);
        var records = new List<object>();
        var exactCount = 0;
        foreach (var line in File.ReadAllLines(path, new UTF8Encoding(false, true)))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            using var document = JsonDocument.Parse(line);
            var node = document.RootElement;
            var id = node.GetProperty("id").GetString()!;
            var prompt = node.GetProperty("prompt").GetString()!;
            var chosen = node.GetProperty("chosen").GetString()!;
            var rejected = node.GetProperty("rejected").GetString()!;
            // A held-out row must not be a training one either by the name or by the prompt.
            if (trainedIds.Contains(id) || trainedPrompts.Contains(prompt))
                throw new InvalidOperationException("P126_HELDOUT_OVERLAPS_TRAIN:" + id);
            var good = Score(model, encode(prompt), encode(chosen));
            var bad = Score(model, encode(prompt), encode(rejected));
            var isExact = good.Correct == good.Count;
            if (isExact) exactCount++;
            records.Add(new
            {
                lesson_id = id,
                in_training_set = false,
                correct_tokens = good.Correct,
                denominator = good.Count,
                whole_response_exact = isExact,
                chosen_nll = -good.MeanLogProbability,
                margin_chosen_over_rejected = good.MeanLogProbability - bad.MeanLogProbability
            });
        }
        return new
        {
            path,
            sha256 = actual,
            rows = records.Count,
            whole_exact_count = exactCount,
            accounted_separately_from_programme_ceiling = true,
            note = "строки того же закона, которых в обучении этого опыта нет; обобщение доказывает только их улучшение",
            rows_detail = records
        };
    }

    // ── Small helpers ──────────────────────────────────────────────────────────

    private sealed record ParameterState(string Hash, bool IsBase);

    // A named snapshot of all weights: name -> fingerprint, plus the mark of a base weight.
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

    // One fingerprint of the whole state: the names in a stable order, then their fingerprints.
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

    // The state of the optimizer by named fields and not by a tuple. The type of the portable
    // state lives in a foreign assembly and is not called by name here: we take it as
    // an object, and pass the step number as a separate number.
    private static object DescribeOptimizer(object state, int step) => new
    {
        step,
        serialized_sha256 = HashText(JsonSerializer.Serialize(state, Json))
    };

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static string HashText(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static void WriteNew(string path, object payload)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(stream, payload, Json);
    }

    private static T Require<T>(OperationResult<T> result) =>
        result.IsSuccess && result.Value is not null
            ? result.Value
            : throw new InvalidOperationException("P126_REQUIRED_RESULT_FAILED:" + result.ErrorCode);
}
