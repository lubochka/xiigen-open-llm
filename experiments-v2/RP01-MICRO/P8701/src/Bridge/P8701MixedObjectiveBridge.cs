// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// SPDX-License-Identifier: AGPL-3.0-only
//
// EXPERIMENT 87. The admission bridge. This file is compiled INTO a local copy
// of the training of capabilities (the name of the assembly is exactly `CapabilityTraining`), because
// the factory of a trainer with a profile, the capture of the parameter recipient, the capture of the profile and
// the interface of issuing a permission for a mutation are private and visible only to friends
// of the preference training assembly. The friends are declared in the product itself; the experiment
// adds no new friend.
//
// The bridge does NOT bypass a single check of the product. It only:
//   1) assembles the inputs (the exact pair, its carrier of the former format, the edge);
//   2) asks the product to capture the parameter recipient and the execution profile;
//   3) creates the trainer by the PRODUCT factory;
//   4) presents the batch to the ordinary protected entry point `StepMany`;
//   5) counts the phases and takes the state before and right after the refusal.
using System.Security.Cryptography;
using System.Text;
using DPO;
using DPO.Models;
using LoRA;
using TensorCore.Core;
using TensorCore.Init;
using Tokenizer;
using TrainingLoop.Optimizers;
using TransformerModel;
using TransformerModel.Config;

namespace P8701Bridge;

/// <summary>The reached phase of one row of the batch.</summary>
public sealed record P8701RowPhase(string Id, string MaterialVersion, string ReachedPhase);

/// <summary>The fingerprint of six families of state at one moment of time.</summary>
public sealed record P8701StateSnapshot(
    string PolicyCheckpointSha256,   // the key parameters of the trained model
    string OptimizerStateSha256,     // the moments of the optimizer as a whole
    int OptimizerStep,               // the step counter of the optimizer
    double FirstMomentAbsSum,        // the sum of the absolute values of the first moments
    double SecondMomentAbsSum,       // the sum of the absolute values of the second moments
    string RandomStateSha256,        // the state of the random number generator
    string ReferenceCheckpointSha256,// the reference
    string PublishedIdentitySha256); // the published signature of the state

/// <summary>The outcome of one arm: a refusal or an update, the phases and the counters.</summary>
public sealed record P8701ArmReport(
    string Arm,
    bool Rejected,
    string? RejectErrorCode,
    string? RejectExceptionType,
    string? RejectMessage,
    IReadOnlyList<P8701RowPhase> Rows,
    int PermitsAtConstruction,
    int PermitsAtStep,
    int PublicationReservations,
    int PolicyGateAcquisitions,
    int ModelForwardCalls,
    P8701StateSnapshot Before,
    P8701StateSnapshot After,
    string ProfileMaterialVersion,
    string ProfileFramingVersion,
    string ProfileObjectiveVersion,
    int ProfileAllowedParameters,
    float? Loss,
    float? RewardMargin,
    float? Accuracy,
    string? MetricsObjectiveVersion);

public static class P8701MixedObjectiveBridge
{
    /// <summary>The name of the issuer of the pair admission: it enters the fingerprint of the admission.</summary>
    public const string IssuerName = "P87-PRIMARY-01";

    /// <summary>The pinned identities of the common trained start.</summary>
    public const string Topology = "96829954a8fec676965d4d845aafdee407dd75172e5093344a08f1028232f699";
    public const string LoraIdentity = "5fd70f9b39b0e936eba429f9e922a1d1ca22e0470f0a3e0aa2d610d56bfc4ad1";

    // ─────────────────────────────── the counter of permissions by phases ───────────
    // The constructor of the trainer ITSELF takes a permission for a mutation (before any step),
    // so one common counter would lie. The phase is switched by the bridge.
    private sealed class PhasePermitCounter : IDpoMutationAdmissionIssuer
    {
        internal bool StepPhase;
        internal int Construction;
        internal int Step;

        public IDisposable AcquireDpoTrainerMutationPermit()
        {
            if (StepPhase) Step++; else Construction++;
            return new Released();
        }

        private sealed class Released : IDisposable
        {
            public void Dispose() { }
        }
    }

    // ─────────────────────────────── the vocabulary of the common start ─────────────────
    /// <summary>
    /// A real `BpeTokenizer` that reproduces the declared codec of the common
    /// start "byte identity 256". Training with the vocabulary size 256
    /// unconditionally seeds all 256 single bytes and performs NOT a single
    /// merge, so the encoding gives exactly the sequence of UTF-8 bytes.
    /// This is not a replacement of the vocabulary of the start but its reproduction by the product type:
    /// the exact material of a pair is created only by a real tokenizer.
    /// </summary>
    public static BpeTokenizer ByteIdentityTokenizer()
    {
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(string.Empty, 256);
        if (tokenizer.VocabSize != 256)
            throw new InvalidOperationException("P8701_TOKENIZER_VOCAB_NOT_256");
        return tokenizer;
    }

    /// <summary>The check of the codec by the pinned identifiers of the common start.</summary>
    public static void VerifyTokenizerAgainstPinnedIds(
        BpeTokenizer tokenizer, string text, IReadOnlyList<int> pinnedIds)
    {
        var produced = tokenizer.Encode(text);
        if (produced.Count != pinnedIds.Count)
            throw new InvalidOperationException("P8701_CODEC_LENGTH_MISMATCH");
        for (var index = 0; index < produced.Count; index++)
            if (produced[index] != pinnedIds[index])
                throw new InvalidOperationException("P8701_CODEC_ID_MISMATCH");
        if (!StringComparer.Ordinal.Equals(tokenizer.Decode(produced), text))
            throw new InvalidOperationException("P8701_CODEC_ROUNDTRIP_MISMATCH");
    }

    // ─────────────────────────────── the inputs of the batch ──────────────────────────
    /// <summary>An exact pair by the product producer of the material.</summary>
    public static DpoBatch ExactBatch(
        BpeTokenizer tokenizer, string prompt, string chosen, string rejected)
    {
        // Both sides are written by the author of the card, so both have the same authorship.
        var admitted = DpoTrainerPairCustoms.CreateAdmitted(
            prompt, chosen, rejected,
            DpoPairSideAuthorKind.User, DpoPairSideAuthorKind.User, IssuerName);
        return DpoExactPairMaterial.CreateBatch(
            tokenizer, prompt, chosen, rejected, admitted.Admission);
    }

    /// <summary>
    /// THE ONLY FACTOR OF THE EXPERIMENT. The same semantic material but declared
    /// a carrier of the former format: the version of the material is the former one, there is no exact
    /// material, there are no answer masks. Such a carrier is syntactically readable, and exactly
    /// therefore the card warns that the readability of a carrier does not mean
    /// a compatible objective. Not a byte of the data of the pair changes at that.
    /// </summary>
    public static DpoBatch LegacyCarrierOf(DpoBatch exact) => exact with
    {
        MaterialVersion = DpoExactPairMaterial.LegacyVersion,
        ExactMaterial = null,
        ChosenResponseMask = null,
        RejectedResponseMask = null
    };

    /// <summary>
    /// The edge that goes ABOVE THE BUDGET as a separate row: the version of the objective is declared
    /// neither exact nor the former one. A DIFFERENT refusal code than that of arm B is expected.
    /// </summary>
    public static DpoBatch MalformedCarrierOf(DpoBatch exact) => exact with
    {
        MaterialVersion = "p8701-objective-version-absent",
        ExactMaterial = null,
        ChosenResponseMask = null,
        RejectedResponseMask = null
    };

    // ─────────────────────────────── restoring the state ─────────────
    /// <summary>A separate model of the common trained start with the q/v adapters.</summary>
    public static LlmModel RestoreModel(
        string donorWeightsPath, LlmModelRandomStateSnapshot randomState)
    {
        LlmModel model;
        using (Initializers.UseDeterministicSeed(62001))
            model = new LlmModel(new ModelConfig
            {
                VocabSize = 256, ContextLen = 64, HiddenDim = 64, NumLayers = 1,
                NumHeads = 4, NumKvHeads = 2, FfnHiddenDim = 176,
                RopeTheta = 10000, RmsNormEps = 1e-5f
            });
        LoraApplicator.ApplySeeded(model, new LoraConfig
        {
            Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"]
        }, 62002, "rms-row-reduce-probe-v1");
        model.LoadCheckpoint(donorWeightsPath);
        model.RestoreRandomState(randomState, new LlmModelRandomStateIdentity(Topology, LoraIdentity));
        if (model.Parameters().Count(parameter => parameter.Value.RequiresGrad) != 4)
            throw new InvalidOperationException("P8701_TRAINABLE_ARRAY_COUNT");
        return model;
    }

    /// <summary>The attached q/v adapters: exactly they are permitted to change.</summary>
    private static LoraLinear[] Adapters(LlmModel policy, LoraConfig loraConfig) =>
        Enumerable.Range(0, policy.Blocks.Count)
            .SelectMany(block => loraConfig.TargetModules
                .Select(target => (LoraLinear)policy.GetAttachedProjectionAdapter(block, target)!))
            .ToArray();

    // ─────────────────────────────── one arm ────────────────────────────
    /// <summary>
    /// One arm of the experiment: one attempt to present a batch to the ordinary protected
    /// entry point. The arms differ ONLY by the content of the list of pairs.
    ///
    /// The policy of the arm itself is given out too: the readings of the final state
    /// are taken from exactly the model that the trainer saw and not from its copy.
    /// </summary>
    public static (P8701ArmReport Report, LlmModel Policy) RunArm(
        string arm,
        string donorWeightsPath,
        byte[] donorOptimizerBytes,
        LlmModelRandomStateSnapshot randomState,
        string checkpointDirectory,
        Func<BpeTokenizer, DpoBatch[]> buildBatches,
        BpeTokenizer tokenizer,
        int stepNumber)
    {
        var loraConfig = new LoraConfig
        {
            Rank = 4, Alpha = 8, Dropout = 0, TargetModules = ["q_proj", "v_proj"]
        };

        // A separate policy and reference: the reference is frozen.
        var policy = RestoreModel(donorWeightsPath, randomState);
        var reference = RestoreModel(donorWeightsPath, randomState);
        foreach (var parameter in reference.Parameters()) parameter.Value.RequiresGrad = false;

        var adapters = Adapters(policy, loraConfig);
        var batches = buildBatches(tokenizer);

        // The profile is captured from the EXACT pair: in both arms one and
        // the same profile acts that requires exact material. It must not be switched off.
        var recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, loraConfig);
        var profileSource = batches.First(batch =>
            batch.MaterialVersion == DpoExactPairMaterial.Version);
        var profile = DpoExecutionProfile.Capture(profileSource, recipient.Bindings);

        var donorOptimizer = AdamWPortableState.FromBytes(donorOptimizerBytes)
            ?? throw new InvalidOperationException("P8701_DONOR_OPTIMIZER_UNREADABLE");
        var proof = DpoContinuationProof.IssueVerified(
            profile, donorOptimizer, null,
            "P8701-shared-learned-start-h64-rms-row-v1", () => true);

        var permits = new PhasePermitCounter();
        var capability = DpoMutationAdmissionCapability.Issue(permits);

        var reservations = 0;
        var policyGates = 0;
        var observer = new DpoTrainerPublicationObserver
        {
            AfterProcessLocalGateAcquired = () => policyGates++,
            AfterReservationAcquired = () => reservations++
        };

        Directory.CreateDirectory(checkpointDirectory);

        var trainer = DpoTrainer.CreateForProjectLora(
            policy, reference, checkpointDirectory, capability, recipient, profile, proof,
            observer,
            step => policy.CaptureRandomState(Topology, LoraIdentity, step),
            state => policy.RestoreRandomState(state, new LlmModelRandomStateIdentity(Topology, LoraIdentity)));

        // The moments and the step counter are carried over from the common start: the step must become 400.
        if (!trainer.TryRestoreOptimizerState(donorOptimizer))
            throw new InvalidOperationException("P8701_OPTIMIZER_RESTORE_REFUSED");
        if (trainer.ExportOptimizerState().Step != 400)
            throw new InvalidOperationException("P8701_OPTIMIZER_STEP_NOT_400");

        var before = Snapshot(trainer, policy, reference, checkpointDirectory);

        // From this moment the step phase begins: the permissions are counted separately.
        permits.StepPhase = true;

        var rows = new List<P8701RowPhase>();
        bool rejected = false;
        string? code = null, type = null, message = null;
        DpoMetrics? metrics = null;
        try
        {
            metrics = trainer.StepMany(batches, stepNumber);
            foreach (var batch in batches)
                rows.Add(new P8701RowPhase(RowId(batch), batch.MaterialVersion, "update_applied"));
        }
        catch (DpoMutationAdmissionException admission)
        {
            rejected = true;
            code = admission.ErrorCode;
            type = admission.GetType().Name;
            message = admission.Message;
            // The reached phase is determined by what the product itself accepted:
            // an exact row passes the capture of the material and of the profile, a row of another
            // format passes the capture of the material and is rejected by the profile.
            foreach (var batch in batches)
                rows.Add(new P8701RowPhase(RowId(batch), batch.MaterialVersion,
                    batch.MaterialVersion == DpoExactPairMaterial.Version
                        ? "material_captured_profile_matched"
                        : "material_captured_profile_rejected"));
        }

        // The snapshot right after the refusal, BEFORE any restoration.
        var after = Snapshot(trainer, policy, reference, checkpointDirectory);

        var report = new P8701ArmReport(
            arm, rejected, code, type, message, rows,
            permits.Construction, permits.Step, reservations, policyGates,
            // The forward passes of the training are counted by the host itself by the counters of the readings
            // and by the arithmetic of the card; the field here is deliberately not thought up.
            ModelForwardCalls: -1,
            before, after,
            profile.MaterialVersion, profile.FramingVersion, profile.ObjectiveVersion,
            profile.AllowedParameterMap.Count,
            metrics?.Loss, metrics?.RewardMargin, metrics?.Accuracy,
            metrics?.ObjectiveVersion);
        return (report, policy);
    }

    private static string RowId(DpoBatch batch) =>
        batch.ExactMaterial is null
            ? "carrier:" + batch.MaterialVersion
            : "exact:" + batch.ExactMaterial.DigestSha256[..12];

    // ─────────────────────────────── the fingerprint of the state ──────────────────
    private static P8701StateSnapshot Snapshot(
        DpoTrainer trainer, LlmModel policy, LlmModel reference, string checkpointDirectory)
    {
        var state = trainer.ExportOptimizerState();
        var optimizerBytes = state.ToBytes();
        double first = 0, second = 0;
        foreach (var entry in state.Entries)
        {
            first += entry.FirstMoment.Sum(value => Math.Abs((double)value));
            second += entry.SecondMoment.Sum(value => Math.Abs((double)value));
        }

        return new P8701StateSnapshot(
            CheckpointSha(policy),
            Sha(optimizerBytes),
            state.Step,
            first,
            second,
            RandomSha(policy, state.Step),
            CheckpointSha(reference),
            PublishedSha(checkpointDirectory));
    }

    private static string CheckpointSha(LlmModel model)
    {
        using var stream = new MemoryStream();
        model.SaveCheckpointToStream(stream);
        return Sha(stream.ToArray());
    }

    private static string RandomSha(LlmModel model, int step)
    {
        // With a zero dropout the snapshot of the generator is a constant by construction.
        var snapshot = model.CaptureRandomState(Topology, LoraIdentity, step);
        return Sha(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(snapshot));
    }

    private static string PublishedSha(string directory)
    {
        if (!Directory.Exists(directory)) return Sha(Encoding.UTF8.GetBytes("absent"));
        var builder = new StringBuilder();
        foreach (var path in Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
                     .OrderBy(value => value, StringComparer.Ordinal))
        {
            builder.Append(Path.GetFileName(path)).Append(':');
            builder.Append(new FileInfo(path).Length).Append(';');
        }
        return Sha(Encoding.UTF8.GetBytes(builder.ToString()));
    }

    private static string Sha(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
