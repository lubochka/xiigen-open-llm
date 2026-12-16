// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the admission of lesson names by the trainable nearest-neighbour block
// (work R1 of repair plan 102 from the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments, finding A29L-01 of audit 101 of 29 October).
//
// What is checked here, in human terms. The nearest-neighbour block remembers lessons
// under names. The name of a lesson is a key of the memory: by it the dictionary of examples stores
// the right answer, and the vector of the lesson in the neighbour index gets the same name. If
// two different lessons get one name, the memory stops being unambiguous.
//
// What was broken. The name was trimmed of spaces only at the moment of writing, and
// uniqueness was not checked at all. The lesson "alpha → A" with the name " same-id " and
// the lesson "beta → B" with the name "same-id" got one name after trimming. The dictionary
// of examples replaced the first record with the second, while the neighbour index kept BOTH
// vectors. Training completed successfully: two rows accepted, while the counter in
// the passport equalled one. The query "alpha" found its OWN exact
// vector and by the common name read ANOTHER lesson's answer "B" with a confidence of 1.0. A confidence
// threshold does not catch such an error: the vector found is exact, the confidence is
// the largest, only the answer is wrong.
//
// What it became. A batch with a repeated normalised name is rejected as a whole
// BEFORE the tokenizer is trained and BEFORE the neighbour index is built, with one stable
// refusal code. The policy "the last one wins" is deliberately NOT chosen: it
// would require replacing the vector, the answer and the passport counter at the same time.
// After a successful training the invariant holds: accepted rows = unique
// normalised names = entries of the neighbour index = passport counter.
//
// What counts as normalisation of a name. Exactly two things and nothing more:
// trimming whitespace characters at the edges (String.Trim) and a byte-for-byte comparison
// of the rest (StringComparer.Ordinal). Checked on the current .NET platform:
// Trim removes the ordinary space U+0020, the tab U+0009 and the no-break space
// U+00A0, because char.IsWhiteSpace is true for them; Trim does NOT remove
// the invisible U+200B and U+FEFF, because char.IsWhiteSpace is false for them.
// Ordinal distinguishes case. So names that differ only in edge
// whitespace characters are ONE lesson and a refusal; names that differ in case
// or in an invisible character are DIFFERENT lessons and an ordinary admission. A case-insensitive
// comparison is deliberately not introduced here: it would be a change of the contract.
//
// The budget of this coverage. Four successful trainings on very small sets (from two
// to three rows), several readings of the answer and five rejected training attempts
// that stop before the tokenizer. Not a single supervised training, not
// a single preference pair, not a single write to disk. Former trained states
// are neither read nor overwritten.
//
// What this coverage does NOT prove. It does not change the meaning of successful training:
// training still creates a new block on the full set and does not add
// lessons to the former one. It does not prove a rollback of a shared store on a refusal:
// here the former block is a separate object, and the check shows only
// that the rejected batch does not touch it; preserving the memory in a shared store is
// the subject of separate work R4. It does not concern the ownership of a mutable answer:
// that is separate work R2. It does not check the quality of the approximate neighbour
// search and does not extend to neighbouring blocks of another design.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;

public sealed class KnnExampleIdentityAdmissionTests
{
    // A reproduction of the defect from the audit: two different lessons under one name after
    // trimming. The batch is rejected before training, while the previously trained block goes on
    // answering exactly as before.
    [Fact]
    public async Task DuplicateIdAfterTrim_IsRefusedBeforeTokenizer_AndEarlierMemoryKeepsAnswering()
    {
        // The former memory: an ordinary sound block on two unique names.
        var earlier = TrainTwoLessons("lesson-alpha", "lesson-beta");
        // Training of the former memory must go through the ordinary result envelope.
        Assert.True(earlier.IsSuccess, earlier.ErrorMessage);
        // This same object will be asked once more after the rejected batch.
        var earlierUnit = earlier.Value!;

        // The former memory answers correctly before the attempt to train on an ambiguous batch.
        Assert.Equal("A", await Ask(earlierUnit, "alpha"));
        Assert.Equal("B", await Ask(earlierUnit, "beta"));

        // A counter of calls to the text selector: only the costly preparation asks it.
        var textSelectorCalls = 0;
        // The same text selector but with a count of the calls.
        string CountingSelector(string input)
        {
            textSelectorCalls++;
            return input;
        }

        // Exactly the set that the audit saved as the reproduction of the defect:
        // the name of the first lesson is written with spaces at the edges, that of the second without them.
        var ambiguous = KnnLogicalUnit<string, string>.Train(
            "unit-knn-identity-duplicate-after-trim",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    " same-id ", "alpha", "A", ["ALPHA"], ["test-domain"], ["lesson-alpha"]),
                new LogicalKnnTrainingExample<string, string>(
                    "same-id", "beta", "B", ["BETA"], ["test-domain"], ["lesson-beta"])
            ],
            CountingSelector,
            vectorDimensions: 32,
            k: 1);

        // The batch is rejected by the ordinary result envelope, not by an exception.
        Assert.False(ambiguous.IsSuccess);
        // The refusal code is the stable code assigned by this work.
        Assert.Equal("TRAINING_EXAMPLE_ID_DUPLICATE", ambiguous.ErrorCode);
        // There is no trained block in the rejected result.
        Assert.Null(ambiguous.Value);
        // The proof of an early refusal: the text selector is needed only by the tokenizer
        // corpus and by the lesson vector, and it was not asked even once.
        Assert.Equal(0, textSelectorCalls);

        // The former memory is alive and answers with the same literal values.
        Assert.Equal("A", await Ask(earlierUnit, "alpha"));
        Assert.Equal("B", await Ask(earlierUnit, "beta"));
        // The passport counter of the former memory did not change either.
        Assert.Equal(2, earlierUnit.Manifest.TrainingExampleCount);
    }

    // An exact repeat of a name without any spaces is rejected just as early.
    [Fact]
    public void ExactDuplicateId_WithDifferentLessons_IsRefusedBeforeTokenizer()
    {
        // The counter of calls to the text selector proves the place of the refusal.
        var textSelectorCalls = 0;
        // The text selector with a count of the calls.
        string CountingSelector(string input)
        {
            textSelectorCalls++;
            return input;
        }

        // Two different lessons are written under a literally identical name.
        var exactDuplicate = KnnLogicalUnit<string, string>.Train(
            "unit-knn-identity-exact-duplicate",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    "same-id", "alpha", "A", ["ALPHA"], ["test-domain"], ["lesson-alpha"]),
                new LogicalKnnTrainingExample<string, string>(
                    "same-id", "beta", "B", ["BETA"], ["test-domain"], ["lesson-beta"])
            ],
            CountingSelector,
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the ordinary envelope with the same stable code.
        Assert.False(exactDuplicate.IsSuccess);
        Assert.Equal("TRAINING_EXAMPLE_ID_DUPLICATE", exactDuplicate.ErrorCode);
        // The refusal happened before the preparation of the tokenizer and of the neighbour index.
        Assert.Equal(0, textSelectorCalls);
    }

    // A repeat of a name with the very same answer is rejected too: the name policy is general,
    // not "a refusal only when the answers differ". Silently merging two rows
    // into one would hide from the calling side that one lesson is lost.
    [Fact]
    public void RepeatedIdWithTheSameOutput_IsRefusedByTheSameIdentityPolicy()
    {
        // Two lessons with the same name AND the same answer.
        var repeated = KnnLogicalUnit<string, string>.Train(
            "unit-knn-identity-repeated-same-output",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    "same-id", "alpha", "A", ["ALPHA"], ["test-domain"], ["lesson-alpha"]),
                new LogicalKnnTrainingExample<string, string>(
                    "same-id", "alpha vtoroy raz", "A", ["ALPHA"], ["test-domain"], ["lesson-alpha"])
            ],
            input => input,
            vectorDimensions: 32,
            k: 1);

        // The general name policy: a refusal, not an accidental silent merging.
        Assert.False(repeated.IsSuccess);
        Assert.Equal("TRAINING_EXAMPLE_ID_DUPLICATE", repeated.ErrorCode);
    }

    // A positive control from the audit: with unique names each query
    // receives ITS OWN answer, not the answer of the neighbouring lesson.
    [Fact]
    public async Task UniqueIds_AreAccepted_AndEachQueryGetsItsOwnAnswer()
    {
        // The same two lessons but under different names.
        var trained = TrainTwoLessons("lesson-alpha", "lesson-beta");
        // The training must go through the ordinary result envelope.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        var unit = trained.Value!;

        // Each query receives its own answer; the expectations are written out literally.
        Assert.Equal("A", await Ask(unit, "alpha"));
        Assert.Equal("B", await Ask(unit, "beta"));
        // The passport counter equals the number of accepted rows, not one.
        Assert.Equal(2, unit.Manifest.TrainingExampleCount);
    }

    // The invariant after a successful training: the accepted rows, the unique names,
    // the entries of the neighbour index and the passport counter describe one and the same number.
    [Fact]
    public void AcceptedBatch_KeepsAcceptedRowsUniqueIdsIndexEntriesAndManifestCountEqual()
    {
        // Three rows with unique names: the number is known to differ from one.
        var trained = KnnLogicalUnit<string, string>.Train(
            "unit-knn-identity-counts-agree",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    "lesson-alpha", "alpha", "A", ["ALPHA"], ["test-domain"], ["lesson-alpha"]),
                new LogicalKnnTrainingExample<string, string>(
                    "lesson-beta", "beta", "B", ["BETA"], ["test-domain"], ["lesson-beta"]),
                new LogicalKnnTrainingExample<string, string>(
                    "lesson-gamma", "gamma", "G", ["GAMMA"], ["test-domain"], ["lesson-gamma"])
            ],
            input => input,
            vectorDimensions: 32,
            k: 1);

        // Success here is by itself a proof of consistency:
        // training returns the block only after all four carriers have been reconciled.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        // The passport counter is visible from outside and equals the number of accepted rows.
        Assert.Equal(3, trained.Value!.Manifest.TrainingExampleCount);

        // The same reconciliation is called directly on a consistent four: it must
        // accept it and return the agreed number of lessons.
        var agreed = KnnLogicalUnit<string, string>.VerifyTrainedMemoryConsistency(3, 3, 3, 3);
        Assert.True(agreed.IsSuccess, agreed.ErrorMessage);
        Assert.Equal(3, agreed.Value);
    }

    // A negative control of the reconciliation itself: if any of the four carriers
    // is inconsistent, the reconciliation must catch it and not stay silent.
    [Fact]
    public void DesynchronizedCarrier_IsCaughtByTheConsistencyCheck()
    {
        // The passport counter is inconsistent: exactly the form that the audit
        // recorded on the broken code, two rows accepted, one in the passport.
        var manifestOutOfStep = KnnLogicalUnit<string, string>.VerifyTrainedMemoryConsistency(2, 2, 2, 1);
        Assert.False(manifestOutOfStep.IsSuccess);
        Assert.Equal("TRAINED_MEMORY_COUNT_MISMATCH", manifestOutOfStep.ErrorCode);

        // The dictionary of examples is inconsistent: two rows but one unique name,
        // the original cause of the defect, when the second record replaced the first.
        var storedExamplesOutOfStep = KnnLogicalUnit<string, string>.VerifyTrainedMemoryConsistency(2, 1, 2, 1);
        Assert.False(storedExamplesOutOfStep.IsSuccess);
        Assert.Equal("TRAINED_MEMORY_COUNT_MISMATCH", storedExamplesOutOfStep.ErrorCode);

        // The neighbour index is inconsistent: an extra vector without its own lesson.
        var indexOutOfStep = KnnLogicalUnit<string, string>.VerifyTrainedMemoryConsistency(2, 2, 3, 2);
        Assert.False(indexOutOfStep.IsSuccess);
        Assert.Equal("TRAINED_MEMORY_COUNT_MISMATCH", indexOutOfStep.ErrorCode);

        // The refusal message names all four numbers so that the divergence
        // can be read without reproducing the batch again.
        Assert.Contains("accepted rows 2", manifestOutOfStep.ErrorMessage);
        Assert.Contains("unique normalized ids 2", manifestOutOfStep.ErrorMessage);
        Assert.Contains("vector index entries 2", manifestOutOfStep.ErrorMessage);
        Assert.Contains("manifest training example count 1", manifestOutOfStep.ErrorMessage);
    }

    // The boundary of normalisation, part one: names that differ ONLY in edge
    // whitespace characters are one lesson. Different kinds of whitespace
    // character are checked, not only the ordinary space.
    [Fact]
    public void IdsDifferingOnlyByEdgeWhitespaceKinds_AreTheSameLesson_AndRefused()
    {
        // A tab at the edges against a no-break space at the edges: for both
        // characters char.IsWhiteSpace is true, so Trim removes both, and
        // one and the same name remains.
        var trimmedToTheSameName = KnnLogicalUnit<string, string>.Train(
            "unit-knn-identity-whitespace-kinds",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    "\tsame-id\t", "alpha", "A", ["ALPHA"], ["test-domain"], ["lesson-alpha"]),
                new LogicalKnnTrainingExample<string, string>(
                    " same-id ", "beta", "B", ["BETA"], ["test-domain"], ["lesson-beta"])
            ],
            input => input,
            vectorDimensions: 32,
            k: 1);

        // One name after trimming means a refusal, as with ordinary spaces.
        Assert.False(trimmedToTheSameName.IsSuccess);
        Assert.Equal("TRAINING_EXAMPLE_ID_DUPLICATE", trimmedToTheSameName.ErrorCode);
    }

    // The boundary of normalisation, part two: names that differ in case or
    // in an invisible character that Trim does NOT remove are different lessons. Here
    // training must pass, not refuse: otherwise the check would silently widen
    // the contract to a case-insensitive one or to cleaning invisible characters.
    [Fact]
    public void IdsDifferingByCaseOrByNonTrimmedInvisibleCharacter_AreDifferentLessons()
    {
        // Case: Ordinal distinguishes "L" and "l", so these are two different names.
        var caseDiffers = TrainTwoLessons("Lesson-Alpha", "lesson-alpha");
        // The batch is accepted: a case-insensitive comparison does not apply here.
        Assert.True(caseDiffers.IsSuccess, caseDiffers.ErrorMessage);
        Assert.Equal(2, caseDiffers.Value!.Manifest.TrainingExampleCount);

        // The invisible zero-width character U+200B: char.IsWhiteSpace is false for it,
        // so Trim does NOT remove it and the names stay different.
        var zeroWidthDiffers = TrainTwoLessons("lesson-alpha​", "lesson-alpha");
        // The batch is accepted: this contract does not promise to clean invisible characters.
        Assert.True(zeroWidthDiffers.IsSuccess, zeroWidthDiffers.ErrorMessage);
        Assert.Equal(2, zeroWidthDiffers.Value!.Manifest.TrainingExampleCount);
    }

    // One and the same small set of two lessons under given names:
    // the lesson "alpha → A" and the lesson "beta → B".
    private static OperationResult<KnnLogicalUnit<string, string>> TrainTwoLessons(
        string firstId,
        string secondId)
    {
        // Training goes by the ordinary path, without any special settings.
        return KnnLogicalUnit<string, string>.Train(
            "unit-knn-identity-admission",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    firstId, "alpha", "A", ["ALPHA"], ["test-domain"], ["lesson-alpha"]),
                new LogicalKnnTrainingExample<string, string>(
                    secondId, "beta", "B", ["BETA"], ["test-domain"], ["lesson-beta"])
            ],
            input => input,
            vectorDimensions: 32,
            k: 1);
    }

    // One ordinary reading of the trained block on the given input.
    private static async Task<string> Ask(KnnLogicalUnit<string, string> unit, string input)
    {
        // The query repeats the training input; the query conditions are deliberately not passed,
        // so that the answer relies on the word layer, not on a hint in the features.
        var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-knn-identity-admission",
            "unit-knn-identity-admission",
            "test-classifier",
            "test-domain",
            input,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));

        // The reading must go through the ordinary result envelope.
        Assert.True(result.IsSuccess, result.ErrorMessage);
        // Only the answer itself is given out: it is what the calling check compares.
        return result.Value!.Output;
    }
}
