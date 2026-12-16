// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using TranslationDomain;

// What is checked here, in human terms.
//
// This is a repair of a build breakage published in a remote branch: the publication counter of the state
// version is declared as a LONG integer, while three places read it as an ordinary integer, and in C# a long
// is not implicitly converted into an ordinary one. The project did not build.
//
// Why this is not cosmetics. If the conversion had been added as a cast, it would silently truncate
// the number past the limit of an ordinary integer: two different publications would receive one number, and the conditional
// publication by the version number would stop distinguishing them. A silent truncation is worse here than a build
// refusal, so the readers are widened to the type of the value itself and not cast to an ordinary integer.
//
// These checks fix the repair so that narrowing the type back fails immediately: the type of
// the public version property and the types of the fields of the losing candidate's record are checked directly, and
// a value above the limit of an ordinary integer goes through the real product path of writing the text and
// is read back without a loss.
//
// It is fixed separately that the already written files are read as before: a former small value
// is written and read by the same single text rule and stays the same number, and in the text
// itself it stays an ordinary number without quotation marks, that is, the format of the record did not change.
//
// There was no run, and this is the main honest boundary of this repair: the build in this environment is refused by
// permissions, nothing is checked by the compiler, the proof is an analysis of the types at every place
// and these written checks. I do not call anything a green build.
public sealed class StateVersionWideningTests
{
    // ── Case 1: the types are fixed, narrowing back will fail ──────────────────────

    [Fact]
    public void StateVersionReaders_AreDeclaredAsLong_SoNarrowingBackWouldFailHere()
    {
        // The public version number property must give a long integer: it reads the publication
        // counter, which is declared long.
        var property = typeof(TranslationMachine).GetProperty(nameof(TranslationMachine.CurrentStateVersion));
        Assert.NotNull(property);
        Assert.Equal(typeof(long), property!.PropertyType);

        // The base field in the candidate's record is a long integer.
        var baseField = typeof(TranslationLostCandidateArtifact)
            .GetProperty(nameof(TranslationLostCandidateArtifact.BaseStateVersionNumber));
        Assert.NotNull(baseField);
        Assert.Equal(typeof(long), baseField!.PropertyType);

        // The field of the winning version is a long integer with a possible empty value.
        var winningField = typeof(TranslationLostCandidateArtifact)
            .GetProperty(nameof(TranslationLostCandidateArtifact.WinningStateVersionNumber));
        Assert.NotNull(winningField);
        Assert.Equal(typeof(long?), winningField!.PropertyType);

        // The verifiable pointer to the record carries the same types: otherwise the reference and the record would diverge.
        var refBase = typeof(TranslationLostCandidateArtifactRef)
            .GetProperty(nameof(TranslationLostCandidateArtifactRef.BaseStateVersionNumber));
        var refWinning = typeof(TranslationLostCandidateArtifactRef)
            .GetProperty(nameof(TranslationLostCandidateArtifactRef.WinningStateVersionNumber));
        Assert.Equal(typeof(long), refBase!.PropertyType);
        Assert.Equal(typeof(long?), refWinning!.PropertyType);
    }

    // ── Case 2: a number above the limit of an ordinary integer passes without a loss ───────

    [Fact]
    public void AVersionNumberAboveIntRange_SurvivesTheRealTextRoundTrip()
    {
        // A number knowingly greater than the limit of an ordinary integer: it is precisely what the former type would lose.
        var hugeBase = (long)int.MaxValue + 7;
        var hugeWinning = (long)int.MaxValue + 9;

        var artifact = ArtifactWith(hugeBase, hugeWinning);

        // The writing and the reading go by the ONLY product text rule and not by a home-made one.
        var json = JsonSerializer.Serialize(artifact, TranslationCheckpointJsonOptions.Standard);
        var restored = JsonSerializer.Deserialize<TranslationLostCandidateArtifact>(
            json, TranslationCheckpointJsonOptions.Standard);

        Assert.NotNull(restored);
        Assert.Equal(hugeBase, restored!.BaseStateVersionNumber);
        Assert.NotNull(restored.WinningStateVersionNumber);
        // The comparison goes with the value and not with the possible empty one: the types of both sides are long.
        Assert.Equal(hugeWinning, restored.WinningStateVersionNumber!.Value);

        // And a direct proof that there is no loss precisely because of the limit: with an ordinary integer these
        // numbers are not representable.
        Assert.True(hugeBase > int.MaxValue);
        Assert.True(hugeWinning > int.MaxValue);
    }

    // ── Case 3: already written values are read as before ─────────────────

    [Fact]
    public void AnAlreadyRecordedSmallVersion_ReadsExactlyAsBefore_AndStaysAPlainNumber()
    {
        // A small value, such as lies in the already written files.
        var artifact = ArtifactWith(2, 3);

        var json = JsonSerializer.Serialize(artifact, TranslationCheckpointJsonOptions.Standard);

        // The format did not change: the number stays an ordinary number without quotation marks. If widening the type
        // changed the text, the former files would stop being readable; here it is visible that it does not change it.
        Assert.Contains("\"base_state_version_number\": 2", json);
        Assert.Contains("\"winning_state_version_number\": 3", json);

        var restored = JsonSerializer.Deserialize<TranslationLostCandidateArtifact>(
            json, TranslationCheckpointJsonOptions.Standard);

        Assert.NotNull(restored);
        // The numbers are named long right in the check: a comparison of an ordinary integer with a long one would
        // not be inferred as one type, and this too is part of the proof of the widening.
        Assert.Equal(2L, restored!.BaseStateVersionNumber);
        Assert.NotNull(restored.WinningStateVersionNumber);
        Assert.Equal(3L, restored.WinningStateVersionNumber!.Value);

        // An empty winning version is a separate meaning, and it too is read as before.
        var cancelled = ArtifactWith(2, null);
        var cancelledJson = JsonSerializer.Serialize(cancelled, TranslationCheckpointJsonOptions.Standard);
        var cancelledBack = JsonSerializer.Deserialize<TranslationLostCandidateArtifact>(
            cancelledJson, TranslationCheckpointJsonOptions.Standard);
        Assert.Null(cancelledBack!.WinningStateVersionNumber);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    /// <summary>
    /// A candidate record with a real checkpoint of the state: it is taken from a real machine
    /// by its own export, so that the path of writing the text is a product one as a whole.
    /// </summary>
    private static TranslationLostCandidateArtifact ArtifactWith(long baseVersion, long? winningVersion)
    {
        var machine = new TranslationMachine();            // A real machine of the translation domain.
        var exported = machine.ExportCheckpoint();          // Its own export of the state.
        Assert.True(exported.IsSuccess, exported.ErrorMessage);

        return new TranslationLostCandidateArtifact(
            SchemaVersion: 1,                               // The version of the record format.
            MachineId: TranslationMachine.MachineId,        // The machine to which the candidate belongs.
            DomainTag: TranslationMachine.DomainTag,        // The subject domain of the machine.
            BaseStateVersionNumber: baseVersion,            // The verifiable number of the base.
            BaseSemanticVersion: "1.0.0",                   // The semantic number of the base.
            WinningStateVersionNumber: winningVersion,      // The verifiable number of the winner.
            CandidateBatchId: "version-widening",           // The training batch of the candidate.
            CandidateSemanticVersion: "1.0.1",              // The semantic number of the candidate.
            CandidateStateIdentity: "identity",             // The identity of the candidate's state.
            CandidateCheckpoint: exported.Value!,           // The actual state from the export.
            LineageExampleIdentities: [],                   // The provenance of the training rows.
            Cost: new TranslationLostCandidateCost(1, 2, 3, 4), // The expense already paid.
            RefusalErrorCode: "STATE_VERSION_CHANGED_DURING_TRAINING", // The code of the publication refusal.
            RefusalReason: "проверка расширения типа номера версии",    // The human-readable reason.
            BuiltAtUtc: DateTimeOffset.UnixEpoch);          // A constant time of assembling the record.
    }
}
