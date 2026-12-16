// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The admission bridge of experiment P02-PRIMARY-01.
//
// Why this file is needed at all. The method that issues the permit for changes
// (`DpoMutationAdmissionCapability.Issue`) is closed and visible only to the friends of the preference
// training assembly. The assembly of the experiment's host `P0201Experiment` is not a friend,
// so it cannot obtain the real trainer directly. This file
// is compiled INTO the local copy of continuous learning (the assembly name is exactly
// `ContinuousLearning`, which is a friend) and opens one
// public entry point to the outside. Through it the host lawfully goes through the whole admission
// chain of the product and obtains the real preference trainer.
//
// Not one check of the product is switched off, replaced or imitated here.
// A refusal of the product is returned to the outside as it is, with its own code and text.
//
// The logic of the two arms of the experiment itself is not here: the next slice writes it.

using System.Security.Cryptography; // Needed to create a new salt of the lawful training authority.
using System.Diagnostics;
using System.Text.Json;
using TrainingLoop.Optimizers;
using AgentInfrastructure; // The typed operation result OperationResult is taken from here.
using AgentInfrastructure.Logical; // The admission of training data and the materialiser of the prepared batch are taken from here.
using DPO; // The preference trainer, the parameter recipient and the execution profile live here.
using DPO.Models; // The rich preference pair and the exact pair material live here.
using LoRA; // The q/v adapters and the computation of the topology fingerprints for the random number generator live here.
using ModelServer; // The checked settings of the code documentation generation are read from here.
using Tokenizer; // The tokenizer is needed to materialise the prepared batch.
using TrainableRouter.Training; // The canonical loader of the saved model root is taken from here.
using TransformerModel; // The model itself and its snapshot of the random number generator state live here.

namespace ContinuousLearning; // The namespace of the copy of continuous learning: only this way are the internal members of preference training visible.

/// <summary>
/// The material of one preference pair that the host of the experiment passes to the bridge.
/// This is exactly the data from which the bridge itself builds the rich pair with its provenance.
/// </summary>
/// <param name="LessonId">The identifying name of the lesson; it does not get into the training and is needed only for the report.</param>
/// <param name="Prompt">The prompt of the lesson, the common part of both sides of the pair.</param>
/// <param name="Chosen">The preferred side of the pair.</param>
/// <param name="Rejected">The rejected side of the pair.</param>
/// <param name="DomainTag">The name of the pair's domain, for example code documentation.</param>
/// <param name="SourceSha256">The real fingerprint of the pair's source: 64 characters in lower-case hexadecimal form.</param>
public sealed record P0201PreferencePairMaterial( // A public record: the host of the experiment assembles it itself and passes it to the bridge.
    string LessonId, // The identifying name of the lesson for the human report.
    string Prompt, // The text of the lesson's prompt.
    string Chosen, // The text of the preferred side.
    string Rejected, // The text of the rejected side.
    string DomainTag, // The name of the pair's domain.
    string SourceSha256); // The fingerprint of the source that gets into the provenance data.

/// <summary>
/// The outcome of one real step of preference training performed through the admission chain.
/// It records the fact that the permit was issued, the fact that the trainer was created and the measured numbers of the step.
/// </summary>
public sealed record P0201PreferenceStepOutcome( // A public record of the outcome: the host of the experiment reads it.
    string RunId, // The run identifier of the arm under which the lease was taken.
    bool MutationAdmissionIssued, // True if the lease really issued the permit for changes.
    bool TrainerCreated, // True if the preference trainer was really created with this permit.
    int OptimizerStepBefore, // The step number of the preference optimizer before the update; for a fresh trainer it is zero.
    int OptimizerStepAfter, // The step number of the preference optimizer after the update.
    string PairDigestSha256, // The fingerprint of the exact pair material checked by the product.
    int PromptLength, // The length of the prompt in tokens according to the exact pair material.
    int ChosenLength, // The length of the preferred side in tokens.
    int RejectedLength, // The length of the rejected side in tokens.
    int SequenceLength, // The length of the aligned sequence of the batch.
    int AllowedParameterCount, // How many named parameters the execution profile allows to be changed.
    string TopologySha256, // The topology fingerprint with which the random number generator snapshot is signed.
    string LoraConfigurationSha256, // The fingerprint of the adapter settings with which the same snapshot is signed.
    string CheckpointDirectory, // The folder where the checkpoint observer put the state of the optimizer and the generator.
    DpoMetrics Metrics); // The real metrics of the step returned by the product's trainer itself.

/// <summary>
/// The outcome of a WHOLE arm of the experiment: one admission chain passed and real steps
/// of preference training performed in a row on one and the same trainer.
/// </summary>
public sealed record P0201ArmPreferenceOutcome( // A public record of the arm's outcome: the host of the experiment reads it.
    string RunId, // The run identifier of the arm under which the lease was taken.
    bool MutationAdmissionIssued, // True if the lease really issued the permit for changes.
    bool TrainerCreated, // True if the preference trainer was really created with this permit.
    int OptimizerStepBefore, // The step number of the preference optimizer before the first update of the arm.
    int OptimizerStepAfter, // The step number of the preference optimizer after the last update of the arm.
    int PairCount, // How many pairs went into each step of this arm.
    IReadOnlyList<string> PairDigests, // The fingerprints of the exact material of each pair checked by the product.
    int AllowedParameterCount, // How many named parameters the execution profile allows to be changed.
    string TopologySha256, // The topology fingerprint with which the random number generator snapshot is signed.
    string LoraConfigurationSha256, // The fingerprint of the adapter settings with which the same snapshot is signed.
    string CheckpointDirectory, // The folder where the checkpoint observer put the state of each step.
    IReadOnlyList<DpoMetrics> StepMetrics, // The real metrics of each step in order.
    int PairPresentations); // How many pair presentations in all the trainer received in this arm.

public sealed record P0201DpoStepObservation(int Update, int InputOptimizerStep, int OutputOptimizerStep,
    DpoMetrics? Metrics, DpoStepVectorTimingSnapshot Timing, DateTimeOffset Started,
    DateTimeOffset Finished, double WallMs, double CpuMs, long AllocatedBytes);

/// <summary>
/// The admission bridge: the only place through which the host of experiment P02-PRIMARY-01
/// lawfully obtains the real preference trainer with the permit for changes.
/// </summary>
public static class P0201DpoAdmissionBridge // A static class: the bridge has no state of its own between calls.
{
    /// <summary>The name of the experiment; it is part of the default run identifier.</summary>
    public const string ExperimentId = "P02-PRIMARY-01"; // The constant name of the experiment for the reports and the run identifiers.

    // The pins of the canonical starting point are the same as in the neighbouring experiments of this family.
    private const string ConfigSha256 = "e1f960b8c7d883f84c9b4e55d24c7284794cee2fecfd71beac5835d199746f40"; // The fingerprint of the settings file of the documentation generation.
    private const string B0WeightsSha256 = "a65887cc9d97c793d00e77632013adeba5e2d36efd7e6cebe7e49ba8a9b37911"; // The fingerprint of the weights of the published base point.
    private const string B0ManifestSha256 = "c5f4f7da80f427b8e9aac1dabded5849f0cbc6cb444b99d2bf7daac44ec0246d"; // The fingerprint of the description of the published base point.

    /// <summary>The refusal code when the host passed empty or incomplete pair material to the bridge.</summary>
    public const string PairMaterialInvalidErrorCode = "P0201_PAIR_MATERIAL_INVALID"; // The single refusal code for incorrect input material.

    /// <summary>The refusal code when the checkpoint folder already exists: a repeated run is forbidden.</summary>
    public const string CheckpointDirectoryExistsErrorCode = "P0201_CHECKPOINT_DIRECTORY_EXISTS"; // The single refusal code for a folder already taken.

    /// <summary>The refusal code when the admission chain was interrupted by an exception thrown by the product.</summary>
    public const string BridgeRefusedErrorCode = "P0201_ADMISSION_BRIDGE_REFUSED"; // The single refusal code for an exception inside the chain.

    /// <summary>
    /// Loads the canonical starting point of the product: the trainable model, a separate frozen
    /// reference, the tokenizer, the adapter settings and the seed authority. The host of the experiment cannot do this itself,
    /// because the loader lies behind the same assembly boundary as the rest of the chain.
    /// </summary>
    public static OperationResult<SimulationDpoModelContext> LoadCanonicalModels( // The public loader: it returns a ready set of models or a refusal.
        string repositoryRoot, // The root of the product repository from which the settings are counted.
        CancellationToken cancellationToken) // The cancellation token: a long load must be able to be interrupted.
    {
        try // The whole loader is wrapped: a refusal goes out and not an exception.
        {
            if (string.IsNullOrWhiteSpace(repositoryRoot)) // An empty repository root is an error of the caller.
                return OperationResult<SimulationDpoModelContext>.Fail( // A typed refusal is returned without an exception.
                    "Корень хранилища продукта обязателен.", PairMaterialInvalidErrorCode); // The text in human terms plus the refusal code.

            var verified = CodeDocumentationGenerationConfiguration.ReadVerified(name => name switch // The settings are read by the product's checking read.
            {
                "XIIGEN_CODE_DOCUMENTATION_GENERATION_ENABLED" => "true", // The flag that the documentation generation is switched on.
                "XIIGEN_CODE_DOCUMENTATION_GENERATION_CONFIG_SHA256" => ConfigSha256, // The pin of the settings file's fingerprint.
                _ => null // The bridge needs no other environment variable.
            }, repositoryRoot, cancellationToken); // The repository root and the cancellation token are passed to the product as they are.

            if (!verified.IsSuccess || verified.Value is null) // If the product refused at the check of the settings, the refusal is not hidden.
                return verified.MapError<SimulationDpoModelContext>(); // The code and the text of the product's refusal go out verbatim.

            var options = verified.Value; // The checked settings: the tokenizer and the start request are taken from them.
            var lora = options.StartRequest.LoraConfig; // The settings of the q/v adapters applied to the model.
            var seeds = options.StartRequest.AdapterSeedAuthority; // The seed authority of the adapters: it signs the random number generator snapshot.

            if (lora is null || seeds is null) // Without the adapter settings or the seed authority the admission chain is impossible.
                return OperationResult<SimulationDpoModelContext>.Fail( // An honest refusal is returned and not a fake value.
                    "Проверенная настройка не содержит настройки адаптеров или власти зерён.", // The human-readable reason for the refusal.
                    PairMaterialInvalidErrorCode); // The refusal code of the bridge.

            CodeDocumentationRepositoryOwnedModelCheckpointStart Load() // A local function: one call gives one independent loaded start.
            {
                var loaded = CodeDocumentationRepositoryOwnedModelCheckpointStartService.PrepareStart( // The canonical loader of the saved product root.
                    options.StartRequest, cancellationToken); // The start request and the cancellation token are passed as they are.
                if (!loaded.IsSuccess || loaded.Value is null) // A refusal of the loader turns into an exception locally.
                    throw new InvalidOperationException(loaded.ErrorCode + ":" + loaded.ErrorMessage); // The code and the text are kept in full.
                var parent = loaded.Value.ParentManifest; // The description of the parent checkpoint: the identity of the start is compared by it.
                if (parent is null || parent.WeightsSha256 != B0WeightsSha256 || parent.ManifestSha256 != B0ManifestSha256) // The start must be exactly the published base point.
                    throw new InvalidOperationException("P0201_BASE_IDENTITY_MISMATCH"); // Otherwise the experiment would run on a foreign start.
                return loaded.Value; // The whole loaded start is given out together with its description.
            }

            var policyStart = Load(); // The first loaded start is the trainable policy model.
            var referenceStart = Load(); // The second loaded start is an independent reference, it will be frozen.
            var policy = policyStart.Model; // The policy model itself.
            var reference = referenceStart.Model; // The reference model itself.
            foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is frozen: no gradients are computed for it.

            var weightsPath = Path.GetFullPath(Path.Combine(repositoryRoot, // The full path to the weights file of the base point.
                policyStart.ParentManifest!.RepositoryRelativeWeightsPath)); // The relative path is taken from the description of the loaded start itself.

            return OperationResult<SimulationDpoModelContext>.Ok(new SimulationDpoModelContext( // Success: the product set of models is assembled.
                policy, // The trainable policy model.
                reference, // The frozen reference.
                options.Tokenizer, // The product's tokenizer, without a replacement.
                lora, // The adapter settings.
                seeds, // The seed authority of the adapters.
                weightsPath, // The path to the original weights of the base point.
                B0WeightsSha256, // The fingerprint of these weights.
                token => { token.ThrowIfCancellationRequested(); return Load().Model; })); // The same loader creates a fresh copy for reading back.
        }
        catch (Exception error) // Any exception of the loader turns into an honest refusal.
        {
            return OperationResult<SimulationDpoModelContext>.Fail( // A refusal instead of a thrown exception.
                error.GetType().Name + ": " + error.Message, BridgeRefusedErrorCode); // The type and the text of the exception are kept in full.
        }
    }

    /// <summary>
    /// A convenient overload: the same step of preference training, but the models are taken
    /// from the product set already loaded.
    /// </summary>
    public static OperationResult<P0201PreferenceStepOutcome> RunSinglePreferenceUpdate( // An overload for a host that already holds a set of models.
        SimulationDpoModelContext models, // The ready product set: the policy, the reference, the tokenizer, the adapters, the seeds.
        P0201PreferencePairMaterial pair, // The material of one preference pair.
        string armRunId, // The run identifier of the arm: the lease is taken under it.
        string checkpointDirectory, // The folder where the observer will put the state of the optimizer and the generator.
        CancellationToken cancellationToken) // The cancellation token.
        => models is null // An empty set of models is an error of the caller.
            ? OperationResult<P0201PreferenceStepOutcome>.Fail( // An honest refusal is returned.
                "Набор моделей обязателен.", PairMaterialInvalidErrorCode) // The human-readable reason plus the code.
            : RunSinglePreferenceUpdate(models.Policy, models.Reference, models.Tokenizer, // Otherwise the main entry point is called.
                models.LoraConfig, models.Seeds, pair, armRunId, checkpointDirectory, cancellationToken); // The other parts of the set are passed as they are.

    /// <summary>
    /// THE PUBLIC ENTRY POINT OF THE BRIDGE. It performs the whole admission chain of the product and one
    /// real step of preference training, after which it always releases
    /// the lease and closes the lifetime of the authority.
    ///
    /// The steps of the chain are exactly those described in the training programs of the project:
    /// 1) a rich preference pair with the source fingerprint, the provenance data
    ///    and the authorship of each side -> the admission check of the training data;
    /// 2) the projection of the pair's content onto the training authority and the materialisation of the prepared
    ///    batch by the tokenizer, with the capture and the check of the exact pair material;
    /// 3) the capture of the parameter recipient (the q/v adapters) and of the execution profile;
    /// 4) a new salt of 32 bytes, the creation of the training authority of the lawful teacher and the issue
    ///    of the server authority with its batch checks, its seal and the check callbacks;
    /// 5) the taking of a lease under the run identifier of the arm and the issue of the permit for changes;
    /// 6) the creation of the trainer through the factory for an adapter recipient with this permit,
    ///    the recipient, the profile, the checkpoint observer and the capture/restoration
    ///    of the random number generator state;
    /// 7) the call of the preference training step, then the closing of the lifetime and of the lease.
    /// </summary>
    public static OperationResult<P0201PreferenceStepOutcome> RunSinglePreferenceUpdate( // The main public entry point of the bridge.
        LlmModel policy, // The policy model: it is its adapters that the preference training step changes.
        LlmModel reference, // The unchanged reference model: the reference probability is computed by it.
        BpeTokenizer tokenizer, // The product's tokenizer for materialising the prepared batch.
        LoraConfig loraConfig, // The settings of the q/v adapters applied to the policy model.
        LoraPairRandomSeedAuthority seeds, // The seed authority of the adapters: it signs the random number generator snapshot.
        P0201PreferencePairMaterial pair, // The material of one preference pair.
        string armRunId, // The run identifier of the arm under which the lease is taken.
        string checkpointDirectory, // The checkpoint folder of this step.
        CancellationToken cancellationToken) // The cancellation token.
    {
        var live = true; // The lifetime of the server authority: while it is true, the authority can issue the permit.
        ServerOwnedLegalTrainingTeacherAdmissionLease? lease = null; // The lease is declared outside try so as to release it in finally.

        try // The whole admission chain is wrapped: a refusal goes out and not an exception.
        {
            // ── The check of the input data before any work with the model ───────────────────
            if (policy is null || reference is null || tokenizer is null || loraConfig is null || seeds is null) // Without any one of these parts the chain is impossible.
                return Refuse("Модель-политика, эталон, токенизатор, настройка адаптеров и власть зерён обязательны."); // An honest refusal instead of an exception.
            if (ReferenceEquals(policy, reference)) // The reference must be a separate copy, otherwise the training would spoil the baseline.
                return Refuse("Эталон обязан быть отдельной загруженной копией, а не той же моделью."); // A refusal with a human-readable reason.
            if (pair is null || string.IsNullOrEmpty(pair.Prompt) || string.IsNullOrEmpty(pair.Chosen) || string.IsNullOrEmpty(pair.Rejected)) // The pair must be complete.
                return Refuse("Материал пары обязан содержать непустые запрос, предпочитаемую и отвергаемую стороны."); // A refusal for an incomplete pair.
            if (pair.Chosen == pair.Rejected) // Matching sides are not a preference.
                return Refuse("Стороны пары совпадают: это не предпочтение."); // A refusal for a degenerate pair.
            if (string.IsNullOrWhiteSpace(pair.DomainTag)) // The provenance data needs the name of the domain.
                return Refuse("Имя предметной области пары обязательно."); // A refusal for the absence of a domain.
            if (!IsLowerHexSha256(pair.SourceSha256)) // The fingerprint of the source must be a real one and not free text.
                return Refuse("Отпечаток источника пары обязан быть 64 знаками строчного шестнадцатеричного вида."); // A refusal for an unfit fingerprint.
            if (string.IsNullOrWhiteSpace(armRunId)) // The lease is taken under the name of the arm's run.
                return Refuse("Идентификатор прогона плеча обязателен."); // A refusal for the absence of a run name.
            if (string.IsNullOrWhiteSpace(checkpointDirectory)) // The checkpoint observer needs a folder.
                return Refuse("Папка контрольных точек обязательна."); // A refusal for the absence of a folder.

            var checkpointRoot = Path.GetFullPath(checkpointDirectory); // The path is brought to its full form once.
            if (Directory.Exists(checkpointRoot) || File.Exists(checkpointRoot)) // A taken folder would mean a repeat of a step already performed.
                return OperationResult<P0201PreferenceStepOutcome>.Fail( // A refusal instead of a silent overwrite of a foreign result.
                    "Папка контрольных точек уже существует; разберитесь с прежним прогоном вместо повтора.", // The human-readable reason.
                    CheckpointDirectoryExistsErrorCode); // The refusal code of the bridge.

            foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is frozen before the parameter recipient is captured.

            // ── Step 1. The rich preference pair and the admission check of the training data ──
            var stamp = DateTimeOffset.UtcNow; // The single time mark of the pair: it is part of its provenance.
            var governance = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + pair.SourceSha256 }); // The data governance decision with the real fingerprint of the source.
            var rich = new[] // The rich pair is built with exactly the same product fields as in a product run.
            {
                new DpoPair(pair.Prompt, pair.Chosen, pair.Rejected, pair.DomainTag, stamp) // The text part of the pair plus the domain and the time mark.
                {
                    GovernanceDecision = governance, // The provenance data with the fingerprint of the source.
                    ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator), // The authorship of the preferred side: a deterministic generator.
                    RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator) // The authorship of the rejected side: the same kind of author.
                }
            };

            var admitted = TrainingDataGovernanceAdmission.Validate(rich); // The product's admission check of the training data: the licence, the quarantine, the evidence.
            if (!admitted.IsSuccess) // If the product did not admit the pair, the refusal is not hidden.
                return admitted.MapError<P0201PreferenceStepOutcome>(); // The product's code and text go out verbatim.

            // ── Step 2. The projection of the content onto the training authority and the materialisation of the batch ──
            var projected = DpoPairTrainingContentAuthority.Project(rich); // The content of the pair is projected into the neutral training authority.
            if (!projected.IsSuccess || projected.Value is null) // A refusal of the projection is returned as it is.
                return projected.MapError<P0201PreferenceStepOutcome>(); // The product's code and text are kept.
            var content = projected.Value; // The content batch for which the lease is taken later.

            var preferences = rich.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected) // The logical preference example for the materialiser.
            {
                ChosenAuthorKind = row.ChosenAuthorship!.AuthorKind, // The author kind of the preferred side is carried over without a change.
                RejectedAuthorKind = row.RejectedAuthorship!.AuthorKind // The author kind of the rejected side is carried over without a change.
            }).ToArray(); // The array of examples: here it always has one element.

            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer); // The materialisation of the prepared batch by the product's real tokenizer.
            if (!prepared.IsSuccess || prepared.Value is null) // A refusal of the materialiser is returned as it is.
                return prepared.MapError<P0201PreferenceStepOutcome>(); // The product's code and text are kept.
            var batches = prepared.Value; // The list of prepared batches.
            if (batches.Count != 1) // The bridge is designed for exactly one pair per call.
                return Refuse("Материализатор вернул не одну пачку: " + batches.Count); // A refusal with the observed number.

            var validated = DpoExactPairMaterial.CaptureAndValidate(batches[0].Batch, // The capture and the check of the exact pair material by the product.
                policy.Config.VocabSize, // The vocabulary size of the model: the permissible token numbers are checked by it.
                policy.Config.ContextLen, // The length of the attention window: the capacity of the batch is checked by it.
                tokenizer.ComputeStateSha256(), // The fingerprint of the tokenizer state: it binds the material to the vocabulary.
                DpoExactPairMaterial.Version); // The format version of the product's exact material.
            var material = validated.ExactMaterial; // The exact material itself: the lengths of the sides and the fingerprint of the pair.
            if (material is null) // Without the exact material the chain must not go further.
                return Refuse("Точный материал пары отсутствует после проверки."); // A refusal for the absence of the material.

            // ── Step 3. The parameter recipient and the execution profile ────────────────────
            var adapters = Enumerable.Range(0, policy.Blocks.Count) // All the blocks of the policy model are walked through.
                .SelectMany(block => loraConfig.TargetModules // For each block, all the outputs assigned by the settings.
                    .Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!)) // The really applied adapter of this output is taken.
                .ToArray(); // The array of q/v adapters, which are exactly the weights allowed to be changed.

            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, loraConfig); // The capture of the recipient: it checks the frozen base and the reference.
            var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings); // The capture of the execution profile: the versions of the material, the framing and the target, and the list of allowed parameters.

            // ── Step 4. A new salt, the training authority of the lawful teacher and the server authority ──
            var salt = RandomNumberGenerator.GetBytes(32); // A new salt of exactly 32 bytes: one for this call.
            var legalResult = LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt); // The training authority of the lawful teacher: an empty list of teachers and a zero budget of calls.
            if (!legalResult.IsSuccess || legalResult.Value is null) // A refusal to create the authority is returned as it is.
                return legalResult.MapError<P0201PreferenceStepOutcome>(); // The product's code and text are kept.
            var legal = legalResult.Value; // The created training authority: its checks and seals are passed on.

            var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue( // Issuing the server authority on top of the training one.
                legal.ValidateBatch, // The check of the provenance batch is a real one, from the training authority.
                () => live, // The flag of the live lifetime: after the closing the authority stops issuing the permit.
                null, // There is no concurrency observer for tests here.
                legal.SealLogicalCapabilityReplay, // The replay seal of the logical capability.
                legal.VerifyLogicalCapabilityReplay, // The check of the replay seal.
                legal.SealLogicalCapabilityExecutableManifest, // The seal of the capability's executable manifest.
                legal.VerifyLogicalCapabilityExecutableManifest, // The check of the executable manifest's seal.
                legal.ValidateBatch); // The check of the batch bound to the content.

            // ── Step 5. The lease under the run identifier of the arm and the permit for changes ──
            var leaseResult = ((IServerOwnedDpoTrainingLeaseBroker)authority) // The server authority acts as the lease broker.
                .AcquireCodeDocumentationTrainingLease(content, armRunId); // The lease is taken for the exact content and the exact name of the arm's run.
            if (!leaseResult.IsSuccess || leaseResult.Value is null) // A refusal of the lease is returned as it is.
                return leaseResult.MapError<P0201PreferenceStepOutcome>(); // The product's code and text are kept.
            lease = leaseResult.Value; // The lease is remembered: the finally block must release it.

            var mutationResult = lease.IssueDpoTrainerMutationAdmissionCapability(); // Only a live lease can issue the trainer's permit for changes.
            if (!mutationResult.IsSuccess || mutationResult.Value is null) // A refusal to issue the permit is returned as it is.
                return mutationResult.MapError<P0201PreferenceStepOutcome>(); // The product's code and text are kept.
            var mutation = mutationResult.Value; // The obtained permit: without it the trainer will not be created.

            // ── Step 6. The trainer through the factory for an adapter recipient ─────────────
            var donorRandom = LoadVerifiedDonorRandomState();
            var topology = donorRandom.TopologySha256;
            var loraIdentity = donorRandom.LoraConfigurationSha256;

            Directory.CreateDirectory(Path.GetDirectoryName(checkpointRoot)!); // The parent folder is created in advance, otherwise its own folder will not be created.
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(checkpointRoot); // The checkpoint folder is created with owner-only rights.

            var observer = new DpoTrainerPublicationObserver // The checkpoint observer: it saves the state of the optimizer and the generator before the final publication.
            {
                BeforePolicyFinalMove = bundle => // It is called before the final move of the policy weights.
                {
                    var saved = RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack( // The optimizer state is written and read back at once.
                        checkpointRoot, bundle.Step, bundle.OptimizerState, cancellationToken); // The folder, the step number and the state itself are passed to the owner of the file.
                    if (!saved.IsSuccess) // A failed write must roll back the trainer's publication.
                        throw new InvalidOperationException(saved.ErrorCode + ":" + saved.ErrorMessage); // The code and the text of the refusal are kept in full.
                    if (bundle.RandomState is null) // Without the generator snapshot a continuation of the training would be impossible.
                        throw new InvalidOperationException("P0201_RANDOM_STATE_MISSING"); // The generator state must not be lost silently.
                    var random = RepositoryOwnedDpoRandomStateFile.WriteCreateNew( // The generator snapshot is written as a separate create-new file.
                        Path.Combine(checkpointRoot, RepositoryOwnedDpoRandomStateFile.BuildFileName(bundle.Step)), // The file name is built by the owner of the format itself.
                        bundle.RandomState); // The snapshot itself is passed as it is.
                    if (!random.IsSuccess) // A failed write of the snapshot also rolls back the publication.
                        throw new InvalidOperationException(random.ErrorCode + ":" + random.ErrorMessage); // The code and the text of the refusal are kept in full.
                }
            };

            var trainer = DpoTrainer.CreateForProjectLora( // The trainer factory for the project's adapter recipient.
                policy, // The trainable policy model.
                reference, // The frozen reference.
                checkpointRoot, // The checkpoint folder of this step.
                mutation, // The very permit for changes issued by the live lease.
                recipient, // The captured parameter recipient.
                profile, // The captured execution profile.
                null, // There is no proof of continuing a former run here: the trainer begins from a fresh state.
                observer, // The checkpoint observer.
                step => policy.CaptureRandomState(topology, loraIdentity, step), // The capture of the random number generator state at each step.
                state => policy.RestoreRandomState(state, new(topology, loraIdentity))); // The restoration of the same state on a rollback.

            var stepBefore = trainer.ExportOptimizerState().Step; // The optimizer step number before the update; for a fresh trainer it is zero.

            // ── Step 7. A real step of preference training ───────────────────────────────────
            cancellationToken.ThrowIfCancellationRequested(); // The last cancellation point before the weights are changed.
            var metrics = trainer.StepVector(new[] { batches[0] }, stepBefore + 1); // One real step of preference training on this pair.
            var stepAfter = trainer.ExportOptimizerState().Step; // The optimizer step number after the update.

            return OperationResult<P0201PreferenceStepOutcome>.Ok(new P0201PreferenceStepOutcome( // Success: the outcome of the step is assembled.
                armRunId, // The name of the arm's run under which the lease was taken.
                true, // The permit for changes was really issued: without it the trainer would not have been created.
                true, // The trainer was really created by this factory with this permit.
                stepBefore, // The optimizer step number before the update.
                stepAfter, // The optimizer step number after the update.
                material.DigestSha256, // The fingerprint of the checked exact pair material.
                material.PromptLength, // The length of the prompt in tokens.
                material.ChosenLength, // The length of the preferred side in tokens.
                material.RejectedLength, // The length of the rejected side in tokens.
                material.SequenceLength, // The length of the aligned sequence.
                profile.AllowedParameterMap.Count, // How many named parameters may be changed.
                topology, // The topology fingerprint.
                loraIdentity, // The fingerprint of the adapter settings.
                checkpointRoot, // The folder where the observer put the state.
                metrics)); // The real metrics of the step from the trainer itself.
        }
        catch (DpoMutationAdmissionException admission) // A separate case: the product refused exactly the permit for changes.
        {
            return OperationResult<P0201PreferenceStepOutcome>.Fail( // The refusal is returned with the product's own code.
                admission.Message, admission.ErrorCode); // The product's text and code are kept verbatim.
        }
        catch (Exception error) // Any other exception of the chain is not hidden either.
        {
            return OperationResult<P0201PreferenceStepOutcome>.Fail( // A refusal instead of an exception thrown to the outside.
                error.GetType().Name + ": " + error.Message, BridgeRefusedErrorCode); // The type and the text of the exception are kept in full.
        }
        finally // The release is mandatory on any outcome, including a refusal and a cancellation.
        {
            live = false; // The lifetime of the server authority is closed: it will issue no new permits any more.
            lease?.Dispose(); // The lease is released if it was taken at all.
        }
    }

    /// <summary>
    /// THE PUBLIC ENTRY POINT OF AN ARM OF THE EXPERIMENT. The very same admission chain as above,
    /// but passed ONCE for the whole arm: inside one live lease exactly
    /// <paramref name="updateCount"/> real steps of preference training are performed,
    /// and each step presents the WHOLE set of pairs to the trainer at once.
    ///
    /// Why exactly this form is needed and not a repeated call of the one-step entry point:
    /// a repeated call would each time create a NEW trainer with a fresh optimizer,
    /// that is, four independent first steps instead of one training trajectory of
    /// four steps. The passport of the experiment assigns exactly a trajectory, so the trainer,
    /// its optimizer and its step counter live from the beginning of the arm to its end.
    ///
    /// Not one check of the product is switched off or weakened here: steps 1-7
    /// repeat the one-step path verbatim, only the number of step calls changes.
    /// </summary>
    public static OperationResult<P0201ArmPreferenceOutcome> RunArmPreferenceUpdates( // The entry point of the arm: one lease, several steps.
        LlmModel policy, // The policy model of the arm: it is its adapters that are changed.
        LlmModel reference, // The frozen reference of the arm: the reference probability is computed by it.
        BpeTokenizer tokenizer, // The product's tokenizer for materialising the prepared batches.
        LoraConfig loraConfig, // The settings of the q/v adapters applied to the policy model.
        LoraPairRandomSeedAuthority seeds, // The seed authority of the adapters: it signs the random number generator snapshot.
        IReadOnlyList<P0201PreferencePairMaterial> pairs, // The material of all the pairs of the arm; each step sees them all.
        int updateCount, // How many real steps of preference training to perform in this arm.
        string armRunId, // The run identifier of the arm under which the lease is taken.
        string checkpointDirectory, // The checkpoint folder of this arm.
        string stateDirectory,
        AdamWPortableState optimizerState,
        LlmModelRandomStateSnapshot randomState,
        Action<P0201DpoStepObservation> observeStep,
        CancellationToken cancellationToken) // The cancellation token.
    {
        if (updateCount < 1)
            return RefuseArm("Число шагов обучения предпочтению обязано быть не меньше одного.");
        return WithRestoredTrainer(policy, reference, tokenizer, loraConfig, seeds, pairs,
            armRunId, checkpointDirectory, stateDirectory, optimizerState, randomState,
            (trainer, batches) => RunUpdates(trainer, batches, updateCount, observeStep, cancellationToken),
            cancellationToken);
    }

    public static OperationResult<P0201ArmPreferenceOutcome> RestoreArmStateOnly(
        LlmModel policy, LlmModel reference, BpeTokenizer tokenizer, LoraConfig loraConfig,
        LoraPairRandomSeedAuthority seeds, IReadOnlyList<P0201PreferencePairMaterial> pairs,
        string runId, string receiptDirectory, string stateDirectory,
        AdamWPortableState optimizerState, LlmModelRandomStateSnapshot randomState,
        CancellationToken cancellationToken)
        => WithRestoredTrainer(policy, reference, tokenizer, loraConfig, seeds, pairs,
            runId, receiptDirectory, stateDirectory, optimizerState, randomState,
            ReadbackOnly, cancellationToken);

    // The recovery callback cannot invoke a training/inference API: it only ends the shared handoff.
    private static IReadOnlyList<DpoMetrics> ReadbackOnly(DpoTrainer trainer, IReadOnlyList<DpoVectorBatch> batches)
        => Array.Empty<DpoMetrics>();

    private static OperationResult<P0201ArmPreferenceOutcome> WithRestoredTrainer(
        LlmModel policy, LlmModel reference, BpeTokenizer tokenizer, LoraConfig loraConfig,
        LoraPairRandomSeedAuthority seeds, IReadOnlyList<P0201PreferencePairMaterial> pairs,
        string armRunId, string checkpointDirectory, string stateDirectory,
        AdamWPortableState optimizerState, LlmModelRandomStateSnapshot randomState,
        Func<DpoTrainer, IReadOnlyList<DpoVectorBatch>, IReadOnlyList<DpoMetrics>> afterRestore,
        CancellationToken cancellationToken)
    {
        var live = true; // The lifetime of the server authority: while it is true, the authority can issue the permit.
        ServerOwnedLegalTrainingTeacherAdmissionLease? lease = null; // The lease is declared outside try so as to release it in finally.

        try // The whole admission chain is wrapped: a refusal goes out and not an exception.
        {
            // ── The check of the input data before any work with the model ───────────────────
            if (policy is null || reference is null || tokenizer is null || loraConfig is null || seeds is null) // Without any one of these parts the chain is impossible.
                return RefuseArm("Модель-политика, эталон, токенизатор, настройка адаптеров и власть зерён обязательны."); // An honest refusal instead of an exception.
            if (ReferenceEquals(policy, reference)) // The reference must be a separate copy, otherwise the training would spoil the baseline.
                return RefuseArm("Эталон обязан быть отдельной загруженной копией, а не той же моделью."); // A refusal with a human-readable reason.
            if (pairs is null || pairs.Count == 0) // An arm without pairs teaches nothing.
                return RefuseArm("Плечу нужна хотя бы одна пара предпочтения."); // A refusal for an empty set of pairs.
            foreach (var row in pairs) // Each pair is checked by the same rules as in the one-step path.
            {
                if (row is null || string.IsNullOrEmpty(row.Prompt) || string.IsNullOrEmpty(row.Chosen) || string.IsNullOrEmpty(row.Rejected)) // The pair must be complete.
                    return RefuseArm("Материал пары обязан содержать непустые запрос, предпочитаемую и отвергаемую стороны."); // A refusal for an incomplete pair.
                if (row.Chosen == row.Rejected) // Matching sides are not a preference.
                    return RefuseArm("Стороны пары совпадают: это не предпочтение."); // A refusal for a degenerate pair.
                if (string.IsNullOrWhiteSpace(row.DomainTag)) // The provenance data needs the name of the domain.
                    return RefuseArm("Имя предметной области пары обязательно."); // A refusal for the absence of a domain.
                if (!IsLowerHexSha256(row.SourceSha256)) // The fingerprint of the source must be a real one and not free text.
                    return RefuseArm("Отпечаток источника пары обязан быть 64 знаками строчного шестнадцатеричного вида."); // A refusal for an unfit fingerprint.
            }
            if (string.IsNullOrWhiteSpace(armRunId)) // The lease is taken under the name of the arm's run.
                return RefuseArm("Идентификатор прогона плеча обязателен."); // A refusal for the absence of a run name.
            if (string.IsNullOrWhiteSpace(checkpointDirectory)) // The checkpoint observer needs a folder.
                return RefuseArm("Папка контрольных точек обязательна."); // A refusal for the absence of a folder.

            var checkpointRoot = Path.GetFullPath(checkpointDirectory); // The path is brought to its full form once.
            if (Directory.Exists(checkpointRoot) || File.Exists(checkpointRoot)) // A taken folder would mean a repeat of an arm already performed.
                return OperationResult<P0201ArmPreferenceOutcome>.Fail( // A refusal instead of a silent overwrite of a foreign result.
                    "Папка контрольных точек уже существует; разберитесь с прежним прогоном вместо повтора.", // The human-readable reason.
                    CheckpointDirectoryExistsErrorCode); // The refusal code of the bridge.

            using var referenceBefore = new MemoryStream();
            reference.SaveCheckpointToStream(referenceBefore);
            foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false; // The reference is frozen before the parameter recipient is captured.

            // ── Step 1. The rich preference pairs and the admission check of the training data ──
            var stamp = DateTimeOffset.UtcNow; // The single time mark of the set of pairs: it is part of their provenance.
            var rich = pairs.Select(row => new DpoPair(row.Prompt, row.Chosen, row.Rejected, row.DomainTag, stamp) // The rich pair is built with the product fields.
            {
                GovernanceDecision = new TrainingDataGovernanceDecision(true, false, new[] { "sha256:" + row.SourceSha256 }), // The provenance with the real fingerprint of the source.
                ChosenAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator), // The authorship of the preferred side: a deterministic generator.
                RejectedAuthorship = new(DpoPairSideAuthorKind.DeterministicGenerator) // The authorship of the rejected side: the same kind of author.
            }).ToArray(); // The array of rich pairs: one for each row of the material.

            var admitted = TrainingDataGovernanceAdmission.Validate(rich); // The product's admission check of the training data: the licence, the quarantine, the evidence.
            if (!admitted.IsSuccess) // If the product did not admit the set, the refusal is not hidden.
                return admitted.MapError<P0201ArmPreferenceOutcome>(); // The product's code and text go out verbatim.

            // ── Step 2. The projection of the content onto the training authority and the materialisation of the batches ──
            var projected = DpoPairTrainingContentAuthority.Project(rich); // The content of the pairs is projected into the neutral training authority.
            if (!projected.IsSuccess || projected.Value is null) // A refusal of the projection is returned as it is.
                return projected.MapError<P0201ArmPreferenceOutcome>(); // The product's code and text are kept.
            var content = projected.Value; // The content batch for which the lease is taken.

            var preferences = rich.Select(row => new LogicalDpoPreferenceExample(row.Prompt, row.Chosen, row.Rejected) // The logical preference example for the materialiser.
            {
                ChosenAuthorKind = row.ChosenAuthorship!.AuthorKind, // The author kind of the preferred side is carried over without a change.
                RejectedAuthorKind = row.RejectedAuthorship!.AuthorKind // The author kind of the rejected side is carried over without a change.
            }).ToArray(); // The array of examples by the number of the arm's pairs.

            var prepared = LogicalDpoPreparedBatchMaterializer.Prepare(preferences, tokenizer); // The materialisation of the prepared batches by the product's real tokenizer.
            if (!prepared.IsSuccess || prepared.Value is null) // A refusal of the materialiser is returned as it is.
                return prepared.MapError<P0201ArmPreferenceOutcome>(); // The product's code and text are kept.
            var batches = prepared.Value; // The list of prepared batches: one per pair.
            if (batches.Count != pairs.Count) // The number of batches must match the number of the passed pairs.
                return RefuseArm("Материализатор вернул пачек: " + batches.Count + ", а пар было: " + pairs.Count); // A refusal with the observed numbers.

            var digests = new List<string>(batches.Count); // The fingerprints of the exact material of each pair: they go into the report.
            foreach (var batch in batches) // Each batch goes through the product's capture and check of the exact material.
            {
                var validated = DpoExactPairMaterial.CaptureAndValidate(batch.Batch, // The capture and the check of the exact pair material by the product.
                    policy.Config.VocabSize, // The vocabulary size of the model: the permissible token numbers are checked by it.
                    policy.Config.ContextLen, // The length of the attention window: the capacity of the batch is checked by it.
                    tokenizer.ComputeStateSha256(), // The fingerprint of the tokenizer state: it binds the material to the vocabulary.
                    DpoExactPairMaterial.Version); // The format version of the product's exact material.
                if (validated.ExactMaterial is null) // Without the exact material the chain must not go further.
                    return RefuseArm("Точный материал пары отсутствует после проверки."); // A refusal for the absence of the material.
                digests.Add(validated.ExactMaterial.DigestSha256); // The fingerprint of the checked pair is remembered for the report.
            }

            // ── Step 3. The parameter recipient and the execution profile ────────────────────
            var adapters = Enumerable.Range(0, policy.Blocks.Count) // All the blocks of the policy model are walked through.
                .SelectMany(block => loraConfig.TargetModules // For each block, all the outputs assigned by the settings.
                    .Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!)) // The really applied adapter of this output is taken.
                .ToArray(); // The array of q/v adapters, which are exactly the weights allowed to be changed.

            var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, loraConfig); // The capture of the recipient: it checks the frozen base and the reference.
            var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings); // The capture of the execution profile: the versions of the material, the framing and the target, and the list of allowed parameters.

            // ── Step 4. A new salt, the training authority of the lawful teacher and the server authority ──
            var salt = RandomNumberGenerator.GetBytes(32); // A new salt of exactly 32 bytes: one for this arm.
            var legalResult = LegalTrainingTeacherAdmissionAuthority.Create([], 0, salt); // The training authority of the lawful teacher: an empty list of teachers and a zero budget of calls.
            if (!legalResult.IsSuccess || legalResult.Value is null) // A refusal to create the authority is returned as it is.
                return legalResult.MapError<P0201ArmPreferenceOutcome>(); // The product's code and text are kept.
            var legal = legalResult.Value; // The created training authority: its checks and seals are passed on.

            var authority = ServerOwnedLegalTrainingTeacherAdmissionAuthority.Issue( // Issuing the server authority on top of the training one.
                legal.ValidateBatch, // The check of the provenance batch is a real one, from the training authority.
                () => live, // The flag of the live lifetime: after the closing the authority stops issuing the permit.
                null, // There is no concurrency observer for tests here.
                legal.SealLogicalCapabilityReplay, // The replay seal of the logical capability.
                legal.VerifyLogicalCapabilityReplay, // The check of the replay seal.
                legal.SealLogicalCapabilityExecutableManifest, // The seal of the capability's executable manifest.
                legal.VerifyLogicalCapabilityExecutableManifest, // The check of the executable manifest's seal.
                legal.ValidateBatch); // The check of the batch bound to the content.

            // ── Step 5. The lease under the run identifier of the arm and the permit for changes ──
            var leaseResult = ((IServerOwnedDpoTrainingLeaseBroker)authority) // The server authority acts as the lease broker.
                .AcquireCodeDocumentationTrainingLease(content, armRunId); // The lease is taken for the exact content and the exact name of the arm's run.
            if (!leaseResult.IsSuccess || leaseResult.Value is null) // A refusal of the lease is returned as it is.
                return leaseResult.MapError<P0201ArmPreferenceOutcome>(); // The product's code and text are kept.
            lease = leaseResult.Value; // The lease is remembered: the finally block must release it.

            var mutationResult = lease.IssueDpoTrainerMutationAdmissionCapability(); // Only a live lease can issue the trainer's permit for changes.
            if (!mutationResult.IsSuccess || mutationResult.Value is null) // A refusal to issue the permit is returned as it is.
                return mutationResult.MapError<P0201ArmPreferenceOutcome>(); // The product's code and text are kept.
            var mutation = mutationResult.Value; // The obtained permit: without it the trainer will not be created.

            // ── Step 6. The trainer through the factory for an adapter recipient ─────────────
            var donorRandom = LoadVerifiedDonorRandomState();
            var topology = donorRandom.TopologySha256;
            var loraIdentity = donorRandom.LoraConfigurationSha256;

            // The proof of the continuation is bound to the weights, the moments and the RNG
            // really written and read. The reference here stays the original S0.
            var sourceRoot = Path.GetFullPath(stateDirectory);
            var savedWeights = File.ReadAllBytes(Path.Combine(sourceRoot, "weights.bin"));
            var savedOptimizer = File.ReadAllBytes(Path.Combine(sourceRoot, "optimizer.bin"));
            var savedRandom = File.ReadAllBytes(Path.Combine(sourceRoot, "rng.json"));
            var decodedRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(savedRandom)
                ?? throw new InvalidOperationException("P0201_RANDOM_READBACK");
            using var currentWeights = new MemoryStream();
            policy.SaveCheckpointToStream(currentWeights);
            if (!currentWeights.ToArray().SequenceEqual(savedWeights) ||
                !optimizerState.ToBytes().SequenceEqual(savedOptimizer) ||
                JsonSerializer.Serialize(randomState) != JsonSerializer.Serialize(decodedRandom) ||
                randomState.TopologySha256 != topology || randomState.LoraConfigurationSha256 != loraIdentity)
                throw new InvalidOperationException("P0201_HANDOFF_READBACK_MISMATCH");
            bool SourceMatches() => File.ReadAllBytes(Path.Combine(sourceRoot, "weights.bin")).SequenceEqual(savedWeights)
                && File.ReadAllBytes(Path.Combine(sourceRoot, "optimizer.bin")).SequenceEqual(savedOptimizer)
                && File.ReadAllBytes(Path.Combine(sourceRoot, "rng.json")).SequenceEqual(savedRandom)
                && optimizerState.ToBytes().SequenceEqual(savedOptimizer);
            var continuation = DpoContinuationProof.IssueVerified(profile, optimizerState, randomState, sourceRoot, SourceMatches);

            Directory.CreateDirectory(Path.GetDirectoryName(checkpointRoot)!); // The parent folder is created in advance, otherwise its own folder will not be created.
            SecureLocalFileBoundary.CreateCustodyOwnerOnlyDirectory(checkpointRoot); // The checkpoint folder is created with owner-only rights.

            var observer = new DpoTrainerPublicationObserver // The checkpoint observer: it saves the state of the optimizer and the generator before the final publication.
            {
                BeforePolicyFinalMove = bundle => // It is called before the final move of the policy weights at each step.
                {
                    var saved = RepositoryOwnedDpoOptimizerStateFile.WriteAndReadBack( // The optimizer state is written and read back at once.
                        checkpointRoot, bundle.Step, bundle.OptimizerState, cancellationToken); // The folder, the step number and the state itself are passed to the owner of the file.
                    if (!saved.IsSuccess) // A failed write must roll back the trainer's publication.
                        throw new InvalidOperationException(saved.ErrorCode + ":" + saved.ErrorMessage); // The code and the text of the refusal are kept in full.
                    if (bundle.RandomState is null) // Without the generator snapshot a continuation of the training would be impossible.
                        throw new InvalidOperationException("P0201_RANDOM_STATE_MISSING"); // The generator state must not be lost silently.
                    var random = RepositoryOwnedDpoRandomStateFile.WriteCreateNew( // The generator snapshot is written as a separate create-new file.
                        Path.Combine(checkpointRoot, RepositoryOwnedDpoRandomStateFile.BuildFileName(bundle.Step)), // The file name is built by the owner of the format itself.
                        bundle.RandomState); // The snapshot itself is passed as it is.
                    if (!random.IsSuccess) // A failed write of the snapshot also rolls back the publication.
                        throw new InvalidOperationException(random.ErrorCode + ":" + random.ErrorMessage); // The code and the text of the refusal are kept in full.
                }
            };

            var trainer = DpoTrainer.CreateForProjectLora( // The trainer factory for the project's adapter recipient.
                policy, // The trainable policy model.
                reference, // The frozen reference.
                checkpointRoot, // The checkpoint folder of this arm.
                mutation, // The very permit for changes issued by the live lease.
                recipient, // The captured parameter recipient.
                profile, // The captured execution profile.
                continuation, // The full continuation of S400 for A or of post-SFT404 for B.
                observer, // The checkpoint observer.
                step => policy.CaptureRandomState(topology, loraIdentity, step), // The capture of the random number generator state at each step.
                state => policy.RestoreRandomState(state, new(topology, loraIdentity))); // The restoration of the same state on a rollback.

            if (!trainer.TryRestoreContinuationState(randomState, optimizerState) ||
                !trainer.ExportOptimizerState().ToBytes().SequenceEqual(savedOptimizer))
                throw new InvalidOperationException("P0201_DPO_CONTINUATION_RESTORE_REFUSED");
            using var importedWeights = new MemoryStream();
            policy.SaveCheckpointToStream(importedWeights);
            var importedRandom = policy.CaptureRandomState(topology, loraIdentity, trainer.ExportOptimizerState().Step);
            if (!importedWeights.ToArray().SequenceEqual(savedWeights) ||
                JsonSerializer.Serialize(importedRandom) != JsonSerializer.Serialize(randomState))
                throw new InvalidOperationException("P0201_NATIVE_HANDOFF_READBACK_DIFFERS");
            using var importedReference = new MemoryStream();
            reference.SaveCheckpointToStream(importedReference);
            if (!referenceBefore.ToArray().SequenceEqual(importedReference.ToArray()))
                throw new InvalidOperationException("P0201_REFERENCE_CHANGED_BY_RESTORE");
            var settings = trainer.OptimizerSettings;
            if (settings.LearningRate != 1e-5f || settings.WeightDecay != .01f ||
                settings.Beta1 != .9f || settings.Beta2 != .95f || settings.Epsilon != 1e-8f)
                throw new InvalidOperationException("P0201_DPO_EFFECTIVE_CONFIG");
            File.WriteAllText(Path.Combine(checkpointRoot, "continuation.json"), JsonSerializer.Serialize(new
            {
                sourceRoot, optimizer_step = optimizerState.Step, settings, beta = .1,
                clipping = "none", admission = "server-issued live lease", restored_all_optimizer_bytes = true,
                reference = "original S0, independent immutable model", topology, loraIdentity,
                weights_readback_equal = importedWeights.ToArray().SequenceEqual(savedWeights),
                random_readback_equal = JsonSerializer.Serialize(importedRandom) == JsonSerializer.Serialize(randomState),
                reference_unchanged = referenceBefore.ToArray().SequenceEqual(importedReference.ToArray()),
                imported_optimizer_step = trainer.ExportOptimizerState().Step,
                weights_sha256 = HashBytes(importedWeights.ToArray()),
                optimizer_sha256 = HashBytes(trainer.ExportOptimizerState().ToBytes()),
                reference_weights_sha256 = HashBytes(importedReference.ToArray())
            }));
            var stepBefore = trainer.ExportOptimizerState().Step;

            // ── Step 7. The assigned number of real steps of preference training ─────────────
            var stepMetrics = afterRestore(trainer, batches);
            using var referenceAfter = new MemoryStream();
            reference.SaveCheckpointToStream(referenceAfter);
            if (!referenceBefore.ToArray().SequenceEqual(referenceAfter.ToArray()))
                throw new InvalidOperationException("P0201_REFERENCE_CHANGED_DURING_HANDOFF");
            var stepAfter = trainer.ExportOptimizerState().Step; // The step number of the preference optimizer after all the updates.

            return OperationResult<P0201ArmPreferenceOutcome>.Ok(new P0201ArmPreferenceOutcome( // Success: the outcome of the arm is assembled.
                armRunId, // The name of the arm's run under which the lease was taken.
                true, // The permit for changes was really issued: without it the trainer would not have been created.
                true, // The trainer was really created by this factory with this permit.
                stepBefore, // The optimizer step number before the first update.
                stepAfter, // The optimizer step number after the last update.
                batches.Count, // How many pairs went into each step of this arm.
                digests, // The fingerprints of the checked exact material of each pair.
                profile.AllowedParameterMap.Count, // How many named parameters may be changed.
                topology, // The topology fingerprint.
                loraIdentity, // The fingerprint of the adapter settings.
                checkpointRoot, // The folder where the observer put the state.
                stepMetrics, // The metrics of all the performed steps in order.
                checked(batches.Count * stepMetrics.Count))); // How many pair presentations in all the trainer received in this arm.
        }
        catch (DpoMutationAdmissionException admission) // A separate case: the product refused exactly the permit for changes.
        {
            return OperationResult<P0201ArmPreferenceOutcome>.Fail( // The refusal is returned with the product's own code.
                admission.Message, admission.ErrorCode); // The product's text and code are kept verbatim.
        }
        catch (Exception error) // Any other exception of the chain is not hidden either.
        {
            return OperationResult<P0201ArmPreferenceOutcome>.Fail( // A refusal instead of an exception thrown to the outside.
                error.GetType().Name + ": " + error.Message, BridgeRefusedErrorCode); // The type and the text of the exception are kept in full.
        }
        finally // The release is mandatory on any outcome, including a refusal and a cancellation.
        {
            live = false; // The lifetime of the server authority is closed: it will issue no new permits any more.
            lease?.Dispose(); // The lease is released if it was taken at all.
        }
    }

    private static IReadOnlyList<DpoMetrics> RunUpdates(DpoTrainer trainer,
        IReadOnlyList<DpoVectorBatch> batches, int updateCount,
        Action<P0201DpoStepObservation> observeStep, CancellationToken cancellationToken)
    {
        var stepBefore = trainer.ExportOptimizerState().Step;
            var stepMetrics = new List<DpoMetrics>(updateCount); // The metrics of each step: they go into the arm's report as separate lines.
            for (var index = 0; index < updateCount; index++) // Exactly as many steps as the passport of the experiment assigned.
            {
                cancellationToken.ThrowIfCancellationRequested(); // A cancellation point before each change of the weights.
                var inputStep = trainer.ExportOptimizerState().Step;
                var timing = new DpoStepVectorTiming();
                var watch = Stopwatch.StartNew();
                using var process = Process.GetCurrentProcess();
                var cpu = process.TotalProcessorTime;
                var allocated = GC.GetTotalAllocatedBytes(false);
                var started = DateTimeOffset.UtcNow;
                DpoMetrics? metrics = null;
                try
                {
                    metrics = trainer.StepVector(batches, stepBefore + 1 + index, timing);
                    stepMetrics.Add(metrics);
                }
                finally
                {
                    observeStep(new(index + 1, inputStep, trainer.ExportOptimizerState().Step, metrics,
                        timing.Snapshot(), started, DateTimeOffset.UtcNow, watch.Elapsed.TotalMilliseconds,
                        (process.TotalProcessorTime - cpu).TotalMilliseconds, GC.GetTotalAllocatedBytes(false) - allocated));
                }
            }
        return stepMetrics;
    }

    public static LlmModelRandomStateSnapshot LoadVerifiedDonorRandomState()
    {
        const string bundle = "C:/Projects/llm_mvp_core/experiments-v2/RP01-MICRO/_shared-learned-starts/h64-rms-row/v1";
        var bytes = File.ReadAllBytes(bundle + "/S0.rng.json");
        var recipe = File.ReadAllBytes(bundle + "/generation.json");
        if (HashBytes(bytes) != "f1a52f59651ee91b78219a6e897efcbc94f69e9a1b6259e2675a69c9cd5db9cc" ||
            HashBytes(recipe) != "1ccf772ac2a8802b5bcf0ed9beebb99cffbd27127898bc4f81ea181a8ea82d2c")
            throw new InvalidOperationException("P0201_DONOR_RNG_OR_RECIPE_CHANGED");
        var state = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(bytes)
            ?? throw new InvalidOperationException("P0201_DONOR_RNG_INVALID");
        var expectedTopology = HashBytes(System.Text.Encoding.UTF8.GetBytes("RD01|V256|H64|L1|Q4|KV2|FF176|C64|R4|q_proj,v_proj"));
        var expectedLora = HashBytes(System.Text.Encoding.UTF8.GetBytes("RD01|alpha8|dropout0|seed62002|rms-row-reduce-probe-v1"));
        if (state.TopologySha256 != expectedTopology || state.LoraConfigurationSha256 != expectedLora ||
            state.RandomStateStep != 400 || state.FormatVersion != 1 || state.Algorithm != "splitmix64/v1")
            throw new InvalidOperationException("P0201_DONOR_IDENTITY_RECIPE_MISMATCH");
        return state;
    }

    private static string HashBytes(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>A short refusal of the bridge with its own code; the text is written in human terms.</summary>
    private static OperationResult<P0201PreferenceStepOutcome> Refuse(string message) // The helper that assembles a bridge refusal.
        => OperationResult<P0201PreferenceStepOutcome>.Fail(message, PairMaterialInvalidErrorCode); // The human text plus the code of an incorrect input.

    /// <summary>The same short refusal, but for the outcome of a whole arm of the experiment.</summary>
    private static OperationResult<P0201ArmPreferenceOutcome> RefuseArm(string message) // The helper that assembles an arm refusal.
        => OperationResult<P0201ArmPreferenceOutcome>.Fail(message, PairMaterialInvalidErrorCode); // The human text plus the code of an incorrect input.

    /// <summary>Checks that the fingerprint is written in 64 characters of lower-case hexadecimal form.</summary>
    private static bool IsLowerHexSha256(string? value) // The auxiliary check of the fingerprint's form.
        => value is { Length: 64 } && value.All(symbol => symbol is >= '0' and <= '9' or >= 'a' and <= 'f'); // The length and the permissible characters are checked together.

}
