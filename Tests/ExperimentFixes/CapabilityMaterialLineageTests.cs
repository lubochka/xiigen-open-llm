// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure.Logical;

// What is checked here, in human terms.
//
// To say honestly "the model can generalise", exam rows must not occur in
// training, either with the same bytes or under a new name. The material provenance guard checks
// this over the ACTUAL rows before any training.
//
// Two defects of the experimental checker that are pinned here as refusals. The experimental checker
// from experiment one hundred and twelve (`experiments-v2/RP01-MICRO/P11201/src/MaterialLedgerVerifier.cs`)
// looked for a match by the PRESENTED fingerprint fields (lines 61 and 64), never recomputing
// them from the contents, and on ambiguity took the first entry (lines 37 and 42). On such inputs
// it issued an acceptance. Here both inputs must give a named refusal.
//
// On the "red run on the former logic". These files have no former logic: the guard
// is written anew, and there is nothing to run on it. The former mechanism was the experimental checker, and on
// the inputs of the checks "forged fingerprint" and "ambiguous family" it gave an ACCEPTANCE: precisely this
// divergence is pinned here. I cannot claim a red run on a non-existent predecessor,
// and I do not claim it.
//
// What these checks do NOT prove. They do not prove a growth of quality: on the external exam of the experiment
// both arms gave two right answers out of four, exactly like a constant answer, and one class of rows
// sagged from two out of two to zero out of two. They do not prove independence AFTER the text is turned
// into numbers for the model: source-disjoint does not mean disjoint after
// encoding, and in the receipt this field honestly stands as "not measured". They check the guard itself,
// not its connection to the trainer: the connection is covered by a code review and a build, but not by a run.
public sealed class CapabilityMaterialLineageTests
{
    // ── The frozen trusted source ──────────────────────────────────────

    // The rows of the source: three training ones, one for the intermediate check and one exam one.
    private static IReadOnlyList<CapabilitySourceRow> HonestSourceRows() =>
    [
        new("s1", "g1", CapabilityMaterialRole.Train, "Review the code before merging", "ok"),
        new("s2", "g2", CapabilityMaterialRole.Train, "Build the project before testing", "ok"),
        new("s3", "g3", CapabilityMaterialRole.Train, "Run the tests before pushing", "ok"),
        new("s4", "g4", CapabilityMaterialRole.Dev, "Check the result before returning", "ok"),
        new("s5", "g5", CapabilityMaterialRole.Test, "Before implementing code, review it", "ok")
    ];

    // An evaluation contract with the chosen text normalization and the policy of independent families.
    private static CapabilityEvaluationMaterial Material(
        IReadOnlyList<CapabilitySourceRow>? sourceRows = null) =>
        new(
            ProfileId: "p112-family-disjoint",
            SourceManifestSha256: "0000000000000000000000000000000000000000000000000000000000000000",
            SourceRows: sourceRows ?? HonestSourceRows(),
            NormalizationPolicy: CapabilityMaterialNormalizationPolicy.LowerCaseAndPunctuationStripped,
            IntersectionPolicy: CapabilityMaterialIntersectionPolicy.IndependentFamilies);

    // ── The honest base: whole families on different sides of the boundary ─────────────────

    [Fact]
    public void WholeFamiliesWithActualOwnedRows_AreAdmittedWithRecomputedCounts()
    {
        var material = Material();
        // The actual rows repeat the source, and their fingerprints are computed honestly.
        var actual = material.SourceRows.Select(row => ActualOf(row, row.Content)).ToArray();

        var admission = CapabilityMaterialLineageGuard.ValidateBeforeLearning(material, actual);

        Assert.True(admission.IsSuccess, admission.ErrorMessage);
        // The counters in the receipt are recomputed by the guard, not taken from the claim.
        Assert.Equal(5, admission.Value!.CheckedRowCount);
        Assert.Equal(3, admission.Value.TrainRowCount);
        Assert.Equal(1, admission.Value.DevRowCount);
        Assert.Equal(1, admission.Value.TestRowCount);
        // The families of the training material and of the held-out material do not overlap.
        Assert.Equal(["g1", "g2", "g3"], admission.Value.TrainFamilies);
        Assert.Equal(["g4", "g5"], admission.Value.HeldOutFamilies);
        // Independence after the text is encoded for the model was not measured here, and that is what is written.
        Assert.Equal(CapabilityMaterialAdmissionReceipt.NotMeasured, admission.Value.ModelVisibleCollisionCheck);
    }

    // ── Requirement 1: the presented fingerprint is compared with the recomputed one ───────

    [Fact]
    public void ChangedActualTextWithTheOldPresentedHash_IsRejectedBeforeLearning()
    {
        var material = Material();
        var honest = HonestSourceRows();

        // The actual text of the training row is changed, while the presented fingerprints stayed old:
        // exactly the input on which the experimental checker searched by the claim and accepted it.
        var tampered = new CapabilityActualMaterialRow(
            ExampleId: "e1",
            ClaimedSourceRowId: "s1",
            Role: CapabilityMaterialRole.Train,
            Content: "Review the code before merging AND SILENTLY ADDED TEXT",
            PresentedContentSha256: Sha256(honest[0].Content),
            PresentedNormalizedSha256: Sha256(NormalizeLikeGuard(honest[0].Content)));

        var actual = new[] { tampered }
            .Concat(honest.Skip(1).Select(row => ActualOf(row, row.Content)))
            .ToArray();

        var admission = CapabilityMaterialLineageGuard.ValidateBeforeLearning(material, actual);

        Assert.False(admission.IsSuccess);
        // The refusal code names exactly this reason, not a general "the material is bad".
        Assert.Equal(
            CapabilityMaterialLineageGuard.PresentedDigestMismatchErrorCode,
            admission.ErrorCode);
        // The reason is written in human words and names the culprit row.
        Assert.Contains("e1", admission.ErrorMessage);
    }

    // ── Requirement 2: an ambiguous family is a refusal, not a silent choice ──────

    [Fact]
    public void AmbiguousNormalizedFamilies_GiveTypedRefusalWithoutPickingTheFirstOne()
    {
        // Two source rows of DIFFERENT families that match after normalization of the text.
        var ambiguousSource = new CapabilitySourceRow[]
        {
            new("s1", "gA", CapabilityMaterialRole.Train, "Review the code", "ok"),
            new("s2", "gB", CapabilityMaterialRole.Train, "review the code.", "ok"),
            new("s3", "gC", CapabilityMaterialRole.Test, "Build the project", "ok")
        };
        var material = Material(ambiguousSource);

        // A third spelling of the same text: there are no such exact bytes in the source, and after
        // normalization it matches two families at once.
        var actual = new[]
        {
            ActualOf(ambiguousSource[0], "Review the code!", claimedSourceRowId: "s1"),
            ActualOf(ambiguousSource[2], ambiguousSource[2].Content)
        };

        var admission = CapabilityMaterialLineageGuard.ValidateBeforeLearning(material, actual);

        Assert.False(admission.IsSuccess);
        // The refusal is typed: this is precisely an ambiguity of provenance.
        Assert.Equal(
            CapabilityMaterialLineageGuard.AmbiguousContentLineageErrorCode,
            admission.ErrorCode);
        // The reason names BOTH families: no silent choice of the first took place.
        Assert.Contains("gA", admission.ErrorMessage);
        Assert.Contains("gB", admission.ErrorMessage);
    }

    // ── Requirement 3: a forbidden overlap is rejected before training ─────────

    [Fact]
    public void ExamContentAppearingInTrainUnderANewName_IsRejectedBeforeLearning()
    {
        // A source in which the exam row is also present as a training one: this is the very
        // forbidden overlap of contents under an explicitly given policy.
        var overlappingSource = new CapabilitySourceRow[]
        {
            new("s1", "g1", CapabilityMaterialRole.Train, "Review the code before merging", "ok"),
            new("s5train", "g5", CapabilityMaterialRole.Train, "Before implementing code, review it", "ok"),
            new("s5test", "g5", CapabilityMaterialRole.Test, "Before implementing code, review it", "ok")
        };
        var material = Material(overlappingSource);

        // The actual rows are honest: the fingerprints are right, the link with the source rows is right.
        var actual = new[]
        {
            ActualOf(overlappingSource[0], overlappingSource[0].Content),
            ActualOf(overlappingSource[1], overlappingSource[1].Content),
            ActualOf(overlappingSource[2], overlappingSource[2].Content)
        };

        var admission = CapabilityMaterialLineageGuard.ValidateBeforeLearning(material, actual);

        Assert.False(admission.IsSuccess);
        // The refusal is precisely about the overlap of contents, not about the fingerprint: the form of the material is right.
        Assert.Equal(
            CapabilityMaterialLineageGuard.ForbiddenContentOverlapErrorCode,
            admission.ErrorCode);
    }

    [Fact]
    public void SameFamilyOnBothSidesOfTheBorder_IsRejectedEvenWhenTheRowsDiffer()
    {
        // The rows are different but the origin is one: there is no independent evaluation on such a split.
        // This is the "by rows" arm from the experiment: there the overlap of families lawfully equalled two, while for
        // a product evaluation of independence it becomes a ban.
        var sharedFamilySource = new CapabilitySourceRow[]
        {
            new("s1", "g1", CapabilityMaterialRole.Train, "Review the code before merging", "ok"),
            new("s2", "g3", CapabilityMaterialRole.Train, "Run the tests before pushing", "ok"),
            new("s3", "g3", CapabilityMaterialRole.Test, "Run every test before pushing again", "ok")
        };
        var material = Material(sharedFamilySource);

        var actual = sharedFamilySource.Select(row => ActualOf(row, row.Content)).ToArray();

        var admission = CapabilityMaterialLineageGuard.ValidateBeforeLearning(material, actual);

        Assert.False(admission.IsSuccess);
        // The refusal names the overlap of families and the family itself.
        Assert.Equal(
            CapabilityMaterialLineageGuard.ForbiddenFamilyOverlapErrorCode,
            admission.ErrorCode);
        Assert.Contains("g3", admission.ErrorMessage);
    }

    // ── Only training goes to the trainable unit ──────────────────────────────

    [Fact]
    public void OnlyTrainRows_AreHandedToTheLearner()
    {
        var material = Material();
        var actual = material.SourceRows.Select(row => ActualOf(row, row.Content)).ToArray();

        var trainingRows = CapabilityMaterialLineageGuard.SelectTrainingRows(material, actual);

        Assert.True(trainingRows.IsSuccess, trainingRows.ErrorMessage);
        // Three training rows and not a single held-out one.
        Assert.Equal(3, trainingRows.Value!.Count);
        Assert.Equal(["s1", "s2", "s3"], trainingRows.Value.Select(row => row.ClaimedSourceRowId));
        // The exam row does not get to the trainable unit under any name.
        Assert.DoesNotContain(trainingRows.Value, row => row.ClaimedSourceRowId == "s5");
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // ActualOf assembles an actual row with HONESTLY computed fingerprints of the given text.
    private static CapabilityActualMaterialRow ActualOf(
        CapabilitySourceRow sourceRow,
        string content,
        string? claimedSourceRowId = null)
        => new(
            ExampleId: "example-" + (claimedSourceRowId ?? sourceRow.SourceRowId),
            ClaimedSourceRowId: claimedSourceRowId ?? sourceRow.SourceRowId,
            Role: sourceRow.Role,
            Content: content,
            PresentedContentSha256: Sha256(content),
            PresentedNormalizedSha256: Sha256(NormalizeLikeGuard(content)));

    // Sha256 computes the fingerprint of the exact bytes of the text in the same way as the guard does.
    private static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    // NormalizeLikeGuard repeats the chosen text normalization: lower case, punctuation marks
    // removed, spaces collapsed. It is deliberately repeated here so that the check prepares the input itself and does not
    // depend on the internals of the guard.
    private static string NormalizeLikeGuard(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (char.IsPunctuation(character) || char.IsSymbol(character)) continue;
            builder.Append(char.IsWhiteSpace(character) ? ' ' : char.ToLowerInvariant(character));
        }

        return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
