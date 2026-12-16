// The narrow native shim of experiment one hundred and five.
//
// The purpose: to gather in one file exactly those places where the experiment touches
// the internal members of the product, and to name the boundary "native against our own".
//
// NATIVE (the product code is called, the bytes of the product do not change):
//   ContinuousLearning.SimulationEnRuContinuation.ImportFullCheckpoint
//       - the life cycle in force of loading a checkpoint;
//   DPO.DpoProjectLoraRecipient.Capture / RequireValid
//       - the protection of the training recipient; its refusal is exactly the alias control;
//   DPO.DpoExecutionProfile.Capture, DPO.DpoContinuationProof.IssueVerified,
//   DPO.DpoTrainer.CreateForProjectLora
//       - the native creation of the trainer with the protection active.
//
// OUR OWN (the only element of the weight change path that belongs to the experiment):
//   P10501MutationIssuer, the issue of the permit to change the weights.
//   Why our own and not the product's: the product issuer
//   ContinuousLearning.ServerOwnedLegalTrainingTeacherAdmissionAuthority
//   requires the admission of a paid "lawful teacher" with seals of the content,
//   the replay and the manifest. This experiment has no teacher: the training rows are taken
//   from the donor's bytes and are marked as a deterministic generator. Substituting
//   a teacher admission would mean replacing the input data of the experiment. Therefore
//   the permit is issued by the narrow issuer of the experiment, exactly as
//   the product's own checks do it (Tests/CapabilityResultTranslatorAndDeeperModelTests.cs:946).
//   The protection of the recipient is NOT weakened and NOT bypassed by this: it is created and
//   called by the product at each step.

namespace P10501Host;

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using ContinuousLearning;
using DPO;
using TransformerModel;

/// <summary>
/// The permit to change the weights issued by the experiment's harness. It counts the issues,
/// so that the actual number of permits gets into the raw readings.
/// </summary>
internal sealed class P10501MutationIssuer : IDpoMutationAdmissionIssuer
{
    private int _granted;

    internal int GrantedPermits => Volatile.Read(ref _granted);

    IDisposable IDpoMutationAdmissionIssuer.AcquireDpoTrainerMutationPermit()
    {
        Interlocked.Increment(ref _granted);
        return new Permit();
    }

    private sealed class Permit : IDisposable
    {
        public void Dispose()
        {
            // The permit of this experiment holds no external resources: there is nothing to release.
        }
    }
}

/// <summary>One panel row: what the model output and whether it matched the reference.</summary>
internal sealed record P10501PanelRow(
    string Stage,
    string Arm,
    string Id,
    string Prompt,
    string Gold,
    bool RetentionRow,
    string Produced,
    bool Correct,
    float LogPPlus,
    float LogPMinus,
    string StopReason);

/// <summary>The fingerprint of one named parameter: the identity of the array separately from the value.</summary>
internal sealed record P10501ParameterFingerprint(
    string Key,
    int Length,
    string Shape,
    bool RequiresGrad,
    int ArrayIdentity,
    string ValueSha256);

/// <summary>Reading the state of the models without a single call of the model and the optimizer.</summary>
internal static class P10501Readout
{
    /// <summary>A snapshot of all the named parameters of the model: the identity of the array and the fingerprint of the value separately.</summary>
    internal static List<P10501ParameterFingerprint> Fingerprint(LlmModel model)
    {
        var rows = new List<P10501ParameterFingerprint>();
        foreach (var entry in model.GetCheckpointParameterEntries())
        {
            var value = entry.Parameter.Value;
            rows.Add(new P10501ParameterFingerprint(
                entry.Key,
                value.Data.Length,
                string.Join("x", value.Shape.Dimensions),
                value.RequiresGrad,
                RuntimeHelpers.GetHashCode(value.Data),
                ValueSha256(value.Data)));
        }
        return rows;
    }

    /// <summary>The fingerprint of an array's value: bit by bit, without a dependence on the printing of numbers.</summary>
    internal static string ValueSha256(float[] data)
        => Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes<float>(data))).ToLowerInvariant();

    /// <summary>The summary fingerprint of the whole set of parameters in the order of the checkpoint.</summary>
    internal static string Digest(IReadOnlyList<P10501ParameterFingerprint> rows)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var row in rows)
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(row.Key + "|" + row.Shape + "|" + row.ValueSha256 + "\n"));
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>
    /// How many named parameters of the two models ACTUALLY share one and the same
    /// mutable array. The immobility of the outer wrapper does not prove independence,
    /// so the arrays themselves are compared and not the model objects.
    /// </summary>
    internal static List<string> SharedMutableArrays(LlmModel left, LlmModel right)
    {
        var shared = new List<string>();
        var rightByKey = right.GetCheckpointParameterEntries().ToDictionary(x => x.Key, StringComparer.Ordinal);
        foreach (var entry in left.GetCheckpointParameterEntries())
        {
            if (rightByKey.TryGetValue(entry.Key, out var other) &&
                ReferenceEquals(entry.Parameter.Value.Data, other.Parameter.Value.Data))
            {
                shared.Add(entry.Key);
            }
        }
        return shared;
    }

    /// <summary>Which named parameters changed their value between the two snapshots.</summary>
    internal static List<string> ChangedKeys(
        IReadOnlyList<P10501ParameterFingerprint> before,
        IReadOnlyList<P10501ParameterFingerprint> after)
    {
        var afterByKey = after.ToDictionary(x => x.Key, StringComparer.Ordinal);
        var changed = new List<string>();
        foreach (var row in before)
        {
            if (!afterByKey.TryGetValue(row.Key, out var now) || now.ValueSha256 != row.ValueSha256)
            {
                changed.Add(row.Key);
            }
        }
        return changed;
    }
}

/// <summary>The calls of product code, named by their place in the product.</summary>
internal static class P10501Native
{
    /// <summary>
    /// The native import of a checkpoint in force:
    /// 14.ContinuousLearning/Training/SimulationEnRuContinuation.cs::ImportFullCheckpoint.
    /// Inside it the product itself checks the reparse point of the path, the fingerprint
    /// of the file before and after, then LlmModel.ValidateFullCheckpointArtifact and
    /// LlmModel.LoadCheckpoint.
    /// </summary>
    internal static void ImportFullCheckpoint(
        SimulationDpoModelContext context,
        LlmModel model,
        string path,
        string sha256,
        CancellationToken token)
        => SimulationEnRuContinuation.ImportFullCheckpoint(context, model, path, sha256, token);
}

/// <summary>
/// The preparation of the trainable model for the admission: only the adapter buffers are trained,
/// the frozen base does not require a gradient. The rightness of the preparation is checked by
/// the product itself, DpoProjectLoraRecipient.RequirePreparedPolicy.
/// </summary>
internal static class P10501Policy
{
    internal static void Prepare(LlmModel policy, IReadOnlyList<LoRA.LoraLinear> adapters, LoRA.LoraConfig config)
    {
        foreach (var parameter in policy.BaseParameters) parameter.Value.RequiresGrad = false;
        foreach (var parameter in adapters.SelectMany(x => x.AdapterParameters)) parameter.Parameter.Value.RequiresGrad = true;
        DpoProjectLoraRecipient.RequirePreparedPolicy(policy, config);
    }
}

/// <summary>The outcome of one attempt to admit the training recipient by the product protection.</summary>
internal sealed record P10501AdmissionOutcome(
    bool Accepted,
    string? ErrorCode,
    string? ErrorMessage,
    string? ReferenceIdentity);

/// <summary>An admission attempt: the protection of the product either accepts the recipient or refuses.</summary>
internal static class P10501Admission
{
    /// <summary>
    /// One admission attempt through the product protection
    /// 11.DPO/DpoTrainer.cs::DpoProjectLoraRecipient.Capture. The protection checks
    /// the recipient in its own constructor, that is, the refusal comes BEFORE the creation
    /// of the trainer and the optimizer and before any change of the parameters.
    /// </summary>
    internal static P10501AdmissionOutcome TryCapture(
        LlmModel policy,
        LlmModel reference,
        IReadOnlyList<LoRA.LoraLinear> adapters,
        LoRA.LoraConfig config,
        out DpoProjectLoraRecipient? recipient)
    {
        try
        {
            recipient = DpoProjectLoraRecipient.Capture(policy, reference, adapters, config);
            return new P10501AdmissionOutcome(true, null, null, recipient.ReferenceIdentity);
        }
        catch (DpoMutationAdmissionException refusal)
        {
            recipient = null;
            return new P10501AdmissionOutcome(false, refusal.ErrorCode, refusal.Message, null);
        }
    }
}
