// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using ContinuousLearning;
using Xunit;

namespace LlmFromScratch.Tests.ExperimentFixes;

// One small fact about the own admission of supervised-only training.
// The positive case: the grant of the configuration owner covers two rows,
// the one that is too long is deferred, the short one is trained, and presented/admitted/
// deferred stay three different numbers.
// The discriminating negative cases: the provenance of a sealed set by
// itself does not issue a grant, and the lease of a preference transaction is not a grant.
public sealed class RepositoryOwnedSupervisedTrainingAdmissionTests
{
    // The domain of the lessons of this fact.
    private const string Domain = "csharp-code-documentation";

    // The window of the chosen model: the permissible row length is from 2 to 9 tokens.
    private const int ContextLength = 8;

    [Fact]
    public void GrantBoundLessonsAreAdmitted_ProvenanceAloneDoesNotGrant()
    {
        // The short lesson: it will fit into the window of the chosen model.
        var shortLesson = Lesson("a", "bc", "fixture/short");
        // The long lesson: it will not fit into the window and must be deferred.
        var longLesson = Lesson("a", "defghijklm", "fixture/long");

        // The content fingerprints are computed by the same owner as the grant.
        var shortHash = RepositoryOwnedSupervisedTrainingAdmission
            .ComputeLessonContentSha256(shortLesson);
        var longHash = RepositoryOwnedSupervisedTrainingAdmission
            .ComputeLessonContentSha256(longLesson);
        Assert.True(shortHash.IsSuccess, shortHash.ErrorMessage);
        Assert.True(longHash.IsSuccess, longHash.ErrorMessage);

        // The grant of the configuration owner for these two rows in the training order.
        var allowedRows = new[]
        {
            new RepositoryOwnedSupervisedGrantRow(
                "lesson-1", shortLesson.SourceId, shortHash.Value),
            new RepositoryOwnedSupervisedGrantRow(
                "lesson-2", longLesson.SourceId, longHash.Value),
        };
        var grant = Grant(
            RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
            allowedRows,
            maximumLessonsPerCall: 2);

        // The presented rows in the same training order, from a zero cursor.
        var presented = new[]
        {
            new RepositoryOwnedSupervisedLessonRow("lesson-1", shortLesson),
            new RepositoryOwnedSupervisedLessonRow("lesson-2", longLesson),
        };

        // The positive case: the grant covers both rows.
        var admitted = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            grant,
            presented,
            JointLengthEncoder);

        Assert.True(admitted.IsSuccess, admitted.ErrorMessage);
        Assert.NotNull(admitted.Value);
        var plan = admitted.Value!;

        // Presented, admitted and deferred are three separate numbers.
        Assert.Equal(2, plan.PresentedCount);
        Assert.Equal(1, plan.AdmittedCount);
        Assert.Equal(1, plan.DeferredCount);
        // The admission itself does not perform training, so its updates are zero.
        Assert.Equal(0, plan.PerformedSupervisedUpdateCount);

        // The plan is bound to all the source rows, including the deferred one.
        Assert.Equal(new[] { "lesson-1", "lesson-2" }, plan.PresentedRowIds);
        // The provenance is checked over the whole presented list and not over the admitted one.
        Assert.Equal(2, plan.PresentedSourceManifest.SourceIds.Count);
        // The executable set contains only the admitted row.
        Assert.Single(plan.AdmittedSourceManifest.SourceIds);
        Assert.Equal(shortLesson.SourceId, plan.AdmittedSourceManifest.SourceIds[0]);

        // It is precisely the short row that is admitted, in its original place.
        Assert.Single(plan.AdmittedLessons);
        Assert.Equal("lesson-1", plan.AdmittedLessons[0].RowId);
        Assert.Equal(0, plan.AdmittedLessons[0].SourceIndex);
        Assert.Equal(4, plan.AdmittedLessons[0].EncodedLength);
        Assert.Same(shortLesson, plan.AdmittedLessons[0].Lesson);

        // It is precisely the long row that is deferred, with the named reason of length.
        Assert.Single(plan.DeferredLessons);
        Assert.Equal("lesson-2", plan.DeferredLessons[0].RowId);
        Assert.Equal(1, plan.DeferredLessons[0].SourceIndex);
        Assert.Equal(12, plan.DeferredLessons[0].EncodedLength);
        Assert.Equal(
            "Encoded length is longer than context length + 1.",
            plan.DeferredLessons[0].Reason);

        // The plan is bound to the parent, the vocabulary, the window and the material framing of the grant.
        Assert.Equal(new string('1', 64), plan.ParentManifestSha256);
        Assert.Equal(new string('2', 64), plan.ParentWeightsSha256);
        Assert.Equal(new string('3', 64), plan.TokenizerSha256);
        Assert.Equal(new string('4', 64), plan.SealedDatasetManifestSha256);
        Assert.Equal(ContextLength, plan.ContextLength);
        Assert.Equal(SupervisedTargetMode.AllTargets, plan.TargetMode);
        Assert.Equal(0, plan.Cursor);

        // The first discriminating corruption of the product: the provenance of the sealed set.
        // In the grant the third row repeats the source of the first one. The presented
        // rows are unique meanwhile, so neither their own provenance nor the
        // split by length sees this repeat. A provenance of the set that did not pass
        // must refuse before the grant is issued.
        var duplicatedSealedRows = new[]
        {
            allowedRows[0],
            allowedRows[1],
            new RepositoryOwnedSupervisedGrantRow(
                "lesson-3", shortLesson.SourceId, new string('5', 64)),
        };
        var duplicatedSealedGrant = Grant(
            RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
            duplicatedSealedRows,
            maximumLessonsPerCall: 2);
        var duplicatedSealed = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            duplicatedSealedGrant,
            presented,
            JointLengthEncoder);

        Assert.False(duplicatedSealed.IsSuccess);
        Assert.Equal("TRAINING_SOURCE_ID_DUPLICATE", duplicatedSealed.ErrorCode);
        Assert.Null(duplicatedSealed.Value);

        // The second discriminating corruption of the product: the kind of work. The lease of the first
        // update of a preference transaction is not a grant for supervised-only
        // training, even when all the material and the provenance are in
        // order. Provenance by itself does not issue a grant.
        var preferenceLeaseGrant = Grant(
            "ROOT_B0_FIRST_UPDATE",
            allowedRows,
            maximumLessonsPerCall: 2);
        var preferenceLease = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            preferenceLeaseGrant,
            presented,
            JointLengthEncoder);

        Assert.False(preferenceLease.IsSuccess);
        Assert.Equal(
            RepositoryOwnedSupervisedTrainingAdmission.AdmissionRequiredCode,
            preferenceLease.ErrorCode);
        Assert.Equal("SFT_SOURCE_ADMISSION_REQUIRED", preferenceLease.ErrorCode);
        Assert.Null(preferenceLease.Value);

        // Without a grant of the configuration owner an admission is not issued at all.
        var withoutGrant = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            null,
            presented,
            JointLengthEncoder);
        Assert.False(withoutGrant.IsSuccess);
        Assert.Equal("SFT_SOURCE_ADMISSION_REQUIRED", withoutGrant.ErrorCode);

        // A foreign source with a matching row number is not covered by the grant.
        var foreignSourceLesson = Lesson("a", "bc", "fixture/foreign");
        var foreignSource = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            grant,
            new[]
            {
                new RepositoryOwnedSupervisedLessonRow(
                    "lesson-1", foreignSourceLesson),
            },
            JointLengthEncoder);
        Assert.False(foreignSource.IsSuccess);
        Assert.Equal("SFT_SOURCE_ADMISSION_REQUIRED", foreignSource.ErrorCode);

        // Changed content with a permitted source is refused by the fingerprint.
        // The weight is part of the fingerprint of a training row but not of its source, so
        // it is precisely the weight that isolates this case from the case of a foreign source above.
        var changedContentLesson = Lesson("a", "bc", "fixture/short", weight: 2d);
        var changedContent = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            grant,
            new[]
            {
                new RepositoryOwnedSupervisedLessonRow(
                    "lesson-1", changedContentLesson),
            },
            JointLengthEncoder);
        Assert.False(changedContent.IsSuccess);
        Assert.Equal("SFT_ADMISSION_CONTENT_MISMATCH", changedContent.ErrorCode);

        // A row that is too short is a request error and not a deferral by length.
        var tooShort = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            grant,
            new[] { new RepositoryOwnedSupervisedLessonRow("lesson-1", shortLesson) },
            static (_, _) => new[] { 7 });
        Assert.False(tooShort.IsSuccess);
        Assert.Equal("SFT_ADMISSION_LESSON_TOO_SHORT", tooShort.ErrorCode);

        // When there are no admitted rows, the training is not called. The long row
        // is presented at its own cursor, otherwise it is the row order that would refuse.
        var secondRowGrant = Grant(
            RepositoryOwnedSupervisedTrainingAdmission.SupervisedOnlyOperationKind,
            allowedRows,
            maximumLessonsPerCall: 1,
            expectedCursor: 1);
        var allDeferred = RepositoryOwnedSupervisedTrainingAdmission.Admit(
            secondRowGrant,
            new[] { new RepositoryOwnedSupervisedLessonRow("lesson-2", longLesson) },
            JointLengthEncoder);
        Assert.False(allDeferred.IsSuccess);
        Assert.Equal("DEFERRED_ONLY", allDeferred.ErrorCode);

        Console.WriteLine(
            "presented=" + plan.PresentedCount
            + " admitted=" + plan.AdmittedCount
            + " deferred=" + plan.DeferredCount
            + " updates=" + plan.PerformedSupervisedUpdateCount
            + " admittedLength=" + plan.AdmittedLessons[0].EncodedLength
            + " deferredLength=" + plan.DeferredLessons[0].EncodedLength
            + " admittedBatch=" + plan.AdmittedBatchSha256[..16]
            + " duplicatedSealedCode=" + duplicatedSealed.ErrorCode
            + " preferenceLeaseCode=" + preferenceLease.ErrorCode
            + " foreignSourceCode=" + foreignSource.ErrorCode
            + " changedContentCode=" + changedContent.ErrorCode
            + " tooShortCode=" + tooShort.ErrorCode
            + " allDeferredCode=" + allDeferred.ErrorCode);
    }

    // One lesson with a canonical source from the named provenance.
    private static TrainingExample Lesson(
        string prompt,
        string response,
        string origin,
        double weight = 1d)
        => new(
            prompt,
            response,
            Domain,
            weight,
            new DateTimeOffset(2026, 10, 21, 0, 0, 0, TimeSpan.Zero),
            TrainingSourceProvenance.CreateSourceId(
                origin,
                string.Concat(prompt, "\n", response)));

    // A grant of the configuration owner with the given kind of work and rows.
    private static RepositoryOwnedSupervisedTrainingGrant Grant(
        string operationKind,
        IReadOnlyList<RepositoryOwnedSupervisedGrantRow> allowedRows,
        int maximumLessonsPerCall,
        int expectedCursor = 0)
        => new(
            operationKind,
            RepositoryOwnedSupervisedContinuationMode.NewSftEpoch,
            Domain,
            SupervisedTargetMode.AllTargets,
            ContextLength,
            expectedCursor,
            maximumLessonsPerCall,
            new string('1', 64),
            new string('2', 64),
            new string('3', 64),
            new string('4', 64),
            allowedRows);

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
}
