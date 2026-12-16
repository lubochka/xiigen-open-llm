// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Security.Cryptography;
using System.Text;
using ContinuousLearning;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the own manifest of a sealed set of supervised lessons.
// The positive case: the address names the manifest and the rows file by the canonical path,
// the sealing gives the fingerprints that the existing lesson admission expects, and
// a strict reading returns the same set. The discriminating negative cases:
// changed bytes of the rows file, a rearranged order of the row numbers, a cursor
// inside the manifest, unfit path segments, a repeated row number, a foreign material
// framing and a foreign target mode are refused with named codes.
public sealed class RepositoryOwnedSupervisedDatasetManifestTests
{
    // The domain of the set: it is also a path segment and the domain of each lesson row.
    private const string Domain = "csharp-code-documentation";

    // The design pattern as a path segment of the set.
    private const string DesignPattern = "learning-unit";

    // The version of the set as a path segment.
    private const string DatasetVersion = "v1";

    // The window of the chosen model for checking the seam with the lesson admission.
    private const int ContextLength = 8;

    [Fact]
    public void SealedLessonsAreAddressedSealedAndStrictlyRead_ManifestCarriesNoCursor()
    {
        // The address is built from the real repository root: it is canonicalised by the
        // same training artifact layout as for the neighbouring sets.
        var addressResult = RepositoryOwnedSupervisedDatasetManifest
            .CreateDatasetAddress(
                FindRepositoryRoot(),
                Domain,
                DesignPattern,
                DatasetVersion);
        Assert.True(addressResult.IsSuccess, addressResult.ErrorMessage);
        Assert.NotNull(addressResult.Value);
        var address = addressResult.Value!;

        // The manifest and the rows file lie exactly on the canonical path of the card.
        Assert.Equal(
            "training-data/sft/csharp-code-documentation/learning-unit/v1/manifest.json",
            address.ManifestRelativePath);
        Assert.Equal(
            "training-data/sft/csharp-code-documentation/learning-unit/v1/lessons.jsonl",
            address.LessonsRelativePath);
        Assert.Equal(
            "training-data/sft/csharp-code-documentation/learning-unit/v1",
            address.DatasetRootRelativePath);

        // Two training rows in the training order; both fit into the window of the model.
        var firstLesson = Lesson("a", "bc", "fbe/mc/tiny/row1");
        var secondLesson = Lesson("a", "de", "fbe/mc/tiny/row2");
        var orderedLessons = new[]
        {
            new RepositoryOwnedSupervisedLessonRow("tiny-sft-1", firstLesson),
            new RepositoryOwnedSupervisedLessonRow("tiny-sft-2", secondLesson),
        };

        // The positive case: the set is sealed as a whole.
        var sealedResult = RepositoryOwnedSupervisedDatasetManifest.Seal(
            address,
            orderedLessons,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);
        Assert.True(sealedResult.IsSuccess, sealedResult.ErrorMessage);
        Assert.NotNull(sealedResult.Value);
        var sealedDataset = sealedResult.Value!;

        // The manifest carries its own version name, separate from the neighbouring sets.
        Assert.Equal(
            "xiigen.supervised-only-dataset-manifest.v1",
            sealedDataset.Manifest.SchemaVersion);
        Assert.Equal(
            RepositoryOwnedSupervisedDatasetManifest.ManifestVersionName,
            sealedDataset.Manifest.SchemaVersion);

        // The manifest fixes the number of rows and the immutable sequence of the row numbers.
        Assert.Equal(2, sealedDataset.Manifest.LessonRowCount);
        Assert.Equal(2, sealedDataset.LessonCount);
        Assert.Equal(
            new[] { "tiny-sft-1", "tiny-sft-2" },
            sealedDataset.Manifest.OrderedRowIds);

        // The manifest fixes the bytes and the fingerprint of the rows file; both are checked independently.
        var lessonsBytes = sealedDataset.LessonsUtf8Bytes.ToArray();
        Assert.Equal(lessonsBytes.LongLength, sealedDataset.Manifest.LessonsFileByteLength);
        Assert.Equal(
            Convert.ToHexString(SHA256.HashData(lessonsBytes)).ToLowerInvariant(),
            sealedDataset.Manifest.LessonsFileSha256);
        Assert.Equal("lessons.jsonl", sealedDataset.Manifest.LessonsFileName);

        // The material framing and the target mode went into the manifest precisely as they were sealed.
        Assert.Equal(
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            sealedDataset.Manifest.MaterialFraming);
        Assert.Equal(
            SupervisedTargetMode.AllTargets,
            sealedDataset.Manifest.TargetMode);

        // The provenance of the set is assembled over both rows by the existing assembly.
        Assert.Equal(2, sealedDataset.Manifest.SourceManifest.SourceIds.Count);
        Assert.Equal(
            firstLesson.SourceId,
            sealedDataset.Manifest.SourceManifest.SourceIds[0]);

        // The seam with the admission: the fingerprint of each row is computed by the existing admission
        // and not by a separate computation of this manifest. This check turns red first if the
        // sealing begins to compute the fingerprint over another set of fields.
        var firstExpectedHash = RepositoryOwnedSupervisedTrainingAdmission
            .ComputeLessonContentSha256(firstLesson);
        var secondExpectedHash = RepositoryOwnedSupervisedTrainingAdmission
            .ComputeLessonContentSha256(secondLesson);
        Assert.True(firstExpectedHash.IsSuccess, firstExpectedHash.ErrorMessage);
        Assert.True(secondExpectedHash.IsSuccess, secondExpectedHash.ErrorMessage);
        Assert.Equal(
            firstExpectedHash.Value,
            sealedDataset.Lessons[0].ContentSha256);
        Assert.Equal(
            secondExpectedHash.Value,
            sealedDataset.Lessons[1].ContentSha256);

        // The product seam as a whole: the grant of the configuration owner is assembled from the
        // sealed set, that is, from its row numbers, sources, row fingerprints and the
        // fingerprint of the manifest itself, and the existing admission accepts this grant.
        var grant = new RepositoryOwnedSupervisedTrainingGrant(
            RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
            RepositoryOwnedSupervisedContinuationMode.NewSftEpoch,
            Domain,
            sealedDataset.Manifest.TargetMode,
            ContextLength,
            expectedCursor: 0,
            maximumLessonsPerCall: 2,
            new string('1', 64),
            new string('2', 64),
            new string('3', 64),
            sealedDataset.ManifestSha256,
            sealedDataset.Lessons
                .Select(lesson => new RepositoryOwnedSupervisedGrantRow(
                    lesson.RowId,
                    lesson.Lesson.SourceId,
                    lesson.ContentSha256))
                .ToArray());
        var admitted = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            grant,
            orderedLessons,
            JointLengthEncoder);
        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        Assert.NotNull(admitted.Value);
        Assert.Equal(2, admitted.Value!.AdmittedCount);
        // The admission is bound precisely to the fingerprint of this manifest.
        Assert.Equal(
            sealedDataset.ManifestSha256,
            admitted.Value!.SealedDatasetManifestSha256);

        // A strict reading returns the same set from the same bytes.
        var manifestBytes = sealedDataset.ManifestUtf8Bytes.ToArray();
        var readBack = RepositoryOwnedSupervisedDatasetManifest.ReadSealed(
            address,
            manifestBytes,
            lessonsBytes,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);
        Assert.True(readBack.IsSuccess, readBack.ErrorMessage);
        Assert.NotNull(readBack.Value);
        Assert.Equal(sealedDataset.ManifestSha256, readBack.Value!.ManifestSha256);
        Assert.Equal(
            new[] { "tiny-sft-1", "tiny-sft-2" },
            readBack.Value!.Lessons.Select(lesson => lesson.RowId));
        Assert.Equal(
            sealedDataset.Lessons[0].ContentSha256,
            readBack.Value!.Lessons[0].ContentSha256);
        Assert.Equal(
            sealedDataset.Lessons[1].ContentSha256,
            readBack.Value!.Lessons[1].ContentSha256);
        // There is no cursor in the manifest that was read: it belongs to the grant and to the candidate.
        Assert.DoesNotContain("ursor", Utf8Text(manifestBytes));

        // A negative case: one letter of the answer is changed. The length of the file is the same,
        // so it is precisely the fingerprint of the rows file that refuses and not its length.
        var changedLessonsBytes = Utf8Bytes(
            Utf8Text(lessonsBytes).Replace("\"bc\"", "\"bd\"", StringComparison.Ordinal));
        Assert.Equal(lessonsBytes.Length, changedLessonsBytes.Length);
        var changedLessons = ReadWithSealedManifest(
            address,
            manifestBytes,
            changedLessonsBytes);
        Assert.False(changedLessons.IsSuccess);
        Assert.Equal(
            "SFT_DATASET_LESSONS_HASH_MISMATCH",
            changedLessons.ErrorCode);

        // A negative case: an extra line break changes the length of the file.
        var longerLessonsBytes = lessonsBytes.Append((byte)'\n').ToArray();
        var longerLessons = ReadWithSealedManifest(
            address,
            manifestBytes,
            longerLessonsBytes);
        Assert.False(longerLessons.IsSuccess);
        Assert.Equal(
            "SFT_DATASET_LESSONS_BYTE_LENGTH_MISMATCH",
            longerLessons.ErrorCode);

        // A negative case: a rearranged order of the row numbers in the manifest.
        // This is a discriminating corruption: the number of rows, the bytes and the fingerprint of the file are the same,
        // and it is precisely the order that must refuse.
        var reorderedManifestBytes = Utf8Bytes(
            Utf8Text(manifestBytes).Replace(
                "[\"tiny-sft-1\",\"tiny-sft-2\"]",
                "[\"tiny-sft-2\",\"tiny-sft-1\"]",
                StringComparison.Ordinal));
        Assert.NotEqual(Utf8Text(manifestBytes), Utf8Text(reorderedManifestBytes));
        var reordered = ReadWithSealedManifest(
            address,
            reorderedManifestBytes,
            lessonsBytes);
        Assert.False(reordered.IsSuccess);
        Assert.Equal("SFT_DATASET_ROW_ORDER_MISMATCH", reordered.ErrorCode);

        // A negative case: the number of rows in the manifest is decreased.
        var wrongCountManifestBytes = Utf8Bytes(
            Utf8Text(manifestBytes).Replace(
                "\"lessonRowCount\":2",
                "\"lessonRowCount\":1",
                StringComparison.Ordinal));
        var wrongCount = ReadWithSealedManifest(
            address,
            wrongCountManifestBytes,
            lessonsBytes);
        Assert.False(wrongCount.IsSuccess);
        Assert.Equal("SFT_DATASET_ROW_COUNT_MISMATCH", wrongCount.ErrorCode);

        // A negative case: a cursor is put into the manifest. It belongs to the
        // grant of the configuration owner and to the candidate and not to the sealed set.
        var cursorManifestBytes = Utf8Bytes(
            Utf8Text(manifestBytes).Replace(
                "{\"schemaVersion\"",
                "{\"expectedCursor\":0,\"schemaVersion\"",
                StringComparison.Ordinal));
        var cursorManifest = ReadWithSealedManifest(
            address,
            cursorManifestBytes,
            lessonsBytes);
        Assert.False(cursorManifest.IsSuccess);
        Assert.Equal(
            "SFT_DATASET_MANIFEST_CURSOR_FORBIDDEN",
            cursorManifest.ErrorCode);

        // A negative case: a foreign material framing in the manifest.
        var wrongFramingManifestBytes = Utf8Bytes(
            Utf8Text(manifestBytes).Replace(
                "\"prompt-linefeed-response\"",
                "\"prompt-response\"",
                StringComparison.Ordinal));
        var wrongFraming = ReadWithSealedManifest(
            address,
            wrongFramingManifestBytes,
            lessonsBytes);
        Assert.False(wrongFraming.IsSuccess);
        Assert.Equal("SFT_DATASET_FRAMING_MISMATCH", wrongFraming.ErrorCode);

        // A negative case: the expected target mode did not match the manifest.
        var wrongTargetMode = RepositoryOwnedSupervisedDatasetManifest.ReadSealed(
            address,
            manifestBytes,
            lessonsBytes,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.ResponseTargets);
        Assert.False(wrongTargetMode.IsSuccess);
        Assert.Equal(
            "SFT_DATASET_TARGET_MODE_MISMATCH",
            wrongTargetMode.ErrorCode);

        // A negative case: a repeated row number on sealing.
        var duplicateRowId = RepositoryOwnedSupervisedDatasetManifest.Seal(
            address,
            new[]
            {
                new RepositoryOwnedSupervisedLessonRow("tiny-sft-1", firstLesson),
                new RepositoryOwnedSupervisedLessonRow("tiny-sft-1", secondLesson),
            },
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);
        Assert.False(duplicateRowId.IsSuccess);
        Assert.Equal("SFT_DATASET_ROW_ID_DUPLICATE", duplicateRowId.ErrorCode);

        // A negative case: an unfit path segment. A dot and upper case
        // are forbidden by the same slug check as in the existing layout.
        var invalidSlug = RepositoryOwnedSupervisedDatasetManifest
            .CreateDatasetAddress(
                FindRepositoryRoot(),
                "CSharp.Docs",
                DesignPattern,
                DatasetVersion);
        Assert.False(invalidSlug.IsSuccess);
        Assert.Equal("SFT_DATASET_ADDRESS_INVALID", invalidSlug.ErrorCode);

        // A negative case: an unfit source of a lesson row.
        var foreignSourceLesson = new TrainingExample(
            "a",
            "bc",
            Domain,
            1d,
            new DateTimeOffset(2026, 10, 21, 0, 0, 0, TimeSpan.Zero),
            "not-a-canonical-source");
        var invalidSource = RepositoryOwnedSupervisedDatasetManifest.Seal(
            address,
            new[]
            {
                new RepositoryOwnedSupervisedLessonRow(
                    "tiny-sft-1",
                    foreignSourceLesson),
            },
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);
        Assert.False(invalidSource.IsSuccess);
        Assert.Equal("SFT_DATASET_ROW_SOURCE_INVALID", invalidSource.ErrorCode);

        Console.WriteLine(
            "lessonRows=" + sealedDataset.Manifest.LessonRowCount
            + " lessonsBytes=" + sealedDataset.Manifest.LessonsFileByteLength
            + " manifestBytes=" + manifestBytes.Length
            + " manifestSha=" + sealedDataset.ManifestSha256[..16]
            + " lessonsSha=" + sealedDataset.Manifest.LessonsFileSha256[..16]
            + " admitted=" + admitted.Value!.AdmittedCount
            + " changedLessonsCode=" + changedLessons.ErrorCode
            + " longerLessonsCode=" + longerLessons.ErrorCode
            + " reorderedCode=" + reordered.ErrorCode
            + " wrongCountCode=" + wrongCount.ErrorCode
            + " cursorCode=" + cursorManifest.ErrorCode
            + " wrongFramingCode=" + wrongFraming.ErrorCode
            + " wrongTargetModeCode=" + wrongTargetMode.ErrorCode
            + " duplicateRowIdCode=" + duplicateRowId.ErrorCode
            + " invalidSlugCode=" + invalidSlug.ErrorCode
            + " invalidSourceCode=" + invalidSource.ErrorCode);
    }

    // A strict reading with the expected framing and target mode of the sealed set.
    private static AgentInfrastructure.OperationResult<
        RepositoryOwnedSupervisedSealedDataset> ReadWithSealedManifest(
            RepositoryOwnedSupervisedDatasetAddress address,
            byte[] manifestUtf8Bytes,
            byte[] lessonsUtf8Bytes)
        => RepositoryOwnedSupervisedDatasetManifest.ReadSealed(
            address,
            manifestUtf8Bytes,
            lessonsUtf8Bytes,
            RepositoryOwnedSupervisedMaterialFraming.PromptLineFeedResponse,
            SupervisedTargetMode.AllTargets);

    // One lesson with a canonical source from the named provenance.
    private static TrainingExample Lesson(
        string prompt,
        string response,
        string origin)
        => new(
            prompt,
            response,
            Domain,
            1d,
            new DateTimeOffset(2026, 10, 21, 0, 0, 0, TimeSpan.Zero),
            TrainingSourceProvenance.CreateSourceId(
                origin,
                string.Concat(prompt, "\n", response)));

    // A fake vocabulary: the length matches the length of the concatenation of the request, a line
    // break and the answer. It checks only the length of the admission and does not prove the
    // product binding to the real vocabulary of the captured parent.
    private static IReadOnlyList<int> JointLengthEncoder(
        string prompt,
        string response)
    {
        var length = prompt.Length + 1 + response.Length;
        var tokens = new int[length];
        for (var index = 0; index < length; index++)
            tokens[index] = index;
        return tokens;
    }

    // The text from the bytes strictly as UTF-8 without a byte order mark.
    private static string Utf8Text(byte[] bytes)
        => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetString(bytes);

    // Bytes from text strictly as UTF-8 without a byte order mark.
    private static byte[] Utf8Bytes(string text)
        => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);

    // The repository root is looked for by the same identifying project file
    // that the existing training artifact layout requires.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the repository root for the supervised dataset manifest test.");
    }
}
