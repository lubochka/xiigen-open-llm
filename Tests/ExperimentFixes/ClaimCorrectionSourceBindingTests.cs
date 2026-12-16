// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using AgentInfrastructure;

// What is checked here, in human terms.
//
// The audit sometimes corrects the INTERPRETATION of an old saved result: the raw number stays
// the same, while the conclusion from it turns out weaker than it sounded. Such a correction must not be applied
// "just anywhere": applied to another attempt, it becomes a lie about an experiment that nobody
// checked.
//
// What there was before this edit, by the code. The corrections themselves exist as a saved audit package and already
// carry the identification of their source: the repository, the commit, the path, the fingerprint of the exact bytes and a pointer
// into the document. But a READER did not exist at all: in the whole tree the words "claim
// correction" occur only in data files, they are not in a single code file, and the package itself
// says this about itself directly: each of the six corrections carries the flag "the runtime reader is not
// implemented", and the reading rule is written in words: "compare the fingerprint and the path of the source and the pointer
// into the document; leave the raw value visible; the implementation of the reader remains planned".
//
// What it has become. There is a reader, and its link with the source is inseparable by construction: the identification
// of the source lies INSIDE the correction, a correction cannot be created without a complete identification, and the reader
// has no argument that would accept an interpretation separately from the source. The reader computes the fingerprint
// of the source anew from the actual bytes and calls a commit mismatch a version conflict.
//
// On a red run on the former logic. There is no former logic: there was no reader, so
// there is nothing to run on it, and I do not call this a red run. The honest boundary is this: before this
// edit a correction could not be applied AT ALL, and now it cannot be applied to a source that is NOT
// ITS OWN. The positive control below proves that the lawful path passes at the same time.
//
// What this does NOT cure, directly. This is not a connection to the report builder: there is no such builder in the
// tree, and the queue row itself calls it future work. Therefore a correction does not yet reach
// the human conclusion by itself: it can only be read correctly by whoever asks it.
// This code does not change historical raw data and does not start training.
//
// There was no run: direct build and test run commands are forbidden by the permission policy of the project,
// and I did not bypass the ban with an intermediary shell.
public sealed class ClaimCorrectionSourceBindingTests
{
    // The repository and the commit are taken in the same form as in the saved audit package.
    private const string Repository = "lubochka/llm_mvp_core";
    private const string SourceCommit = "e235f0971d6172f020822d42c61fe34a2819f9f8";
    private const string ForeignCommit = "0000000000000000000000000000000000000000";
    private const string SourcePath = "experiments-v2/RP01-MICRO/P10301/results/attempt-0001/metrics.json";
    private const string ForeignPath = "experiments-v2/RP01-MICRO/P10401/results/attempt-0001/metrics.json";

    // The pointer into the document is written with Russian names of the parts, exactly as in the audit package.
    private const string Pointer = "/контрольная_точка_и_продолжение/продолжение_обучения/вывод";

    // The raw value of the source and the authoritative interpretation of the audit: these are DIFFERENT things.
    private const string RawValueInSource = "обучение продолжено с контрольной точки";
    private const string AuthoritativeInterpretation = "продолжение обучения с контрольной точки НЕ ДОКАЗАНО этим прогоном";

    // ── Check 1: a correction of a foreign source is not applied ──────────────────

    [Fact]
    public void CorrectionFromAnotherPath_IsRefusedAndNothingIsRead()
    {
        // The correction is composed for one file, while another one is presented.
        var correction = HonestCorrection();
        var reading = ClaimCorrectionReader.Read(correction, ActualSource(path: ForeignPath));

        // The refusal comes as an ordinary envelope with a named code.
        Assert.False(reading.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.PathMismatchErrorCode, reading.ErrorCode);
        // Nothing that was read is given out: there is nowhere to apply the correction.
        Assert.Null(reading.Value);
        // The reason names both paths, not only the code.
        Assert.Contains(SourcePath, reading.ErrorMessage);
        Assert.Contains(ForeignPath, reading.ErrorMessage);
    }

    [Fact]
    public void CorrectionFromAnotherCommit_IsRefusedAsAnExplicitVersionConflict()
    {
        // The same file but a different version of it. The audit rule requires precisely an explicit version
        // conflict, not a silent application of the correction to another attempt.
        var reading = ClaimCorrectionReader.Read(HonestCorrection(), ActualSource(commit: ForeignCommit));

        Assert.False(reading.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.CommitConflictErrorCode, reading.ErrorCode);
        Assert.Null(reading.Value);
        // The reason names the version conflict in words, not only by the code.
        Assert.Contains("конфликт версии", reading.ErrorMessage);
    }

    [Fact]
    public void CorrectionWhoseSourceContentChanged_IsRefusedByTheRecomputedDigest()
    {
        // The repository, the path and the commit match, but the contents of the document are different. The fingerprint is computed
        // anew from the actual bytes, so the substitution is visible.
        var changedContent = SourceDocument(RawValueInSource + " (изменено)");
        var reading = ClaimCorrectionReader.Read(HonestCorrection(), ActualSource(content: changedContent));

        Assert.False(reading.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.ContentMismatchErrorCode, reading.ErrorCode);
        Assert.Null(reading.Value);
    }

    // ── Check 2: a correction without source identification does not reach the reader ───

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CorrectionWithoutSourceDigest_IsNotEvenCreated(string emptyDigest)
    {
        // The identification of the source is incomplete: there is no fingerprint.
        var created = ClaimCorrection.Create(
            "C01",
            new ClaimCorrectionSource(Repository, SourceCommit, SourcePath, emptyDigest, Pointer),
            "обучение продолжено",
            "NOT_PROVEN",
            AuthoritativeInterpretation,
            "аудит пересчитал вывод");

        // The correction is not created at all, so there is nothing to pass to the reader.
        Assert.False(created.IsSuccess);
        Assert.Equal(ClaimCorrection.SourceIdentityRequiredErrorCode, created.ErrorCode);
        Assert.Null(created.Value);
    }

    [Fact]
    public void CorrectionWithoutPointer_IsNotEvenCreated()
    {
        // There is no pointer into the document: there is nothing to correct and nowhere to do it.
        var created = ClaimCorrection.Create(
            "C02",
            new ClaimCorrectionSource(Repository, SourceCommit, SourcePath, DigestOfHonestSource(), ""),
            "обучение продолжено",
            "NOT_PROVEN",
            AuthoritativeInterpretation,
            "аудит пересчитал вывод");

        Assert.False(created.IsSuccess);
        Assert.Equal(ClaimCorrection.SourceIdentityRequiredErrorCode, created.ErrorCode);
        Assert.Null(created.Value);
    }

    [Fact]
    public void PackageRowWithoutSourceIdentity_NeverBecomesACorrection()
    {
        // A row of the audit package without source identification: the loader goes through the same
        // single check, so the hole does not come back from the other side.
        var package = """
        {
          "schema": "post107-claim-corrections-v1",
          "corrections": [
            {
              "id": "C09",
              "repository": "lubochka/llm_mvp_core",
              "source_path": "experiments-v2/RP01-MICRO/P10301/results/attempt-0001/metrics.json",
              "json_pointer": "/вывод",
              "interpretation_status": "NOT_PROVEN",
              "authoritative_interpretation": "не доказано"
            }
          ]
        }
        """;

        var loaded = ClaimCorrectionLoader.Load(package);

        // The package is rejected as a whole: this row did not become a correction without a source.
        Assert.False(loaded.IsSuccess);
        Assert.Equal(ClaimCorrection.SourceIdentityRequiredErrorCode, loaded.ErrorCode);
        Assert.Null(loaded.Value);
    }

    // ── Check 3: the lawful path passes, the raw value stays visible ───

    [Fact]
    public void HonestCorrectionOnItsOwnSource_IsReadWithRawValueAndInterpretationSideBySide()
    {
        // The positive control: the same correction on its own source.
        var reading = ClaimCorrectionReader.Read(HonestCorrection(), ActualSource());

        Assert.True(reading.IsSuccess, reading.ErrorMessage);
        var value = reading.Value!;
        // The raw value is read from the document itself by the pointer of the correction.
        Assert.Equal(RawValueInSource, value.RawValue);
        // The authoritative interpretation lies NEXT TO it and differs from the raw value.
        Assert.Equal(AuthoritativeInterpretation, value.AuthoritativeInterpretation);
        Assert.NotEqual(value.RawValue, value.AuthoritativeInterpretation);
        // The state of the interpretation is named in words.
        Assert.Equal("NOT_PROVEN", value.InterpretationStatus);
        // What was read carries the identification of its source: it is visible what it refers to.
        Assert.Equal(SourcePath, value.Source.SourcePath);
        Assert.Equal(SourceCommit, value.Source.SourceCommit);
    }

    [Fact]
    public void PointerMissingInTheSource_IsRefusedWithTheExactPointerNamed()
    {
        // The source is its own, but the needed place is not in the document: there is nothing to correct.
        var documentWithoutPointer = """{"итог": {"вывод": "другое место"}}""";
        var created = ClaimCorrection.Create(
            "C03",
            new ClaimCorrectionSource(Repository, SourceCommit, SourcePath, Sha256(documentWithoutPointer), Pointer),
            "обучение продолжено",
            "NOT_PROVEN",
            AuthoritativeInterpretation,
            "аудит пересчитал вывод");
        Assert.True(created.IsSuccess, created.ErrorMessage);

        var reading = ClaimCorrectionReader.Read(created.Value!, ActualSource(content: documentWithoutPointer));

        Assert.False(reading.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.PointerNotFoundErrorCode, reading.ErrorCode);
        // The reason names the pointer itself, so that a human sees what was not found.
        Assert.Contains(Pointer, reading.ErrorMessage);
    }

    [Fact]
    public void WellFormedPackage_LoadsCorrectionsThatCarryTheirSource()
    {
        // A package in the same form as the saved audit: six identification fields for each row.
        var digest = DigestOfHonestSource();
        var package = $$"""
        {
          "schema": "post107-claim-corrections-v1",
          "scope": "Interpretation overlays; never changes historical raw or starts training",
          "source_commit": "{{SourceCommit}}",
          "corrections": [
            {
              "id": "C01",
              "repository": "{{Repository}}",
              "source_commit": "{{SourceCommit}}",
              "source_path": "{{SourcePath}}",
              "source_sha256": "{{digest}}",
              "json_pointer": "{{Pointer}}",
              "original_claim": "обучение продолжено",
              "interpretation_status": "NOT_PROVEN",
              "authoritative_interpretation": "{{AuthoritativeInterpretation}}",
              "reason": "аудит пересчитал вывод"
            }
          ]
        }
        """;

        var loaded = ClaimCorrectionLoader.Load(package);

        Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
        var correction = Assert.Single(loaded.Value!);
        // The loaded correction carries its source identification in full.
        Assert.Equal(Repository, correction.Source.Repository);
        Assert.Equal(SourceCommit, correction.Source.SourceCommit);
        Assert.Equal(SourcePath, correction.Source.SourcePath);
        Assert.Equal(digest, correction.Source.SourceSha256);
        Assert.Equal(Pointer, correction.Source.JsonPointer);

        // And it is read on its own source, that is, the loader and the reader agree.
        var reading = ClaimCorrectionReader.Read(correction, ActualSource());
        Assert.True(reading.IsSuccess, reading.ErrorMessage);
        Assert.Equal(RawValueInSource, reading.Value!.RawValue);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // The source document in the same form as the saved measurements of the experiment: Russian names of the parts.
    private static string SourceDocument(string conclusion)
        => $$"""
        {
          "контрольная_точка_и_продолжение": {
            "продолжение_обучения": {
              "вывод": "{{conclusion}}"
            }
          }
        }
        """;

    // The fingerprint of the honest source document, computed by the check independently.
    private static string DigestOfHonestSource()
        => Sha256(SourceDocument(RawValueInSource));

    // An honest correction: its source identification corresponds to the honest document.
    private static ClaimCorrection HonestCorrection()
    {
        var created = ClaimCorrection.Create(
            "C01",
            new ClaimCorrectionSource(Repository, SourceCommit, SourcePath, DigestOfHonestSource(), Pointer),
            "обучение продолжено",
            "NOT_PROVEN",
            AuthoritativeInterpretation,
            "аудит пересчитал вывод");
        Assert.True(created.IsSuccess, created.ErrorMessage);
        return created.Value!;
    }

    // The actual source: honest by default, but any part of it can be substituted.
    private static ActualClaimSource ActualSource(
        string? repository = null,
        string? commit = null,
        string? path = null,
        string? content = null)
        => new(
            repository ?? Repository,
            commit ?? SourceCommit,
            path ?? SourcePath,
            content ?? SourceDocument(RawValueInSource));

    // Sha256 computes the fingerprint of the exact bytes of the text in the same way as the reader does.
    private static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
