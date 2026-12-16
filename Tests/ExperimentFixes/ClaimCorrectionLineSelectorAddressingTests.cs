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
// The audit corrects the INTERPRETATION of an old saved result: the raw number stays the same, while
// the conclusion from it turns out weaker than it sounded. Such a correction must arrive exactly at its own
// source and exactly at its own place inside it.
//
// What was wrong before this edit. The real saved package of corrections declares by its own
// rule TWO ways of naming a place inside the source: a pointer into the document OR a line
// selector. But the creation of a correction required a non-empty pointer, and the loader on the very first refusal
// returned an error for the whole package. Of the six saved corrections, two have their place named by line
// numbers, because their source is a markup report, which has no parts of a data document
// at all. Therefore not a single correction was loaded, including the four valid ones: zero out of six.
//
// What it has become. The identification of a source is considered complete when there are the repository, the commit, the path, the fingerprint
// of the bytes AND one of the two ways of addressing. The absence of both ways remained the only
// unfit case and refuses with the former named code. The reader chooses the way by the correction
// itself, so the former path by the pointer did not change in behaviour.
//
// What this does NOT prove, directly. This is not a connection to the construction of a general report: there is no such
// construction in the tree, and the connection was not part of this work. A correction can be read
// correctly by whoever asks it, but by itself it does not yet reach the human conclusion. This code does not change
// historical raw data, metrics and reports and does not start training.
public sealed class ClaimCorrectionLineSelectorAddressingTests
{
    // The repository, the commit and the paths are taken in the same form as in the saved audit package.
    private const string Repository = "lubochka/llm_mvp_core";
    private const string ForeignRepository = "lubochka/some-other-repo";
    private const string SourceCommit = "e235f0971d6172f020822d42c61fe34a2819f9f8";
    private const string ForeignCommit = "0000000000000000000000000000000000000000";

    // The source of the correction with a line selector is the markup report of the attempt, like C03 and C05 in the package.
    private const string ReportPath = "experiments-v2/RP01-MICRO/P10501/results/attempt-0001/report.md";
    private const string ForeignReportPath = "experiments-v2/RP01-MICRO/P10701/results/attempt-0001/report.md";

    // The source of the correction with a pointer is the saved measurements, like C01 in the package.
    private const string MetricsPath = "experiments-v2/RP01-MICRO/P10301/results/attempt-0001/metrics.json";

    // The pointer into the document is written with Russian names of the parts, exactly as in the audit package.
    private const string Pointer = "/контрольная_точка_и_продолжение/продолжение_обучения/вывод";

    // The raw value of the source and the authoritative interpretation of the audit are DIFFERENT things.
    private const string RawValueAtPointer = "обучение продолжено с контрольной точки";
    private const string PointerInterpretation = "продолжение обучения с контрольной точки НЕ ДОКАЗАНО этим прогоном";
    private const string LineInterpretation = "точность осталась 2 из 4; на отсутствие ухудшения вероятностей это не расширяется";

    // ── Case 1: the real saved package is loaded in full ─────────────

    [Fact]
    public void SavedAuditPackage_LoadsAllSixCorrectionsInsteadOfNone()
    {
        // Precisely the saved audit package from disk is taken, not its retelling in the check.
        var packageJson = File.ReadAllText(SavedPackagePath());

        var loaded = ClaimCorrectionLoader.Load(packageJson);

        // The former requirement of a non-empty pointer gave a refusal for the whole package here.
        Assert.Equal(string.Empty, loaded.ErrorCode);
        Assert.True(loaded.IsSuccess, loaded.ErrorMessage);
        // Six corrections instead of zero: exactly as many as the audit recorded.
        Assert.Equal(6, loaded.Value!.Count);
        // Four corrections are addressed by a pointer into the data document.
        Assert.Equal(4, loaded.Value!.Count(correction => !string.IsNullOrWhiteSpace(correction.Source.JsonPointer)));
        // Two are addressed by a line selector, which the package's own rule declares.
        Assert.Equal(2, loaded.Value!.Count(correction => correction.Source.SourceLines is { Count: > 0 }));
        // The line numbers arrived from the package unchanged: these are addresses inside the markup report.
        Assert.Equal(new[] { 44, 47, 66 }, ById(loaded.Value!, "C03").Source.SourceLines!);
        Assert.Equal(new[] { 52, 66, 96, 100 }, ById(loaded.Value!, "C05").Source.SourceLines!);
        // The identification of the source of the by-line correction stayed complete in all the other parts.
        Assert.Equal(Repository, ById(loaded.Value!, "C03").Source.Repository);
        Assert.Equal(SourceCommit, ById(loaded.Value!, "C03").Source.SourceCommit);
        Assert.Equal(
            "experiments-v2/RP01-MICRO/P10501/results/attempt-0001/report.md",
            ById(loaded.Value!, "C03").Source.SourcePath);
    }

    // ── Case 2: a correction with a pointer is read, the raw value is visible next to it ──

    [Fact]
    public void CorrectionAddressedByPointer_IsReadWithRawValueBesideInterpretation()
    {
        // The former path by the pointer: its behaviour was not changed by this edit.
        var document = MetricsDocument(RawValueAtPointer);
        var correction = PointerCorrection(Sha256(document));

        var reading = ClaimCorrectionReader.Read(correction, MetricsSource(document));

        Assert.True(reading.IsSuccess, reading.ErrorMessage);
        var value = reading.Value!;
        // The raw value is read from the document itself by the pointer of the correction.
        Assert.Equal(RawValueAtPointer, value.RawValue);
        // The authoritative interpretation lies NEXT TO it and differs from the raw value.
        Assert.Equal(PointerInterpretation, value.AuthoritativeInterpretation);
        Assert.NotEqual(value.RawValue, value.AuthoritativeInterpretation);
        // The state of the interpretation is named in words, not derived from the raw value.
        Assert.Equal("NOT_PROVEN", value.InterpretationStatus);
        // What was read carries the identification of its source: it is visible what it refers to.
        Assert.Equal(MetricsPath, value.Source.SourcePath);
        Assert.Equal(SourceCommit, value.Source.SourceCommit);
    }

    // ── Case 3: a correction with a line selector is read by its own numbers ───────

    [Fact]
    public void CorrectionAddressedByLineSelector_IsReadAtItsOwnLineNumbers()
    {
        // The source is a markup report: it has no parts of a data document, the address is by lines only.
        var document = ReportDocument();
        var created = ClaimCorrection.Create(
            "C03",
            new ClaimCorrectionSource(Repository, SourceCommit, ReportPath, Sha256(document), string.Empty, new[] { 2, 4 }),
            "Ухудшений не обнаружено.",
            "LIMIT_TO_UNCHANGED_PANEL_ACCURACY",
            LineInterpretation,
            "метрики имеют разные определения");

        // The expectation: a line selector is full-fledged addressing, there must be no identification refusal here.
        Assert.Equal(string.Empty, created.ErrorCode);
        Assert.True(created.IsSuccess, created.ErrorMessage);

        var reading = ClaimCorrectionReader.Read(created.Value!, ReportSource(document));

        Assert.True(reading.IsSuccess, reading.ErrorMessage);
        var value = reading.Value!;
        // The raw value is exactly the named lines 2 and 4 of this report, in the order of the selector.
        Assert.Equal("Точность осталась 2 из 4.\nУхудшений не обнаружено.", value.RawValue);
        // The authoritative interpretation still lies next to it and does not replace the raw value.
        Assert.Equal(LineInterpretation, value.AuthoritativeInterpretation);
        Assert.NotEqual(value.RawValue, value.AuthoritativeInterpretation);
        // What was read carries its selector, so it is visible which lines exactly are corrected.
        Assert.Equal(new[] { 2, 4 }, value.Source.SourceLines!);
    }

    // ── Case 4: neither a pointer nor lines, so a refusal of source identification ──────────

    [Fact]
    public void CorrectionWithNeitherPointerNorLineSelector_IsNotEvenCreated()
    {
        // The only unfit case: there is nothing to name the place inside the source with.
        var document = ReportDocument();

        var created = ClaimCorrection.Create(
            "C03",
            new ClaimCorrectionSource(Repository, SourceCommit, ReportPath, Sha256(document), string.Empty),
            "Ухудшений не обнаружено.",
            "LIMIT_TO_UNCHANGED_PANEL_ACCURACY",
            LineInterpretation,
            "метрики имеют разные определения");

        // The refusal comes with the former named code of source identification.
        Assert.False(created.IsSuccess);
        Assert.Equal(ClaimCorrection.SourceIdentityRequiredErrorCode, created.ErrorCode);
        Assert.Null(created.Value);
        // The reason names both ways of addressing, so that a human sees what was missing.
        Assert.Contains("указатель", created.ErrorMessage);
        Assert.Contains("селектор строк", created.ErrorMessage);
    }

    [Fact]
    public void PackageRowWithNeitherPointerNorLineSelector_NeverBecomesACorrection()
    {
        // The same single check on the loader's side: the hole does not come back from the other side.
        var document = ReportDocument();
        var package = $$"""
        {
          "schema": "post107-claim-corrections-v1",
          "corrections": [
            {
              "id": "C03",
              "repository": "{{Repository}}",
              "source_commit": "{{SourceCommit}}",
              "source_path": "{{ReportPath}}",
              "source_sha256": "{{Sha256(document)}}",
              "json_pointer": null,
              "source_lines": [],
              "interpretation_status": "LIMIT_TO_UNCHANGED_PANEL_ACCURACY",
              "authoritative_interpretation": "{{LineInterpretation}}"
            }
          ]
        }
        """;

        var loaded = ClaimCorrectionLoader.Load(package);

        // An empty selector is an absence of addressing, not addressing: the package is rejected as a whole.
        Assert.False(loaded.IsSuccess);
        Assert.Equal(ClaimCorrection.SourceIdentityRequiredErrorCode, loaded.ErrorCode);
        Assert.Null(loaded.Value);
    }

    // ── Case 5: a foreign source refuses with its own mismatch code ──────────

    [Fact]
    public void LineSelectorCorrectionOnAForeignSource_IsRefusedByMismatchCode()
    {
        var document = ReportDocument();
        var correction = LineCorrection(Sha256(document));

        // A foreign path: the same correction is not applied to another file.
        var byPath = ClaimCorrectionReader.Read(correction, ReportSource(document, path: ForeignReportPath));
        Assert.False(byPath.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.PathMismatchErrorCode, byPath.ErrorCode);
        Assert.Null(byPath.Value);
        // The reason names both paths, not only the code.
        Assert.Contains(ReportPath, byPath.ErrorMessage);
        Assert.Contains(ForeignReportPath, byPath.ErrorMessage);

        // A foreign repository: a correction from another repository does not relate to this document.
        var byRepository = ClaimCorrectionReader.Read(correction, ReportSource(document, repository: ForeignRepository));
        Assert.False(byRepository.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.RepositoryMismatchErrorCode, byRepository.ErrorCode);
        Assert.Null(byRepository.Value);
    }

    // ── Case 6: a mismatched fingerprint is an explicit version conflict ───────────────

    [Fact]
    public void LineSelectorCorrectionWithMismatchedDigest_IsAnExplicitVersionConflictNotASilentFix()
    {
        var honestDocument = ReportDocument();
        var correction = LineCorrection(Sha256(honestDocument));

        // The repository, the path and the commit match, but the contents of the report are different: the fingerprint is computed
        // anew from the actual bytes, so the substitution is visible.
        var changedDocument = honestDocument.Replace(
            "Ухудшений не обнаружено.",
            "Ухудшения обнаружены.",
            StringComparison.Ordinal);
        var byDigest = ClaimCorrectionReader.Read(correction, ReportSource(changedDocument));

        Assert.False(byDigest.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.ContentMismatchErrorCode, byDigest.ErrorCode);
        // No silent correction is given out: there is nothing to read outside.
        Assert.Null(byDigest.Value);
        // The reason names both fingerprints, so the conflict is visible to a human, not only to the code.
        Assert.Contains(Sha256(honestDocument), byDigest.ErrorMessage);
        Assert.Contains(Sha256(changedDocument), byDigest.ErrorMessage);

        // The same report but a different version of it: this is named a version conflict in words.
        var byCommit = ClaimCorrectionReader.Read(correction, ReportSource(honestDocument, commit: ForeignCommit));
        Assert.False(byCommit.IsSuccess);
        Assert.Equal(ClaimCorrectionReader.CommitConflictErrorCode, byCommit.ErrorCode);
        Assert.Null(byCommit.Value);
        Assert.Contains("конфликт версии", byCommit.ErrorMessage);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // The markup report of the attempt: it has no parts of a data document, so the address is a line number.
    private static string ReportDocument()
        => string.Join("\n", new[]
        {
            "# Отчёт попытки P105",             // line 1
            "Точность осталась 2 из 4.",        // line 2
            string.Empty,                       // line 3
            "Ухудшений не обнаружено.",         // line 4
            "Отпечаток эталона сохраняется.",   // line 5
        });

    // The document of saved measurements in the same form as in the experiment: Russian names of the parts.
    private static string MetricsDocument(string conclusion)
        => $$"""
        {
          "контрольная_точка_и_продолжение": {
            "продолжение_обучения": {
              "вывод": "{{conclusion}}"
            }
          }
        }
        """;

    // A correction addressed by a line selector: lines 2 and 4 of its report.
    private static ClaimCorrection LineCorrection(string digest)
    {
        var created = ClaimCorrection.Create(
            "C03",
            new ClaimCorrectionSource(Repository, SourceCommit, ReportPath, digest, string.Empty, new[] { 2, 4 }),
            "Ухудшений не обнаружено.",
            "LIMIT_TO_UNCHANGED_PANEL_ACCURACY",
            LineInterpretation,
            "метрики имеют разные определения");
        Assert.True(created.IsSuccess, created.ErrorMessage);
        return created.Value!;
    }

    // A correction addressed by a pointer into the data document: the former path.
    private static ClaimCorrection PointerCorrection(string digest)
    {
        var created = ClaimCorrection.Create(
            "C01",
            new ClaimCorrectionSource(Repository, SourceCommit, MetricsPath, digest, Pointer),
            "каждое обучение — холодная пересборка состояния",
            "NOT_PROVEN",
            PointerInterpretation,
            "два независимых результата измерены, забывание при продолжении — нет");
        Assert.True(created.IsSuccess, created.ErrorMessage);
        return created.Value!;
    }

    // The actual source report: its own by default, but any part of it can be substituted.
    private static ActualClaimSource ReportSource(
        string content,
        string? repository = null,
        string? commit = null,
        string? path = null)
        => new(repository ?? Repository, commit ?? SourceCommit, path ?? ReportPath, content);

    // The actual source measurements for the former path by the pointer.
    private static ActualClaimSource MetricsSource(string content)
        => new(Repository, SourceCommit, MetricsPath, content);

    // A correction of the package by its identification: the check needs the address of a particular audit row.
    private static ClaimCorrection ById(IReadOnlyList<ClaimCorrection> corrections, string correctionId)
        => corrections.Single(correction => correction.CorrectionId == correctionId);

    // The path to the saved package of audit corrections: it lies in the tree, not in the harness of the check.
    private static string SavedPackagePath() => Path.Combine(
        FindRepositoryRoot(), "experiments-v2", "_audits", "2026-11-02-post107-audit", "codex-claim-corrections.json");

    // Climbs from the build folder to the repository root so that the path does not depend on the place of launch.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("CLAIM_CORRECTION_LINE_SELECTOR_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }

    // Sha256 computes the fingerprint of the exact bytes of the text in the same way as the reader does.
    private static string Sha256(string value)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
