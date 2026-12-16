// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
namespace ContinuousLearning;

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;

/// <summary>An immutable ordered input, including constraints on deferred rows.</summary>
public sealed record SupervisedBatchRowIdentity(
    string RowId, string SourceId, string ContentSha256, double Weight, float LearningRateBudget);

/// <summary>A durable decision in original presentation order; tokens are never truncated.</summary>
public sealed record SupervisedBatchDecision(
    int SourceIndex, int EncodedLength, bool Admitted, string? TokenSha256, string? Reason);

/// <summary>Versioned transaction binding. A lookup carries the input only; creation also requires decisions.</summary>
public sealed class RepositoryOwnedSupervisedBatchIdentity
{
    public const string Version = "xiigen.supervised-ordered-batch.v1";
    public const string InvalidCode = "SFT_TX_BATCH_IDENTITY_CONFLICT";
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 12,
    };

    [JsonConstructor]
    public RepositoryOwnedSupervisedBatchIdentity(string schemaVersion, string domain,
        RepositoryOwnedSupervisedContinuationMode continuationMode, string parentManifestSha256,
        string parentWeightsSha256, string tokenizerSha256, string sealedDatasetManifestSha256,
        int contextLength, RepositoryOwnedSupervisedMaterialFraming materialFraming,
        SupervisedTargetMode targetMode, int startCursor, IReadOnlyList<SupervisedBatchRowIdentity> rows,
        IReadOnlyList<SupervisedBatchDecision>? decisions = null, string? admittedBatchSha256 = null)
    {
        SchemaVersion = schemaVersion; Domain = domain; ContinuationMode = continuationMode;
        ParentManifestSha256 = parentManifestSha256; ParentWeightsSha256 = parentWeightsSha256;
        TokenizerSha256 = tokenizerSha256; SealedDatasetManifestSha256 = sealedDatasetManifestSha256;
        ContextLength = contextLength; MaterialFraming = materialFraming; TargetMode = targetMode;
        StartCursor = startCursor; Rows = Array.AsReadOnly(rows.ToArray());
        Decisions = decisions is null ? null : Array.AsReadOnly(decisions.ToArray());
        AdmittedBatchSha256 = admittedBatchSha256;
    }

    public string SchemaVersion { get; }
    public string Domain { get; }
    public RepositoryOwnedSupervisedContinuationMode ContinuationMode { get; }
    public string ParentManifestSha256 { get; }
    public string ParentWeightsSha256 { get; }
    public string TokenizerSha256 { get; }
    public string SealedDatasetManifestSha256 { get; }
    public int ContextLength { get; }
    public RepositoryOwnedSupervisedMaterialFraming MaterialFraming { get; }
    public SupervisedTargetMode TargetMode { get; }
    public int StartCursor { get; }
    public IReadOnlyList<SupervisedBatchRowIdentity> Rows { get; }
    public IReadOnlyList<SupervisedBatchDecision>? Decisions { get; }
    public string? AdmittedBatchSha256 { get; }

    public bool IsValid(bool requireDecisions)
    {
        if (SchemaVersion != Version || string.IsNullOrWhiteSpace(Domain) || ContextLength < 1
            || StartCursor < 0 || Rows.Count is < 1 or > 4096 || StartCursor > int.MaxValue - Rows.Count
            || !Enum.IsDefined(ContinuationMode) || !Enum.IsDefined(MaterialFraming) || !Enum.IsDefined(TargetMode)
            || new[] { ParentManifestSha256, ParentWeightsSha256, TokenizerSha256, SealedDatasetManifestSha256 }
                .Any(hash => !TrainingSourceProvenance.IsCanonicalSha256(hash))
            || Rows.Any(row => row is null || string.IsNullOrWhiteSpace(row.RowId)
                || string.IsNullOrWhiteSpace(row.SourceId) || !TrainingSourceProvenance.IsCanonicalSha256(row.ContentSha256)
                || !double.IsFinite(row.Weight) || row.Weight <= 0 || row.Weight > float.MaxValue
                || !float.IsFinite(row.LearningRateBudget) || row.LearningRateBudget <= 0)
            || Rows.Select(row => row.RowId).Distinct(StringComparer.Ordinal).Count() != Rows.Count
            || Rows.Select(row => row.SourceId).Distinct(StringComparer.Ordinal).Count() != Rows.Count
            || !TrainingSourceProvenance.BuildManifest(Rows.Select(row => row.SourceId)).IsSuccess)
            return false;
        if (Decisions is null) return !requireDecisions && AdmittedBatchSha256 is null;
        if (Decisions.Count != Rows.Count || Decisions.Any(row => row is null) || !Decisions.Any(row => row.Admitted)
            || !TrainingSourceProvenance.IsCanonicalSha256(AdmittedBatchSha256)) return false;
        for (var index = 0; index < Decisions.Count; index++)
        {
            var row = Decisions[index];
            if (row is null || row.SourceIndex != index || row.EncodedLength < 2
                || row.Admitted != (row.EncodedLength <= (long)ContextLength + 1)
                || (row.Admitted ? !TrainingSourceProvenance.IsCanonicalSha256(row.TokenSha256) || row.Reason is not null
                    : row.TokenSha256 is not null || string.IsNullOrWhiteSpace(row.Reason))) return false;
        }
        var digest = RepositoryOwnedSupervisedTrainingAdmission.ComputeAdmittedBatchSha256(
            Decisions.Where(row => row.Admitted).Select(row =>
                (Rows[row.SourceIndex].RowId, Rows[row.SourceIndex].ContentSha256, row.SourceIndex, row.EncodedLength)).ToArray(), TargetMode);
        return digest.IsSuccess && digest.Value == AdmittedBatchSha256;
    }

    public bool MatchesInput(RepositoryOwnedSupervisedBatchIdentity other)
        => JsonSerializer.Serialize(InputOnly(), JsonOptions) == JsonSerializer.Serialize(other.InputOnly(), JsonOptions);

    private RepositoryOwnedSupervisedBatchIdentity InputOnly()
        => new(SchemaVersion, Domain, ContinuationMode, ParentManifestSha256, ParentWeightsSha256,
            TokenizerSha256, SealedDatasetManifestSha256, ContextLength, MaterialFraming, TargetMode, StartCursor, Rows);

    public OperationResult<RepositoryOwnedSupervisedBatchIdentity> Bind(RepositoryOwnedSupervisedAdmissionPlan plan)
    {
        if (!MatchesPlanInput(plan)) return OperationResult<RepositoryOwnedSupervisedBatchIdentity>.Fail("Исходный пакет допуска изменён.", InvalidCode);
        var decisions = new SupervisedBatchDecision[Rows.Count];
        foreach (var row in plan.AdmittedLessons)
            decisions[row.SourceIndex] = new(row.SourceIndex, row.EncodedLength, true, TokenHash(row.TokenIds), null);
        foreach (var row in plan.DeferredLessons)
            decisions[row.SourceIndex] = new(row.SourceIndex, row.EncodedLength, false, null, row.Reason);
        var result = new RepositoryOwnedSupervisedBatchIdentity(SchemaVersion, Domain, ContinuationMode,
            ParentManifestSha256, ParentWeightsSha256, TokenizerSha256, SealedDatasetManifestSha256,
            ContextLength, MaterialFraming, TargetMode, StartCursor, Rows, decisions, plan.AdmittedBatchSha256);
        return !result.IsValid(requireDecisions: true)
            ? OperationResult<RepositoryOwnedSupervisedBatchIdentity>.Fail("Решения допуска непригодны.", InvalidCode)
            : OperationResult<RepositoryOwnedSupervisedBatchIdentity>.Ok(result);
    }

    public bool MatchesPlan(RepositoryOwnedSupervisedAdmissionPlan plan)
    {
        if (!IsValid(true) || !MatchesPlanInput(plan)) return false;
        var bound = Bind(plan);
        return bound.IsSuccess && JsonSerializer.Serialize(this, JsonOptions) == JsonSerializer.Serialize(bound.Value, JsonOptions);
    }

    private bool MatchesPlanInput(RepositoryOwnedSupervisedAdmissionPlan plan)
        => plan.Domain == Domain && plan.ContinuationMode == ContinuationMode
            && plan.ParentManifestSha256 == ParentManifestSha256 && plan.ParentWeightsSha256 == ParentWeightsSha256
            && plan.TokenizerSha256 == TokenizerSha256 && plan.SealedDatasetManifestSha256 == SealedDatasetManifestSha256
            && plan.ContextLength == ContextLength && plan.TargetMode == TargetMode && plan.Cursor == StartCursor
            && plan.PresentedRowIds.SequenceEqual(Rows.Select(row => row.RowId), StringComparer.Ordinal)
            && plan.AdmittedLessons.Select(row => row.SourceIndex).Concat(plan.DeferredLessons.Select(row => row.SourceIndex))
                .OrderBy(index => index).SequenceEqual(Enumerable.Range(0, Rows.Count))
            && plan.DeferredLessons.All(row => row.SourceIndex >= 0 && row.SourceIndex < Rows.Count
                && Rows[row.SourceIndex].RowId == row.RowId && Rows[row.SourceIndex].SourceId == row.SourceId)
            && plan.AdmittedLessons.All(row => row.SourceIndex >= 0 && row.SourceIndex < Rows.Count
                && Rows[row.SourceIndex].RowId == row.RowId && Rows[row.SourceIndex].SourceId == row.Lesson.SourceId
                && Rows[row.SourceIndex].ContentSha256 == row.ContentSha256
                && Rows[row.SourceIndex].Weight == row.Lesson.Weight);

    public OperationResult<RepositoryOwnedSupervisedAdmissionReport> ToReport()
    {
        if (!IsValid(true)) return OperationResult<RepositoryOwnedSupervisedAdmissionReport>.Fail("Решения допуска непригодны.", InvalidCode);
        return OperationResult<RepositoryOwnedSupervisedAdmissionReport>.Ok(new(Array.AsReadOnly(Rows.Select(row => row.RowId).ToArray()),
            Array.AsReadOnly(Decisions!.Where(row => row.Admitted).Select(row => Rows[row.SourceIndex].RowId).ToArray()),
            Array.AsReadOnly(Decisions.Where(row => !row.Admitted).Select(row => new RepositoryOwnedSupervisedDeferredLesson(
                Rows[row.SourceIndex].RowId, Rows[row.SourceIndex].SourceId, row.SourceIndex, row.EncodedLength, row.Reason!)).ToArray()),
            TrainingSourceProvenance.BuildManifest(Rows.Select(row => row.SourceId)).Value!, ParentManifestSha256,
            ParentWeightsSha256, TokenizerSha256, SealedDatasetManifestSha256, ContextLength, TargetMode, StartCursor, AdmittedBatchSha256));
    }

    private static string TokenHash(IReadOnlyList<int> tokens)
        => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(tokens))).ToLowerInvariant();
}
