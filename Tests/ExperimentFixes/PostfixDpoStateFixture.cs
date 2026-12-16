// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using TensorCore.Layers;
using Tokenizer;
using TrainableRouter.Training;
using TransformerModel;
using TransformerModel.Config;

// The common harness for restoring the trained start "postfix increment" for
// the training acceptance of queue row 31 of the register of fixes from the experiments (work
// identifier FIX-FBM, the card about the map of a frozen broadcasting multiplication,
// section "One shared S0 and exact inputs").
//
// What this harness does, in human words. It takes one already trained
// start that lies in the store of experiments and honestly raises from it the very
// model to which this start belongs: it builds the reference and the trainable models
// by the product start from the sealed bytes, freezes the reference one entirely,
// loads the trained weights only into the trainable one, restores its stream
// of random numbers and assembles the preference batch by the product preparer.
//
// What this harness does NOT do. There is no copy here of the tensor kernel under check, no
// copy of the preference trainer, no own rule of joining the request and the answer, and
// no own loss function. If there were, the acceptance would check its own
// copy of the algorithm and not the product. All the essential calls go by the same path as
// those of an ordinary caller.
//
// Two devices that define the design of the file.
// The first: the trained weights are not copied into the tests. The passport refers to one
// shared immutable trained start and fixes its bytes by fingerprints, which
// are compared BEFORE any pass of the model. So a silent substitution of the donor is visible, and
// the repository does not grow by copies of weights of forty-eight megabytes for each check.
// The second: the reference model must remain the original untrained baseline. If
// the trained start got into it too, the preference difference would be computed relative to
// itself, and the "training" would look successful with any behaviour of the model.

// One checked side of the start: the raised model and the passport of the bytes from
// which it was raised. The passport is needed next to the model because it is what
// proves that the product start chose the original untrained baseline and not
// some later compatible checkpoint.
internal sealed record PostfixB0Side(
    LlmModel Model,
    RepositoryOwnedModelCheckpointManifest ParentManifest,
    IReadOnlyList<string> EvidenceRefs);

// The fully restored beginning of the training step together with everything needed for
// its check and for recording the evidence.
internal sealed record PostfixDpoStart(
    LlmModel Policy,
    LlmModel Reference,
    PostfixB0Side PolicyStart,
    PostfixB0Side ReferenceStart,
    BpeTokenizer Tokenizer,
    ModelConfig Config,
    LoraConfig Lora,
    LoraPairRandomSeedAuthority Seeds,
    IReadOnlyList<LoraLinear> PolicyAdapters,
    string TopologySha256,
    string LoraConfigurationSha256,
    LlmModelRandomStateSnapshot DonorRandomState);

internal static class PostfixDpoStateFixture
{
    // The identifying name of the passport of this acceptance.
    public const string FixtureId = "FrozenBroadcastMap01";

    // The mark of the setup defect named by the card: the product start did not choose
    // the original untrained baseline. This is a defect BEFORE training and not a reason to pick
    // another model.
    public const string B0NotSelectedDefect = "POSTFIX_B0_NOT_SELECTED";

    // The profile of reading the answer: the request and the answer are encoded separately and joined
    // end to end, as in the material of the direct preference comparison.
    public const string ReadoutProfile = SupervisedResponseReadout.DiagnosticNoSeparatorProfile;

    // The coefficient of divergence from the reference model is fixed inside the product
    // trainer by a private constant and is not exposed. The harness does NOT
    // override it and records this limitation right in the evidence.
    public const string KlBetaExposure =
        "коэффициент расхождения с опорной моделью (beta 0,1) задан закрытой постоянной продуктового обучателя и доступа для чтения не имеет; проверка его не переопределяет";

    // ── The passport and the bytes of the donor ──────────────────────────────────

    // The passport lies in the repository, not in the build folder: the path does not depend on
    // where the run is launched from.
    public static JsonDocument OpenManifest()
    {
        // The full path of the passport is built from the root of the working copy.
        var path = Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", FixtureId, "manifest.json");

        // An absent passport is a setup defect and not a reason to read something similar.
        if (!File.Exists(path))
            throw new FileNotFoundException("POSTFIX_FIXTURE_MANIFEST_NOT_FOUND:" + path, path);

        // The passport is returned as a parsed document: the caller reads the fields by name.
        return JsonDocument.Parse(File.ReadAllBytes(path));
    }

    // The donor stays in its place: the check reads it but does not duplicate it.
    // A mismatch of the fingerprint, an absent file or a large file storage pointer
    // instead of the weights is a concrete setup defect BEFORE the first pass
    // of the model and not a reason to pick another trained start.
    public static string VerifyDonorAndGetPath(JsonElement manifest)
    {
        // The path of the donor is taken from the passport and brought to the separators of this system.
        var donor = Path.Combine(
            RepositoryRoot(),
            manifest.GetProperty("donor_relative_path").GetString()!
                .Replace('/', Path.DirectorySeparatorChar));

        // An absent donor directory stops the acceptance before training.
        if (!Directory.Exists(donor))
            throw new DirectoryNotFoundException("POSTFIX_DONOR_DIRECTORY_NOT_FOUND:" + donor);

        // Each fixed file is compared whole by its content.
        foreach (var pinned in manifest.GetProperty("whole_file_sha256").EnumerateObject())
        {
            // The full path of the next fixed file of the donor.
            var path = Path.Combine(donor, pinned.Name);

            // An absent donor file is a setup defect with the exact path.
            if (!File.Exists(path))
                throw new FileNotFoundException("POSTFIX_DONOR_FILE_NOT_FOUND:" + path, path);

            // The fingerprint is computed from the actual bytes and not from the name of the path.
            var actual = Sha256Hex(File.ReadAllBytes(path));

            // Any divergence of the fingerprint stops the acceptance with both numbers.
            if (!StringComparer.Ordinal.Equals(actual, pinned.Value.GetString()))
            {
                throw new InvalidOperationException(
                    $"POSTFIX_DONOR_FINGERPRINT_MISMATCH:{pinned.Name}:ожидался "
                    + $"{pinned.Value.GetString()}, прочитан {actual}");
            }
        }

        // The declared sizes are compared too: a large file storage pointer
        // instead of the real weights weighs differently and must be noticed.
        foreach (var declared in manifest.GetProperty("file_bytes").EnumerateObject())
        {
            // The actual length of the donor's file on disk.
            var length = new FileInfo(Path.Combine(donor, declared.Name)).Length;

            // A divergence of the size stops the acceptance with both numbers.
            if (length != declared.Value.GetInt64())
            {
                throw new InvalidOperationException(
                    $"POSTFIX_DONOR_SIZE_MISMATCH:{declared.Name}:объявлено "
                    + $"{declared.Value.GetInt64()}, прочитано {length}");
            }
        }

        // The checked path of the donor is returned to the caller.
        return donor;
    }

    // ── The product start from the original untrained baseline ────────────────

    // The start request is built from the CHECKED passport and not from a mutable
    // setting of the application: otherwise an edit of the setting would silently change the model.
    public static CodeDocumentationRepositoryOwnedModelCheckpointStartRequest BuildStartRequest(
        JsonElement manifest)
    {
        // The structure of the model is read from the passport field by field.
        var model = manifest.GetProperty("model_ru");

        // The settings of the low-rank adapters are read from the same place.
        var lora = manifest.GetProperty("lora_ru");

        // The seeds and the names of the random streams are taken from the passport.
        var seeds = manifest.GetProperty("seeds_ru");

        // The six compatibility fields are written out by the passport from the donor's checked generation.json.
        var compatibility = manifest.GetProperty("runtime_compatibility_ru");

        // The request names the exact model tree and the exact fingerprints to which the
        // sealed parent checkpoint must correspond.
        return new CodeDocumentationRepositoryOwnedModelCheckpointStartRequest(
            RepositoryRoot(),
            "csharp-code-documentation",
            "ilearning-unit",
            "rp01-csharp-small",
            "v1",
            BuildModelConfig(model),
            new RepositoryOwnedModelRuntimeCompatibility(
                compatibility.GetProperty("configSha256").GetString()!,
                compatibility.GetProperty("topologySha256").GetString()!,
                compatibility.GetProperty("tokenizerSha256").GetString()!,
                compatibility.GetProperty("trainerSha256").GetString()!,
                compatibility.GetProperty("schemaSha256").GetString()!,
                compatibility.GetProperty("compatibilityKey").GetString()!),
            // A cold start is forbidden: the acceptance must rest on the sealed bytes.
            RepositoryOwnedIncrementalTrainingColdStartPolicy.Denied,
            // The size limit of the checkpoint stays the former value of the product.
            16L * 1024L * 1024L * 1024L,
            BuildLoraConfig(lora),
            BuildSeedAuthority(seeds),
            seeds.GetProperty("base_initialization_seed").GetUInt64());
    }

    // One call of the product start plus a full check that it chose
    // precisely the original untrained baseline. The card requires this BEFORE the import
    // of the trained weights and before the first pass of the model.
    public static PostfixB0Side StartFromB0(JsonElement manifest)
    {
        // The request is built anew for each side: there are no shared mutable objects.
        var request = BuildStartRequest(manifest);

        // The product start is called with the initial control switched off: that control
        // would reject ANY existing candidate, including the needed baseline.
        var started = CodeDocumentationRepositoryOwnedModelCheckpointStartService
            .PrepareStart(request, CancellationToken.None, initialOnly: false);

        // A refusal of the start is a setup defect with the exact code and message of the product.
        if (!started.IsSuccess || started.Value is null)
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:старт отказал:{started.ErrorCode}:{started.ErrorMessage}");
        }

        // The expectations of the original untrained baseline are read from the passport.
        var expected = manifest.GetProperty("reference_b0_ru");

        // The passport of the parent is mandatory: without it the model did not come from the sealed bytes.
        var parent = started.Value.ParentManifest
            ?? throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:родительский паспорт отсутствует, значит это не загрузка из хранилища");

        // A cold start reason must be absent: otherwise this is a fresh empty model.
        if (started.Value.ColdStartReason is not null)
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:объявлена причина холодного старта: {started.Value.ColdStartReason}");
        }

        // The step number must be the first one: a later step means another checkpoint.
        if (parent.Step != expected.GetProperty("expected_step").GetInt32())
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:номер шага {parent.Step} вместо "
                + $"{expected.GetProperty("expected_step").GetInt32()}");
        }

        // The original checkpoint must have no parent: it is itself the root of the origin.
        if (parent.ParentCheckpoint is not null)
            throw new InvalidOperationException($"{B0NotSelectedDefect}:у выбранной точки есть родитель");

        // The role must be precisely "the original untrained baseline without an update".
        if (parent.DpoApplication != RepositoryOwnedModelCheckpointDpoApplication.InitialBaselineNoUpdate)
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:роль точки {parent.DpoApplication?.ToString() ?? "отсутствует"} "
                + "вместо исходного необученного baseline");
        }

        // The fingerprint of the weights is compared with the one declared by the acceptance passport.
        if (!StringComparer.Ordinal.Equals(
                parent.WeightsSha256, expected.GetProperty("weights_sha256").GetString()))
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:отпечаток весов {parent.WeightsSha256} вместо "
                + $"{expected.GetProperty("weights_sha256").GetString()}");
        }

        // The fingerprint of the checkpoint's passport itself is compared by a separate field: this is a field
        // inside the passport and not the fingerprint of the file, and they must not be confused.
        if (!StringComparer.Ordinal.Equals(
                parent.ManifestSha256, expected.GetProperty("manifest_sha256_field").GetString()))
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:отпечаток паспорта точки {parent.ManifestSha256} вместо "
                + $"{expected.GetProperty("manifest_sha256_field").GetString()}");
        }

        // The path of the weights inside the repository is compared with the declared one: it identifies the model tree.
        if (!StringComparer.Ordinal.Equals(
                parent.RepositoryRelativeWeightsPath,
                expected.GetProperty("repository_relative_weights_path").GetString()))
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:путь весов {parent.RepositoryRelativeWeightsPath} вместо "
                + $"{expected.GetProperty("repository_relative_weights_path").GetString()}");
        }

        // The length of the weights is compared as a number: a substitution by a pointer weighs differently.
        if (parent.WeightsByteLength != expected.GetProperty("weights_byte_length").GetInt64())
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:длина весов {parent.WeightsByteLength} вместо "
                + $"{expected.GetProperty("weights_byte_length").GetInt64()}");
        }

        // The number of the checkpoint entries is compared: it identifies the topology with adapters.
        var entries = started.Value.Model.GetCheckpointParameterEntries();
        if (entries.Count != expected.GetProperty("expected_checkpoint_parameter_entries").GetInt32())
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:записей контрольной точки {entries.Count} вместо "
                + $"{expected.GetProperty("expected_checkpoint_parameter_entries").GetInt32()}");
        }

        // The number of base parameters is compared separately from the entries with adapters.
        if (started.Value.Model.BaseParameters.Count
            != expected.GetProperty("expected_base_parameter_entries").GetInt32())
        {
            throw new InvalidOperationException(
                $"{B0NotSelectedDefect}:базовых параметров {started.Value.Model.BaseParameters.Count} вместо "
                + $"{expected.GetProperty("expected_base_parameter_entries").GetInt32()}");
        }

        // The product's receipts must confirm three boundaries: the discovery in the
        // repository, the full check of the checkpoint and the actual import of the weights.
        foreach (var evidence in new[]
                 {
                     CodeDocumentationRepositoryOwnedModelCheckpointStartService.LoadedFromRepositoryEvidence,
                     CodeDocumentationRepositoryOwnedModelCheckpointStartService.FullCheckpointValidatedEvidence,
                     CodeDocumentationRepositoryOwnedModelCheckpointStartService.LlmModelLoadCheckpointCalledEvidence,
                 })
        {
            // The absence of a receipt means that the named boundary was not performed.
            if (!started.Value.EvidenceRefs.Contains(evidence, StringComparer.Ordinal))
                throw new InvalidOperationException($"{B0NotSelectedDefect}:отсутствует расписка {evidence}");
        }

        // The checked side of the start is returned to the caller together with its passport.
        return new PostfixB0Side(started.Value.Model, parent, started.Value.EvidenceRefs);
    }

    // ── Restoring the assigned trained beginning ───────────────────────

    // The order of the steps is taken from the card verbatim: two independent product starts
    // from the original untrained baseline, a full freeze of the reference model, an import
    // of the trained weights ONLY into the trainable model and a restoration of its stream
    // of random numbers. The state of the donor's optimizer is not imported: the preference
    // trainer is fresh and goes from zero to one.
    public static PostfixDpoStart Restore(JsonElement manifest, string donorPath)
    {
        // The two sides are raised by separate calls: there are no shared mutable objects.
        var policyStart = StartFromB0(manifest);
        var referenceStart = StartFromB0(manifest);

        // Different instances of the models are mandatory: one object cannot be both sides.
        if (ReferenceEquals(policyStart.Model, referenceStart.Model))
            throw new InvalidOperationException($"{B0NotSelectedDefect}:обе стороны получили один экземпляр модели");

        // The reference model is frozen entirely before any pass and update.
        foreach (var parameter in referenceStart.Model.Parameters())
            parameter.Value.RequiresGrad = false;

        // The trained weights are read from the shared donor as a stream, without a copy into the check.
        using (var weights = new FileStream(
                   Path.Combine(donorPath, "S0.weights.bin"),
                   FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            // The reading begins from the start of the file: the position of the stream is set explicitly.
            weights.Position = 0;

            // The trained start gets ONLY into the trainable model.
            policyStart.Model.LoadCheckpoint(weights);
        }

        // The trainable and the frozen arrays of the trainable model are separated before training.
        var trainable = policyStart.Model.Parameters().Where(x => x.Value.RequiresGrad).ToArray();
        var frozen = policyStart.Model.Parameters().Where(x => !x.Value.RequiresGrad).ToArray();

        // An empty set on either side means that the low-rank adapters are not attached.
        if (trainable.Length == 0 || frozen.Length == 0)
            throw new InvalidOperationException("POSTFIX_MISSING_TRAINABLE_OR_FROZEN_STATE");

        // The settings of the model and of the adapters are needed further on for the identity of the random stream.
        var config = BuildModelConfig(manifest.GetProperty("model_ru"));
        var lora = BuildLoraConfig(manifest.GetProperty("lora_ru"));
        var seeds = BuildSeedAuthority(manifest.GetProperty("seeds_ru"));

        // The actually attached adapters of the assigned projections are collected in
        // the order of blocks and targets: it is by them that the recipient of the training is identified.
        var adapters = Enumerable.Range(0, policyStart.Model.Blocks.Count)
            .SelectMany(block => lora.TargetModules
                .Select(target => policyStart.Model.GetAttachedProjectionAdapter(block, target)))
            .OfType<LoraLinear>()
            .ToArray();

        // An empty set of adapters means that there is nothing to train.
        if (adapters.Length == 0)
            throw new InvalidOperationException("POSTFIX_ADAPTERS_NOT_ATTACHED");

        // The identity of the topology and of the adapter settings is computed by the product owner.
        var topologySha = LoraRandomStateIdentity.ComputeTopologySha256(config, lora, seeds);
        var loraSha = LoraRandomStateIdentity.ComputeLoraConfigurationSha256(lora, seeds);

        // The state of the donor's random number generator is read from its file.
        var donorRandom = JsonSerializer.Deserialize<LlmModelRandomStateSnapshot>(
                File.ReadAllBytes(Path.Combine(donorPath, "S0.rng.json")))
            ?? throw new InvalidOperationException("POSTFIX_RANDOM_STATE_UNREADABLE");

        // The stream of random numbers is restored only in the trainable model and
        // only under the identity of the topology and settings that the donor declared.
        policyStart.Model.RestoreRandomState(
            donorRandom, new LlmModelRandomStateIdentity(topologySha, loraSha));

        // The vocabulary is taken by the product loader from the checked file of the donor.
        var tokenizer = BpeTokenizer.Load(Path.Combine(donorPath, "tokenizer.json"));

        // The restored beginning is returned to the caller whole.
        return new PostfixDpoStart(
            policyStart.Model,
            referenceStart.Model,
            policyStart,
            referenceStart,
            tokenizer,
            config,
            lora,
            seeds,
            adapters,
            topologySha,
            loraSha,
            donorRandom);
    }

    // ── The preference batch and the trainer ──────────────────────────────────────

    // The donor's vocabulary is raised separately from the model. This is needed by the mode of the repeated
    // comparison: the carrier of the preference batch can be reassembled and its numbers compared
    // without raising the model, without training and without a single pass of the network.
    public static BpeTokenizer LoadTokenizer(string donorPath)
        // The loader is the product one, the file is the donor's file checked by its fingerprint.
        => BpeTokenizer.Load(Path.Combine(donorPath, "tokenizer.json"));

    // The preference batch is assembled by the product preparer. There is no own rule
    // of joining, no own answer mask and no own vocabulary here, and there must not be.
    public static IReadOnlyList<DpoVectorBatch> PreferenceBatches(
        PostfixDpoStart start, JsonElement manifest)
        // The restored beginning gives its vocabulary: the batch is assembled by the same path.
        => PreferenceBatches(start.Tokenizer, manifest);

    // The same assembly of the batch, but from the vocabulary alone. The model is not needed here: the carrier
    // of preferences depends only on the vocabulary and on the texts of the source pair.
    public static IReadOnlyList<DpoVectorBatch> PreferenceBatches(
        BpeTokenizer tokenizer, JsonElement manifest)
    {
        // The only source pair is read from the passport verbatim.
        var pair = manifest.GetProperty("source_pair_ru");

        // The preference example names three texts and the authorship of both sides.
        var example = new LogicalDpoPreferenceExample(
            pair.GetProperty("prompt").GetString()!,
            pair.GetProperty("chosen").GetString()!,
            pair.GetProperty("rejected").GetString()!)
        {
            // Both sides are written out by one and the same deterministic producer:
            // a paid model takes no part in this material.
            ChosenAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
            RejectedAuthorKind = DpoPairSideAuthorKind.DeterministicGenerator,
        };

        // The preparation goes through the product preparer of the preference batch.
        var prepared = LogicalDpoPreparedBatchMaterializer.Prepare([example], tokenizer);

        // A refusal of the preparation is a setup defect with the exact code of the product.
        if (!prepared.IsSuccess || prepared.Value is null)
        {
            throw new InvalidOperationException(
                $"POSTFIX_CARRIER_PREPARATION_REFUSED:{prepared.ErrorCode}:{prepared.ErrorMessage}");
        }

        // An empty batch means that there is nothing to train with.
        if (prepared.Value.Count == 0)
            throw new InvalidOperationException("POSTFIX_CARRIER_EMPTY");

        // The ready batch is returned to the caller without changes.
        return prepared.Value;
    }

    // The preference trainer is created by the existing sample of the tests:
    // the lease, the capability to change, the recipient and the execution profile. The product
    // admission is not weakened here, the historical issuer is not copied and
    // no public bypass appears.
    public static DpoTrainer CreateTrainer(
        PostfixDpoStart start, string checkpointDirectory, IReadOnlyList<DpoVectorBatch> batches)
    {
        // The recipient of the training is identified by both models, the actual adapters and the settings.
        var recipient = DpoProjectLoraRecipient.Capture(
            start.Policy, start.Reference, start.PolicyAdapters, start.Lora);

        // The execution profile is taken from the first batch and the bindings of the recipient.
        var profile = DpoExecutionProfile.Capture(batches[0].Batch, recipient.Bindings);

        // The trainer is assembled by the product factory; the taking and the restoration of
        // the state of random numbers are passed with the same identity of the topology.
        return DpoTrainer.CreateForProjectLora(
            start.Policy,
            start.Reference,
            checkpointDirectory,
            DpoMutationAdmissionCapability.Issue(new PostfixTestLease()),
            recipient,
            profile,
            null,
            null,
            step => start.Policy.CaptureRandomState(
                start.TopologySha256, start.LoraConfigurationSha256, step),
            state => start.Policy.RestoreRandomState(
                state, new LlmModelRandomStateIdentity(start.TopologySha256, start.LoraConfigurationSha256)));
    }

    // ── Teacher-forced reading of the answer ──────────────────────────────────

    // One reading of the right answer without a weight update. This is NOT an independent
    // exam and NOT free generation: at each answer position the model has already been given
    // the right previous token, and the only thing checked is that the needed next
    // token stands in first place.
    public static SupervisedResponseReadoutResult ReadChosenResponse(
        LlmModel model, PostfixDpoStart start, JsonElement manifest)
    {
        // The only source pair is read from the passport.
        var pair = manifest.GetProperty("source_pair_ru");

        // The reading material is prepared by the product helper by the assigned profile.
        var material = SupervisedResponseReadout.Prepare(
            start.Tokenizer,
            pair.GetProperty("prompt").GetString()!,
            pair.GetProperty("chosen").GetString()!,
            ReadoutProfile);

        // A refusal to prepare the reading is a setup defect with the exact code.
        if (!material.IsSuccess || material.Value is null)
        {
            throw new InvalidOperationException(
                $"POSTFIX_READOUT_PREPARE_REFUSED:{material.ErrorCode}:{material.ErrorMessage}");
        }

        // The only pass of the model without training: the weights do not change.
        var readout = SupervisedResponseReadout.Evaluate(model, material.Value);

        // A refusal of the reading is a setup defect with the exact code.
        if (!readout.IsSuccess || readout.Value is null)
        {
            throw new InvalidOperationException(
                $"POSTFIX_READOUT_REFUSED:{readout.ErrorCode}:{readout.ErrorMessage}");
        }

        // The reading that was taken is returned to the caller whole.
        return readout.Value;
    }

    // ── Accounting of the state ─────────────────────────────────────────────

    // A snapshot of the adapter values by their identifying keys. The snapshot is needed before and
    // after the step so that the difference is computed over the same arrays.
    public static IReadOnlyDictionary<string, float[]> AdapterValues(
        LlmModel model, IReadOnlyList<LoraLinear> adapters)
    {
        // The set of adapter parameters is recognised by the identity of references.
        var allowed = adapters
            .SelectMany(adapter => adapter.AdapterParameters)
            .Select(entry => entry.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);

        // The keys are taken from the real checkpoint entries and not invented.
        return model.GetCheckpointParameterEntries()
            .Where(entry => allowed.Contains(entry.Parameter))
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Parameter.Value.Data.ToArray(),
                StringComparer.Ordinal);
    }

    // The Euclidean length of the difference of the adapters before and after the step. Zero means that
    // the update did not reach the weights; this is a forbidden outcome of the training step.
    public static double AdapterDeltaL2(
        IReadOnlyDictionary<string, float[]> before,
        IReadOnlyDictionary<string, float[]> after)
    {
        // The sets of keys must match: otherwise different arrays are compared.
        if (before.Count != after.Count)
            throw new InvalidOperationException("POSTFIX_ADAPTER_KEY_SET_MISMATCH");

        // The sum of the squares of the differences is accumulated in double precision.
        var sum = 0d;

        // The pass goes over the keys of the "before" snapshot in a stable order of characters.
        foreach (var key in before.Keys.OrderBy(x => x, StringComparer.Ordinal))
        {
            // A key absent from the "after" snapshot is a divergence of the set.
            if (!after.TryGetValue(key, out var next))
                throw new InvalidOperationException("POSTFIX_ADAPTER_KEY_MISSING:" + key);

            // A different array length is a divergence of the shape.
            if (before[key].Length != next.Length)
                throw new InvalidOperationException("POSTFIX_ADAPTER_LENGTH_MISMATCH:" + key);

            // Each difference is squared and accumulated.
            for (var index = 0; index < next.Length; index++)
            {
                var difference = (double)next[index] - before[key][index];
                sum += difference * difference;
            }
        }

        // The length of the difference is the root of the accumulated sum of squares.
        return Math.Sqrt(sum);
    }

    // The difference FOR EACH adapter array separately: the key of the array and the length of its
    // own difference. One summary length over all the arrays at once does not say
    // whether each array has shifted: a non-zero sum can be given even by one array out of
    // sixteen. So "16 out of 16 are touched" is a statement that is measured
    // only here, by a separate number for each array.
    public static IReadOnlyDictionary<string, double> AdapterDeltaPerKey(
        IReadOnlyDictionary<string, float[]> before,
        IReadOnlyDictionary<string, float[]> after)
    {
        // The sets of keys must match: otherwise different arrays are compared.
        if (before.Count != after.Count)
            throw new InvalidOperationException("POSTFIX_ADAPTER_KEY_SET_MISMATCH");

        // The result is assembled in a stable order of characters: a human reads it.
        var perKey = new Dictionary<string, double>(StringComparer.Ordinal);

        // The pass goes over the keys of the "before" snapshot in the same order as the summary length.
        foreach (var key in before.Keys.OrderBy(x => x, StringComparer.Ordinal))
        {
            // A key absent from the "after" snapshot is a divergence of the set.
            if (!after.TryGetValue(key, out var next))
                throw new InvalidOperationException("POSTFIX_ADAPTER_KEY_MISSING:" + key);

            // A different array length is a divergence of the shape.
            if (before[key].Length != next.Length)
                throw new InvalidOperationException("POSTFIX_ADAPTER_LENGTH_MISMATCH:" + key);

            // The sum of the squares of the differences of this one array is accumulated separately.
            var sum = 0d;

            // Each difference inside the array is squared and accumulated.
            for (var index = 0; index < next.Length; index++)
            {
                var difference = (double)next[index] - before[key][index];
                sum += difference * difference;
            }

            // The length of the difference of this array is the root of its own sum.
            perKey[key] = Math.Sqrt(sum);
        }

        // The ready table "array -> its difference" is returned to the caller.
        return perKey;
    }

    // The fingerprint of a set of parameters: the rank, all the dimensions, then all the values
    // in binary form. A bit-by-bit comparison forbids hiding a divergence
    // by weakening the tolerance.
    public static string ParametersHash(IEnumerable<Parameter> parameters)
    {
        // The bytes are collected in memory and not on disk: this is diagnostics, not an artifact.
        using var stream = new MemoryStream();

        // The write goes by a binary writer in an encoding without a byte order mark.
        using var writer = new BinaryWriter(stream, new UTF8Encoding(false), leaveOpen: true);

        // The pass goes in the order of the parameters declared by the caller.
        foreach (var parameter in parameters)
        {
            // First the rank of the shape is written.
            writer.Write(parameter.Value.Shape.Rank);

            // Then all the dimensions in storage order.
            foreach (var dimension in parameter.Value.Shape.Dimensions) writer.Write(dimension);

            // Then all the values in storage order.
            foreach (var value in parameter.Value.Data) writer.Write(value);
        }

        // The buffer is flushed to the end before the fingerprint is taken.
        writer.Flush();

        // The fingerprint is computed from the actually collected bytes.
        return Sha256Hex(stream.ToArray());
    }

    // A receipt about the actually loaded product assemblies: the place, the fingerprint and
    // the assembly identifier. Without it one cannot say exactly which bytes computed
    // this result. The assemblies are taken from the types actually used and not by a
    // presumed directory name.
    public static string NativeAssemblyReceipt()
    {
        // The three assemblies that compute this result are named in human words.
        var targets = new (string Human, System.Reflection.Assembly Assembly)[]
        {
            ("ядро тензоров, где находится изменённое растягивающее умножение", typeof(TensorOps).Assembly),
            ("модель, которая вызывает нормализацию и растягивающее умножение", typeof(LlmModel).Assembly),
            ("обучатель предпочтений, который делает учебное обновление", typeof(DpoTrainer).Assembly),
        };

        // The lines of the receipt are collected one per assembly.
        var parts = new List<string>();

        // The pass goes over the three named assemblies.
        foreach (var (human, assembly) in targets)
        {
            // The simple name of the assembly is taken from its own description.
            var name = assembly.GetName().Name ?? "БЕЗ_ИМЕНИ";

            // Without a place on disk the fingerprint of the file cannot be taken; this is said directly.
            if (string.IsNullOrEmpty(assembly.Location))
            {
                parts.Add($"{human} ({name}): расположение недоступно, отпечаток файла снять нельзя");
                continue;
            }

            // The fingerprint is computed from the actual bytes of the loaded library.
            var hash = Sha256Hex(File.ReadAllBytes(assembly.Location));

            // The assembly identifier distinguishes two assemblies with the same file name.
            var moduleId = assembly.ManifestModule.ModuleVersionId;

            // The ready line of the receipt is added to the common list.
            parts.Add(
                $"{human} ({name}): файл {assembly.Location}, отпечаток {hash}, "
                + $"опознаватель сборки {moduleId}");
        }

        // The receipt is returned as one human-readable multi-line record.
        return string.Join(Environment.NewLine, parts);
    }

    // ── Small helpers ───────────────────────────────────────────────────

    // The structure of the model is assembled from the passport field by field.
    private static ModelConfig BuildModelConfig(JsonElement model)
        => new()
        {
            VocabSize = model.GetProperty("VocabSize").GetInt32(),
            ContextLen = model.GetProperty("ContextLen").GetInt32(),
            HiddenDim = model.GetProperty("HiddenDim").GetInt32(),
            NumLayers = model.GetProperty("NumLayers").GetInt32(),
            NumHeads = model.GetProperty("NumHeads").GetInt32(),
            NumKvHeads = model.GetProperty("NumKvHeads").GetInt32(),
            FfnHiddenDim = model.GetProperty("FfnHiddenDim").GetInt32(),
            RopeTheta = model.GetProperty("RopeTheta").GetSingle(),
            RmsNormEps = model.GetProperty("RmsNormEps").GetSingle(),
        };

    // The settings of the low-rank adapters are assembled from the passport field by field.
    private static LoraConfig BuildLoraConfig(JsonElement lora)
        => new()
        {
            Rank = lora.GetProperty("Rank").GetInt32(),
            Alpha = lora.GetProperty("Alpha").GetSingle(),
            Dropout = lora.GetProperty("Dropout").GetSingle(),
            TargetModules = lora.GetProperty("TargetModules").EnumerateArray()
                .Select(value => value.GetString()!).ToArray(),
        };

    // The seeds and the names of the random streams are assembled from the passport field by field.
    private static LoraPairRandomSeedAuthority BuildSeedAuthority(JsonElement seeds)
        => new(
            seeds.GetProperty("root_initialization_seed").GetUInt64(),
            seeds.GetProperty("policy_dropout_stream_domain").GetString()!,
            seeds.GetProperty("reference_dropout_stream_domain").GetString()!);

    // The fingerprint of the bytes in lower-case hexadecimal characters.
    public static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // The climb from the build folder to the root of the working copy. The root is confirmed
    // by the project file of preference training: a fake root in a temporary
    // folder with a planted solution file would look like a working copy.
    public static string RepositoryRoot()
    {
        // The search begins from the directory from which the test assembly is launched.
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        // The climb goes up as long as there is a parent directory.
        while (current is not null)
        {
            // The root is the directory where the project of preference training lies.
            if (File.Exists(Path.Combine(current.FullName, "11.DPO", "DPO.csproj")))
                return current.FullName;

            // Otherwise the search continues one level higher.
            current = current.Parent;
        }

        // Without a found root it is impossible to continue: the paths of the donor and of the passport are unknown.
        throw new DirectoryNotFoundException("POSTFIX_REPOSITORY_ROOT_NOT_FOUND");
    }

    // The lease of the permission to change the weights: an existing sample of the tests.
    // The product admission is not weakened by this, the historical issuer is not
    // copied, no public bypass appears.
    private sealed class PostfixTestLease : IDpoMutationAdmissionIssuer
    {
        // The permission is issued for the time of one step and is released by the caller.
        public IDisposable AcquireDpoTrainerMutationPermit() => new CancellationTokenSource();

        // Releasing the lease holds nothing additional.
        public void Dispose() { }
    }
}
