// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using TensorCore.Core;
using DPO.Models;
using LoRA;
using TensorCore.Layers;
using TrainingLoop.Optimizers;
using TransformerModel;

namespace DPO;

public enum DpoTrainerArtifactKind
{
    ReservationLock,
    PolicySerialization,
    PolicyStaging,
    MetricsStaging,
    PolicyFinal,
    MetricsFinal
}

internal enum DpoReservationPlatform
{
    Windows,
    Unix
}

internal enum DpoReservationFailurePhase
{
    Create,
    Open,
    Lock
}

public enum DpoTrainerArtifactIdentityPlatform
{
    Windows = 1,
    Linux = 2
}

public readonly record struct DpoTrainerArtifactIdentity(
    DpoTrainerArtifactIdentityPlatform Platform,
    ulong VolumeSerialNumber,
    ulong FileIdLow,
    ulong FileIdHigh);

public sealed record DpoTrainerArtifactOwnershipProof(
    int Step,
    DpoTrainerArtifactKind Kind,
    string Path,
    long Length,
    string Sha256,
    uint LinkCount,
    DpoTrainerArtifactIdentity Identity,
    DpoTrainerArtifactKind? TransitionFromKind = null,
    string? TransitionFromPath = null,
    DpoTrainerArtifactIdentity? TransitionFromIdentity = null);

// Direct preference optimization receives pairs that have already been validated and packaged:
// the preferred and rejected responses are represented as tensors of one context.
// Checks of licensing, data provenance, and training/evaluation separation begin
// upstream, but the low-level trainer holds the final boundary before the weights.
// The frozen reference model provides the starting point; only the trainable
// model receives gradients. Its weights and output directory may be changed only with
// a valid permit issued by the server boundary.
// Direct Preference Optimisation trainer.
// Loss = -E[log σ(β · (log π(y_w|x) - log π(y_l|x) - log π_ref(y_w|x) + log π_ref(y_l|x)))]
// DNA rule 8: metrics are saved BEFORE incrementing the step counter.
public sealed record DpoTrainingOptimizerSettings(
    float LearningRate,
    float Beta1,
    float Beta2,
    float WeightDecay,
    float Epsilon)
{
    public bool IsWellFormed
        => float.IsFinite(LearningRate) && LearningRate > 0f
           && float.IsFinite(Beta1) && Beta1 >= 0f && Beta1 < 1f
           && float.IsFinite(Beta2) && Beta2 >= 0f && Beta2 < 1f
           && float.IsFinite(WeightDecay) && WeightDecay >= 0f
           && float.IsFinite(Epsilon) && Epsilon > 0f;
}

public sealed record DpoTrainingPublicationBundle(
    AdamWPortableState OptimizerState,
    LlmModelRandomStateSnapshot? RandomState,
    int OptimizerStateStep,
    int DpoStep,
    string TrialWeightsSha256 = "",
    long TrialWeightsByteLength = 0,
    DpoExecutionProfile? ExecutionProfile = null)
{
    public int Step => OptimizerStateStep;
}

public sealed record DpoRandomStateColdStartAuthorization(
    string AuthorityId,
    string Reason,
    ulong RootSeed)
{
    public bool IsWellFormed
        => !string.IsNullOrWhiteSpace(AuthorityId) &&
           !string.IsNullOrWhiteSpace(Reason) &&
           AuthorityId.Length <= 256 && Reason.Length <= 512 &&
           AuthorityId.IndexOfAny(['\r', '\n']) < 0 &&
           Reason.IndexOfAny(['\r', '\n']) < 0;
}

public sealed record DpoAllowedParameterIdentity(string Key, int ElementCount);

/// <summary>Closed identity of the validated execution, not caller-supplied labels.</summary>
public sealed class DpoExecutionProfile
{
    public const string MismatchErrorCode = "DPO_CONTINUATION_PROFILE_MISMATCH";

    // FIX-SC: this execution's input version identifies exactly what input the model receives.
    //
    // The previous and only input used so far: the entire sequence.
    // It remains the default, so a profile captured or restored
    // in the previous way describes exactly the previous execution.
    public const string FullSequenceInputVersion = "full-sequence-input-v1";

    // The assigned shifted input: the model receives the prefix without the last token, while
    // targets are shifted by one token. This is a separate execution version, not
    // a variant of the previous one: continuation captured on one input does not fit the other.
    public const string ShiftedPrefixInputVersion = "shifted-prefix-input-v2";

    private DpoExecutionProfile(string material, string framing, string objective, string input,
        IEnumerable<DpoAllowedParameterIdentity> parameters)
    {
        MaterialVersion = material; FramingVersion = framing; ObjectiveVersion = objective;
        // The input version is stored alongside material, framing, and objective versions:
        // all four together form the execution identity.
        InputVersion = input;
        AllowedParameterMap = Array.AsReadOnly(parameters.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray());
        RequireCurrent();
    }
    public string MaterialVersion { get; }
    public string FramingVersion { get; }
    public string ObjectiveVersion { get; }

    /// <summary>FIX-SC: what input the model receives — the full sequence or a shifted prefix.</summary>
    public string InputVersion { get; }
    public IReadOnlyList<DpoAllowedParameterIdentity> AllowedParameterMap { get; }
    internal static DpoExecutionProfile Capture(DpoBatch validatedBatch, IReadOnlyList<AdamWParameterBinding> bindings,
        string inputVersion = FullSequenceInputVersion)
    {
        if (validatedBatch.MaterialVersion != DpoExactPairMaterial.Version || validatedBatch.ExactMaterial is null) Mismatch();
        return new(validatedBatch.MaterialVersion, DpoExactPairMaterial.FramingVersion,
            DpoExactPairMaterial.ObjectiveVersion, inputVersion, bindings.Select(x => new DpoAllowedParameterIdentity(x.Key, x.Parameter.Value.Data.Length)));
    }
    // The previous receipt format did not record the input version, so the restored
    // profile defaults to describing the previous full input. This fails safely:
    // shifted execution will not accept that continuation.
    internal static DpoExecutionProfile FromVerifiedManifest(string material, string framing, string objective,
        IEnumerable<DpoAllowedParameterIdentity> parameters, string inputVersion = FullSequenceInputVersion)
        => new(material, framing, objective, inputVersion, parameters);
    internal void RequireCurrent()
    {
        if (MaterialVersion != DpoExactPairMaterial.Version || FramingVersion != DpoExactPairMaterial.FramingVersion ||
            ObjectiveVersion != DpoExactPairMaterial.ObjectiveVersion || AllowedParameterMap.Count == 0 ||
            // FIX-SC: the input version must be one of the two assigned versions; an invented
            // input name does not constitute an execution.
            InputVersion is not (FullSequenceInputVersion or ShiftedPrefixInputVersion) ||
            AllowedParameterMap.Any(x => x is null || string.IsNullOrWhiteSpace(x.Key) || x.ElementCount <= 0) ||
            AllowedParameterMap.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() != AllowedParameterMap.Count) Mismatch();
    }
    internal bool Matches(DpoExecutionProfile other) => MaterialVersion == other.MaterialVersion &&
        FramingVersion == other.FramingVersion && ObjectiveVersion == other.ObjectiveVersion &&
        // FIX-SC: different inputs mean different executions, even with the same material and weights.
        InputVersion == other.InputVersion && AllowedParameterMap.SequenceEqual(other.AllowedParameterMap);
    internal static void Mismatch() => throw new DpoMutationAdmissionException("The exact DPO continuation profile/source proof does not match execution.", MismatchErrorCode);
}

/// <summary>Issued only after canonical manifest/address/hash/readback validation.</summary>
public sealed class DpoContinuationProof
{
    private readonly byte[] _optimizerBytes;
    private readonly byte[]? _randomBytes;
    private readonly Func<bool> _sourceStillMatches;
    private DpoContinuationProof(DpoExecutionProfile profile, AdamWPortableState optimizer,
        LlmModelRandomStateSnapshot? random, string sourceIdentity, Func<bool> sourceStillMatches)
    {
        Profile = profile; SourceIdentity = sourceIdentity; _optimizerBytes = optimizer.ToBytes();
        _randomBytes = RandomBytes(random); _sourceStillMatches = sourceStillMatches;
    }
    public DpoExecutionProfile Profile { get; }
    public string SourceIdentity { get; }
    internal static DpoContinuationProof IssueVerified(DpoExecutionProfile profile, AdamWPortableState optimizer,
        LlmModelRandomStateSnapshot? random, string sourceIdentity, Func<bool> sourceStillMatches)
    {
        profile.RequireCurrent();
        if (string.IsNullOrWhiteSpace(sourceIdentity) || !sourceStillMatches()) DpoExecutionProfile.Mismatch();
        return new(profile, optimizer, random, sourceIdentity, sourceStillMatches);
    }
    public void RequireMatches(AdamWPortableState? optimizer, LlmModelRandomStateSnapshot? random)
    {
        Profile.RequireCurrent();
        var bytes = RandomBytes(random);
        if (optimizer is null || !CryptographicOperations.FixedTimeEquals(_optimizerBytes, optimizer.ToBytes()) ||
            (_randomBytes is null ? bytes is not null : bytes is null || !CryptographicOperations.FixedTimeEquals(_randomBytes, bytes)) ||
            !_sourceStillMatches()) DpoExecutionProfile.Mismatch();
    }
    internal void RequireProfile(DpoExecutionProfile profile)
    { if (!Profile.Matches(profile)) DpoExecutionProfile.Mismatch(); }
    private static byte[]? RandomBytes(LlmModelRandomStateSnapshot? state)
        => state is null ? null : System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(state);
}

/// <summary>Actual installed project-LoRA objects and their immutable canonical bindings.</summary>
internal sealed class DpoProjectLoraRecipient
{
    internal const string InvalidErrorCode = "DPO_PROJECT_LORA_RECIPIENT_INVALID";
    private readonly LlmModel _policy, _reference;
    private readonly LoraConfig _config;
    private readonly LoraLinear[] _adapters;
    private readonly byte[] _referenceHash;
    internal IReadOnlyList<AdamWParameterBinding> Bindings { get; }
    private DpoProjectLoraRecipient(LlmModel policy, LlmModel reference, IReadOnlyList<LoraLinear> adapters, LoraConfig config)
    {
        _policy = policy; _reference = reference; _adapters = adapters.ToArray();
        _config = LoraApplicator.ValidateAndCanonicalize(config);
        var allowed = _adapters.SelectMany(x => x.AdapterParameters).Select(x => x.Parameter).ToHashSet(ReferenceEqualityComparer.Instance);
        Bindings = Array.AsReadOnly(policy.GetCheckpointParameterEntries().Where(x => allowed.Contains(x.Parameter))
            .Select(x => new AdamWParameterBinding(x.Key, x.Parameter)).OrderBy(x => x.Key, StringComparer.Ordinal).ToArray());
        _referenceHash = HashReference(); RequireValid();
        // FIX-PD: the dropout eligibility of the shortened per-side forward is fixed here once,
        // on the already validated topology, so no later caller flag can switch that shortening
        // on for a pair whose random stream was never measured with it.
        AllActiveDropoutIsZero = AllDropoutIsZero(policy, _config) && AllDropoutIsZero(reference, _config);
        // FIX-LC: immutable frozen-reference identity, fixed
        // here once. The answer cache uses it as part of the key and does not hash
        // the full reference on every access.
        ReferenceIdentity = Convert.ToHexString(_referenceHash);
        // Live identity of the ACTUAL parameter objects, captured here once.
        //
        // Why it is separate from reference identity. Reference identity hashes its CONTENT,
        // while binding keys are NAMES. Two recipients captured from the same
        // checkpoint file have identical content and names but modify different
        // objects in memory. Thus only this string distinguishes one actual weight set from
        // another; without it, substitution of another project's adapter passes silently.
        //
        // Concatenation follows the same fixed key order already used by the bindings
        // (sorted by key above), making the string reproducible when the exact same
        // objects are captured again.
        LiveParameterIdentity = string.Join(
            "|",
            Bindings.Select(binding => DpoLiveParameterHandles.Handle(binding.Parameter)));
    }

    internal string ReferenceIdentity { get; }

    /// <summary>Identity of this recipient's live parameter objects: neither content nor names.</summary>
    internal string LiveParameterIdentity { get; }

    // FIX-PD: is every neuron-dropout probability this pair can activate a known exact zero?
    // The measured shortened per-side forward was taken with dropout switched off everywhere.
    // Dropout draws one random number per input element, so a shorter input shifts the whole
    // following random stream and with it the model's own answer; that case was never measured.
    internal bool AllActiveDropoutIsZero { get; }

    // FIX-PD: read the neuron-dropout probability of every adapter slot this configuration can
    // activate on one model. A probability that cannot be read counts as unknown, never as zero.
    private static bool AllDropoutIsZero(LlmModel model, LoraConfig config)
    {
        // The canonical configuration states the probability every attached adapter must carry.
        if (config.Dropout is not 0f) return false;
        // Walk exactly the block/target slots the topology validation above already walks.
        for (var block = 0; block < model.Blocks.Count; block++)
            foreach (var target in config.TargetModules)
            {
                // An empty slot holds no adapter, so it can activate no dropout of its own.
                if (model.GetAttachedProjectionAdapter(block, target) is not { } attached) continue;
                // Only a LoRA adapter states its probability here; any other adapter is unknown.
                if (attached is not LoraLinear adapter) return false;
                // A positive, a negative, or a not-a-number probability is outside the measured area.
                if (adapter.DropoutProbability is not 0f) return false;
            }
        // Every slot this configuration can run on this model carries a known zero probability.
        return true;
    }
    internal static DpoProjectLoraRecipient Capture(LlmModel policy, LlmModel reference, IReadOnlyList<LoraLinear> adapters, LoraConfig config)
        => new(policy, reference, adapters, config);
    internal static void RequirePreparedPolicy(LlmModel policy, LoraConfig config)
    {
        var canonical = LoraApplicator.ValidateAndCanonicalize(config);
        if (canonical.TargetModules.Length == 0) Invalid();
        var slots = Enumerable.Range(0, policy.Blocks.Count).SelectMany(block => canonical.TargetModules
            .Select(target => policy.GetAttachedProjectionAdapter(block, target))).ToArray();
        if (slots.All(x => x is null))
        {
            if (policy.Parameters().Count() != policy.BaseParameters.Count) Invalid();
            return; // Explicit first preparation owns installing the absent topology.
        }
        if (slots.Any(x => x is not LoraLinear)) Invalid();
        var allowed = slots.Cast<LoraLinear>().SelectMany(x => x.AdapterParameters).Select(x => x.Parameter)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        var all = policy.GetCheckpointParameterEntries();
        if (allowed.Count != slots.Length * 2 || all.Count != policy.BaseParameters.Count + allowed.Count ||
            all.Any(x => x.Parameter.Value.RequiresGrad != allowed.Contains(x.Parameter)) ||
            policy.Parameters().Count() != all.Count) Invalid();
    }
    internal void RequireValid()
    {
        if (ReferenceEquals(_policy, _reference) || _policy.Config != _reference.Config || _adapters.Length == 0 ||
            _adapters.Distinct(ReferenceEqualityComparer.Instance).Count() != _adapters.Length ||
            _adapters.Length != _policy.Blocks.Count * _config.TargetModules.Length) Invalid();
        var installed = new HashSet<LoraLinear>(ReferenceEqualityComparer.Instance);
        for (var block = 0; block < _policy.Blocks.Count; block++)
            foreach (var target in _config.TargetModules)
            {
                if (_policy.GetAttachedProjectionAdapter(block, target) is not LoraLinear adapter || !_adapters.Contains(adapter) ||
                    !installed.Add(adapter) || adapter.Rank != _config.Rank || adapter.Alpha != _config.Alpha ||
                    adapter.DropoutProbability != _config.Dropout || adapter.AdapterParameters.Count != 2 ||
                    !adapter.AdapterParameters.Select(x => x.Suffix).SequenceEqual(new[] { "lora_a", "lora_b" })) Invalid();
            }
        var allowed = _adapters.SelectMany(x => x.AdapterParameters).Select(x => x.Parameter).ToHashSet(ReferenceEqualityComparer.Instance);
        var all = _policy.GetCheckpointParameterEntries();
        var bases = _policy.BaseParameters.ToHashSet(ReferenceEqualityComparer.Instance);
        if (allowed.Count != _adapters.Length * 2 || allowed.Overlaps(bases) || Bindings.Count != allowed.Count ||
            Bindings.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() != Bindings.Count ||
            all.Count != bases.Count + allowed.Count || _policy.Parameters().Count() != all.Count ||
            all.Select(x => x.Parameter).Distinct(ReferenceEqualityComparer.Instance).Count() != all.Count ||
            all.Any(x => !bases.Contains(x.Parameter) && !allowed.Contains(x.Parameter)) ||
            all.Any(x => x.Parameter.Value.RequiresGrad != allowed.Contains(x.Parameter)) ||
            Bindings.Any(x => !all.Any(entry => entry.Key == x.Key && ReferenceEquals(entry.Parameter, x.Parameter))) ||
            _reference.Parameters().Any(x => x.Value.RequiresGrad) || !CryptographicOperations.FixedTimeEquals(_referenceHash, HashReference())) Invalid();
        var reference = _reference.GetCheckpointParameterEntries();
        if (reference.Count != all.Count || _reference.Parameters().Count() != reference.Count) Invalid();
        foreach (var entry in all)
        {
            var other = reference.SingleOrDefault(x => x.Key == entry.Key);
            if (other is null || ReferenceEquals(entry.Parameter.Value.Data, other.Parameter.Value.Data) ||
                !entry.Parameter.Value.Shape.Dimensions.SequenceEqual(other.Parameter.Value.Shape.Dimensions) ||
                (bases.Contains(entry.Parameter) &&
                    !FrozenBaseBitsEqual(entry.Parameter.Value.Data, other.Parameter.Value.Data))) Invalid();
        }
    }
    // FIX-FBC: the same full bitwise comparison of the frozen base, without
    // unnecessary objects. For each base tensor on every call, the previous
    // predicate built two enumerable sequences over the numbers; this was
    // the sole source of unnecessary allocations in the integrity check.
    // It still compares the 32-bit patterns of the numbers, not their numeric
    // values: positive and negative zero differ, different NaN (Not a Number)
    // payloads differ, infinities of different signs
    // differ, and there is no tolerance. No check call site or check condition
    // is removed here: only the comparison method changes.
    private static bool FrozenBaseBitsEqual(float[] left, float[] right)
    {
        // Different lengths immediately mean different bases; the previous predicate returned the same result.
        if (left.Length != right.Length) return false;
        // Byte length is computed using long arithmetic BEFORE multiplication so the
        // boundary calculation itself does not overflow on a huge array.
        var byteLength = 4L * left.Length;
        // The byte range is addressed by a 32-bit length. Beyond that boundary,
        // the previous elementwise path is used, without rejection, sampling, or
        // truncation of the comparison.
        if (byteLength > int.MaxValue)
            return left.Select(BitConverter.SingleToInt32Bits)
                .SequenceEqual(right.Select(BitConverter.SingleToInt32Bits));
        // Compare the bytes of both arrays in place: no copy, no cache,
        // no omissions; every byte must match.
        return MemoryMarshal.AsBytes(left.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(right.AsSpan()));
    }
    internal void RequireAllowedState(AdamWPortableState state, bool validateRecipient = true)
    {
        if (validateRecipient) RequireValid();
        foreach (var entry in state.Entries)
        {
            var binding = Bindings.SingleOrDefault(x => x.Key == entry.Key);
            if (binding is null || !entry.Dimensions.SequenceEqual(binding.Parameter.Value.Shape.Dimensions) ||
                entry.FirstMoment.Count != binding.Parameter.Value.Data.Length || entry.SecondMoment.Count != entry.FirstMoment.Count) Invalid();
        }
    }
    // FIX-OSR: the same recipient check as RequireAllowedState, carried out on metadata that
    // holds no accumulated numbers. The full RequireValid still runs, and every entry is
    // still matched against the live bindings by name, by exact shape and by the lengths of
    // both accumulated estimates; only the numbers themselves are absent, and this check
    // never looked at them. A plain step getter or an early return would drop these checks,
    // so the narrow reading path keeps them here.
    internal void RequireAllowedMetadata(AdamWPortableMetadata metadata, bool validateRecipient = true)
    {
        // The recipient's own topology, allowlist and frozen-base identity, as before.
        if (validateRecipient) RequireValid();
        foreach (var entry in metadata.Entries)
        {
            // Exactly one binding may carry this name; anything else is a foreign entry.
            var binding = Bindings.SingleOrDefault(x => x.Key == entry.Key);
            // Name must resolve, shape must match exactly, and both estimate lengths must
            // equal the live parameter's element count.
            if (binding is null || !entry.Dimensions.SequenceEqual(binding.Parameter.Value.Shape.Dimensions) ||
                entry.FirstMomentLength != binding.Parameter.Value.Data.Length ||
                entry.SecondMomentLength != entry.FirstMomentLength) Invalid();
        }
    }
    private byte[] HashReference()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> buffer = stackalloc byte[1024];
        var encoding = System.Text.Encoding.UTF8;
        var encoder = encoding.GetEncoder();
        // Preserve BinaryWriter's private encoding: canonical entry order,
        // 7-bit UTF8 byte length + key, then little-endian shapes/float bits.
        foreach (var entry in _reference.GetCheckpointParameterEntries())
        {
            var remaining = (uint)encoding.GetByteCount(entry.Key);
            var prefixLength = 0;
            while (remaining >= 0x80)
            {
                buffer[prefixLength++] = (byte)((remaining & 0x7f) | 0x80);
                remaining >>= 7;
            }
            buffer[prefixLength++] = (byte)remaining;
            hash.AppendData(buffer[..prefixLength]);

            encoder.Reset();
            var characters = entry.Key.AsSpan();
            bool completed;
            do
            {
                encoder.Convert(characters, buffer, flush: true,
                    out var charactersUsed, out var bytesUsed, out completed);
                hash.AppendData(buffer[..bytesUsed]);
                characters = characters[charactersUsed..];
            } while (!completed);

            foreach (var dimension in entry.Parameter.Value.Shape.Dimensions)
            {
                System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(buffer, dimension);
                hash.AppendData(buffer[..sizeof(int)]);
            }
            var values = entry.Parameter.Value.Data;
            for (var offset = 0; offset < values.Length;)
            {
                var count = Math.Min(buffer.Length / sizeof(float), values.Length - offset);
                for (var i = 0; i < count; i++)
                    System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(
                        buffer.Slice(i * sizeof(float), sizeof(float)), values[offset + i]);
                hash.AppendData(buffer[..(count * sizeof(float))]);
                offset += count;
            }
        }
        return hash.GetHashAndReset();
    }
    private static void Invalid() => throw new DpoMutationAdmissionException("The actual project-LoRA recipient, active objects or frozen base/reference is invalid.", InvalidErrorCode);
}

public class DpoTrainer
{
    private const float Beta = 0.1f;  // KL penalty coefficient
    public const string PolicyCheckpointFilePrefix = "dpo_policy_step_";
    public const string PolicyCheckpointFileExtension = ".bin";
    public const string MetricsFilePrefix = "dpo_step_";
    public const string MetricsFileExtension = ".json";
    public const string CheckpointCollisionErrorCode = "DPO_CHECKPOINT_COLLISION";
    public const string CheckpointIncompleteErrorCode = "DPO_CHECKPOINT_INCOMPLETE";
    public const string CheckpointReservationActiveErrorCode = "DPO_CHECKPOINT_RESERVATION_ACTIVE";
    public const string CheckpointReservationCreateFailedErrorCode = "DPO_RESERVATION_CREATE_FAILED";
    public const string CheckpointReservationLockFailedErrorCode = "DPO_RESERVATION_LOCK_FAILED";
    public const string CheckpointReservationReleaseFailedErrorCode = "DPO_RESERVATION_RELEASE_FAILED";
    public const string CheckpointPublicationCleanupFailedErrorCode = "DPO_PUBLICATION_CLEANUP_FAILED";
    public const string StepRollbackFailedErrorCode = "DPO_STEP_ROLLBACK_FAILED";
    public const string ContinuationRestoreRollbackFailedErrorCode =
        "DPO_CONTINUATION_RESTORE_ROLLBACK_FAILED";
    public const string ContinuationRestoreOptimizerRollbackFailedErrorCode =
        "DPO_CONTINUATION_RESTORE_OPTIMIZER_ROLLBACK_FAILED";
    public const string ContinuationRestoreRandomRollbackFailedErrorCode =
        "DPO_CONTINUATION_RESTORE_RANDOM_ROLLBACK_FAILED";
    public const string PolicyMutationActiveErrorCode = "DPO_POLICY_MUTATION_ACTIVE";

    // The weight-mutation capability carries a declared owner, but the ACTUAL weights being modified
    // are empty or cannot be fully identified by checkpoint names: there is nothing against which
    // to check the declared owner.
    //
    // Why a separate rejection code. The two previous owner-ledger codes identify CONTRADICTIONS between
    // declarations over one weight set. Here there is no contradiction: the other side of the
    // check itself is missing. This is a different rejection reason and needs its own name; otherwise, a reader
    // would think someone presented another project's adapter when no adapter was presented at all.
    //
    // The name's precision is addressed explicitly, without renaming it. Initially, this reason
    // occurred exactly when a project recipient was absent, and the name described it. Now
    // recipient absence alone is not a rejection: the mutable weight set can also be identified
    // without it. Two legitimate reasons remain: there is nothing to change at all, or the mutable set
    // cannot be fully identified. A more precise name would be
    // DPO_TRAINER_DECLARED_OWNER_OVER_UNIDENTIFIABLE_WEIGHTS. Renaming is a separate
    // decision for the code owner: the name already appears in checks and the contract description, so it
    // is retained here, with the imprecision recorded in this paragraph.
    public const string DeclaredOwnerWithoutProjectRecipientErrorCode =
        "DPO_TRAINER_DECLARED_OWNER_WITHOUT_PROJECT_RECIPIENT";

    // After the optimizer step, the bytes of a value that is not among the admitted owner's
    // bindings ACTUALLY changed.
    //
    // Why this refusal is needed separately from the owner reconciliation. The owner reconciliation decides
    // WHOSE lesson is admitted, and does so BEFORE the step, by the fingerprint of the weight set. It does not
    // observe what actually changed: the set of mutable values may become wider already after admission,
    // because the model is held by the caller and its "requires gradient" flag is live. Then
    // the optimizer would step on a value that was never issued to the owner, and the lesson would go
    // beyond its address. This comparison looks at the bytes themselves and therefore catches such an overrun.
    //
    // What happens on refusal. It is raised inside the step, publication is not complete, so
    // the existing step rollback restores the weights, the optimizer memory and the random state
    // from the snapshot: a change beyond the address boundary does not survive.
    public const string MutatedWeightsOutsideOwnerBindingsErrorCode =
        "DPO_TRAINER_MUTATED_WEIGHTS_OUTSIDE_OWNER_BINDINGS";

    // There is nothing to compare the actually changed bytes with: there is no snapshot of the state before
    // the step or there are no owner bindings recorded at admission.
    //
    // Why this is a refusal and not a skip. Skipping the comparison would mean bringing back the former
    // behaviour, in which nobody looked at whose bytes had changed. On all current step paths the snapshot
    // is created before the model pass, and the bindings are recorded at admission, so this code
    // only closes off the appearance of a new path that forgot to do both.
    public const string MutatedWeightsUnverifiableErrorCode =
        "DPO_TRAINER_MUTATED_WEIGHTS_UNVERIFIABLE";

    // FIX-SC: the number of prediction rows returned by the model did not match
    // the number assigned by this execution's input version.
    public const string TargetRowCountErrorCode = "DPO_TARGET_ROW_COUNT_INVALID";

    // FIX-SC: the shifted input received a token shape from which the required
    // prefix cannot be taken (exactly one row at least two tokens long is needed).
    public const string ShiftedInputShapeErrorCode = "DPO_SHIFTED_INPUT_SHAPE_INVALID";

    private readonly LlmModel _policy;
    private readonly LlmModel _reference;
    private readonly AdamW    _optimizer;
    private readonly string   _checkpointDir;
    private readonly float    _learningRate;
    private readonly DpoTrainerPublicationObserver? _publicationObserver;
    private readonly Func<int, LlmModelRandomStateSnapshot>? _captureRandomState;
    private readonly Action<LlmModelRandomStateSnapshot>? _restoreRandomState;
    private readonly DpoMutationAdmissionCapability? _mutationAdmission;
    private readonly bool _deferCheckpointDirectory;
    private readonly DpoProjectLoraRecipient? _projectRecipient;

    // Bindings of the ADMITTED owner: the names of those checkpoint values that the owner
    // is allowed to change. They are recorded exactly where the weight set fingerprint for the owner
    // reconciliation is computed, that is, at the moment of admission, and are not recomputed afterwards.
    //
    // Why exactly at the moment of admission and not before the step. If the set were recomputed before
    // the step by the same "requires gradient" flag that the optimizer follows, the comparison would compare
    // the set with itself and could not catch anything. Admission is the only moment when
    // the set is named by THE PARTY that issued the right.
    private IReadOnlyCollection<string>? _admittedMutableKeys;

    // A snapshot of the contents of all values of the trained model BEFORE the step, taken by the existing step snapshot.
    //
    // Why a field. The snapshot is created in the publication wrapper, while the comparison of changed bytes
    // is needed right after the optimizer step, that is, deeper in the stack. The field lives only within one
    // step: the wrapper sets it after the snapshot is created and clears it in the finally block. Simultaneous
    // steps on one trained model do not happen (the existing model mutation lock
    // ensures this), so the field is not shared between two steps.
    private DpoTrainerStepSnapshot? _valuesBeforeStep;

    // FIX-LC: frozen-reference answer cache. Owned by one trainer,
    // shared with no other trainer, and excluded from the checkpoint.
    private readonly DpoReferenceScoreCache _referenceScoreCache;

    // Cache counters: observations for checks, not control. They do not affect pair
    // selection, admission, or step results and add no calls to the
    // model.
    internal (int Capacity, int Lookups, int Hits, int Misses, int Stores) ReferenceScoreCacheCounters
        => (_referenceScoreCache.Capacity, _referenceScoreCache.Lookups,
            _referenceScoreCache.Hits, _referenceScoreCache.Misses, _referenceScoreCache.Stores);
    private readonly DpoExecutionProfile? _executionProfile;
    private readonly DpoContinuationProof? _continuationProof;

    // FIX-SC: this trainer's input version. It is assigned at construction and never
    // changes, so the same trainer cannot supply full input to the model on
    // one step and a shifted prefix on another. Every constructor explicitly
    // sets the field: a future constructor that forgets it will not compile.
    private readonly string _inputVersion;

    // The shifted profile applies only to exact material: legacy material
    // retains the full input as before, and the last token does not disappear.
    private bool ShiftedInputFor(DpoBatch batch)
        => _inputVersion == DpoExecutionProfile.ShiftedPrefixInputVersion && IsExact(batch);

    // FIX-PD: may this trainer hand the model one side's own useful length instead of the shared
    // padded row? Only inside the area that was actually measured: a validated project LoRA
    // recipient whose every active neuron-dropout probability is a known exact zero. A trainer
    // built without such a recipient knows no probability at all, and unknown stays padded.
    private bool ValidLengthForwardEligible
        => _projectRecipient is { AllActiveDropoutIsZero: true };

    public const float DefaultLearningRate = 1e-5f;
    public const float DefaultWeightDecay = 0.01f;

    public static DpoTrainingOptimizerSettings ProductionOptimizerSettings
    {
        get
        {
            var optimizer = new AdamW(weightDecay: DefaultWeightDecay);
            return new DpoTrainingOptimizerSettings(
                DefaultLearningRate,
                optimizer.Beta1,
                optimizer.Beta2,
                optimizer.WeightDecay,
                optimizer.Epsilon);
        }
    }

    public DpoTrainingOptimizerSettings OptimizerSettings
        => new(
            _learningRate,
            _optimizer.Beta1,
            _optimizer.Beta2,
            _optimizer.WeightDecay,
            _optimizer.Epsilon);
    private static readonly ConcurrentDictionary<string, byte> ActiveReservationGates = new(
        OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<LlmModel, object> ActivePolicyMutationGates = new(
        ReferenceEqualityComparer.Instance);

    // Constructors without server permission leave the trainer usable for reading
    // and evaluation, but any attempt to change weights ends before the first mutation.
    // The trainer cannot grant itself permission and thereby bypass external admission.
    public DpoTrainer(LlmModel policy, LlmModel reference, string checkpointDir, float learningRate = 1e-5f)
        : this(policy, reference, checkpointDir, learningRate, publicationObserver: null)
    {
    }

    public DpoTrainer(
        LlmModel policy,
        LlmModel reference,
        string checkpointDir,
        float learningRate,
        DpoTrainerPublicationObserver? publicationObserver)
    {
        // FIX-R1: this path has no project training recipient, so the reference
        // answer cache is created disabled, with the same capacity 0 that
        // the private constructor assigns to a legacy recipient. Without this line, the field
        // remained null and the first clear after an accepted restoration
        // failed; rollback failed on it again. The field is set explicitly here, not through
        // a shared initializer: any future constructor that forgets it will
        // again trigger a compiler warning instead of leaving a silent null.
        _referenceScoreCache = new DpoReferenceScoreCache(0);
        _policy        = policy;
        _reference     = reference;
        _optimizer     = new AdamW(weightDecay: DefaultWeightDecay);
        _checkpointDir = checkpointDir;
        _learningRate  = learningRate;
        // FIX-SC: this path has no execution profile, so input is full only,
        // exactly what this constructor supplied to the model before.
        _inputVersion  = DpoExecutionProfile.FullSequenceInputVersion;
        _publicationObserver = publicationObserver;
        _mutationAdmission = null;
        _captureRandomState = null;
        _restoreRandomState = null;
    }

    public DpoTrainer(
        LlmModel policy,
        LlmModel reference,
        string checkpointDir,
        DpoMutationAdmissionCapability mutationAdmission,
        float learningRate = 1e-5f,
        DpoTrainerPublicationObserver? publicationObserver = null,
        Func<int, LlmModelRandomStateSnapshot>? captureRandomState = null,
        Action<LlmModelRandomStateSnapshot>? restoreRandomState = null)
        : this(policy, reference, checkpointDir, mutationAdmission, learningRate,
            publicationObserver, captureRandomState, restoreRandomState,
            deferCheckpointDirectory: false)
    {
    }

    // Prepared continuation owns no output until preparation hands off to an
    // admitted first step. Ordinary admitted construction remains eager.
    internal static DpoTrainer CreateForPreparedContinuation(
        LlmModel policy,
        LlmModel reference,
        string checkpointDir,
        DpoMutationAdmissionCapability mutationAdmission,
        float learningRate,
        DpoTrainerPublicationObserver? publicationObserver,
        Func<int, LlmModelRandomStateSnapshot>? captureRandomState,
        Action<LlmModelRandomStateSnapshot>? restoreRandomState,
        // The project recipient of this continuation. The argument is deliberately optional and last:
        // existing calls without it compile and behave as before, while
        // a caller with a recipient can now name it, and the lesson then
        // targets that recipient's adapters rather than every model value.
        DpoProjectLoraRecipient? recipient = null,
        // Proof of continuation of this same execution. It accompanies the recipient
        // because restoring optimizer memory for a named recipient requires
        // proof: another training trajectory must not be continued.
        DpoContinuationProof? proof = null)
        => new(policy, reference, checkpointDir, mutationAdmission, learningRate,
            publicationObserver, captureRandomState, restoreRandomState,
            deferCheckpointDirectory: true, recipient: recipient, profile: null, proof: proof,
            // The reference answer cache stays disabled: this branch did not use it
            // before, and the presence of a recipient must not itself change training.
            referenceScoreCacheCapacity: 0);

    // FIX-LC: referenceScoreCacheCapacity is a comparison-test axis, not an
    // admission switch. Only 0 (answer cache disabled) and 2
    // (the exact capacity measured in the experiment) are allowed; the default is 2.
    // The execution-profile argument now permits an absent value: exact material passes
    // the captured profile as before, while a branch without a profile passes null
    // rather than inventing one. With a null profile, execution identity remains
    // the previous full input, exactly what this branch supplied to the model before the change.
    internal static DpoTrainer CreateForProjectLora(LlmModel policy, LlmModel reference, string checkpointDir,
        DpoMutationAdmissionCapability mutationAdmission, DpoProjectLoraRecipient recipient, DpoExecutionProfile? profile,
        DpoContinuationProof? proof, DpoTrainerPublicationObserver? observer,
        Func<int, LlmModelRandomStateSnapshot>? captureRandomState, Action<LlmModelRandomStateSnapshot>? restoreRandomState,
        int referenceScoreCacheCapacity = DefaultReferenceScoreCacheCapacity,
        // FIX-SC: the input version is assigned here and must match the input version
        // of the supplied profile; the default is the previous full input.
        string inputVersion = DpoExecutionProfile.FullSequenceInputVersion,
        // Whether to defer output-directory creation until the first publication.
        //
        // The default is true, exactly how this factory has always behaved, so the exact-material
        // branch and all existing calls remain unchanged. The argument is needed by the branch
        // previously constructed through the public admitted constructor: that constructor created the directory IMMEDIATELY
        // at construction, and adding a recipient address to the lesson must not also change when the
        // directory appears on disk. That branch passes false to preserve creation timing.
        bool deferCheckpointDirectory = true)
    {
        if (referenceScoreCacheCapacity is not (0 or DefaultReferenceScoreCacheCapacity))
            throw new ArgumentOutOfRangeException(nameof(referenceScoreCacheCapacity));

        return new(policy, reference, checkpointDir, mutationAdmission, DefaultLearningRate, observer,
            // Directory-creation timing comes from the argument, rather than being hard-coded here.
            captureRandomState, restoreRandomState, deferCheckpointDirectory, recipient, profile, proof,
            referenceScoreCacheCapacity,
            inputVersion);
    }

    internal const int DefaultReferenceScoreCacheCapacity = 2;

    private DpoTrainer(
        LlmModel policy,
        LlmModel reference,
        string checkpointDir,
        DpoMutationAdmissionCapability mutationAdmission,
        float learningRate,
        DpoTrainerPublicationObserver? publicationObserver,
        Func<int, LlmModelRandomStateSnapshot>? captureRandomState,
        Action<LlmModelRandomStateSnapshot>? restoreRandomState,
        bool deferCheckpointDirectory,
        DpoProjectLoraRecipient? recipient = null,
        DpoExecutionProfile? profile = null,
        DpoContinuationProof? proof = null,
        int referenceScoreCacheCapacity = 0,
        string inputVersion = DpoExecutionProfile.FullSequenceInputVersion)
    {
        // FIX-LC: the reference answer cache is always disabled for a legacy recipient.
        _referenceScoreCache = new DpoReferenceScoreCache(recipient is null ? 0 : referenceScoreCacheCapacity);
        ArgumentNullException.ThrowIfNull(mutationAdmission);
        _policy        = policy;
        _reference     = reference;
        _optimizer     = new AdamW(weightDecay: DefaultWeightDecay);
        _checkpointDir = checkpointDir;
        _learningRate  = learningRate;
        _publicationObserver = publicationObserver;
        _mutationAdmission = mutationAdmission;
        _captureRandomState = captureRandomState;
        _restoreRandomState = restoreRandomState;
        _deferCheckpointDirectory = deferCheckpointDirectory;
        _projectRecipient = recipient; _executionProfile = profile; _continuationProof = proof;
        // FIX-SC: the input version is part of execution identity, not a separate setting
        // alongside it. It must therefore match the profile's input version; without a
        // profile, only the previous full input is permitted. An inconsistent pair
        // is stopped here, before directory creation or the first model pass.
        _inputVersion = inputVersion;
        if (_inputVersion is not (DpoExecutionProfile.FullSequenceInputVersion
                or DpoExecutionProfile.ShiftedPrefixInputVersion) ||
            (profile is null && _inputVersion != DpoExecutionProfile.FullSequenceInputVersion) ||
            (profile is not null && profile.InputVersion != _inputVersion))
            DpoExecutionProfile.Mismatch();
        recipient?.RequireValid();
        profile?.RequireCurrent();
        if (proof is not null && profile is not null) proof.RequireProfile(profile);

        // Check the server-issued permit before creating the output directory:
        // a missing or revoked permit stops the path before any change to
        // the file system or model weights.
        using var permit = AcquireMutationPermit();
        if (!deferCheckpointDirectory)
            Directory.CreateDirectory(checkpointDir);
    }

    /// <summary>
    /// Returns this trainer's optimizer memory in portable form, bound to
    /// the trainable model's checkpoint parameter names.
    ///
    /// Why the product needs this: a weight file stores only the weights, so
    /// after a process restart the optimizer would start from scratch and the lesson
    /// would continue along a different training trajectory. Export allows the accumulated
    /// gradient estimates and step counter to be stored alongside trial weights.
    ///
    /// This neither writes to disk nor proves training quality: the caller
    /// decides where and under which rules to save these bytes.
    /// </summary>
    public AdamWPortableState ExportOptimizerState()
    {
        if (_projectRecipient is not null)
        {
            var state = _optimizer.ExportPortableState(_projectRecipient.Bindings);
            _projectRecipient.RequireAllowedState(state);
            return state;
        }
        var checkpointEntries = _policy.GetCheckpointParameterEntries();
        var bindings = new AdamWParameterBinding[checkpointEntries.Count];
        for (var index = 0; index < checkpointEntries.Count; index++)
        {
            var entry = checkpointEntries[index];
            bindings[index] = new AdamWParameterBinding(entry.Key, entry.Parameter);
        }

        return _optimizer.ExportPortableState(bindings);
    }

    // FIX-OSR: the step counter for the pre-step random-state snapshot, read without
    // copying the accumulated gradient estimates.
    //
    // What the snapshot needs. The random-state callback is handed exactly one number: how
    // many optimizer updates have been completed before this step. Reading it through
    // ExportOptimizerState() built the whole portable state first — a copy of both
    // accumulated estimates of every trainable parameter — and then kept only that number.
    //
    // What is deliberately unchanged. The project recipient's validation must not weaken
    // because the read became narrow, so the same allowlist check runs here on metadata:
    // names, exact shapes and estimate lengths against the live bindings. A rejected read
    // stops the step at the same point and with the same named reason and exception type as
    // the full export did, before the callback runs. The full export itself stays untouched
    // and is still used for publication, continuation and rollback.
    private int ReadOptimizerStepForRandomState()
    {
        // Only the project recipient has its own verified bindings, so the recipient
        // reconciliation stands exactly on its branch. A trainer without a recipient did not have such a
        // reconciliation and does not get one, but it too now reads the step number just as narrowly, from metadata.
        if (_projectRecipient is not null)
        {
            // Metadata only: format version, step counter, names, shapes, estimate lengths.
            var metadata = _optimizer.ReadPortableMetadata(_projectRecipient.Bindings);
            // A rejected read must stop this step, exactly as the full export's exception did.
            if (!metadata.IsSuccess)
                throw new InvalidOperationException(metadata.ErrorCode);
            // The same recipient allowlist check the full state used to receive here.
            _projectRecipient.RequireAllowedMetadata(metadata.Value!);
            // The single number the snapshot asked for.
            return metadata.Value!.Step;
        }

        // A trainer without a project recipient needs the same single number, so here
        // exactly the same bindings are collected that the full export collected on this path, but
        // only metadata is read: the arrays of accumulated values themselves stay inside
        // the optimizer and are not copied. The format and bounds checks are preserved: they are done by the same
        // metadata reader as on the recipient's branch.
        var checkpointEntries = _policy.GetCheckpointParameterEntries();
        // The bindings are the same checkpoint names and the same live values as in the export.
        var bindings = new AdamWParameterBinding[checkpointEntries.Count];
        for (var index = 0; index < checkpointEntries.Count; index++)
        {
            // The name from the checkpoint and the value itself: the pair by which the entry is read.
            var entry = checkpointEntries[index];
            bindings[index] = new AdamWParameterBinding(entry.Key, entry.Parameter);
        }

        // Metadata: format version, step number, names, shapes and lengths of the accumulated values.
        var legacyMetadata = _optimizer.ReadPortableMetadata(bindings);
        // The refusal stops the step with the same exception type, with the same named code and at the
        // same point (before the callback) as the full export stopped it.
        if (!legacyMetadata.IsSuccess)
            throw new InvalidOperationException(legacyMetadata.ErrorCode);
        // The only number that the random number generator snapshot asked for.
        return legacyMetadata.Value!.Step;
    }

    /// <summary>
    /// Transfers previously saved optimizer memory into this trainer. Returns
    /// false without changing anything if parameter names cannot be resolved in the current
    /// model or shapes differ: a lesson must not continue with foreign or incomplete
    /// optimizer memory, and silently falling back to a fresh optimizer
    /// is prohibited.
    /// </summary>
    public bool TryRestoreOptimizerState(AdamWPortableState? portableState)
    {
        if (_projectRecipient is not null && portableState is not null)
        {
            if (_continuationProof is null) DpoExecutionProfile.Mismatch();
            _continuationProof!.RequireMatches(portableState, null);
        }
        return TryImportOptimizerState(portableState);
    }

    // Existing preparation rollback restores a locally captured optimizer, not
    // an external continuation. It must also work while restoring caller flags.
    internal bool TryRestorePreparationOptimizerState(AdamWPortableState? snapshot)
    {
        if (_projectRecipient is null) return TryImportOptimizerState(snapshot);
        if (snapshot is null) return false;
        _projectRecipient.RequireAllowedState(snapshot, validateRecipient: false);
        return _optimizer.TryImportPortableState(_projectRecipient.Bindings, snapshot);
    }

    private bool TryImportOptimizerState(AdamWPortableState? portableState)
    {
        if (portableState is null)
            return false;
        if (_projectRecipient is not null)
        {
            _projectRecipient.RequireAllowedState(portableState);
            return _optimizer.TryImportPortableState(_projectRecipient.Bindings, portableState);
        }

        var checkpointEntries = _policy.GetCheckpointParameterEntries();
        var bindings = new AdamWParameterBinding[checkpointEntries.Count];
        for (var index = 0; index < checkpointEntries.Count; index++)
        {
            var entry = checkpointEntries[index];
            bindings[index] = new AdamWParameterBinding(entry.Key, entry.Parameter);
        }

        return _optimizer.TryImportPortableState(bindings, portableState);
    }

    public bool TryRestoreContinuationState(
        LlmModelRandomStateSnapshot? randomState,
        AdamWPortableState? optimizerState)
    {
        if (_projectRecipient is not null && optimizerState is null &&
            (randomState is not null || _continuationProof is not null))
            DpoExecutionProfile.Mismatch();
        if (_projectRecipient is not null && optimizerState is not null)
        {
            _projectRecipient.RequireAllowedState(optimizerState);
            if (_continuationProof is null) DpoExecutionProfile.Mismatch();
            _continuationProof!.RequireMatches(optimizerState, randomState);
        }
        var optimizerStateBeforeRestore = ExportOptimizerState();
        LlmModelRandomStateSnapshot? randomStateBeforeRestore = null;
        if (randomState is not null)
        {
            if (_captureRandomState is null || _restoreRandomState is null)
                throw new InvalidOperationException("DPO_RANDOM_STATE_RESTORE_SEAM_MISSING");

            randomStateBeforeRestore =
                _captureRandomState(optimizerStateBeforeRestore.Step);
        }

        try
        {
            if (randomState is not null)
                _restoreRandomState!(randomState);

            if (optimizerState is null || TryImportOptimizerState(optimizerState))
            {
                // FIX-LC: an accepted continuation restoration makes previous reference answers
                // foreign to the current state, for exactly the same reason that
                // rollback below discards them. Clearing occurs after the permitted import
                // finishes and before success is returned: admission rejection never reaches here
                // or touches the warmed cache, while failure during an already-started
                // restoration clears the cache through the existing rollback.
                _referenceScoreCache.Clear();
                return true;
            }
        }
        catch (Exception exception)
        {
            try
            {
                RestoreContinuationState(
                    optimizerStateBeforeRestore,
                    randomStateBeforeRestore);
            }
            catch (Exception rollbackException)
            {
                throw new AggregateException(
                    ContinuationRestoreRollbackFailedErrorCode,
                    exception,
                    rollbackException);
            }

            throw;
        }

        RestoreContinuationState(
            optimizerStateBeforeRestore,
            randomStateBeforeRestore);
        return false;
    }

    // FIX-LC: a key exists only for a project recipient and only for
    // already-validated exact material. The full reference is not rehashed:
    // its immutable identity, fixed at construction, is used.
    private DpoReferenceScoreCache.Key? ReferenceScoreKeyFor(DpoBatch batch)
    {
        if (_projectRecipient is null || _referenceScoreCache.Capacity == 0)
            return null;
        if (batch.ExactMaterial is null || batch.MaterialVersion != DpoExactPairMaterial.Version)
            return null;

        return new DpoReferenceScoreCache.Key(
            batch.ExactMaterial.DigestSha256,
            batch.ExactMaterial.TokenizerSha256,
            batch.ExactMaterial.TokenizerVocabSize,
            batch.MaterialVersion,
            DpoExactPairMaterial.FramingVersion,
            DpoExactPairMaterial.ObjectiveVersion,
            _projectRecipient.ReferenceIdentity,
            // FIX-SC: the key also remembers the input. The previous full input yields the previous
            // field value, so an already-warmed cache works as before,
            // while shifted execution cannot read answers obtained on full input.
            _inputVersion);
    }

    private void RestoreContinuationState(
        AdamWPortableState optimizerState,
        LlmModelRandomStateSnapshot? randomState)
    {
        // After continuation restoration, this is no longer the same trainer: previous
        // reference answers no longer belong to the current state.
        _referenceScoreCache.Clear();
        if (!TryImportOptimizerState(optimizerState))
        {
            throw new InvalidOperationException(
                ContinuationRestoreOptimizerRollbackFailedErrorCode);
        }

        if (randomState is not null)
        {
            if (_restoreRandomState is null)
                throw new InvalidOperationException(
                    ContinuationRestoreRandomRollbackFailedErrorCode);
            _restoreRandomState(randomState);
        }
    }

    public DpoMetrics Step(DpoBatch batch, int step)
    {
        batch = CaptureBatch(batch);
        // Pair admission is checked before the server mutation permit, lock, forward pass,
        // and publication: a bad pair must not even request permission to change weights.
        RequirePairAdmission(batch);
        using var mutationPermit = AcquireMutationPermit();
        return ExecuteWithPublication(step, publication =>
        {

        // Reference log-probs: the model is frozen, no gradient is needed
        float refChosenLogP   = BatchLogProbs(_reference, batch, chosen: true);
        float refRejectedLogP = BatchLogProbs(_reference, batch, chosen: false);

        // Policy log-probs: the trainable model needs backward
        var polChosen = ForwardPolicyBatchLogProbs(_policy, batch, chosen: true);
        var polRejected = ForwardPolicyBatchLogProbs(_policy, batch, chosen: false);

        // DPO margin: how much the policy prefers chosen over rejected relative to the reference
        float chosenReward   = Beta * (polChosen.LogProbability   - refChosenLogP);
        float rejectedReward = Beta * (polRejected.LogProbability - refRejectedLogP);
        float margin         = chosenReward - rejectedReward;

        var objective = ObjectiveTerms(batch, margin);
        float loss = objective.Loss;

        // Manual backward: d(-log σ(m))/dm = -(1 - σ(m)) = σ(m) - 1
        float gradMargin = objective.Derivative;
        BackwardLogProbs(polChosen,  gradMargin * Beta);
        BackwardLogProbs(polRejected, -gradMargin * Beta);

        ApplyOptimizer();
        _policy.ZeroGrad();

        var metrics = new DpoMetrics
        {
            Step           = step,
            Loss           = loss,
            // FIX-MEASURER-02: this path has no training-vector density
            // factor, so unscaled loss equals ordinary loss. It
            // must still be recorded: otherwise, the stop guard reading the new field
            // would receive null here and stop halting training on
            // single steps. The field is populated specifically to make the single,
            // grouped, and vector paths comparable through one number.
            UnscaledLoss   = loss,
            ChosenReward   = chosenReward,
            RejectedReward = rejectedReward,
            RewardMargin   = margin,
            Accuracy       = margin > 0 ? 1f : 0f,
            ObjectiveVersion = IsExact(batch) ? DpoExactPairMaterial.ObjectiveVersion : null
        };

        // Metrics are the commit marker and are published only after the policy file.
        publication.Publish(_policy, metrics, BuildPublicationBundle(step));
        return metrics;
        });
    }

    public DpoMetrics StepMany(IReadOnlyList<DpoBatch> batches, int step)
    {
        if (batches.Count == 0)
            throw new ArgumentException("At least one DPO batch is required.", nameof(batches));
        // The entire list is checked before the first mutation: a valid first pair must not
        // receive a partial optimizer step if a later pair lacks an admission descriptor.
        batches = batches.Select(CaptureBatch).ToArray();
        RequirePairAdmissions(batches);
        if (batches.Count == 1)
            return Step(batches[0], step);

        using var mutationPermit = AcquireMutationPermit();
        return ExecuteWithPublication(step, publication =>
        {

        float lossSum = 0f;
        float chosenRewardSum = 0f;
        float rejectedRewardSum = 0f;
        float marginSum = 0f;
        float accuracySum = 0f;
        var gradientScale = 1f / batches.Count;

        foreach (var batch in batches)
        {
            float refChosenLogP   = BatchLogProbs(_reference, batch, chosen: true);
            float refRejectedLogP = BatchLogProbs(_reference, batch, chosen: false);
            var polChosen = ForwardPolicyBatchLogProbs(_policy, batch, chosen: true);
            var polRejected = ForwardPolicyBatchLogProbs(_policy, batch, chosen: false);

            float chosenReward   = Beta * (polChosen.LogProbability   - refChosenLogP);
            float rejectedReward = Beta * (polRejected.LogProbability - refRejectedLogP);
            float margin         = chosenReward - rejectedReward;
            var objective        = ObjectiveTerms(batch, margin);
            float loss           = objective.Loss;
            float gradMargin     = objective.Derivative * gradientScale;

            BackwardLogProbs(polChosen, gradMargin * Beta);
            BackwardLogProbs(polRejected, -gradMargin * Beta);

            lossSum += loss;
            chosenRewardSum += chosenReward;
            rejectedRewardSum += rejectedReward;
            marginSum += margin;
            accuracySum += margin > 0 ? 1f : 0f;
        }

        ApplyOptimizer();
        _policy.ZeroGrad();

        var count = batches.Count;
        var metrics = new DpoMetrics
        {
            Step = step,
            Loss = lossSum / count,
            // FIX-MEASURER-02: the grouped path also does not multiply loss by training-
            // vector density, so the unscaled quantity here equals
            // ordinary loss. It is recorded for the same reason as on a single step:
            // so the stop guard reads the same field on every path.
            UnscaledLoss = lossSum / count,
            ChosenReward = chosenRewardSum / count,
            RejectedReward = rejectedRewardSum / count,
            RewardMargin = marginSum / count,
            Accuracy = accuracySum / count,
            ObjectiveVersion = HomogeneousObjectiveVersion(batches)
        };

        publication.Publish(_policy, metrics, BuildPublicationBundle(step));
        return metrics;
        });
    }

    public DpoMetrics EvaluateMany(IReadOnlyList<DpoBatch> batches, int step)
    {
        if (batches.Count == 0)
            throw new ArgumentException("At least one DPO batch is required.", nameof(batches));
        batches = batches.Select(CaptureBatch).ToArray();

        float lossSum = 0f;
        float chosenRewardSum = 0f;
        float rejectedRewardSum = 0f;
        float marginSum = 0f;
        float accuracySum = 0f;

        foreach (var batch in batches)
        {
            float refChosenLogP   = BatchLogProbs(_reference, batch, chosen: true);
            float refRejectedLogP = BatchLogProbs(_reference, batch, chosen: false);
            float polChosenLogP   = BatchLogProbs(_policy, batch, chosen: true);
            float polRejectedLogP = BatchLogProbs(_policy, batch, chosen: false);

            float chosenReward   = Beta * (polChosenLogP   - refChosenLogP);
            float rejectedReward = Beta * (polRejectedLogP - refRejectedLogP);
            float margin         = chosenReward - rejectedReward;
            float loss           = ObjectiveTerms(batch, margin).Loss;

            lossSum += loss;
            chosenRewardSum += chosenReward;
            rejectedRewardSum += rejectedReward;
            marginSum += margin;
            accuracySum += margin > 0 ? 1f : 0f;
        }

        var count = batches.Count;
        return new DpoMetrics
        {
            Step = step,
            Loss = lossSum / count,
            // FIX-MEASURER-02: evaluation does not apply density, so
            // the unscaled quantity equals ordinary loss. It is recorded for the same
            // consistency: a receipt reader uses one field regardless of path.
            UnscaledLoss = lossSum / count,
            ChosenReward = chosenRewardSum / count,
            RejectedReward = rejectedRewardSum / count,
            RewardMargin = marginSum / count,
            Accuracy = accuracySum / count,
            ObjectiveVersion = HomogeneousObjectiveVersion(batches)
        };
    }

    public DpoMetrics StepVector(IReadOnlyList<DpoVectorBatch> batches, int step)
        => StepVectorCore(batches, step, timing: null);

    /// <summary>Same transactional step with optional in-process phase observation, separate from DpoMetrics.</summary>
    public DpoMetrics StepVector(IReadOnlyList<DpoVectorBatch> batches, int step, DpoStepVectorTiming timing)
    {
        ArgumentNullException.ThrowIfNull(timing);
        timing.Begin(step);
        var returned = false;
        try
        {
            var metrics = StepVectorCore(batches, step, timing);
            returned = true;
            return metrics;
        }
        finally
        {
            timing.End(returned);
        }
    }

    private DpoMetrics StepVectorCore(IReadOnlyList<DpoVectorBatch> batches, int step, DpoStepVectorTiming? timing)
    {
        // Empty input must not publish a step that saw no preference
        // pairs and therefore could not teach the model anything.
        if (batches.Count == 0)
            throw new ArgumentException("At least one vector DPO batch is required.", nameof(batches));

        // The vector path carries admission inside DpoVectorBatch.Batch; check
        // all nested batches before the permit, teaching-vector weight, and publication.
        batches = batches.Select(vectorBatch =>
        {
            ArgumentNullException.ThrowIfNull(vectorBatch);
            ArgumentNullException.ThrowIfNull(vectorBatch.TeachingVector);
            return new DpoVectorBatch(CaptureBatch(vectorBatch.Batch),
                vectorBatch.TeachingVector.ToArray(), vectorBatch.Weight);
        }).ToArray();
        RequireVectorPairAdmissions(batches);

        // Active pairs are selected AFTER admission and BEFORE permission to change weights.
        //
        // What was wrong. Below, each pair's weight passed through a one-hundredth floor twice:
        // in the averaging denominator and in the pair's own weight. Thus a pair with EXACTLY zero weight
        // contributed in two ways at once: computing its own gradient and inflating the
        // denominator. Experiment one hundred fourteen measured this on two pairs: a denominator of 1.01 instead of
        // 1.0; the intended pair lost 0.99 percent of its weight, while the zero-weight pair received nearly
        // one percent of the influence and its own gradient of minus 0.0053630364. The set still paid
        // the full cost: four forward and two backward passes for a pair that was intended
        // to teach nothing.
        //
        // What changed. A pair whose raw weight is exactly zero is excluded BEFORE loss, gradient, and
        // averaging. The arm with this exclusion matched control training without the extra pair
        // BYTE FOR BYTE: identical trainable-weight fingerprints, identical optimizer moments,
        // and exactly zero value differences. Step cost on that set halved.
        //
        // What this does NOT fix. Any POSITIVE weight below one hundredth is still
        // raised to one hundredth by the floor, so one millionth and one hundredth remain
        // indistinguishable. This is the other half of the same problem, requiring its own work order, and is
        // deliberately untouched here.
        //
        // Weight does not replace admission: zero weight excludes a pair's CONTRIBUTION, not its training
        // admission. The admission check above already examined every pair in the set, including excluded pairs.
        var activeBatches = batches.Where(vectorBatch => vectorBatch.Weight != 0f).ToArray();

        // A set with no active pairs remaining is a NO-UPDATE case.
        //
        // The explicit behavior difference. Previously, a set whose weights were ALL zero trained at full
        // strength: the floor raised each weight to one hundredth, and the pairs shared influence
        // equally. Such a set now teaches nothing. This fixes an error rather than
        // degrading behavior: zero weight means "this pair does not teach," and a set containing only such pairs cannot
        // teach more strongly than a set of unit weights.
        //
        // Return occurs BEFORE live server permission and BEFORE publication, so the step does not
        // reserve a checkpoint name, invoke the weight updater, or publish
        // a completed-step receipt. This is not rejection: the set was valid and admitted;
        // none of its pairs requested inclusion.
        if (activeBatches.Length == 0)
            return new DpoMetrics
            {
                // The step number is retained to identify exactly which step produced no update.
                Step = step,
                // All accumulated quantities are zero because no pair was computed.
                Loss = 0f,
                UnscaledLoss = 0f,
                ChosenReward = 0f,
                RejectedReward = 0f,
                RewardMargin = 0f,
                Accuracy = 0f,
                // The objective version describes the set's material, which was read and admitted.
                ObjectiveVersion = HomogeneousObjectiveVersion(
                    batches.Select(vectorBatch => vectorBatch.Batch)),
                // The only field distinguishing this case from an ordinary step with zero values:
                // NO update occurred. Null on other paths means "not stated",
                // so receipts already written are read and written back with identical bytes.
                UpdateApplied = false
            };

        // Obtain live server permission before name reservation, the forward
        // pass, gradients, weight changes, or writing result files.
        using var mutationPermit = AcquireMutationPermit();
        return ExecuteWithPublication(step, publication =>
        {

        float lossSum = 0f;
        // FIX-MEASURER-02: a second loss sum that is NOT multiplied by training-
        // vector density on any branch. It accumulates alongside the first sum,
        // row by row, before each row's individual scaling, because
        // it cannot be obtained by dividing the finished weighted sum by average density:
        // with different densities in one batch, that division yields
        // a different number. Not a single operation in the first sum changes.
        float unscaledLossSum = 0f;
        float chosenRewardSum = 0f;
        float rejectedRewardSum = 0f;
        float marginSum = 0f;
        float accuracySum = 0f;
        // Each already-admitted pair's weight is floored and normalized across
        // the set. This represents relative contribution strength, not proof of quality,
        // licensing, or the pair's provenance.
        //
        // The denominator uses ONLY active pairs. Previously, it also included an exactly-zero-weight
        // pair through the one-hundredth floor, making the denominator
        // larger than the summed influence of the pairs that actually teach: the intended pair lost
        // part of its weight to a pair that had not requested inclusion.
        var totalWeight = Math.Max(1e-6f, activeBatches.Sum(batch => Math.Max(0.01f, batch.Weight)));

        // The loop visits only active pairs, so an excluded pair costs no
        // forward or backward passes: exclusion removes both contribution and cost.
        foreach (var vectorBatch in activeBatches)
        {
            var batch = vectorBatch.Batch;
            var vectorWeight = Math.Max(0.01f, vectorBatch.Weight) / totalWeight;
            // The teaching vector only scales the contribution of a pair already accepted
            // upstream; it does not replace the decision to admit data for training.
            var vectorSignal = VectorSignal(vectorBatch.TeachingVector);
            var scaledWeight = vectorWeight * vectorSignal;

            // The reference model scores both responses without a gradient graph. The trainable
            // model builds separate graphs for the preferred and rejected
            // responses so that only its own parameters change.
            //
            // FIX-LC: the reference is frozen, so for an already-seen pair it returns
            // exactly the same two numbers. Admission, recipient validation, and RequireValid
            // have run upstream before any answer-cache access.
            var cacheKey = ReferenceScoreKeyFor(batch);
            float refChosenLogP;
            float refRejectedLogP;
            var phaseStart = 0L;
            if (cacheKey is not null
                && _referenceScoreCache.TryGet(cacheKey, out var cachedChosen, out var cachedRejected))
            {
                // A cache hit is not a model pass, so the reference phase is not
                // opened: its counters continue to count actual calls.
                refChosenLogP = cachedChosen;
                refRejectedLogP = cachedRejected;
            }
            else
            {
                phaseStart = timing?.ReferenceForward.Begin() ?? 0;
                refChosenLogP = BatchLogProbs(_reference, batch, chosen: true);
                timing?.ReferenceForward.Complete(phaseStart);
                phaseStart = timing?.ReferenceForward.Begin() ?? 0;
                refRejectedLogP = BatchLogProbs(_reference, batch, chosen: false);
                timing?.ReferenceForward.Complete(phaseStart);

                // Store only after both scores are obtained: an exception
                // between them leaves no half-filled entry. A pair without a key —
                // legacy or unvalidated material — is not cached at all.
                if (cacheKey is not null)
                    _referenceScoreCache.Store(cacheKey, refChosenLogP, refRejectedLogP);
            }

            phaseStart = timing?.PolicyForward.Begin() ?? 0;
            var polChosen = ForwardPolicyBatchLogProbs(_policy, batch, chosen: true);
            timing?.PolicyForward.Complete(phaseStart);
            phaseStart = timing?.PolicyForward.Begin() ?? 0;
            var polRejected = ForwardPolicyBatchLogProbs(_policy, batch, chosen: false);
            timing?.PolicyForward.Complete(phaseStart);

            float chosenReward   = Beta * (polChosen.LogProbability   - refChosenLogP);
            float rejectedReward = Beta * (polRejected.LogProbability - refRejectedLogP);
            float margin         = chosenReward - rejectedReward;
            var objective        = ObjectiveTerms(batch, margin);
            float loss           = objective.Loss;
            float gradMargin     = objective.Derivative * scaledWeight;

            // Opposite gradient signs strengthen the preferred response and
            // weaken the rejected one relative to the unchanged reference model.
            phaseStart = timing?.Backward.Begin() ?? 0;
            BackwardLogProbs(polChosen, gradMargin * Beta);
            timing?.Backward.Complete(phaseStart);
            phaseStart = timing?.Backward.Begin() ?? 0;
            BackwardLogProbs(polRejected, -gradMargin * Beta);
            timing?.Backward.Complete(phaseStart);

            // All pairs accumulate their contribution into one shared optimizer step; no
            // pair independently publishes an intermediate model version.
            lossSum += loss * (IsExact(batch) ? scaledWeight : vectorWeight);
            // FIX-MEASURER-02: the same row loss, but using ONLY the normalized
            // weight, identically on both branches without branching on pair exactness.
            // This makes the exact-pair and ordinary branches comparable
            // and stops the stop guard's fixed threshold from depending on
            // training-vector density, a property of the data rather than training progress.
            unscaledLossSum += loss * vectorWeight;
            chosenRewardSum += chosenReward * vectorWeight;
            rejectedRewardSum += rejectedReward * vectorWeight;
            marginSum += margin * vectorWeight;
            accuracySum += (margin > 0 ? 1f : 0f) * vectorWeight;
            timing?.CompleteVectorBatch();
        }

        // The optimizer is called once for the entire set and sees only parameters
        // explicitly permitted to receive gradients, protecting frozen parameters from
        // accidental updates alongside the trainable model.
        var optimizerStart = timing?.ApplyOptimizer.Begin() ?? 0;
        ApplyOptimizer();
        timing?.ApplyOptimizer.Complete(optimizerStart);
        _policy.ZeroGrad();

        // These metrics describe only the current training set. They do not prove
        // quality on held-out examples or replace subsequent evaluation.
        var metrics = new DpoMetrics
        {
            Step = step,
            Loss = lossSum,
            // FIX-MEASURER-02: this is where the two quantities diverge. Ordinary
            // loss above includes density on the exact-pair branch; this one includes it
            // on neither branch. The previous field remains byte-for-byte unchanged.
            UnscaledLoss = unscaledLossSum,
            ChosenReward = chosenRewardSum,
            RejectedReward = rejectedRewardSum,
            RewardMargin = marginSum,
            Accuracy = accuracySum,
            // The objective version describes the set that the step actually trained on:
            // the active pairs. An excluded pair did not participate in training, so calling its
            // objective version the version of this step would be incorrect.
            ObjectiveVersion = HomogeneousObjectiveVersion(
                activeBatches.Select(vectorBatch => vectorBatch.Batch))
        };

        // Weights and metrics are published as a linked pair; the final metrics file
        // appears last, marking a fully completed step.
        publication.Publish(_policy, metrics, BuildPublicationBundle(step));
        return metrics;
        });
    }

    public static string BuildPolicyCheckpointFileName(int step)
        => $"{PolicyCheckpointFilePrefix}{step:D6}{PolicyCheckpointFileExtension}";

    public static string BuildMetricsFileName(int step)
        => $"{MetricsFilePrefix}{step:D6}{MetricsFileExtension}";

    internal static bool TryDeleteFinalArtifactIfOwned(
        DpoTrainerArtifactOwnershipProof proof)
        => CheckpointPublication.TryDeleteProofMatchedForTransaction(proof);

    // Mean model log-prob over unaligned positions
    public static float EvaluateAverageNextTokenLogProbability(
        LlmModel model,
        Tensor ids,
        Tensor mask,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(mask);

        if (ids.Shape.Rank != 2 ||
            mask.Shape.Rank != 2 ||
            ids.Shape.Dimensions[0] != 1 ||
            mask.Shape.Dimensions[0] != 1 ||
            ids.Shape.Dimensions[1] != mask.Shape.Dimensions[1] ||
            ids.Data.Length != mask.Data.Length)
        {
            throw new ArgumentException("DPO inference ids and mask must be [1, sequence] tensors with matching lengths.");
        }

        var logits = model.Forward(ids, training: false, cancellationToken);
        if (logits.Shape.Rank != 3 ||
            logits.Shape.Dimensions[0] != 1 ||
            logits.Shape.Dimensions[1] != ids.Shape.Dimensions[1] ||
            logits.Shape.Dimensions[2] <= 0)
        {
            throw new ArgumentException("DPO inference logits must be [1, sequence, vocab].");
        }

        return ComputeLogProbs(logits, ids, mask);
    }

    private static float LogProbs(LlmModel model, Tensor ids, Tensor mask)
        => ComputeLogProbs(model.Forward(ids, training: false), ids, mask);

    private DpoBatch CaptureBatch(DpoBatch batch)
    {
        var captured = DpoExactPairMaterial.CaptureAndValidate(batch,
            Math.Min(_policy.Config.VocabSize, _reference.Config.VocabSize),
            Math.Min(_policy.Config.ContextLen, _reference.Config.ContextLen),
            // FIX-SC: the window is checked using the same input version that the step will
            // use for computation. The smaller window remains min(policyC, referenceC).
            shiftedInput: _inputVersion == DpoExecutionProfile.ShiftedPrefixInputVersion);
        if (_executionProfile is not null &&
            !_executionProfile.Matches(DpoExecutionProfile.Capture(captured, _projectRecipient!.Bindings, _inputVersion)))
            DpoExecutionProfile.Mismatch();
        return captured;
    }

    private static Tensor TargetMask(DpoBatch batch, bool chosen)
        => batch.MaterialVersion == DpoExactPairMaterial.Version
            ? (chosen ? batch.ChosenResponseMask! : batch.RejectedResponseMask!)
            : (chosen ? batch.ChosenMask : batch.RejectedMask);

    // FIX-SC: the input actually supplied to the model. Without the shifted profile, it is the
    // same token tensor as before, with no copy or new shape. With the shifted
    // profile, it is the prefix without the last token: causal attention makes the last
    // full-input position unnecessary for previous prediction rows, so the model needs a window
    // one token shorter while the last token itself remains a target.
    private static Tensor ShiftedModelInputIds(Tensor ids, bool shiftedInput)
    {
        if (!shiftedInput) return ids;
        if (ids.Shape.Rank != 2 || ids.Shape.Dimensions[0] != 1 || ids.Shape.Dimensions[1] < 2)
            throw new ArgumentException(
                $"{ShiftedInputShapeErrorCode}: shifted DPO input needs a [1, sequence >= 2] ids tensor.");
        var prefixLength = ids.Shape.Dimensions[1] - 1;
        var prefix = new float[prefixLength];
        // The copy owns its tokens: the graph is built on it, while the full token tensor
        // remains untouched for the graph to read targets and the response mask.
        Array.Copy(ids.Data, prefix, prefixLength);
        return new Tensor(prefix, new TensorShape(1, prefixLength));
    }

    // FIX-PD: how many tokens of this side the model actually reads. Exact material stores that
    // count before both sides are padded to the shared maximum. A legacy row has no separate
    // count, so its stored width is already the useful length. The shortened read is also
    // limited to the area it was measured in: zero neuron dropout everywhere in this pair.
    // Nonzero or unknown dropout keeps the previous padded row, because dropout draws one
    // random number per input element and a shorter input would change that whole stream.
    private int SideUsefulLength(DpoBatch batch, bool chosen, Tensor ids)
    {
        // The stored width is what we fall back to when the batch does not name a side length.
        var storedLength = ids.Shape.Dimensions[1];
        // Outside the measured dropout area the model keeps reading the whole shared row.
        if (!ValidLengthForwardEligible) return storedLength;
        // Read the material once so a missing carrier is a local fact, not a second lookup.
        var material = batch.ExactMaterial;
        // Legacy and non-exact batches still feed the model the whole stored row.
        if (batch.MaterialVersion != DpoExactPairMaterial.Version || material is null)
            return storedLength;
        // Exact material keeps the chosen length and the rejected length as two different numbers.
        var usefulLength = chosen ? material.ChosenLength : material.RejectedLength;
        // A length outside the stored row cannot be a prefix of that row.
        if (usefulLength < 1 || usefulLength > storedLength)
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: side useful length {usefulLength} does not fit the stored row of {storedLength}.");
        return usefulLength;
    }

    // FIX-PD: the tensor the model actually reads for one side. The stored row may be
    // longer only because the other side is longer. That padding tail is not an input
    // position here. The shifted profile then applies its existing prefix rule to this
    // side's own length, not to the shared maximum.
    private static Tensor ModelInputIds(Tensor ids, int usefulLength, bool shiftedInput)
    {
        // A DPO side is one sequence. Any other shape is not a row this path can shorten.
        if (ids.Shape.Rank != 2 || ids.Shape.Dimensions[0] != 1)
            throw new ArgumentException(
                $"{ShiftedInputShapeErrorCode}: DPO model input needs a [1, sequence] ids tensor.");
        // The stored width is the shared padded length of the pair.
        var storedLength = ids.Shape.Dimensions[1];
        // The useful length has to sit inside that stored row.
        if (usefulLength < 1 || usefulLength > storedLength)
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: side useful length {usefulLength} does not fit the stored row of {storedLength}.");
        // This side already fills the stored row, so the existing shift rule is the whole change.
        if (usefulLength == storedLength)
            return ShiftedModelInputIds(ids, shiftedInput);
        // The shorter side keeps only its own tokens. The padding that belongs to the other side stays out.
        var sideTokens = new float[usefulLength];
        // The copy starts at the first token and stops at this side's own length.
        Array.Copy(ids.Data, sideTokens, usefulLength);
        // This temporary row is the side's own sequence. The stored batch row is left intact.
        var side = new Tensor(sideTokens, new TensorShape(1, usefulLength));
        // The shifted profile, when it is on, now drops the last token of this shorter row.
        return ShiftedModelInputIds(side, shiftedInput);
    }

    private float BatchLogProbs(LlmModel model, DpoBatch batch, bool chosen)
    {
        var ids = chosen ? batch.ChosenIds : batch.RejectedIds;
        // FIX-SC: the input version determines whether the model receives the full token row or the prefix.
        var shiftedInput = ShiftedInputFor(batch);
        // FIX-PD: this side's own length, which may be shorter than the shared padded row.
        var usefulLength = SideUsefulLength(batch, chosen, ids);
        // The model receives that length, minus one only when the shifted profile is on.
        var forwardIds = ModelInputIds(ids, usefulLength, shiftedInput);
        // Targets and the answer mask stay the full stored tensors. Only the forward input was shortened.
        var mask = TargetMask(batch, chosen);
        // The exact carrier has already been validated upstream, and only it carries
        // the answer mask the row map is built from.
        var exact = batch.MaterialVersion == DpoExactPairMaterial.Version;
        // FIX-NH: the rows of the output projection this score reads. The frozen
        // reference goes through the same map as the trainable model, so the two
        // sides of the comparison stay one regime.
        var scoredRows = exact ? BuildScoredRowMap(mask, usefulLength) : [];
        if (scoredRows.Length > 0)
            return ScoreSelectedSideLogProbs(
                // The whole sequence still goes through the transformer; only the
                // vocabulary projection is spared the rows this score never reads.
                model.ForwardSelectedOutputRows(forwardIds, scoredRows, training: false, CancellationToken.None),
                ids, mask, exact, scoredRows);
        // Legacy material, and an answer with no scored row at all, keep the previous
        // full projection: there is nothing to shorten and nothing to change.
        return ScoreSideLogProbs(model.Forward(forwardIds, training: false), ids,
            mask, exact,
            shiftedInput, usefulLength);
    }

    private PolicyLogProbGraph ForwardPolicyBatchLogProbs(LlmModel model, DpoBatch batch, bool chosen)
    {
        // The full stored token row of this side. Scoring continues to read targets from it.
        var ids = chosen ? batch.ChosenIds : batch.RejectedIds;
        // FIX-PD: the real token count of this side, before the shared padding tail.
        var usefulLength = SideUsefulLength(batch, chosen, ids);
        // The exact carrier has already been validated upstream, and only it carries
        // the answer mask the row map is built from.
        var exact = batch.MaterialVersion == DpoExactPairMaterial.Version;
        var mask = TargetMask(batch, chosen);
        // This is the policy forward the training step calls. The full ids and mask go with it.
        return ForwardPolicyLogProbs(model, ids,
            mask, exact,
            ShiftedInputFor(batch), usefulLength,
            // FIX-NH: the same row map the frozen reference uses for this side.
            exact ? BuildScoredRowMap(mask, usefulLength) : []);
    }

    private static PolicyLogProbGraph ForwardPolicyLogProbs(
        LlmModel model,
        Tensor ids,
        Tensor mask,
        bool sumTargets = false,
        bool shiftedInput = false,
        int usefulLength = 0,
        int[]? scoredRows = null)
    {
        // A caller that does not name a side length is asking for the whole stored row.
        var sideLength = usefulLength > 0 ? usefulLength : ids.Shape.Dimensions[1];
        // FIX-PD: Forward sees this side's own input length. The ids argument below stays the full row.
        var forwardIds = ModelInputIds(ids, sideLength, shiftedInput);
        // FIX-NH: the measured width of the input the model is about to receive.
        var forwardRowCount = forwardIds.Shape.Dimensions[1];
        // FIX-NH: with a row map the vocabulary projection computes only the scored
        // rows; without one this is the previous full projection, unchanged.
        if (scoredRows is { Length: > 0 })
        {
            var selectedLogits = model.ForwardSelectedOutputRows(
                forwardIds, scoredRows, training: true, CancellationToken.None);
            return new PolicyLogProbGraph(
                selectedLogits,
                ids,
                mask,
                ScoreSelectedSideLogProbs(selectedLogits, ids, mask, sumTargets, scoredRows),
                sumTargets,
                // The backward pass reads the same compact rows this forward wrote.
                scoredRows)
            {
                ShiftedInput = shiftedInput,
                UsefulLength = sideLength,
                ForwardRowCount = forwardRowCount
            };
        }

        var logits = model.Forward(forwardIds, training: true);
        return new PolicyLogProbGraph(
            logits,
            ids,
            mask,
            ScoreSideLogProbs(logits, ids, mask, sumTargets, shiftedInput, sideLength),
            sumTargets)
        {
            // The backward pass must traverse the same rows as the forward pass, so
            // the input version travels with the graph rather than being rederived from shapes.
            ShiftedInput = shiftedInput,
            // FIX-PD: the backward pass must score this side's own length, not the shared pad.
            UsefulLength = sideLength,
            // FIX-NH: the same measured input width on the unshortened path, so one
            // reader serves both paths.
            ForwardRowCount = forwardRowCount
        };
    }

    private static float ComputeLogProbs(Tensor logits, Tensor ids, Tensor mask)
        => ComputeTargetLogProbs(logits, ids, mask, sumTargets: false);

    // FIX-SC: how many prediction rows are scored and whether the model received the
    // correct input. There are always T−1 scored rows: token i predicts
    // token i+1, and the last token has nothing left to predict. However, the model
    // returns T rows for full input and exactly T−1 for shifted input: that is the entire
    // window saving. A shape matching neither stops computation.
    private static int TargetRowCount(Tensor logits, Tensor ids, Tensor mask, bool shiftedInput)
    {
        if (logits.Shape.Rank != 3 || ids.Shape.Rank != 2 || mask.Shape.Rank != 2 ||
            logits.Shape.Dimensions[0] != 1 || ids.Shape.Dimensions[0] != 1 || mask.Shape.Dimensions[0] != 1 ||
            logits.Shape.Dimensions[2] <= 0 || mask.Shape.Dimensions[1] != ids.Shape.Dimensions[1])
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: DPO scoring needs [1, sequence, vocab] logits with [1, sequence] ids and mask.");
        var sequence = ids.Shape.Dimensions[1];
        // Shifted input must have a prefix, which requires at least two tokens.
        if (shiftedInput && sequence < 2)
            throw new ArgumentException(
                $"{ShiftedInputShapeErrorCode}: shifted DPO input needs a [1, sequence >= 2] ids tensor.");
        var expectedRows = shiftedInput ? sequence - 1 : sequence;
        if (logits.Shape.Dimensions[1] != expectedRows)
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: expected {expectedRows} logit rows for a sequence of {sequence}.");
        return sequence - 1;
    }

    // FIX-PD: the same row contract as TargetRowCount, but the sequence that owns the
    // rows is this side's useful length. The ids and mask tensors stay the full stored
    // row, so a padding tail on the short side is not required to have a logit row.
    private static int SideTargetRowCount(Tensor logits, Tensor ids, Tensor mask, bool shiftedInput, int usefulLength)
    {
        // The stored ids and the stored mask still have to be one matching pair.
        if (logits.Shape.Rank != 3 || ids.Shape.Rank != 2 || mask.Shape.Rank != 2 ||
            logits.Shape.Dimensions[0] != 1 || ids.Shape.Dimensions[0] != 1 || mask.Shape.Dimensions[0] != 1 ||
            logits.Shape.Dimensions[2] <= 0 || mask.Shape.Dimensions[1] != ids.Shape.Dimensions[1])
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: DPO scoring needs [1, sequence, vocab] logits with [1, sequence] ids and mask.");
        // The stored width is the shared padded length. This side may be shorter than that.
        var storedLength = ids.Shape.Dimensions[1];
        // The useful length must be a non-empty prefix of the stored row.
        if (usefulLength < 1 || usefulLength > storedLength)
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: side useful length {usefulLength} does not fit the stored row of {storedLength}.");
        // Shifted input must have a prefix, which requires at least two real tokens on this side.
        if (shiftedInput && usefulLength < 2)
            throw new ArgumentException(
                $"{ShiftedInputShapeErrorCode}: shifted DPO input needs a [1, sequence >= 2] ids tensor.");
        // Full input returns one row per real token. Shifted input returns one fewer, the prefix.
        var expectedRows = shiftedInput ? usefulLength - 1 : usefulLength;
        // A model that returned the shared pad, or any other width, is not this side's forward.
        if (logits.Shape.Dimensions[1] != expectedRows)
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: expected {expectedRows} logit rows for a useful length of {usefulLength}.");
        // Scored predictions run through the last real token. That token stays a target in the full row.
        return SideScoredRowCount(usefulLength);
    }

    // FIX-NH: the one place that says how many prediction rows a side owns. It was
    // the last line of SideTargetRowCount and is now named, because the row map for
    // the shortened output projection has to take this bound from the same source
    // the score itself takes it from, not from a second rule that could drift.
    private static int SideScoredRowCount(int usefulLength) => usefulLength - 1;

    // FIX-NH: the rows of the output projection that actually enter this side's
    // score. The two facts below are the two facts the scoring loop uses, read from
    // the same tensors: the bound above, and a nonzero answer mask one position
    // later. Row i predicts the token at i+1, so a row whose target is masked out
    // contributes nothing at all and its vocabulary scores are never read.
    //
    // The result is strictly increasing by construction, which is what lets the
    // caller read compact row j as original row map[j].
    private static int[] BuildScoredRowMap(Tensor mask, int usefulLength)
    {
        // The same bound the score uses. A side of one token has no prediction row.
        var rows = SideScoredRowCount(usefulLength);
        if (rows < 1) return [];
        // The mask must still cover the position each row predicts.
        if (mask.Shape.Rank != 2 || mask.Shape.Dimensions[0] != 1 ||
            mask.Shape.Dimensions[1] < rows + 1)
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: answer mask of {mask.Shape} cannot cover {rows} scored rows.");
        var scored = new List<int>(rows);
        for (var i = 0; i < rows; i++)
            // Exactly the predicate of the scoring loop: the target of row i is the
            // position i+1, and a zero there means this row is skipped.
            if (mask.Data[i + 1] != 0f)
                scored.Add(i);
        return scored.ToArray();
    }

    // The previous signature retains exactly four parameters: existing checks invoke it
    // by name, and an added parameter would break such a call.
    private static float ComputeTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets)
        => ScoreTargetLogProbs(logits, ids, mask, sumTargets, shiftedInput: false);

    private static float ScoreTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets,
        bool shiftedInput)
    {
        // FIX-SC: the number of scored rows comes from token length, not the model's
        // row count. For full input, this is exactly the previous t−1, so no previous
        // calculation changes; for shifted input, it is all its rows.
        int rows   = TargetRowCount(logits, ids, mask, shiftedInput);
        // The arithmetic below is the previous loop, now shared with the per-side scorer.
        return AccumulateTargetLogProbs(logits, ids, mask, sumTargets, rows);
    }

    // FIX-PD: score this side's real targets from the full stored ids and mask.
    // The logit rows come from the shorter forward. The padding tail is not scored,
    // because it was never an input position of this side.
    private static float ScoreSideLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets,
        bool shiftedInput, int usefulLength)
    {
        // The row count follows this side's useful length, while ids and mask stay full.
        int rows = SideTargetRowCount(logits, ids, mask, shiftedInput, usefulLength);
        // The same sum reads targets from the full row, stopping at this side's last real token.
        return AccumulateTargetLogProbs(logits, ids, mask, sumTargets, rows);
    }

    // FIX-NH: the same row contract for a projection result that holds only the
    // scored rows. The stored ids and mask stay the full row; what shrinks is the
    // number of vocabulary rows the projection produced.
    private static void RequireSelectedRowShape(Tensor logits, Tensor ids, Tensor mask, int[] scoredRows)
    {
        // The stored ids and the stored mask still have to be one matching pair.
        if (logits.Shape.Rank != 3 || ids.Shape.Rank != 2 || mask.Shape.Rank != 2 ||
            logits.Shape.Dimensions[0] != 1 || ids.Shape.Dimensions[0] != 1 || mask.Shape.Dimensions[0] != 1 ||
            logits.Shape.Dimensions[2] <= 0 || mask.Shape.Dimensions[1] != ids.Shape.Dimensions[1])
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: DPO scoring needs [1, sequence, vocab] logits with [1, sequence] ids and mask.");
        // One projection row per scored row, no more and no fewer. A different count
        // means this result is not the result of this map.
        if (logits.Shape.Dimensions[1] != scoredRows.Length)
            throw new ArgumentException(
                $"{TargetRowCountErrorCode}: expected {scoredRows.Length} logit rows for the scored row map.");
    }

    // FIX-NH: this side's score read from the shortened projection. The arithmetic
    // of one row is character for character the arithmetic of the shared loop below;
    // only the place the row is read from differs, because compact row j holds what
    // the full projection held at row map[j].
    private static float ScoreSelectedSideLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets,
        int[] scoredRows)
    {
        RequireSelectedRowShape(logits, ids, mask, scoredRows);
        int v = logits.Shape.Dimensions[2];

        float sum = 0f;
        float cnt = 0f;

        for (int j = 0; j < scoredRows.Length; j++)
        {
            // The original row this compact row stands for. Its target is one later.
            int i = scoredRows[j];
            // The mask value is still read, not assumed to be one: a weighted mask
            // has to weigh the same here as it does on the full path.
            float maskVal = mask.Data[i + 1];
            if (maskVal == 0f) continue;

            int targetId = (int)ids.Data[i + 1];

            // LogSoftmax of compact row j, over the whole vocabulary. The shortening
            // removed rows, never vocabulary entries: the normaliser is unchanged.
            float maxVal = float.NegativeInfinity;
            for (int k = 0; k < v; k++)
                if (logits.Data[j * v + k] > maxVal)
                    maxVal = logits.Data[j * v + k];

            float logSumExp = 0f;
            for (int k = 0; k < v; k++)
                logSumExp += MathF.Exp(logits.Data[j * v + k] - maxVal);
            logSumExp = MathF.Log(logSumExp);

            float logP = logits.Data[j * v + targetId] - maxVal - logSumExp;
            sum += logP * maskVal;
            cnt += maskVal;
        }

        return sumTargets ? sum : cnt > 0f ? sum / cnt : 0f;
    }

    // The shared scoring loop. `rows` is already the number of predictions to read.
    // Each row i predicts the token at position i+1 in the full stored row.
    private static float AccumulateTargetLogProbs(Tensor logits, Tensor ids, Tensor mask, bool sumTargets, int rows)
    {
        int v      = logits.Shape.Dimensions[2];

        float sum  = 0f;
        float cnt  = 0f;

        // Shift by 1: predict ids[t+1] from the context through t
        for (int i = 0; i < rows; i++)
        {
            float maskVal = mask.Data[i + 1];
            if (maskVal == 0f) continue;

            int targetId = (int)ids.Data[i + 1];

            // LogSoftmax of row i
            float maxVal = float.NegativeInfinity;
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal)
                    maxVal = logits.Data[i * v + j];

            float logSumExp = 0f;
            for (int j = 0; j < v; j++)
                logSumExp += MathF.Exp(logits.Data[i * v + j] - maxVal);
            logSumExp = MathF.Log(logSumExp);

            float logP = logits.Data[i * v + targetId] - maxVal - logSumExp;
            sum += logP * maskVal;
            cnt += maskVal;
        }

        return sumTargets ? sum : cnt > 0f ? sum / cnt : 0f;
    }

    // Simplified backward for log-probs (accumulate the gradient in logits)
    private static void BackwardLogProbs(PolicyLogProbGraph graph, float upstream)
    {
        // FIX-NH: a graph built from the shortened projection carries its row map, so
        // the backward pass reads the same compact rows the forward pass wrote. A
        // graph without a map is the previous full-projection graph and is unchanged.
        if (graph.OutputRowIndices is { Length: > 0 } scoredRows)
        {
            BackwardSelectedLogProbs(graph, scoredRows, upstream);
            return;
        }

        var logits = graph.Logits;
        var ids = graph.Ids;
        var mask = graph.Mask;
        // FIX-SC: the same shared row count as in the forward pass, with the same
        // input version; backward cannot score a different number of rows.
        // FIX-PD: a graph that recorded a side length scores that length. A graph built
        // by an older caller leaves the length at zero and keeps the full-row count.
        // A recorded side length means this graph came from the per-side forward.
        int rows   = graph.UsefulLength > 0
            // Score the same useful length the forward pass just used.
            ? SideTargetRowCount(logits, ids, mask, graph.ShiftedInput, graph.UsefulLength)
            // No recorded length: keep the previous full-row count.
            : TargetRowCount(logits, ids, mask, graph.ShiftedInput);
        int v      = logits.Shape.Dimensions[2];

        if (logits.Grad == null)
            logits.Grad = TensorOps.ZerosLike(logits);

        float cnt = 0f;
        for (int i = 0; i < rows; i++)
            cnt += mask.Data[i + 1];
        if (cnt <= 0f) return;

        float scale = graph.SumTargets ? upstream : upstream / cnt;

        // FIX-BWS transfer, plan 60-backward-softmax-scratch.md, from experiment BWS01.
        // One softmax scratch row per call, instead of a new array for every scored
        // position. The loop below writes all v cells of this array before it reads any
        // of them: the writing loop finishes, and only then does the gradient loop read.
        // No value can therefore survive from the previous position, and no clearing is
        // needed. The array is local to this call, so the chosen side and the rejected
        // side each own one, and nothing is shared between calls, trainers or threads.
        // The zero-mask path has already returned above, so it still builds no scratch.
        var expVals = new float[v];

        for (int i = 0; i < rows; i++)
        {
            if (mask.Data[i + 1] == 0f) continue;
            float targetScale = scale * mask.Data[i + 1];

            int targetId = (int)ids.Data[i + 1];

            // Softmax of row i
            float maxVal = float.NegativeInfinity;
            for (int j = 0; j < v; j++)
                if (logits.Data[i * v + j] > maxVal) maxVal = logits.Data[i * v + j];

            // The sum is still built from scratch for this row, next to the row's own
            // maximum, and the array above is fully overwritten by the same loop.
            float expSum = 0f;
            for (int j = 0; j < v; j++)
            {
                expVals[j] = MathF.Exp(logits.Data[i * v + j] - maxVal);
                expSum    += expVals[j];
            }

            // The supplied upstream value is dLoss/d(log-probability), so chain it with
            // d(log-softmax(target))/d(logit_j) = oneHot(target)_j - softmax_j.
            for (int j = 0; j < v; j++)
            {
                float sm = expVals[j] / expSum;
                float oh = j == targetId ? 1f : 0f;
                logits.Grad.Data[i * v + j] += (oh - sm) * targetScale;
            }
        }

        logits.Backward(logits.Grad);
    }

    // FIX-NH: the same backward pass for the shortened projection. Every number is
    // produced by the same expression as above; the only difference is that the
    // derivative of the score with respect to compact row j is written at row j,
    // while the mask value and the target token still come from the original row
    // map[j] of the full stored row. The last selected row is an ordinary member of
    // the map, so it cannot be dropped as if it were a sequence tail.
    private static void BackwardSelectedLogProbs(PolicyLogProbGraph graph, int[] scoredRows, float upstream)
    {
        var logits = graph.Logits;
        var ids = graph.Ids;
        var mask = graph.Mask;
        RequireSelectedRowShape(logits, ids, mask, scoredRows);
        int v = logits.Shape.Dimensions[2];

        if (logits.Grad == null)
            logits.Grad = TensorOps.ZerosLike(logits);

        // The same denominator as the full path: the rows the map leaves out had a
        // zero mask value, and adding zeros to a sum changes nothing.
        float cnt = 0f;
        for (int j = 0; j < scoredRows.Length; j++)
            cnt += mask.Data[scoredRows[j] + 1];
        if (cnt <= 0f) return;

        float scale = graph.SumTargets ? upstream : upstream / cnt;

        // FIX-BWS carried into this branch, plan 60-backward-softmax-scratch.md, audit
        // addendum of 22 November 2026. The same single softmax scratch row the
        // full-projection path above already owns, now here too: one array per call
        // instead of a new array for every selected row. The writing loop below covers
        // every one of the v cells before the gradient loop reads any of them, and the
        // set of cells it reads is exactly the set it writes, so no value can survive
        // from the previous selected row and no clearing is needed. The vocabulary
        // length v was fixed before this loop from the one logits tensor, so a single
        // array of that length fits every row. The array stays local to this call, so
        // the chosen side and the rejected side each own one, and nothing is shared
        // between calls, trainers or threads. The zero-mask path has already returned
        // above, so a fully masked side still builds no scratch at all.
        var expVals = new float[v];

        for (int j = 0; j < scoredRows.Length; j++)
        {
            // The original row this compact row stands for.
            int i = scoredRows[j];
            if (mask.Data[i + 1] == 0f) continue;
            float targetScale = scale * mask.Data[i + 1];

            int targetId = (int)ids.Data[i + 1];

            // Softmax of compact row j, over the whole vocabulary.
            float maxVal = float.NegativeInfinity;
            for (int k = 0; k < v; k++)
                if (logits.Data[j * v + k] > maxVal) maxVal = logits.Data[j * v + k];

            // The sum is still built from scratch for this row, next to the row's own
            // maximum, and the array hoisted above is fully overwritten by this loop.
            float expSum = 0f;
            for (int k = 0; k < v; k++)
            {
                expVals[k] = MathF.Exp(logits.Data[j * v + k] - maxVal);
                expSum += expVals[k];
            }

            // The same chain rule as the full path: the supplied upstream value is
            // dLoss/d(log-probability), multiplied by oneHot(target) − softmax.
            for (int k = 0; k < v; k++)
            {
                float sm = expVals[k] / expSum;
                float oh = k == targetId ? 1f : 0f;
                logits.Grad.Data[j * v + k] += (oh - sm) * targetScale;
            }
        }

        // The selection operation inside the graph scatters this compact gradient
        // back to the original hidden rows, so everything upstream trains unchanged.
        logits.Backward(logits.Grad);
    }

    private static float Sigmoid(float x) => 1f / (1f + MathF.Exp(-x));

    private static bool IsExact(DpoBatch batch)
        => batch.MaterialVersion == DpoExactPairMaterial.Version;

    private static string? HomogeneousObjectiveVersion(IEnumerable<DpoBatch> batches)
        => batches.All(IsExact) ? DpoExactPairMaterial.ObjectiveVersion : null;

    private static (float Loss, float Derivative) ObjectiveTerms(DpoBatch batch, float margin)
        => IsExact(batch) ? ExactObjective(margin)
            : (-MathF.Log(Sigmoid(margin) + 1e-8f), Sigmoid(margin) - 1f);

    private static (float Loss, float Derivative) ExactObjective(float margin)
    {
        var tail = MathF.Exp(-MathF.Abs(margin));
        var loss = MathF.Max(0f, -margin) + LogOnePlusPositive(tail);
        // Avoid subtracting one from a sigmoid rounded to one at positive margins.
        var derivative = margin >= 0f ? -tail / (1f + tail) : -1f / (1f + tail);
        return (loss, derivative);
    }

    // z lies in [0,1]. Compensate rounding in 1+z using double arithmetic;
    // when even double loses z, log1p(z) rounds to z in float. This keeps
    // representable tails (including margin +100) instead of rounding to zero.
    private static float LogOnePlusPositive(float z)
    {
        var sum = 1d + z;
        return sum == 1d ? z : (float)(Math.Log(sum) * (z / (sum - 1d)));
    }

    private sealed record PolicyLogProbGraph(
        Tensor Logits,
        Tensor Ids,
        Tensor Mask,
        float LogProbability,
        bool SumTargets = false,
        // FIX-NH: the original projection rows this graph's logits stand for, or null
        // when the logits are the full projection. Compact row j is original row
        // OutputRowIndices[j], and the backward pass needs that map to find the mask
        // value and the target token of each row it writes a gradient for.
        int[]? OutputRowIndices = null)
    {
        // FIX-NH: the real five-argument constructor is kept as its own constructor,
        // which simply passes no row map. Existing checks build this graph through
        // Activator.CreateInstance with exactly five arguments, and that binder does
        // not fill in an omitted optional parameter, so a sixth optional parameter on
        // its own would break those calls before they reach the gradient. It is public
        // for the same reason the record's own generated constructor is: that binder
        // looks only at public constructors, and this type is already private.
        public PolicyLogProbGraph(Tensor logits, Tensor ids, Tensor mask, float logProbability, bool sumTargets)
            : this(logits, ids, mask, logProbability, sumTargets, null)
        {
        }

        // FIX-NH: how many input positions the model was actually given for this
        // side. It is the width of the token tensor handed to the forward pass, so it
        // is a measurement of the real input rather than a restatement of a rule. It
        // is recorded because the shortened projection no longer returns one logit row
        // per input position, and the input width is what the per-side and shifted
        // input profiles are about.
        internal int ForwardRowCount { get; init; }

        // FIX-SC: this graph's input version. A separate field, not another primary-
        // constructor parameter: existing checks call the previous five parameters by position,
        // and a sixth parameter would break such a call.
        internal bool ShiftedInput { get; init; }

        // FIX-PD: this side's own useful length. Zero means the caller did not set it,
        // so backward keeps the previous full-row count. It is not a sixth constructor
        // argument: existing checks still build the graph with the original five.
        internal int UsefulLength { get; init; }
    }

    private static float VectorSignal(IReadOnlyList<float> vector)
    {
        if (vector.Count == 0)
            return 1f;

        var activeSlots = vector.Count(value => MathF.Abs(value) > 1e-6f);
        return Math.Clamp(1f + (activeSlots / 60f), 1f, 2f);
    }

    private static void RequirePairAdmissions(IReadOnlyList<DpoBatch> batches)
    {
        for (var index = 0; index < batches.Count; index++)
            RequirePairAdmission(batches[index]);
    }

    private static void RequireVectorPairAdmissions(
        IReadOnlyList<DpoVectorBatch> batches)
    {
        for (var index = 0; index < batches.Count; index++)
        {
            var vectorBatch = batches[index];
            ArgumentNullException.ThrowIfNull(vectorBatch);
            RequirePairAdmission(vectorBatch.Batch);
        }
    }

    private static void RequirePairAdmission(DpoBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        var admission = batch.Admission;
        if (admission is null)
        {
            throw new DpoMutationAdmissionException(
                "A DPO pair admission passport is required before trainer mutation.",
                DpoTrainerPairAdmission.MissingErrorCode);
        }

        if (admission.HasPaidExternalModelSide)
        {
            throw new DpoMutationAdmissionException(
                "A paid external model output cannot be a DPO trainer pair side.",
                DpoTrainerPairAdmission.PaidExternalModelSideErrorCode);
        }
    }

    // The low-level trainer accepts only an already-issued server permit and
    // never creates one itself. Thus a constructor without permission remains
    // safe for evaluation, while the mutation path ends before the first mutation.
    private IDisposable AcquireMutationPermit()
    {
        _projectRecipient?.RequireValid();

        // Identity is checked BEFORE permission is granted: the owner declared when the capability was issued
        // must match the weights that will actually change.
        //
        // What was wrong. This boundary had no declared owner at all, so
        // the party supplying the model chose the recipient: requesting training for one project while supplying
        // another project's model updated the other project's weights without objection.
        // Experiment one hundred twenty-one measured this directly: the weight fingerprint was identical in both cases,
        // the product measurement differed by exactly zero, and only the owner differed.
        //
        // What the check rests on. The set fingerprint is computed below from recipient bindings and
        // the frozen-reference identity, that is, reference identity of REAL objects:
        // the caller cannot merely claim it; it either supplied the same objects or different ones.
        // What it does not close: internal access to this assembly is granted by assembly name,
        // so an allowed name can be used to issue oneself a capability and declare any
        // owner; this check catches contradictory declarations, not name authenticity.
        // A declared owner WITHOUT a project recipient: this path also has an address.
        //
        // What was wrong. The check below ran only when a recipient was supplied. But
        // the public admitted constructor accepts no recipient at all, leaving its recipient
        // field null, skipping the entire check, and letting the optimizer step over
        // ALL values of the supplied model. A holder of a capability issued for one project
        // passed another project's model to this constructor and changed its weights without a single
        // objection, precisely the addressing failure this work item closes. Different
        // "first owner / second owner" strings did not catch the attempt: this path had no other side
        // of the check at all, so there was nothing to compare against.
        //
        // What changed. The other side of the check is also computed without a recipient, using the live identity
        // of the very trainable-model values the optimizer will step over. Thus the path without
        // a recipient is no longer rejected indiscriminately; it is CHECKED: its own project passes, while
        // another project's model loaded from the same checkpoint file is rejected
        // with a named owner-ledger code. The gradient shape remains entirely unchanged:
        // what learns stays as before; only address checking is added.
        //
        // Why check rather than silently bypass. A capability with a declared owner is a
        // trusted party's statement that "the lesson targets this project." Accepting that
        // statement without checking it presents something unchecked as checked.
        //
        // Exactly where it applies. The same protection is present at every weight-mutation entry point because
        // this method is their common boundary: the single step, grouped step,
        // vector step, and constructor all call it. In the constructor, the decision is made BEFORE output-
        // directory creation and BEFORE the first model pass.
        //
        // What it does NOT touch. The previous path without a declared owner is fully preserved:
        // with an empty declaration, the condition is false and everything proceeds as before. Constructors with no
        // server permit do not reach this check: their permit field is null, and the existing
        // missing-permission rejection stops them below.
        // The condition has narrowed to the presence of the capability: the former check for a non-empty declaration
        // was exactly the door through which the blanket right passed. Issuing now guarantees
        // an owner, so the reconciliation runs on EVERY admitted mutation without exceptions.
        if (_mutationAdmission is not null)
        {
            // The fingerprint of the actual weights being modified is computed in TWO ways, chosen
            // solely according to whether a project recipient is named.
            //
            // Why two. The check exists not for the adapter recipient but for one
            // assertion: the declared owner must match the weights that
            // will ACTUALLY change. A recipient is only one way to identify that set. Where
            // there is no recipient, the set is known without it: exactly the trainable-model
            // values requiring gradients, that is, what the optimizer steps over below.
            //
            // What this changes. Previously, the recipient-less branch was not checked at all, and the lesson went to
            // whichever model was supplied. Both paths now have an address, while gradient shape remains
            // entirely unchanged: what learns stays as before.
            var mutatedWeightsIdentity = _projectRecipient is not null
                ? MutatedWeightsIdentity(_projectRecipient)
                : MutatedWeightsIdentityOfGradientRequiringPolicyWeights();

            // An empty or unidentifiable set: there really is nothing to compare, and silently changing
            // weights is forbidden. This is the only case where the declared owner is rejected.
            if (mutatedWeightsIdentity is null)
                throw new DpoMutationAdmissionException(
                    "Возможность изменения весов объявляет владельца «" + _mutationAdmission.DeclaredOwnerId +
                    "», но набор фактически изменяемых весов пуст или не опознаётся по именам " +
                    "контрольной точки: сверить объявленного владельца не с чем, поэтому веса " +
                    "не меняются.",
                    DeclaredOwnerWithoutProjectRecipientErrorCode);

            // Check the declared owner against the actual weights being modified.
            _mutationAdmission.RequireOwnerMatchesWeights(mutatedWeightsIdentity);

            // The binding names of the admitted owner are remembered HERE, at the moment of admission: exactly
            // the set whose fingerprint the owner ledger reconciled. After the optimizer step
            // the actually changed bytes are compared with exactly this set.
            _admittedMutableKeys = AdmittedMutableKeys();
        }

        var permit = _mutationAdmission?.AcquireMutationPermit()
           ?? throw new DpoMutationAdmissionException(
               "A server-issued DPO trainer mutation capability is required.",
               DpoMutationAdmissionCapability.RequiredErrorCode);
        try { _projectRecipient?.RequireValid(); return permit; }
        catch { permit.Dispose(); throw; }
    }

    // MutatedWeightsIdentity is the fingerprint of the weights that will actually change.
    //
    // It is assembled from THREE named parts, each addressing its own kind of substitution:
    //   "живые-параметры" (live parameters) — identity of the actual value objects the optimizer will receive;
    //   "эталон" (reference) — content hash of this recipient's frozen reference model;
    //   "ключи" (keys) — binding names in their fixed order.
    //
    // Why the live part is required. The previous fingerprint consisted only of the second and third
    // parts: reference CONTENT and key NAMES. For two recipients captured from
    // the same checkpoint file, both parts match completely, but the parameter
    // objects differ. Thus their previous fingerprints were IDENTICAL, and a holder of a
    // capability issued for one project could substitute another project's adapter: the boundary accepted
    // the substitution silently and the lesson went to foreign weights. The live part distinguishes these sets.
    //
    // Why the parts are labeled. A rejection reveals exactly which part differs: a different weight
    // object, reference model, or key composition. Without labels, rejection would look
    // the same for three different reasons.
    //
    // What the fingerprint does not close. It does not make an assembly name a verifiable identity:
    // an allowed name can be used to issue oneself a capability and declare any owner. It catches
    // CONTRADICTORY declarations over one actual weight set.
    private static string MutatedWeightsIdentity(DpoProjectLoraRecipient recipient)
        => "живые-параметры=" + recipient.LiveParameterIdentity +
           ";эталон=" + recipient.ReferenceIdentity +
           ";ключи=" + string.Join("|", recipient.Bindings.Select(binding => binding.Key));

    // Fingerprint of the actual weights being modified for the path WITHOUT a project recipient.
    //
    // Which set it describes. Exactly the set the optimizer steps over below in the branch without
    // a recipient: trainable-model values requiring gradients. It describes nothing else
    // and does not change the gradient shape; it only reads it.
    //
    // Its composition, by labeled part:
    //   "живые-параметры" (live parameters) — identities of the ACTUAL value objects the optimizer will receive;
    //   "ключи" (keys) — their checkpoint names in a fixed order.
    // Frozen-reference identity is not involved here: without a recipient it has not been computed, and
    // hashing the entire reference at every admission would be an unrelated cost. The live part does the work: two
    // models loaded from the same checkpoint file yield DIFFERENT value
    // objects, so a capability issued for one project yields a different fingerprint
    // over another project's model and is rejected with a named owner-ledger code.
    //
    // What guarantees stable ordering — answered explicitly because otherwise legitimate retries
    // would begin failing. Order comes from sorting by checkpoint value NAME
    // (ordinal comparison, independent of the environment's language and case conventions), not model traversal
    // order or object identities. The same model has the same names on every run,
    // so recapturing the same set yields the same string. Object identities enter the string
    // as values but do not determine order: they are allocated by a counter and differ
    // between loads.
    //
    // When null is returned. If no value requires a gradient, there is nothing to
    // change. If at least one gradient-requiring value cannot be identified by a checkpoint
    // name, the set is unknown, and an incomplete fingerprint must not be presented as complete:
    // an incomplete fingerprint would silently match for two different sets. Both cases cause rejection above,
    // not silent admission.
    private string? MutatedWeightsIdentityOfGradientRequiringPolicyWeights()
    {
        // The set the optimizer will step over: exactly the condition used by the recipient-less branch below.
        var stepped = _policy.Parameters()
            .Where(parameter => parameter.Value.RequiresGrad)
            .ToHashSet(ReferenceEqualityComparer.Instance);

        // Nothing to change means nothing to check.
        if (stepped.Count == 0)
            return null;

        // The same objects, now paired with checkpoint names and sorted by
        // name: the name provides stable order, the object provides live identity.
        var named = _policy.GetCheckpointParameterEntries()
            .Where(entry => stepped.Contains(entry.Parameter))
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .ToArray();

        // At least one mutable value has no identifying name: the full set is unknown.
        if (named.Length != stepped.Count)
            return null;

        // Labeled parts, in the same style as the fingerprint with a recipient.
        return "живые-параметры=" +
               string.Join("|", named.Select(entry => DpoLiveParameterHandles.Handle(entry.Parameter))) +
               ";ключи=" + string.Join("|", named.Select(entry => entry.Key));
    }

    // AdmittedMutableKeys: the names of the checkpoint values that the ADMITTED owner
    // is allowed to change. The set is taken from the same source from which the owner reconciliation took
    // the fingerprint: with a named recipient these are the keys of its bindings, without a recipient, the names
    // of those values of the trained model that required a gradient at the moment of admission.
    //
    // Why both ways give exactly the "owner's bindings". By this moment the owner reconciliation has already
    // accepted a fingerprint collected from exactly this set: when a recipient is named, the set is its
    // bindings; when it is not named, the set is the mutable values of the model that the optimizer
    // will go over. Admission has no other set, so it is correct to compare the changed bytes
    // only with this one.
    private IReadOnlyCollection<string> AdmittedMutableKeys()
        => _projectRecipient is not null
            // A named recipient: its own binding keys.
            ? _projectRecipient.Bindings.Select(binding => binding.Key).ToHashSet(StringComparer.Ordinal)
            // Without a recipient: the names of the model's mutable values at the moment of admission.
            : _policy.GetCheckpointParameterEntries()
                .Where(entry => entry.Parameter.Value.RequiresGrad)
                .Select(entry => entry.Key)
                .ToHashSet(StringComparer.Ordinal);

    private void ApplyOptimizer()
    {
        _projectRecipient?.RequireValid();
        _optimizer.Step(_projectRecipient is null
            ? _policy.Parameters().Where(parameter => parameter.Value.RequiresGrad)
            : _projectRecipient.Bindings.Select(x => x.Parameter), lr: _learningRate);
        // Right after the optimizer step: the actually changed bytes are compared with the bindings
        // recorded at the moment of admission. The check stands here, before the repeated recipient check,
        // because this very step is the change whose address is being compared.
        RequireMutatedBytesBelongToAdmittedOwner();
        _projectRecipient?.RequireValid();
    }

    // RequireMutatedBytesBelongToAdmittedOwner compares the ACTUALLY changed bytes with the bindings
    // of the admitted owner.
    //
    // What exactly is compared. The step snapshot keeps a copy of the numbers of every checkpoint value,
    // taken before the model pass. Here, for each value, the bytes of its numbers are compared with this
    // copy bit by bit, with no tolerance: zeros of different sign, different "not a number" values and
    // different infinities are considered different. The names of changed values that are not among the
    // owner's bindings are exactly the lesson going beyond its address.
    //
    // Why the comparison is precisely with the snapshot BEFORE the pass and not merely before the step. The model pass
    // does not change weights, it reads them; therefore any divergence in this window is a change of a value,
    // and the wider window also catches someone else's edit between admission and the step.
    //
    // What this comparison does NOT assert. It does not say that the owner's weights changed: a step with a zero
    // gradient legitimately changes nothing. It asserts only the reverse inclusion: not one
    // changed byte lies outside the owner's bindings.
    private void RequireMutatedBytesBelongToAdmittedOwner()
    {
        // The snapshot before the step and the admission bindings: without either of them there is nothing to compare with.
        var before = _valuesBeforeStep;
        var admitted = _admittedMutableKeys;
        if (before is null || admitted is null)
            throw new DpoMutationAdmissionException(
                "Сверить фактически изменённые байты не с чем: нет снимка состояния до шага " +
                "или нет записанных при допуске привязок владельца, поэтому шаг не принимается.",
                MutatedWeightsUnverifiableErrorCode);

        // The names of the values whose bytes really changed and for which no owner was issued.
        var changedOutside = before.KeysWhoseValueBytesChanged()
            .Where(key => !admitted.Contains(key))
            .OrderBy(key => key, StringComparer.Ordinal)
            .ToArray();

        // Not a single such name: the change did not go beyond the address.
        if (changedOutside.Length == 0)
            return;

        // Otherwise the refusal names both the reason and the very values that changed beyond the boundary.
        throw new DpoMutationAdmissionException(
            "Шаг обновителя изменил байты величин, которых нет среди привязок допущенного " +
            "владельца: " + string.Join("|", changedOutside) +
            ". Урок вышел за пределы выданного адреса, поэтому шаг не принимается.",
            MutatedWeightsOutsideOwnerBindingsErrorCode);
    }

    private T ExecuteWithPublication<T>(
        int step,
        Func<CheckpointPublication, T> operation)
    {
        using var policyMutation = AcquirePolicyMutationGate();
        _projectRecipient?.RequireValid();
        var publication = ReservePublication(step);
        DpoTrainerStepSnapshot? rollback = null;
        Exception? primaryFailure = null;
        try
        {
            rollback = DpoTrainerStepSnapshot.Capture(
                _policy,
                _optimizer,
                // FIX-OSR: the step counter is read narrowly here. The call stays inside the
                // null-conditional argument on purpose: with no capture callback installed the
                // argument is not evaluated at all, so that path gains no work and no objects.
                _captureRandomState?.Invoke(ReadOptimizerStepForRandomState()),
                _restoreRandomState);
            // This same snapshot becomes the reference for comparing the actually changed bytes after
            // the optimizer step: no separate copy of the weights is taken, no extra work is added.
            _valuesBeforeStep = rollback;
            _projectRecipient?.RequireValid();
            return operation(publication);
        }
        catch (Exception exception)
        {
            primaryFailure = exception;
            if (rollback is not null && !publication.PublicationCompleted)
            {
                RestoreBeforeRetry(rollback, exception);
                // FIX-LC: the step was rolled back after a publication error. The reference
                // did not change, but its answer cache is still cleared:
                // after rollback, the trainer does not continue the previous run.
                _referenceScoreCache.Clear();
            }
            if (!publication.PublicationCompleted)
            {
                try
                {
                    _publicationObserver?.PublicationFailed?.Invoke();
                }
                catch (Exception cleanupFailure)
                {
                    AttachCleanupFailure(exception, cleanupFailure);
                }
            }
            throw;
        }
        finally
        {
            // The "before the step" snapshot belongs only to this step: the field is cleared both on success and on
            // refusal, so that the next step does not compare itself with a foreign, stale state.
            _valuesBeforeStep = null;
            // The reservation is released after both success and failure. A cleanup
            // failure is attached to the original error without hiding its cause.
            publication.Release(primaryFailure);
        }
    }

    private DpoTrainingPublicationBundle BuildPublicationBundle(int dpoStep)
    {
        var optimizerState = ExportOptimizerState();
        var randomState = _captureRandomState?.Invoke(optimizerState.Step);
        return new DpoTrainingPublicationBundle(
            optimizerState,
            randomState,
            optimizerState.Step,
            dpoStep,
            ExecutionProfile: _executionProfile);
    }

    private PolicyMutationLease AcquirePolicyMutationGate()
    {
        var token = new object();
        if (!ActivePolicyMutationGates.TryAdd(_policy, token))
        {
            throw new InvalidOperationException(
                $"{PolicyMutationActiveErrorCode}: policy model is already being mutated by another DPO trainer step.");
        }

        return new PolicyMutationLease(_policy, token);
    }

    private static void RestoreBeforeRetry(
        DpoTrainerStepSnapshot rollback,
        Exception primaryFailure)
    {
        try
        {
            rollback.Restore();
        }
        catch (Exception rollbackFailure)
        {
            AttachStepRollbackFailure(primaryFailure, rollbackFailure);
        }
    }

    private CheckpointPublication ReservePublication(int step)
    {
        // Reached only after step admission. Preparation never creates, adopts
        // or removes a directory; publication keeps its existing collision rules.
        if (_deferCheckpointDirectory)
            Directory.CreateDirectory(_checkpointDir);
        var policyPath = Path.Combine(_checkpointDir, BuildPolicyCheckpointFileName(step));
        var metricsPath = Path.Combine(_checkpointDir, BuildMetricsFileName(step));
        var lockPath = Path.Combine(
            _checkpointDir,
            $".{MetricsFilePrefix}{step:D6}.lock");
        // Reserve step names first: an occupied or incomplete file pair must
        // stop a retry before weight changes or creation of a new result.
        var reservation = AcquireReservation(lockPath, step, _publicationObserver);

        try
        {
            _publicationObserver?.AfterReservationAcquired?.Invoke();
            EnsureFinalArtifactsAreAbsent(policyPath, metricsPath, step);
            return new CheckpointPublication(
                reservation,
                step,
                policyPath,
                metricsPath,
                _publicationObserver,
                _projectRecipient is null ? null : _projectRecipient.RequireValid);
        }
        catch (Exception exception)
        {
            try
            {
                var releaseFailure = reservation.Release();
                if (releaseFailure is not null)
                    AttachCleanupFailure(exception, releaseFailure);
            }
            catch (Exception cleanupFailure)
            {
                if (IsNonFatalExceptionGraph(exception) &&
                    !IsNonFatalExceptionGraph(cleanupFailure))
                {
                    AttachCleanupFailure(cleanupFailure, exception);
                    ExceptionDispatchInfo.Capture(cleanupFailure).Throw();
                }
                AttachCleanupFailure(exception, cleanupFailure);
            }
            throw;
        }
    }

    private static StepReservation AcquireReservation(
        string lockPath,
        int step,
        DpoTrainerPublicationObserver? publicationObserver)
    {
        var normalizedLockPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(lockPath));
        if (!ActiveReservationGates.TryAdd(normalizedLockPath, 0))
        {
            throw new InvalidOperationException(
                $"{CheckpointReservationActiveErrorCode}: step {step:D6} is already reserved.");
        }

        FileStream? lockStream = null;
        var createdByTrainer = false;
        var byteRangeLocked = false;
        DpoTrainerArtifactOwnershipProof? creationProof = null;
        try
        {
            if (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux())
            {
                throw new PlatformNotSupportedException(
                    "DPO checkpoint reservations are supported only on Windows and Linux x64.");
            }
            var reservationPlatform = OperatingSystem.IsWindows()
                ? DpoReservationPlatform.Windows
                : DpoReservationPlatform.Unix;

            publicationObserver?.AfterProcessLocalGateAcquired?.Invoke();
            try
            {
                publicationObserver?.ReservationCreateFailureForTesting?.Invoke();
                lockStream = OpenReservationStream(
                    normalizedLockPath,
                    out createdByTrainer,
                    publicationObserver?.ReservationOpenFailureForTesting);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                var phase = exception is ReservationPhaseException phaseFailure
                    ? phaseFailure.Phase
                    : DpoReservationFailurePhase.Create;
                var cause = exception is ReservationPhaseException { InnerException: not null } wrapped
                    ? wrapped.InnerException!
                    : exception;
                if (IsReservationContentionForTesting(cause, phase, reservationPlatform))
                {
                    var active = ReservationActive(step, cause);
                    ReleaseFailedReservation(
                        lockStream,
                        normalizedLockPath,
                        step,
                        createdByTrainer,
                        creationProof,
                        byteRangeLocked,
                        active);
                    lockStream = null;
                    throw active;
                }

                var failure = ReservationOperationFailure(
                    CheckpointReservationCreateFailedErrorCode,
                    "Reservation file could not be created or opened.",
                    cause);
                ReleaseFailedReservation(
                    lockStream,
                    normalizedLockPath,
                    step,
                    createdByTrainer,
                    creationProof,
                    byteRangeLocked,
                    failure);
                lockStream = null;
                throw failure;
            }

            if (createdByTrainer || OperatingSystem.IsLinux())
            {
                try
                {
                    creationProof = CaptureOwnershipProof(
                        lockStream,
                        normalizedLockPath,
                        step,
                        DpoTrainerArtifactKind.ReservationLock);
                }
                catch (Exception exception)
                {
                    ReleaseFailedReservation(
                        lockStream,
                        normalizedLockPath,
                        step,
                        createdByTrainer,
                        creationProof,
                        byteRangeLocked,
                        exception);
                    lockStream = null;
                    throw;
                }
            }

            try
            {
                publicationObserver?.ReservationLockFailureForTesting?.Invoke();
                LockReservationStream(lockStream, normalizedLockPath);
                byteRangeLocked = true;
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                if (IsReservationContentionForTesting(
                        exception,
                        DpoReservationFailurePhase.Lock,
                        reservationPlatform))
                {
                    var active = ReservationActive(step, exception);
                    ReleaseFailedReservation(
                        lockStream,
                        normalizedLockPath,
                        step,
                        createdByTrainer,
                        creationProof,
                        byteRangeLocked,
                        active);
                    lockStream = null;
                    throw active;
                }

                var failure = ReservationOperationFailure(
                    CheckpointReservationLockFailedErrorCode,
                    "Reservation byte-range lock could not be acquired.",
                    exception);
                ReleaseFailedReservation(
                    lockStream,
                    normalizedLockPath,
                    step,
                    createdByTrainer,
                    creationProof,
                    byteRangeLocked,
                    failure);
                lockStream = null;
                throw failure;
            }

            if (creationProof is not null)
            {
                try
                {
                    ReportOwnershipProof(publicationObserver, creationProof);
                }
                catch (Exception exception)
                {
                    ReleaseFailedReservation(
                        lockStream,
                        normalizedLockPath,
                        step,
                        createdByTrainer,
                        creationProof,
                        byteRangeLocked,
                        exception);
                    lockStream = null;
                    throw;
                }
            }

            var reservation = new StepReservation(
                lockStream,
                normalizedLockPath,
                step,
                createdByTrainer,
                creationProof,
                publicationObserver?.BeforeReservationUnlockForTesting,
                publicationObserver?.BeforeReservationStreamDisposeForTesting);
            lockStream = null;
            return reservation;
        }
        catch (Exception acquisitionFailure)
        {
            Exception? disposeFailure = null;
            try
            {
                try
                {
                    lockStream?.Dispose();
                }
                catch (Exception exception)
                {
                    disposeFailure = exception;
                }
            }
            finally
            {
                ActiveReservationGates.TryRemove(normalizedLockPath, out _);
            }
            if (disposeFailure is not null)
            {
                if (IsNonFatalExceptionGraph(acquisitionFailure) &&
                    !IsNonFatalExceptionGraph(disposeFailure))
                {
                    AttachCleanupFailure(
                        disposeFailure,
                        acquisitionFailure);
                    ExceptionDispatchInfo.Capture(disposeFailure).Throw();
                }
                AttachCleanupFailure(acquisitionFailure, disposeFailure);
            }
            return RethrowPreserving<StepReservation>(acquisitionFailure);
        }
    }

    private static InvalidOperationException ReservationActive(int step, Exception inner)
        => new(
            $"{CheckpointReservationActiveErrorCode}: step {step:D6} is already reserved.",
            inner);

    private static IOException ReservationOperationFailure(
        string code,
        string message,
        Exception inner)
        => new($"{code}: {message}", inner);

    internal static bool IsReservationContentionForTesting(
        Exception exception,
        DpoReservationFailurePhase phase,
        DpoReservationPlatform platform)
    {
        return NativeErrorCodes(exception).Any(nativeError => platform switch
        {
            DpoReservationPlatform.Windows => phase switch
            {
                DpoReservationFailurePhase.Create =>
                    nativeError is ErrorFileExists or ErrorAlreadyExists,
                DpoReservationFailurePhase.Open => nativeError == ErrorSharingViolation,
                DpoReservationFailurePhase.Lock => nativeError == ErrorLockViolation,
                _ => false
            },
            DpoReservationPlatform.Unix => phase switch
            {
                DpoReservationFailurePhase.Create => nativeError == UnixErrorFileExists,
                DpoReservationFailurePhase.Lock =>
                    nativeError is UnixErrorAgain or UnixErrorAccessDenied,
                _ => false
            },
            _ => false
        });
    }

    private static IEnumerable<int> NativeErrorCodes(Exception exception)
    {
        var pending = new Stack<Exception>();
        var visited = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        pending.Push(exception);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current))
                continue;

            if (current is System.ComponentModel.Win32Exception win32)
            {
                yield return win32.NativeErrorCode;
            }
            else if (current is IOException or UnauthorizedAccessException)
            {
                yield return current.HResult & 0xffff;
            }

            if (current is AggregateException aggregate)
            {
                for (var index = aggregate.InnerExceptions.Count - 1; index >= 0; index--)
                    pending.Push(aggregate.InnerExceptions[index]);
            }
            else if (current.InnerException is not null)
            {
                pending.Push(current.InnerException);
            }
        }
    }

    private static FileStream OpenReservationStream(
        string normalizedLockPath,
        out bool createdByTrainer,
        Action? beforeOpenExistingForTesting)
    {
        if (OperatingSystem.IsLinux())
        {
            createdByTrainer = false;
            return OpenLinuxReservationStream(
                normalizedLockPath,
                beforeOpenExistingForTesting);
        }

        if (!OperatingSystem.IsWindows())
        {
            createdByTrainer = false;
            throw new PlatformNotSupportedException(
                "DPO checkpoint reservations are supported only on Windows and Linux x64.");
        }

        var handle = CreateFileWindows(
            ToWindowsExtendedPath(normalizedLockPath),
            GenericReadAccess | GenericWriteAccess | DeleteAccess,
            (uint)(FileShare.Read | FileShare.Write),
            IntPtr.Zero,
            CreateNewDisposition,
            FileAttributeNormal,
            IntPtr.Zero);
        if (!handle.IsInvalid)
        {
            createdByTrainer = true;
            return new FileStream(handle, FileAccess.ReadWrite);
        }

        var error = Marshal.GetLastWin32Error();
        handle.Dispose();
        if (error is not ErrorFileExists and not ErrorAlreadyExists)
        {
            createdByTrainer = false;
            throw new ReservationPhaseException(
                DpoReservationFailurePhase.Create,
                new System.ComponentModel.Win32Exception(error));
        }

        createdByTrainer = false;
        return OpenExistingReservationStream(
            normalizedLockPath,
            beforeOpenExistingForTesting);
    }

    private static string ToWindowsExtendedPath(string path)
    {
        if (!OperatingSystem.IsWindows())
            return path;

        var fullPath = Path.GetFullPath(path);
        if (fullPath.StartsWith(@"\\?\", StringComparison.Ordinal))
            return fullPath;
        if (fullPath.StartsWith(@"\\", StringComparison.Ordinal))
            return @"\\?\UNC\" + fullPath[2..];
        return @"\\?\" + fullPath;
    }

    private static FileStream OpenLinuxReservationStream(
        string normalizedLockPath,
        Action? beforeOpenForTesting)
    {
        EnsureLinuxX64StatLayout();
        var parentPath = Path.GetDirectoryName(normalizedLockPath);
        var leafName = Path.GetFileName(normalizedLockPath);
        if (string.IsNullOrWhiteSpace(parentPath) ||
            string.IsNullOrWhiteSpace(leafName) ||
            leafName is "." or "..")
        {
            throw new ReservationPhaseException(
                DpoReservationFailurePhase.Create,
                new IOException("DPO_RESERVATION_PATH_UNSAFE"));
        }

        using var parentHandle = OpenLinuxDirectoryForReservation(parentPath);
        try
        {
            beforeOpenForTesting?.Invoke();
            var descriptor = OpenAtLinux(
                ToFileDescriptor(parentHandle),
                leafName,
                LinuxOpenReadWrite | LinuxOpenCreate | LinuxOpenNoFollow |
                LinuxOpenCloseOnExec,
                LinuxReservationFileMode);
            if (descriptor < 0)
            {
                throw LinuxIOExceptionWithNativeCause(
                    "open persistent DPO reservation sidecar",
                    normalizedLockPath,
                    Marshal.GetLastPInvokeError());
            }

            var handle = new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
            try
            {
                ValidateLinuxReservationHandle(handle, normalizedLockPath);
                // The auxiliary lock file lives as long as the checkpoint
                // directory. After opening with `O_CREAT`, force the directory entry
                // to disk so the name survives a crash.
                if (FsyncLinux(ToFileDescriptor(parentHandle)) != 0)
                {
                    throw LinuxIOExceptionWithNativeCause(
                        "flush DPO reservation parent directory",
                        parentPath,
                        Marshal.GetLastPInvokeError());
                }
                return new FileStream(handle, FileAccess.ReadWrite, 4096, isAsync: false);
            }
            catch
            {
                handle.Dispose();
                throw;
            }
        }
        catch (ReservationPhaseException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new ReservationPhaseException(
                DpoReservationFailurePhase.Open,
                exception);
        }
    }

    private static SafeFileHandle OpenLinuxDirectoryForReservation(string path)
    {
        var descriptor = OpenLinux(
            path,
            LinuxOpenReadOnly | LinuxOpenDirectory | LinuxOpenNoFollow |
            LinuxOpenCloseOnExec,
            0);
        if (descriptor < 0)
        {
            throw new ReservationPhaseException(
                DpoReservationFailurePhase.Open,
                LinuxIOExceptionWithNativeCause(
                    "open DPO reservation parent without following links",
                    path,
                    Marshal.GetLastPInvokeError()));
        }
        return new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
    }

    private static void ValidateLinuxReservationHandle(
        SafeFileHandle handle,
        string path)
    {
        EnsureLinuxX64StatLayout();
        if (FStatLinux(ToFileDescriptor(handle), out var stat) != 0)
        {
            throw LinuxIOExceptionWithNativeCause(
                "inspect DPO reservation sidecar",
                path,
                Marshal.GetLastPInvokeError());
        }
        if ((stat.Mode & LinuxFileTypeMask) != LinuxRegularFileType)
            throw new IOException("DPO_RESERVATION_NON_REGULAR_FILE");
        if (stat.LinkCount != 1)
            throw new IOException("DPO_RESERVATION_LINK_COUNT_UNSAFE");
        if (stat.Size < 0 || stat.Size > LinuxReservationMaximumBytes)
            throw new IOException("DPO_RESERVATION_SIZE_UNSAFE");
    }

    private static void LockReservationStream(FileStream stream, string path)
    {
        if (OperatingSystem.IsWindows())
        {
            stream.Lock(0, 1);
            return;
        }
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("DPO reservation locking is unavailable.");

        ValidateLinuxReservationHandle(stream.SafeFileHandle, path);
        if (FlockLinux(
                ToFileDescriptor(stream.SafeFileHandle),
                LinuxFlockExclusive | LinuxFlockNonBlocking) != 0)
        {
            throw LinuxIOExceptionWithNativeCause(
                "acquire DPO reservation flock",
                path,
                Marshal.GetLastPInvokeError());
        }
        ValidateLinuxReservationHandle(stream.SafeFileHandle, path);
    }

    private static void UnlockReservationStream(FileStream stream, string path)
    {
        if (OperatingSystem.IsWindows())
        {
            stream.Unlock(0, 1);
            return;
        }
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("DPO reservation unlocking is unavailable.");
        if (FlockLinux(ToFileDescriptor(stream.SafeFileHandle), LinuxFlockUnlock) != 0)
        {
            throw LinuxIOExceptionWithNativeCause(
                "release DPO reservation flock",
                path,
                Marshal.GetLastPInvokeError());
        }
    }

    private static FileStream OpenExistingReservationStream(
        string normalizedLockPath,
        Action? beforeOpenExistingForTesting)
    {
        try
        {
            beforeOpenExistingForTesting?.Invoke();
            return new FileStream(
                normalizedLockPath,
                FileMode.Open,
                FileAccess.ReadWrite,
                FileShare.ReadWrite | FileShare.Delete);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            throw new ReservationPhaseException(
                DpoReservationFailurePhase.Open,
                exception);
        }
    }

    private static void ReleaseFailedReservation(
        FileStream? stream,
        string normalizedLockPath,
        int step,
        bool createdByTrainer,
        DpoTrainerArtifactOwnershipProof? creationProof,
        bool byteRangeLocked,
        Exception primaryException)
    {
        Exception? unlockFailure = null;
        Exception? deleteFailure = null;
        Exception? disposeFailure = null;
        static void Capture(Action action, ref Exception? failure)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }

        try
        {
            if (stream is not null)
            try
            {
                if (byteRangeLocked)
                {
                    Capture(
                        () => UnlockReservationStream(stream, normalizedLockPath),
                        ref unlockFailure);
                }
            }
            finally
            {
                try
                {
                    if (OperatingSystem.IsWindows() &&
                        createdByTrainer && creationProof is not null)
                    {
                        Capture(() =>
                        {
                            var observed = CaptureOwnershipProof(
                                stream,
                                normalizedLockPath,
                                step,
                                DpoTrainerArtifactKind.ReservationLock);
                            if (!ReservationProofMatches(
                                    creationProof,
                                    observed))
                            {
                                throw new IOException(
                                    "DPO_RESERVATION_OWNERSHIP_REVALIDATION_FAILED");
                            }
                            MarkPinnedStreamForDeletion(stream, normalizedLockPath);
                        }, ref deleteFailure);
                    }
                }
                finally
                {
                    Capture(stream.Dispose, ref disposeFailure);
                }
            }
        }
        finally
        {
            ActiveReservationGates.TryRemove(normalizedLockPath, out _);
        }
        var fatalCleanup = FirstFatal(
            unlockFailure,
            deleteFailure,
            disposeFailure);
        if (!IsNonFatalExceptionGraph(primaryException))
        {
            AttachCleanupFailures(
                primaryException,
                unlockFailure,
                deleteFailure,
                disposeFailure);
            return;
        }
        if (fatalCleanup is not null)
        {
            AttachCleanupFailures(
                fatalCleanup,
                primaryException,
                unlockFailure,
                deleteFailure,
                disposeFailure);
            ExceptionDispatchInfo.Capture(fatalCleanup).Throw();
        }
        AttachCleanupFailures(
            primaryException,
            unlockFailure,
            deleteFailure,
            disposeFailure);
    }

    private static void AttachCleanupFailure(
        Exception primaryException,
        Exception cleanupFailure)
        => AttachCleanupFailures(primaryException, cleanupFailure, null);

    private static void AttachStepRollbackFailure(
        Exception primaryException,
        Exception rollbackFailure)
    {
        try
        {
            primaryException.Data["DPO_STEP_ROLLBACK_FAILURE"] =
                new IOException(
                    $"{StepRollbackFailedErrorCode}: failed to restore pre-step trainer state.",
                    rollbackFailure);
        }
        catch
        {
            // Rollback-error details must not replace the already-established
            // primary failure cause.
        }
    }

    private static void AttachCleanupFailures(
        Exception primaryException,
        Exception? first,
        Exception? second,
        Exception? third = null,
        Exception? fourth = null,
        Exception? fifth = null)
    {
        try
        {
            var cleanupFailures = new[]
            {
                first,
                second,
                third,
                fourth,
                fifth
            }.Where(failure =>
                    failure is not null &&
                    !ReferenceEquals(failure, primaryException))
             .Select(static failure => failure!)
             .ToArray();
            if (cleanupFailures.Length == 0)
                return;
            primaryException.Data["DPO_CLEANUP_FAILURE"] =
                cleanupFailures.Length == 1
                    ? cleanupFailures[0]
                    : new AggregateException(cleanupFailures);
        }
        catch
        {
            // Cleanup diagnostics must never replace the established primary failure.
        }
    }

    private static bool IsNonFatalExceptionGraph(Exception exception)
    {
        var pending = new Stack<Exception>();
        var visited = new HashSet<Exception>(
            ReferenceEqualityComparer.Instance);
        pending.Push(exception);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!visited.Add(current))
                continue;
            if (current is OperationCanceledException
                or OutOfMemoryException
                or StackOverflowException
                or AccessViolationException
                or AppDomainUnloadedException
                or BadImageFormatException ||
                StringComparer.Ordinal.Equals(
                    current.GetType().FullName,
                    "System.Threading.ThreadAbortException"))
            {
                return false;
            }
            if (current is AggregateException aggregate)
            {
                foreach (var inner in aggregate.InnerExceptions)
                    pending.Push(inner);
            }
            else if (current.InnerException is not null)
            {
                pending.Push(current.InnerException);
            }
        }
        return true;
    }

    private static Exception? FirstFatal(
        Exception? first,
        Exception? second,
        Exception? third = null,
        Exception? fourth = null,
        Exception? fifth = null)
    {
        if (first is not null && !IsNonFatalExceptionGraph(first))
            return first;
        if (second is not null && !IsNonFatalExceptionGraph(second))
            return second;
        if (third is not null && !IsNonFatalExceptionGraph(third))
            return third;
        if (fourth is not null && !IsNonFatalExceptionGraph(fourth))
            return fourth;
        return fifth is not null && !IsNonFatalExceptionGraph(fifth)
            ? fifth
            : null;
    }

    private static T RethrowPreserving<T>(Exception exception)
    {
        ExceptionDispatchInfo.Capture(exception).Throw();
        return default!;
    }

    private static bool ReservationProofMatches(
        DpoTrainerArtifactOwnershipProof expected,
        DpoTrainerArtifactOwnershipProof observed)
        => expected.Identity == observed.Identity &&
           expected.LinkCount == observed.LinkCount &&
           expected.Length == observed.Length &&
           string.Equals(expected.Sha256, observed.Sha256, StringComparison.Ordinal);

    private static void EnsureFinalArtifactsAreAbsent(
        string policyPath,
        string metricsPath,
        int step)
    {
        var policyExists = PathExists(policyPath);
        var metricsExists = PathExists(metricsPath);

        if (policyExists && metricsExists)
        {
            throw new InvalidOperationException(
                $"{CheckpointCollisionErrorCode}: step {step:D6} already has a published policy and metrics pair.");
        }

        if (policyExists || metricsExists)
        {
            throw new InvalidOperationException(
                $"{CheckpointIncompleteErrorCode}: step {step:D6} has a lone policy or metrics artifact.");
        }
    }

    private static bool PathExists(string path)
        => File.Exists(path) || Directory.Exists(path);

    private sealed class ReservationPhaseException(
        DpoReservationFailurePhase phase,
        Exception inner) : IOException("DPO_RESERVATION_PHASE_FAILED", inner)
    {
        internal DpoReservationFailurePhase Phase { get; } = phase;
    }

    private sealed class PolicyMutationLease(LlmModel policy, object token) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            var entry = new KeyValuePair<LlmModel, object>(policy, token);
            ((ICollection<KeyValuePair<LlmModel, object>>)ActivePolicyMutationGates)
                .Remove(entry);
        }
    }

    private sealed class StepReservation
    {
        private readonly FileStream _lockStream;
        private readonly string _normalizedLockPath;
        private readonly int _step;
        private readonly bool _createdByTrainer;
        private readonly DpoTrainerArtifactOwnershipProof? _creationProof;
        private readonly Action? _beforeUnlockForTesting;
        private readonly Action? _beforeStreamDisposeForTesting;
        private int _disposed;

        public StepReservation(
            FileStream lockStream,
            string normalizedLockPath,
            int step,
            bool createdByTrainer,
            DpoTrainerArtifactOwnershipProof? creationProof,
            Action? beforeUnlockForTesting,
            Action? beforeStreamDisposeForTesting)
        {
            _lockStream = lockStream;
            _normalizedLockPath = normalizedLockPath;
            _step = step;
            _createdByTrainer = createdByTrainer;
            _creationProof = creationProof;
            _beforeUnlockForTesting = beforeUnlockForTesting;
            _beforeStreamDisposeForTesting = beforeStreamDisposeForTesting;
        }

        public IOException? Release()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return null;

            Exception? beforeUnlockFailure = null;
            Exception? unlockFailure = null;
            Exception? deleteFailure = null;
            Exception? beforeDisposeFailure = null;
            Exception? disposeFailure = null;
            static void Capture(Action action, ref Exception? failure)
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            }
            try
            {
                Capture(
                    () => _beforeUnlockForTesting?.Invoke(),
                    ref beforeUnlockFailure);
                try
                {
                    Capture(
                        () => UnlockReservationStream(
                            _lockStream,
                            _normalizedLockPath),
                        ref unlockFailure);
                }
                finally
                {
                    try
                    {
                        if (OperatingSystem.IsWindows() &&
                            _createdByTrainer && _creationProof is not null)
                        {
                            Capture(() =>
                            {
                                var observed = CaptureOwnershipProof(
                                    _lockStream,
                                    _normalizedLockPath,
                                    _step,
                                    DpoTrainerArtifactKind.ReservationLock);
                                if (!ReservationProofMatches(
                                        _creationProof,
                                        observed))
                                {
                                    throw new IOException(
                                        "DPO_RESERVATION_OWNERSHIP_REVALIDATION_FAILED");
                                }
                                MarkPinnedStreamForDeletion(
                                    _lockStream,
                                    _normalizedLockPath);
                            }, ref deleteFailure);
                        }
                    }
                    finally
                    {
                        try
                        {
                            Capture(
                                () => _beforeStreamDisposeForTesting?.Invoke(),
                                ref beforeDisposeFailure);
                        }
                        finally
                        {
                            Capture(_lockStream.Dispose, ref disposeFailure);
                        }
                    }
                }
            }
            finally
            {
                ActiveReservationGates.TryRemove(_normalizedLockPath, out _);
            }

            if (beforeUnlockFailure is null && unlockFailure is null &&
                deleteFailure is null && beforeDisposeFailure is null &&
                disposeFailure is null)
            {
                return null;
            }
            var fatalFailure = FirstFatal(
                beforeUnlockFailure,
                unlockFailure,
                deleteFailure,
                beforeDisposeFailure,
                disposeFailure);
            if (fatalFailure is not null)
            {
                AttachCleanupFailures(
                    fatalFailure,
                    beforeUnlockFailure,
                    unlockFailure,
                    deleteFailure,
                    beforeDisposeFailure,
                    disposeFailure);
                ExceptionDispatchInfo.Capture(fatalFailure).Throw();
            }
            var failures = new[]
            {
                beforeUnlockFailure,
                unlockFailure,
                deleteFailure,
                beforeDisposeFailure,
                disposeFailure
            }.Where(static failure => failure is not null)
             .Select(static failure => failure!)
             .ToArray();
            var failure = new IOException(
                $"{CheckpointReservationReleaseFailedErrorCode}: reservation handle release failed.",
                failures[0]);
            if (failures.Length > 1)
            {
                failure.Data["DPO_ADDITIONAL_RELEASE_FAILURES"] =
                    failures.Skip(1).ToArray();
            }
            return failure;
        }
    }

    private sealed class CheckpointPublication
    {
        private readonly StepReservation _reservation;
        private readonly int _step;
        private readonly string _policyPath;
        private readonly string _metricsPath;
        private readonly string _policyStagingPath;
        private readonly string _metricsStagingPath;
        private readonly DpoTrainerPublicationObserver? _publicationObserver;
        private readonly Action? _validateRecipient;
        private readonly Dictionary<DpoTrainerArtifactIdentity, ArtifactCustody> _artifactCustody = [];
        private readonly List<UnprovenArtifact> _unprovenArtifacts = [];
        private bool _publicationCompleted;

        public CheckpointPublication(
            StepReservation reservation,
            int step,
            string policyPath,
            string metricsPath,
            DpoTrainerPublicationObserver? publicationObserver,
            Action? validateRecipient)
        {
            _reservation = reservation;
            _step = step;
            _policyPath = policyPath;
            _metricsPath = metricsPath;
            _publicationObserver = publicationObserver;
            _validateRecipient = validateRecipient;
            var attemptId = Guid.NewGuid().ToString("N");
            var checkpointDirectory = Path.GetDirectoryName(policyPath)
                ?? throw new InvalidDataException("DPO_CHECKPOINT_STAGING_PATH_INVALID");
            _policyStagingPath = Path.Combine(
                checkpointDirectory,
                $".{Path.GetFileName(policyPath)}.{attemptId}.staging");
            _metricsStagingPath = Path.Combine(
                checkpointDirectory,
                $".{Path.GetFileName(metricsPath)}.{attemptId}.staging");
        }

        public bool PublicationCompleted => _publicationCompleted;

        public void Publish(
            LlmModel policy,
            DpoMetrics metrics,
            DpoTrainingPublicationBundle publicationBundle)
        {
            _validateRecipient?.Invoke();
            // Both temporary files are fully written and flushed to disk before
            // either final name appears.
            var policyStagingProof = WritePolicyStaging(policy);
            var metricsStagingProof = WriteMetricsStaging(metrics);
            var expectedPolicyFinalProof = BuildExpectedFinalTransitionProof(
                _policyPath,
                DpoTrainerArtifactKind.PolicyFinal,
                policyStagingProof);
            var expectedMetricsFinalProof = BuildExpectedFinalTransitionProof(
                _metricsPath,
                DpoTrainerArtifactKind.MetricsFinal,
                metricsStagingProof);
            var policyFinalCustody = OwnershipObservationEnabled
                ? new ArtifactCustody(
                    expectedPolicyFinalProof,
                    policyStagingProof)
                : null;
            var metricsFinalCustody = OwnershipObservationEnabled
                ? new ArtifactCustody(
                    expectedMetricsFinalProof,
                    metricsStagingProof)
                : null;
            // Ownership proof ties subsequent cleanup to the same
            // file object, preventing deletion of another file with a matching name.
            if (policyFinalCustody is not null)
                PreinstallFinalCustody(policyStagingProof, policyFinalCustody);
            if (metricsFinalCustody is not null)
                PreinstallFinalCustody(metricsStagingProof, metricsFinalCustody);

            // The optimizer state is prepared before either final policy or metrics
            // name becomes visible. If this callback fails, ExecuteWithPublication
            // restores the in-memory step and the final metrics commit marker never
            // exists.
            _publicationObserver?.BeforePolicyFinalMove?.Invoke(
                publicationBundle with
                {
                    // The staging proof is the immutable identity that will be
                    // transferred to the final trial path below. The executor
                    // persists this identity in the same manifest as optimizer
                    // and RNG state before evaluation can observe the trial.
                    TrialWeightsSha256 = policyStagingProof.Sha256,
                    TrialWeightsByteLength = policyStagingProof.Length
                });
            _validateRecipient?.Invoke();

            // The weights file becomes visible first. The metrics file moves
            // last and indicates that both parts of the step have been published.
            MoveArtifact(
                _policyStagingPath,
                _policyPath,
                policyStagingProof,
                policyFinalCustody);
            _publicationObserver?
                .AfterPolicyFinalMoveBeforeProofForTesting?.Invoke();
            PublishMovedOwnershipProof(
                _policyPath,
                expectedPolicyFinalProof,
                policyFinalCustody);
            _publicationObserver?.AfterPolicyFinalMove?.Invoke();
            MoveArtifact(
                _metricsStagingPath,
                _metricsPath,
                metricsStagingProof,
                metricsFinalCustody);
            _publicationObserver?
                .AfterMetricsFinalMoveBeforeProofForTesting?.Invoke();
            PublishMovedOwnershipProof(
                _metricsPath,
                expectedMetricsFinalProof,
                metricsFinalCustody);
            _publicationObserver?.AfterMetricsFinalMove?.Invoke();
            _publicationCompleted = true;
        }

        private void MoveArtifact(
            string sourcePath,
            string destinationPath,
            DpoTrainerArtifactOwnershipProof sourceProof,
            ArtifactCustody? custody)
        {
            if (_publicationObserver?.MoveArtifactForTesting is not null)
            {
                _publicationObserver.MoveArtifactForTesting(
                    sourcePath,
                    destinationPath);
                return;
            }
            if (OperatingSystem.IsLinux())
            {
                MoveLinuxArtifactNoReplace(
                    sourcePath,
                    destinationPath,
                    sourceProof,
                    custody?.RetainedStream);
                return;
            }
            File.Move(sourcePath, destinationPath);
        }

        private static void MoveLinuxArtifactNoReplace(
            string sourcePath,
            string destinationPath,
            DpoTrainerArtifactOwnershipProof sourceProof,
            FileStream? retainedSourceStream)
        {
            EnsureLinuxX64StatLayout();
            var source = SplitLinuxPublicationPath(sourcePath);
            var destination = SplitLinuxPublicationPath(destinationPath);
            if (!string.Equals(
                    source.ParentPath,
                    destination.ParentPath,
                    StringComparison.Ordinal))
            {
                throw new IOException(
                    "DPO_ARTIFACT_PUBLICATION_PARENT_PATH_CHANGED");
            }

            // Staging and final must reside in the same checkpoint directory. One
            // held parent handle closes the gap between two directory open()
            // calls and prevents checking source in one directory but
            // publishing destination in another.
            using var parentHandle = OpenLinuxDirectoryForDeletion(
                source.ParentPath);
            ValidateLinuxMoveSource(
                parentHandle,
                source,
                sourceProof,
                retainedSourceStream,
                expectedLinkCount: 1);

            var renameError = TryRenameLinuxNoReplace(
                parentHandle,
                source.LeafName,
                parentHandle,
                destination.LeafName);
            if (renameError is null)
            {
                ValidateLinuxMovedArtifact(
                    parentHandle,
                    destination,
                    sourceProof,
                    retainedSourceStream,
                    expectedLinkCount: 1);
                FlushLinuxDirectoryHandle(parentHandle, source.ParentPath);
                return;
            }
            if (renameError == UnixErrorFileExists)
                throw new IOException("DPO_ARTIFACT_PUBLICATION_DESTINATION_EXISTS");
            if (!IsLinuxNoReplaceRenameUnsupported(renameError.Value))
            {
                throw LinuxIOException(
                    "publish DPO artifact with renameat2 no-replace",
                    destination.FullPath,
                    renameError.Value);
            }

            LinkThenUnlinkLinuxNoReplace(
                parentHandle,
                source,
                destination,
                sourceProof,
                retainedSourceStream);
        }

        private static int? TryRenameLinuxNoReplace(
            SafeFileHandle sourceParentHandle,
            string sourceLeafName,
            SafeFileHandle destinationParentHandle,
            string destinationLeafName)
        {
            try
            {
                if (RenameAt2Linux(
                        ToFileDescriptor(sourceParentHandle),
                        sourceLeafName,
                        ToFileDescriptor(destinationParentHandle),
                        destinationLeafName,
                        LinuxRenameNoReplace) == 0)
                {
                    return null;
                }

                return Marshal.GetLastPInvokeError();
            }
            catch (EntryPointNotFoundException)
            {
                return UnixErrorFunctionNotImplemented;
            }
        }

        private static void LinkThenUnlinkLinuxNoReplace(
            SafeFileHandle parentHandle,
            LinuxPublicationPath source,
            LinuxPublicationPath destination,
            DpoTrainerArtifactOwnershipProof sourceProof,
            FileStream? retainedSourceStream)
        {
            if (LinkAtLinux(
                    ToFileDescriptor(parentHandle),
                    source.LeafName,
                    ToFileDescriptor(parentHandle),
                    destination.LeafName,
                    flags: 0) != 0)
            {
                var linkError = Marshal.GetLastPInvokeError();
                if (linkError == UnixErrorFileExists)
                    throw new IOException("DPO_ARTIFACT_PUBLICATION_DESTINATION_EXISTS");
                throw LinuxIOException(
                    "link DPO artifact final name without replacing destination",
                    destination.FullPath,
                    linkError);
            }

            // On /mnt/c, atomic renameat2(RENAME_NOREPLACE) is unavailable, and
            // File.Move hides the final name while the staging proof handle
            // is open. The fallback first creates a second link without overwriting and
            // checks identity/hash under both names before removing staging.
            ValidateLinuxMovedArtifact(
                parentHandle,
                destination,
                sourceProof,
                retainedSourceStream,
                expectedLinkCount: 2);
            ValidateLinuxSourceNameAfterLink(
                parentHandle,
                source,
                sourceProof,
                retainedSourceStream);
            FlushLinuxDirectoryHandle(parentHandle, source.ParentPath);
            if (UnlinkAtLinux(
                    ToFileDescriptor(parentHandle),
                    source.LeafName,
                    flags: 0) != 0)
            {
                throw LinuxIOException(
                    "unlink DPO artifact staging name after no-replace link",
                    source.FullPath,
                    Marshal.GetLastPInvokeError());
            }

            ValidateLinuxMovedArtifact(
                parentHandle,
                destination,
                sourceProof,
                retainedSourceStream,
                expectedLinkCount: 1);
            FlushLinuxDirectoryHandle(parentHandle, source.ParentPath);
        }

        private static void ValidateLinuxSourceNameAfterLink(
            SafeFileHandle sourceParentHandle,
            LinuxPublicationPath source,
            DpoTrainerArtifactOwnershipProof sourceProof,
            FileStream? retainedSourceStream)
        {
            using var sourceNameStream = OpenLinuxLeafReadStream(
                sourceParentHandle,
                source);
            var sourceNameProof = CaptureLinuxOwnershipProofAllowingLinkCount(
                sourceNameStream,
                source.FullPath,
                sourceProof.Step,
                sourceProof.Kind);
            ValidateSameLinuxArtifactProof(
                sourceProof,
                sourceNameProof,
                expectedLinkCount: 2,
                "DPO_ARTIFACT_PUBLICATION_SOURCE_CHANGED_AFTER_LINK");
            if (retainedSourceStream is not null)
            {
                ValidateRetainedLinuxArtifactProof(
                    source.FullPath,
                    sourceProof,
                    retainedSourceStream,
                    expectedLinkCount: 2);
            }
        }

        private static void ValidateLinuxMoveSource(
            SafeFileHandle sourceParentHandle,
            LinuxPublicationPath source,
            DpoTrainerArtifactOwnershipProof sourceProof,
            FileStream? retainedSourceStream,
            uint expectedLinkCount)
        {
            using var sourceNameStream = OpenLinuxLeafReadStream(
                sourceParentHandle,
                source);
            var sourceNameProof = CaptureLinuxOwnershipProofAllowingLinkCount(
                sourceNameStream,
                source.FullPath,
                sourceProof.Step,
                sourceProof.Kind);
            ValidateSameLinuxArtifactProof(
                sourceProof,
                sourceNameProof,
                expectedLinkCount,
                "DPO_ARTIFACT_PUBLICATION_SOURCE_CHANGED_BEFORE_MOVE");
            if (retainedSourceStream is not null)
            {
                ValidateRetainedLinuxArtifactProof(
                    source.FullPath,
                    sourceProof,
                    retainedSourceStream,
                    expectedLinkCount);
            }
        }

        private static void ValidateLinuxMovedArtifact(
            SafeFileHandle destinationParentHandle,
            LinuxPublicationPath destination,
            DpoTrainerArtifactOwnershipProof sourceProof,
            FileStream? retainedSourceStream,
            uint expectedLinkCount)
        {
            using var destinationStream = OpenLinuxLeafReadStream(
                destinationParentHandle,
                destination);
            var destinationProof = CaptureLinuxOwnershipProofAllowingLinkCount(
                destinationStream,
                destination.FullPath,
                sourceProof.Step,
                sourceProof.Kind);
            ValidateSameLinuxArtifactProof(
                sourceProof,
                destinationProof,
                expectedLinkCount,
                "DPO_ARTIFACT_PUBLICATION_DESTINATION_IDENTITY_CHANGED");
            if (retainedSourceStream is not null)
            {
                ValidateRetainedLinuxArtifactProof(
                    destination.FullPath,
                    sourceProof,
                    retainedSourceStream,
                    expectedLinkCount);
            }
        }

        private static void ValidateRetainedLinuxArtifactProof(
            string path,
            DpoTrainerArtifactOwnershipProof sourceProof,
            FileStream retainedSourceStream,
            uint expectedLinkCount)
        {
            var retainedProof = CaptureLinuxOwnershipProofAllowingLinkCount(
                retainedSourceStream,
                path,
                sourceProof.Step,
                sourceProof.Kind);
            ValidateSameLinuxArtifactProof(
                sourceProof,
                retainedProof,
                expectedLinkCount,
                "DPO_ARTIFACT_PUBLICATION_RETAINED_IDENTITY_CHANGED");
        }

        private static void ValidateSameLinuxArtifactProof(
            DpoTrainerArtifactOwnershipProof expected,
            DpoTrainerArtifactOwnershipProof observed,
            uint expectedLinkCount,
            string errorCode)
        {
            if (observed.Identity != expected.Identity ||
                observed.Length != expected.Length ||
                observed.LinkCount != expectedLinkCount ||
                !string.Equals(observed.Sha256, expected.Sha256, StringComparison.Ordinal))
            {
                throw new IOException(errorCode);
            }
        }

        private static DpoTrainerArtifactOwnershipProof
            CaptureLinuxOwnershipProofAllowingLinkCount(
                FileStream stream,
                string path,
                int step,
                DpoTrainerArtifactKind kind)
        {
            var fullPath = Path.GetFullPath(path);
            var fileShape = CaptureLinuxArtifactFileShapeAllowingLinkCount(
                stream.SafeFileHandle,
                fullPath);
            var originalPosition = stream.Position;
            stream.Position = 0;
            var hash = Convert.ToHexString(SHA256.HashData(stream))
                .ToLowerInvariant();
            stream.Position = originalPosition;
            var length = stream.Length;
            if (fileShape.Length != length)
            {
                throw new IOException(
                    "DPO_ARTIFACT_PUBLICATION_LENGTH_CHANGED_DURING_PROOF");
            }

            return new DpoTrainerArtifactOwnershipProof(
                step,
                kind,
                fullPath,
                length,
                hash,
                fileShape.LinkCount,
                fileShape.Identity);
        }

        private static DpoTrainerArtifactFileShape
            CaptureLinuxArtifactFileShapeAllowingLinkCount(
                SafeFileHandle handle,
                string fullPath)
        {
            EnsureLinuxX64StatLayout();
            if (handle.IsInvalid || handle.IsClosed)
                throw new IOException("DPO_ARTIFACT_OWNERSHIP_PROOF_UNAVAILABLE");

            var descriptor = checked((int)handle.DangerousGetHandle().ToInt64());
            if (FStatLinux(descriptor, out var stat) != 0)
            {
                throw LinuxIOException(
                    "inspect DPO artifact handle",
                    fullPath,
                    Marshal.GetLastPInvokeError());
            }
            if ((stat.Mode & LinuxFileTypeMask) != LinuxRegularFileType)
                throw new IOException("DPO_ARTIFACT_OWNERSHIP_NON_REGULAR_FILE");
            if (stat.LinkCount > uint.MaxValue)
                throw new IOException("DPO_ARTIFACT_OWNERSHIP_LINK_COUNT_UNSAFE");

            return new DpoTrainerArtifactFileShape(
                checked((long)stat.Size),
                (uint)stat.LinkCount,
                new DpoTrainerArtifactIdentity(
                    DpoTrainerArtifactIdentityPlatform.Linux,
                    stat.Device,
                    stat.Inode,
                    0UL));
        }

        private static bool IsLinuxNoReplaceRenameUnsupported(int error)
            => error is UnixErrorInvalidArgument or
                UnixErrorFunctionNotImplemented or
                UnixErrorOperationNotSupported;

        private static LinuxPublicationPath SplitLinuxPublicationPath(
            string path)
        {
            var fullPath = Path.GetFullPath(path);
            var parentPath = Path.GetDirectoryName(fullPath);
            var leafName = Path.GetFileName(fullPath);
            if (string.IsNullOrWhiteSpace(parentPath) ||
                string.IsNullOrWhiteSpace(leafName) ||
                leafName is "." or "..")
            {
                throw new IOException("DPO_ARTIFACT_PUBLICATION_PARENT_PATH_UNSAFE");
            }

            return new LinuxPublicationPath(fullPath, parentPath, leafName);
        }

        private static FileStream OpenLinuxLeafReadStream(
            SafeFileHandle parentHandle,
            LinuxPublicationPath path)
        {
            var handle = OpenLinuxLeafForDeletion(
                parentHandle,
                path.LeafName,
                path.FullPath);
            try
            {
                return new FileStream(handle, FileAccess.Read);
            }
            catch
            {
                handle.Dispose();
                throw;
            }
        }

        private static void FlushLinuxDirectoryHandle(
            SafeFileHandle directoryHandle,
            string directoryPath)
        {
            if (FsyncLinux(ToFileDescriptor(directoryHandle)) != 0)
            {
                throw LinuxIOException(
                    "flush DPO artifact publication parent directory",
                    directoryPath,
                    Marshal.GetLastPInvokeError());
            }
        }

        private readonly record struct LinuxPublicationPath(
            string FullPath,
            string ParentPath,
            string LeafName);

        public void Release(Exception? primaryFailure)
        {
            try
            {
                // If publication is incomplete, delete only temporary objects owned by
                // this attempt, then always release the reservation.
                // A cleanup error supplements the original error rather than replacing it.
                Exception? publicationCleanupFailure = null;
                try
                {
                    if (!_publicationCompleted && OwnershipObservationEnabled)
                    {
                        foreach (var custody in _artifactCustody.Values.Where(static value => !value.Transferred))
                            DeleteCustodyMatchedBestEffort(custody);
                        foreach (var artifact in _unprovenArtifacts)
                            DeleteUnprovenIdentityMatchedBestEffort(artifact);
                    }
                }
                catch (Exception exception)
                {
                    publicationCleanupFailure = IsNonFatalExceptionGraph(exception)
                        ? new IOException(
                            $"{CheckpointPublicationCleanupFailedErrorCode}: publication cleanup failed.",
                            exception)
                        : exception;
                }

                Exception? reservationCleanupFailure = null;
                try
                {
                    var reservationFailure = _reservation.Release();
                    if (reservationFailure is not null)
                        reservationCleanupFailure = reservationFailure;
                }
                catch (Exception exception)
                {
                    reservationCleanupFailure = exception;
                }

                if (publicationCleanupFailure is null &&
                    reservationCleanupFailure is null)
                {
                    return;
                }
                if (primaryFailure is not null)
                {
                    var fatalCleanup = FirstFatal(
                        publicationCleanupFailure,
                        reservationCleanupFailure);
                    if (IsNonFatalExceptionGraph(primaryFailure) &&
                        fatalCleanup is not null)
                    {
                        AttachCleanupFailures(
                            fatalCleanup,
                            primaryFailure,
                            publicationCleanupFailure,
                            reservationCleanupFailure);
                        ExceptionDispatchInfo.Capture(fatalCleanup).Throw();
                    }
                    AttachCleanupFailures(
                        primaryFailure,
                        publicationCleanupFailure,
                        reservationCleanupFailure);
                    return;
                }
                var fatalFailure = FirstFatal(
                    publicationCleanupFailure,
                    reservationCleanupFailure);
                if (fatalFailure is not null)
                {
                    AttachCleanupFailures(
                        fatalFailure,
                        publicationCleanupFailure,
                        reservationCleanupFailure);
                    ExceptionDispatchInfo.Capture(fatalFailure).Throw();
                }
                var cleanupFailures = new[]
                {
                    publicationCleanupFailure,
                    reservationCleanupFailure
                }.Where(static failure => failure is not null)
                 .Select(static failure => failure!)
                 .ToArray();
                if (cleanupFailures.Length == 1)
                    throw cleanupFailures[0];
                var combined = new IOException(
                    $"{CheckpointPublicationCleanupFailedErrorCode}: multiple cleanup operations failed.",
                    cleanupFailures[0]);
                AttachCleanupFailures(
                    combined,
                    cleanupFailures.Length > 1 ? cleanupFailures[1] : null,
                    null);
                throw combined;
            }
            finally
            {
                DisposeRetainedProducerStreams();
            }
        }

        private DpoTrainerArtifactOwnershipProof WritePolicyStaging(LlmModel policy)
        {
            FileStream? stream = new FileStream(
                _policyStagingPath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.Read,
                bufferSize: 81920,
                FileOptions.WriteThrough);
            try
            {
                TrackUnprovenArtifact(stream, _policyStagingPath);
                _publicationObserver?.BeforePolicySerialization?.Invoke(stream);
                policy.SaveCheckpointToStream(stream);
                stream.Flush(flushToDisk: true);
                _publicationObserver?.AfterPolicySerializationBeforeProof?.Invoke(stream);
                if (stream.Length <= 0)
                    throw new InvalidDataException(
                        "DPO_CHECKPOINT_STAGING_INCOMPLETE: staged policy artifact is empty.");
                return PublishOwnedArtifact(
                    ref stream,
                    _policyStagingPath,
                    DpoTrainerArtifactKind.PolicyStaging);
            }
            finally
            {
                stream?.Dispose();
            }
        }

        private DpoTrainerArtifactOwnershipProof WriteMetricsStaging(DpoMetrics metrics)
        {
            FileStream? stream = new FileStream(
                _metricsStagingPath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.Read,
                bufferSize: 4096,
                FileOptions.WriteThrough);
            try
            {
                TrackUnprovenArtifact(stream, _metricsStagingPath);
                System.Text.Json.JsonSerializer.Serialize(stream, metrics);
                stream.Flush(flushToDisk: true);
                if (stream.Length <= 0)
                    throw new InvalidDataException(
                        "DPO_CHECKPOINT_STAGING_INCOMPLETE: staged metrics artifact is empty.");
                return PublishOwnedArtifact(
                    ref stream,
                    _metricsStagingPath,
                    DpoTrainerArtifactKind.MetricsStaging);
            }
            finally
            {
                stream?.Dispose();
            }
        }

        private DpoTrainerArtifactOwnershipProof PublishOwnedArtifact(
            ref FileStream? stream,
            string path,
            DpoTrainerArtifactKind kind)
        {
            var activeStream = stream ??
                throw new ObjectDisposedException(nameof(stream));
            var proof = CaptureOwnershipProof(activeStream, path, _step, kind);
            if (RegisterProducerCustody(proof, activeStream))
                stream = null;
            _unprovenArtifacts.RemoveAll(value =>
                value.Identity == proof.Identity &&
                string.Equals(value.Path, proof.Path, StringComparison.Ordinal));
            // Staging is observable evidence, not an ownership-transfer
            // boundary. The producer retains exact custody until the same
            // identity has moved to and been reproved at its final path.
            _publicationObserver?.ArtifactOwnershipProven?.Invoke(proof);
            return proof;
        }

        private void TrackUnprovenArtifact(FileStream stream, string path)
        {
            if (!OwnershipObservationEnabled)
                return;
            var proof = CaptureOwnershipProof(
                stream,
                path,
                _step,
                DpoTrainerArtifactKind.PolicyStaging);
            _unprovenArtifacts.Add(new UnprovenArtifact(proof.Path, proof.Identity));
        }

        private static DpoTrainerArtifactOwnershipProof
            BuildExpectedFinalTransitionProof(
                string path,
                DpoTrainerArtifactKind kind,
                DpoTrainerArtifactOwnershipProof previousProof)
            => previousProof with
            {
                Kind = kind,
                Path = Path.GetFullPath(path),
                TransitionFromKind = previousProof.Kind,
                TransitionFromPath = previousProof.Path,
                TransitionFromIdentity = previousProof.Identity
            };

        private void PreinstallFinalCustody(
            DpoTrainerArtifactOwnershipProof previousProof,
            ArtifactCustody finalCustody)
        {
            if (!_artifactCustody.TryGetValue(
                    previousProof.Identity,
                    out var currentCustody) ||
                currentCustody.Proof != previousProof ||
                currentCustody.Transferred)
            {
                throw new IOException(
                    "DPO_ARTIFACT_OWNERSHIP_TRANSITION_SOURCE_MISSING");
            }

            // Install final-path custody before File.Move. The fallback proof
            // binds the same identity at the staging path, so cleanup remains
            // exact whether the move fails before changing the namespace,
            // succeeds, or succeeds and a foreign staging entry is recreated.
            finalCustody.ReplaceRetainedStream(
                currentCustody.DetachRetainedStream());
            _artifactCustody[previousProof.Identity] = finalCustody;
        }

        private DpoTrainerArtifactOwnershipProof PublishMovedOwnershipProof(
            string path,
            DpoTrainerArtifactOwnershipProof expectedProof,
            ArtifactCustody? finalCustody)
        {
            if (_publicationObserver?.TryAcceptArtifactOwnership is null &&
                _publicationObserver?.ArtifactOwnershipProven is null)
            {
                return expectedProof;
            }

            using var stream = OpenArtifactProofReadStream(path);
            var captured = CaptureOwnershipProof(
                stream,
                path,
                _step,
                expectedProof.Kind);
            if (captured.Identity != expectedProof.Identity ||
                captured.LinkCount != expectedProof.LinkCount ||
                captured.Length != expectedProof.Length ||
                !string.Equals(
                    captured.Path,
                    expectedProof.Path,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    captured.Sha256,
                    expectedProof.Sha256,
                    StringComparison.Ordinal))
            {
                throw new IOException("DPO_ARTIFACT_OWNERSHIP_IDENTITY_CHANGED_DURING_PUBLICATION");
            }

            if (finalCustody is null ||
                !_artifactCustody.TryGetValue(
                    expectedProof.Identity,
                    out var currentCustody) ||
                !ReferenceEquals(currentCustody, finalCustody) ||
                currentCustody.Proof != expectedProof ||
                currentCustody.Transferred)
            {
                throw new IOException(
                    "DPO_ARTIFACT_OWNERSHIP_TRANSITION_INVALID");
            }

            var actualTransitionProof = captured with
            {
                TransitionFromKind = expectedProof.TransitionFromKind,
                TransitionFromPath = expectedProof.TransitionFromPath,
                TransitionFromIdentity = expectedProof.TransitionFromIdentity
            };
            _publicationObserver?.ArtifactOwnershipProven?.Invoke(
                actualTransitionProof);
            if ((actualTransitionProof.Kind is
                    DpoTrainerArtifactKind.PolicyFinal or
                    DpoTrainerArtifactKind.MetricsFinal) &&
                _publicationObserver?.TryAcceptArtifactOwnership is not null)
            {
                if (!_publicationObserver.TryAcceptArtifactOwnership(
                        actualTransitionProof))
                {
                    throw new IOException(
                        "DPO_ARTIFACT_OWNERSHIP_TRANSFER_REJECTED");
                }
                finalCustody.Transferred = true;
                finalCustody.DisposeRetainedStream();
            }
            return actualTransitionProof;
        }

        private bool RegisterProducerCustody(
            DpoTrainerArtifactOwnershipProof proof,
            FileStream stream)
        {
            if (!OwnershipObservationEnabled)
                return false;
            var retainsProducerStream =
                OperatingSystem.IsLinux() &&
                proof.Kind is DpoTrainerArtifactKind.PolicyStaging
                    or DpoTrainerArtifactKind.MetricsStaging;
            if (!_artifactCustody.TryAdd(
                    proof.Identity,
                    new ArtifactCustody(
                        proof,
                        retainedStream: retainsProducerStream ? stream : null)))
            {
                throw new IOException(
                    "DPO_ARTIFACT_OWNERSHIP_TRANSITION_INVALID");
            }
            return retainsProducerStream;
        }

        private bool OwnershipObservationEnabled =>
            _publicationObserver?.ArtifactOwnershipProven is not null ||
            _publicationObserver?.TryAcceptArtifactOwnership is not null;

        private void DisposeRetainedProducerStreams()
        {
            foreach (var custody in _artifactCustody.Values)
                custody.DisposeRetainedStream();
        }

        private void DeleteCustodyMatchedBestEffort(ArtifactCustody custody)
        {
            if (TryDeleteProofMatchedBestEffort(custody.Proof))
                return;
            if (custody.FallbackProof is not null)
                TryDeleteProofMatchedBestEffort(custody.FallbackProof);
        }

        private bool TryDeleteProofMatchedBestEffort(
            DpoTrainerArtifactOwnershipProof proof)
        {
            try
            {
                using var stream = OpenPinnedDeleteStream(proof.Path);
                if (stream is null)
                    return false;
                var observed = CaptureOwnershipProof(
                    stream,
                    proof.Path,
                    proof.Step,
                    proof.Kind);
                if (observed.Identity != proof.Identity ||
                    observed.LinkCount != proof.LinkCount ||
                    observed.LinkCount != 1 ||
                    observed.Length != proof.Length ||
                    !string.Equals(
                        observed.Sha256,
                        proof.Sha256,
                        StringComparison.Ordinal))
                {
                    return false;
                }
                _publicationObserver?
                    .AfterFallbackProofValidationBeforeDeleteForTesting?
                    .Invoke(proof);
                MarkPinnedStreamForDeletion(stream, proof.Path);
                return true;
            }
            catch (Exception exception)
                when (exception is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        internal static bool TryDeleteProofMatchedForTransaction(
            DpoTrainerArtifactOwnershipProof proof)
        {
            if (proof.Kind is not
                    (DpoTrainerArtifactKind.PolicyFinal or
                     DpoTrainerArtifactKind.MetricsFinal))
            {
                return false;
            }

            try
            {
                using var stream = OpenPinnedDeleteStream(proof.Path);
                if (stream is null)
                    return false;

                var observed = CaptureOwnershipProof(
                    stream,
                    proof.Path,
                    proof.Step,
                    proof.Kind);
                if (observed.Identity != proof.Identity ||
                    observed.LinkCount != proof.LinkCount ||
                    observed.LinkCount != 1 ||
                    observed.Length != proof.Length ||
                    !string.Equals(
                        observed.Sha256,
                        proof.Sha256,
                        StringComparison.Ordinal))
                {
                    return false;
                }

                MarkPinnedStreamForDeletion(stream, proof.Path);
                return true;
            }
            catch (Exception exception)
                when (exception is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static void DeleteUnprovenIdentityMatchedBestEffort(UnprovenArtifact artifact)
        {
            try
            {
                using var stream = OpenPinnedDeleteStream(artifact.Path);
                if (stream is null)
                    return;
                var observed = CaptureOwnershipProof(
                    stream,
                    artifact.Path,
                    step: 1,
                    DpoTrainerArtifactKind.PolicyStaging);
                if (observed.Identity != artifact.Identity || observed.LinkCount != 1)
                    return;
                MarkPinnedStreamForDeletion(stream, artifact.Path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }

        private static FileStream? OpenPinnedDeleteStream(string path)
        {
            if (OperatingSystem.IsLinux())
                return OpenArtifactProofReadStream(path);
            if (!OperatingSystem.IsWindows())
                return null;
            var handle = CreateFileWindows(
                ToWindowsExtendedPath(path),
                GenericReadAccess | DeleteAccess,
                (uint)FileShare.Read,
                IntPtr.Zero,
                OpenExisting,
                FileAttributeNormal,
                IntPtr.Zero);
            if (handle.IsInvalid)
            {
                handle.Dispose();
                return null;
            }
            return new FileStream(handle, FileAccess.Read);
        }

        private sealed class ArtifactCustody(
            DpoTrainerArtifactOwnershipProof proof,
            DpoTrainerArtifactOwnershipProof? fallbackProof = null,
            FileStream? retainedStream = null)
        {
            internal DpoTrainerArtifactOwnershipProof Proof { get; set; } = proof;
            internal DpoTrainerArtifactOwnershipProof? FallbackProof { get; } =
                fallbackProof;
            internal FileStream? RetainedStream { get; private set; } =
                retainedStream;
            internal bool Transferred { get; set; }

            internal FileStream? DetachRetainedStream()
            {
                var retainedStream = RetainedStream;
                RetainedStream = null;
                return retainedStream;
            }

            internal void ReplaceRetainedStream(FileStream? retainedStream)
            {
                DisposeRetainedStream();
                RetainedStream = retainedStream;
            }

            internal void DisposeRetainedStream()
            {
                var retainedStream = RetainedStream;
                RetainedStream = null;
                retainedStream?.Dispose();
            }
        }

        private sealed record UnprovenArtifact(
            string Path,
            DpoTrainerArtifactIdentity Identity);

    }

    private static void ReportOwnershipProof(
        DpoTrainerPublicationObserver? observer,
        DpoTrainerArtifactOwnershipProof proof)
    {
        observer?.ArtifactOwnershipProven?.Invoke(proof);
    }

    private static void MarkPinnedStreamForDeletion(FileStream stream, string path)
    {
        if (OperatingSystem.IsWindows())
        {
            MarkPinnedWindowsStreamForDeletion(stream);
            return;
        }

        if (OperatingSystem.IsLinux())
        {
            MarkPinnedLinuxStreamForDeletion(stream, path);
            return;
        }

        throw new IOException("DPO_ARTIFACT_DELETE_DISPOSITION_UNAVAILABLE");
    }

    private static void MarkPinnedWindowsStreamForDeletion(FileStream stream)
    {
        var disposition = new FileDispositionInformation { DeleteFile = 1 };
        if (!SetFileInformationByHandleWindows(
                stream.SafeFileHandle,
                FileDispositionInfoClass,
                ref disposition,
                (uint)Marshal.SizeOf<FileDispositionInformation>()))
        {
            throw new IOException("DPO_ARTIFACT_DELETE_DISPOSITION_REJECTED");
        }
    }

    private static void MarkPinnedLinuxStreamForDeletion(FileStream stream, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var parentPath = Path.GetDirectoryName(fullPath);
        var leafName = Path.GetFileName(fullPath);
        if (string.IsNullOrEmpty(parentPath) || string.IsNullOrEmpty(leafName) ||
            leafName is "." or "..")
        {
            throw new IOException("DPO_ARTIFACT_DELETE_PATH_UNSAFE");
        }

        var originalShape = CaptureLinuxArtifactFileShape(
            stream.SafeFileHandle,
            fullPath);
        using var parentHandle = OpenLinuxDirectoryForDeletion(parentPath);
        using var reopenedHandle = OpenLinuxLeafForDeletion(parentHandle, leafName, fullPath);
        var reopenedShape = CaptureLinuxArtifactFileShape(reopenedHandle, fullPath);
        if (reopenedShape.Identity != originalShape.Identity ||
            reopenedShape.Length != originalShape.Length ||
            reopenedShape.LinkCount != originalShape.LinkCount)
        {
            throw new IOException("DPO_ARTIFACT_DELETE_IDENTITY_CHANGED");
        }

        // Linux removes the name through the open parent-directory handle.
        // Before `unlinkat`, we proved the name points to the same open
        // regular file, so another file at that path will not be deleted.
        if (UnlinkAtLinux(ToFileDescriptor(parentHandle), leafName, 0) != 0)
        {
            throw LinuxIOException(
                "unlink retained DPO artifact",
                fullPath,
                Marshal.GetLastPInvokeError());
        }

        if (CaptureLinuxArtifactIdentity(stream.SafeFileHandle, fullPath) !=
            originalShape.Identity)
        {
            throw new IOException("DPO_ARTIFACT_DELETE_HANDLE_CHANGED");
        }

        if (FsyncLinux(ToFileDescriptor(parentHandle)) != 0)
        {
            throw LinuxIOException(
                "flush DPO artifact parent directory",
                parentPath,
                Marshal.GetLastPInvokeError());
        }
    }

    private static SafeFileHandle OpenLinuxDirectoryForDeletion(string path)
    {
        var descriptor = OpenLinux(
            path,
            LinuxOpenReadOnly | LinuxOpenDirectory | LinuxOpenNoFollow |
            LinuxOpenCloseOnExec,
            0);
        if (descriptor < 0)
        {
            throw LinuxIOException(
                "open DPO artifact parent without following links",
                path,
                Marshal.GetLastPInvokeError());
        }

        return new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
    }

    private static SafeFileHandle OpenLinuxLeafForDeletion(
        SafeFileHandle parentHandle,
        string leafName,
        string fullPath)
    {
        var descriptor = OpenAtLinux(
            ToFileDescriptor(parentHandle),
            leafName,
            LinuxOpenReadOnly | LinuxOpenNoFollow | LinuxOpenCloseOnExec,
            0);
        if (descriptor < 0)
        {
            throw LinuxIOException(
                "open DPO artifact leaf without following links",
                fullPath,
                Marshal.GetLastPInvokeError());
        }

        return new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
    }

    private static DpoTrainerArtifactOwnershipProof CaptureOwnershipProof(
        FileStream stream,
        string path,
        int step,
        DpoTrainerArtifactKind kind)
    {
        var fullPath = Path.GetFullPath(path);
        // Trust the open file itself, not its string name: the same
        // handle supplies type, hard-link count, size, and physical
        // file identity; the content checksum is computed from it too.
        var fileShape = CaptureArtifactFileShape(stream.SafeFileHandle, fullPath);

        var originalPosition = stream.Position;
        stream.Position = 0;
        var hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        stream.Position = originalPosition;
        var length = stream.Length;
        if (fileShape.Length != length)
        {
            throw new IOException(
                "DPO_ARTIFACT_OWNERSHIP_LENGTH_CHANGED_DURING_PROOF");
        }

        return new DpoTrainerArtifactOwnershipProof(
            step,
            kind,
            fullPath,
            length,
            hash,
            fileShape.LinkCount,
            fileShape.Identity);
    }

    private const int FileIdInfoClass = 18;
    private const int FileDispositionInfoClass = 4;
    private const uint FileAttributeDirectory = 0x00000010;
    private const uint GenericReadAccess = 0x80000000;
    private const uint GenericWriteAccess = 0x40000000;
    private const uint DeleteAccess = 0x00010000;
    private const uint CreateNewDisposition = 1;
    private const uint OpenExisting = 3;
    private const uint FileAttributeNormal = 0x00000080;
    private const int ErrorSharingViolation = 32;
    private const int ErrorLockViolation = 33;
    private const int ErrorFileExists = 80;
    private const int ErrorAlreadyExists = 183;
    private const int UnixErrorAgain = 11;
    private const int UnixErrorAccessDenied = 13;
    private const int UnixErrorFileExists = 17;
    private const int UnixErrorInvalidArgument = 22;
    private const int UnixErrorFunctionNotImplemented = 38;
    private const int UnixErrorOperationNotSupported = 95;
    private const int LinuxCurrentWorkingDirectory = -100;
    private const int LinuxOpenReadOnly = 0;
    private const int LinuxOpenReadWrite = 2;
    private const int LinuxOpenCreate = 0x40;
    private const int LinuxOpenDirectory = 0x10000;
    private const int LinuxOpenNoFollow = 0x20000;
    private const int LinuxOpenCloseOnExec = 0x80000;
    private const int LinuxFlockExclusive = 0x02;
    private const int LinuxFlockNonBlocking = 0x04;
    private const int LinuxFlockUnlock = 0x08;
    private const int LinuxFileTypeMask = 0xF000;
    private const int LinuxRegularFileType = 0x8000;
    private const uint LinuxRenameNoReplace = 1;
    private const uint LinuxReservationFileMode = 0x180; // 0600: owner only.
    private const long LinuxReservationMaximumBytes = 4L * 1024;

    private static FileStream OpenArtifactProofReadStream(string path)
    {
        if (!OperatingSystem.IsLinux())
        {
            return new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read | FileShare.Delete);
        }

        // On Linux, the name is opened with symbolic-link traversal prohibited.
        // All subsequent trust attributes are read from the held handle.
        var descriptor = OpenLinux(
            path,
            LinuxOpenReadOnly | LinuxOpenNoFollow | LinuxOpenCloseOnExec,
            0);
        if (descriptor < 0)
        {
            throw LinuxIOException(
                "open DPO artifact without following links",
                path,
                Marshal.GetLastPInvokeError());
        }

        var handle = new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
        try
        {
            return new FileStream(handle, FileAccess.Read);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    private static DpoTrainerArtifactFileShape CaptureArtifactFileShape(
        SafeFileHandle handle,
        string fullPath)
    {
        if (OperatingSystem.IsWindows())
            return CaptureWindowsArtifactFileShape(handle);
        if (OperatingSystem.IsLinux())
            return CaptureLinuxArtifactFileShape(handle, fullPath);

        throw new IOException("DPO_ARTIFACT_OWNERSHIP_PROOF_UNAVAILABLE");
    }

    private static DpoTrainerArtifactFileShape CaptureWindowsArtifactFileShape(
        SafeFileHandle handle)
    {
        if (!GetFileInformationByHandleWindows(handle, out var fileInfo) ||
            !GetFileInformationByHandleExWindows(
                handle,
                FileIdInfoClass,
                out var identityInfo,
                (uint)Marshal.SizeOf<FileIdInfo>()))
        {
            throw new IOException("DPO_ARTIFACT_OWNERSHIP_PROOF_UNAVAILABLE");
        }

        if ((fileInfo.FileAttributes & FileAttributeDirectory) != 0)
            throw new IOException("DPO_ARTIFACT_OWNERSHIP_NON_REGULAR_FILE");
        if (fileInfo.NumberOfLinks != 1)
            throw new IOException("DPO_ARTIFACT_OWNERSHIP_LINK_COUNT_UNSAFE");

        var length = checked(
            ((long)fileInfo.FileSizeHigh << 32) | fileInfo.FileSizeLow);
        return new DpoTrainerArtifactFileShape(
            length,
            fileInfo.NumberOfLinks,
            new DpoTrainerArtifactIdentity(
                DpoTrainerArtifactIdentityPlatform.Windows,
                identityInfo.VolumeSerialNumber,
                identityInfo.FileIdLow,
                identityInfo.FileIdHigh));
    }

    private static DpoTrainerArtifactFileShape CaptureLinuxArtifactFileShape(
        SafeFileHandle handle,
        string fullPath)
    {
        EnsureLinuxX64StatLayout();
        if (handle.IsInvalid || handle.IsClosed)
            throw new IOException("DPO_ARTIFACT_OWNERSHIP_PROOF_UNAVAILABLE");

        var descriptor = checked((int)handle.DangerousGetHandle().ToInt64());
        if (FStatLinux(descriptor, out var stat) != 0)
        {
            throw LinuxIOException(
                "inspect DPO artifact handle",
                fullPath,
                Marshal.GetLastPInvokeError());
        }

        if ((stat.Mode & LinuxFileTypeMask) != LinuxRegularFileType)
            throw new IOException("DPO_ARTIFACT_OWNERSHIP_NON_REGULAR_FILE");
        if (stat.LinkCount > uint.MaxValue)
            throw new IOException("DPO_ARTIFACT_OWNERSHIP_LINK_COUNT_UNSAFE");
        if (stat.LinkCount != 1)
            throw new IOException("DPO_ARTIFACT_OWNERSHIP_LINK_COUNT_UNSAFE");

        // The trainer and protected directory must identify the physical
        // file identically: device and object number come through `fstat` on the same
        // handle. On mismatch, the bridge stops cleanup as unsafe.
        return new DpoTrainerArtifactFileShape(
            checked((long)stat.Size),
            (uint)stat.LinkCount,
            new DpoTrainerArtifactIdentity(
                DpoTrainerArtifactIdentityPlatform.Linux,
                stat.Device,
                stat.Inode,
                0UL));
    }

    private static DpoTrainerArtifactIdentity CaptureLinuxArtifactIdentity(
        SafeFileHandle handle,
        string fullPath)
    {
        EnsureLinuxX64StatLayout();
        var descriptor = ToFileDescriptor(handle);
        if (FStatLinux(descriptor, out var stat) != 0)
        {
            throw LinuxIOException(
                "inspect DPO artifact handle",
                fullPath,
                Marshal.GetLastPInvokeError());
        }

        return new DpoTrainerArtifactIdentity(
            DpoTrainerArtifactIdentityPlatform.Linux,
            stat.Device,
            stat.Inode,
            0UL);
    }

    private static IOException LinuxIOException(string operation, string path, int error)
        => new($"DPO artifact custody failed to {operation} '{path}' (errno {error}).");

    private static IOException LinuxIOExceptionWithNativeCause(
        string operation,
        string path,
        int error)
        => new(
            $"DPO artifact custody failed to {operation} '{path}' (errno {error}).",
            new System.ComponentModel.Win32Exception(error));

    private static void EnsureLinuxX64StatLayout()
    {
        if (!OperatingSystem.IsLinux() ||
            RuntimeInformation.ProcessArchitecture != Architecture.X64)
        {
            throw new PlatformNotSupportedException(
                "DPO Linux file identity is verified only for the x64 stat layout.");
        }
    }

    private readonly record struct DpoTrainerArtifactFileShape(
        long Length,
        uint LinkCount,
        DpoTrainerArtifactIdentity Identity);

    private static int ToFileDescriptor(SafeFileHandle handle)
    {
        if (handle.IsInvalid || handle.IsClosed)
            throw new IOException("DPO_ARTIFACT_HANDLE_UNAVAILABLE");
        return checked((int)handle.DangerousGetHandle().ToInt64());
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileDispositionInformation
    {
        [MarshalAs(UnmanagedType.U1)]
        internal byte DeleteFile;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileIdInfo
    {
        internal ulong VolumeSerialNumber;
        internal ulong FileIdLow;
        internal ulong FileIdHigh;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ByHandleFileInformation
    {
        internal uint FileAttributes;
        internal System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
        internal System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
        internal System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
        internal uint VolumeSerialNumber;
        internal uint FileSizeHigh;
        internal uint FileSizeLow;
        internal uint NumberOfLinks;
        internal uint FileIndexHigh;
        internal uint FileIndexLow;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LinuxStat
    {
        internal ulong Device;
        internal ulong Inode;
        internal ulong LinkCount;
        internal uint Mode;
        internal uint Uid;
        internal uint Gid;
        internal int Padding0;
        internal ulong DeviceId;
        internal long Size;
        internal long BlockSize;
        internal long Blocks;
        internal long AccessTimeSeconds;
        internal long AccessTimeNanoseconds;
        internal long ModificationTimeSeconds;
        internal long ModificationTimeNanoseconds;
        internal long ChangeTimeSeconds;
        internal long ChangeTimeNanoseconds;
        internal long Unused0;
        internal long Unused1;
        internal long Unused2;
    }

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandle", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleWindows(
        SafeFileHandle fileHandle,
        out ByHandleFileInformation fileInformation);

    [DllImport("kernel32.dll", EntryPoint = "GetFileInformationByHandleEx", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleExWindows(
        SafeFileHandle fileHandle,
        int fileInformationClass,
        out FileIdInfo fileInformation,
        uint bufferSize);

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern SafeFileHandle CreateFileWindows(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport("kernel32.dll", EntryPoint = "SetFileInformationByHandle", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandleWindows(
        SafeFileHandle fileHandle,
        int fileInformationClass,
        ref FileDispositionInformation fileInformation,
        uint bufferSize);

    [DllImport("libc", EntryPoint = "open", SetLastError = true)]
    private static extern int OpenLinux(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags,
        uint mode);

    [DllImport("libc", EntryPoint = "openat", SetLastError = true)]
    private static extern int OpenAtLinux(
        int directoryFileDescriptor,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags,
        uint mode);

    [DllImport("libc", EntryPoint = "unlinkat", SetLastError = true)]
    private static extern int UnlinkAtLinux(
        int directoryFileDescriptor,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        int flags);

    [DllImport("libc", EntryPoint = "renameat2", SetLastError = true)]
    private static extern int RenameAt2Linux(
        int oldDirectoryFileDescriptor,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        int newDirectoryFileDescriptor,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath,
        uint flags);

    [DllImport("libc", EntryPoint = "linkat", SetLastError = true)]
    private static extern int LinkAtLinux(
        int oldDirectoryFileDescriptor,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
        int newDirectoryFileDescriptor,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath,
        int flags);

    [DllImport("libc", EntryPoint = "fstat", SetLastError = true)]
    private static extern int FStatLinux(
        int fileDescriptor,
        out LinuxStat status);

    [DllImport("libc", EntryPoint = "fsync", SetLastError = true)]
    private static extern int FsyncLinux(int fileDescriptor);

    [DllImport("libc", EntryPoint = "flock", SetLastError = true)]
    private static extern int FlockLinux(int fileDescriptor, int operation);
}

public sealed class DpoTrainerPublicationObserver
{
    internal Action? AfterProcessLocalGateAcquired { get; init; }
    internal Action? AfterReservationAcquired { get; init; }
    internal Action? AfterPolicyFinalMove { get; init; }
    internal Action? AfterMetricsFinalMove { get; init; }
    internal Action? AfterPolicyFinalMoveBeforeProofForTesting { get; init; }
    internal Action? AfterMetricsFinalMoveBeforeProofForTesting { get; init; }
    internal Action<string, string>? MoveArtifactForTesting { get; init; }
    internal Action<DpoTrainerArtifactOwnershipProof>?
        AfterFallbackProofValidationBeforeDeleteForTesting { get; init; }
    internal Action<FileStream>? BeforePolicySerialization { get; init; }
    internal Action<FileStream>? AfterPolicySerializationBeforeProof { get; init; }
    internal Action? ReservationCreateFailureForTesting { get; init; }
    internal Action? ReservationOpenFailureForTesting { get; init; }
    internal Action? ReservationLockFailureForTesting { get; init; }
    internal Action? BeforeReservationUnlockForTesting { get; init; }
    internal Action? BeforeReservationStreamDisposeForTesting { get; init; }
    public Action<DpoTrainerArtifactOwnershipProof>? ArtifactOwnershipProven { get; init; }
    public Func<DpoTrainerArtifactOwnershipProof, bool>? TryAcceptArtifactOwnership { get; init; }
    public Action<DpoTrainingPublicationBundle>? BeforePolicyFinalMove { get; init; }
    public Action? PublicationFailed { get; init; }
}

public sealed record DpoVectorBatch(DpoBatch Batch, float[] TeachingVector, float Weight = 1f);
