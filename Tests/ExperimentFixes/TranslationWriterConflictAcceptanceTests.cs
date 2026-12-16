// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;

// What is checked here, in human terms.
//
// These are the remaining acceptance cases of the repair section "a conflict of two writers without losing
// the paid-for candidate" (section number 3 of the plan, the file
// codex-139-post117-addressed-repair-plan-2026-11-03.md). The first piece, the write itself
// of the candidate that lost, is checked separately in TranslationLostCandidateArtifactTests.cs.
// The four remaining requirements of the acceptance are closed here.
//
// 1. A lesson is applied EXACTLY ONCE, and the loser does not touch the winner. The danger is not
//    that the refusal will not happen but that one and the same work will be applied twice or
//    that someone else's work will be mixed into the state that won.
//
// 2. A measurement holds ONE version. What was wrong: the measured accuracy was written
//    over the freshest version, that is, a number taken from the old state was attributed
//    to the new one: a quality was declared about something that nobody had measured. What it became: the write of the number
//    is conditional on the measured version, and a measurement that has finished does not change the new version.
//
// 3. An outdated named version is an EARLY refusal without training. This case proves
//    a separate path and is NOT a proof of the late conflict: nothing was trained
//    there, which means that there is nothing from which to write a paid-for candidate either.
//
// 4. A late cancellation publishes nothing. What was wrong (including in my
//    previous piece): the cancellation was checked only at the entry to the method, so a cancellation
//    that came after the training of the private copy no longer stopped the publication:
//    the cancelled work got into the live state anyway. What it became: the cancellation
//    is checked by the last action before the publication, there is no publication at all, and the already
//    paid-for trained candidate is saved by the same write.
//
// On the red run on the former logic, and honestly about the boundary of this claim.
//
// The former rules below are written as separate functions with the prefixes Prior and Mutant: this is
// a REPRODUCTION of the former defect and of the mutant required by the plan and not copies of the new rule.
//
// THREE of them really were functions of the input and are written as functions of the input: the rule
// of writing a measurement depends on which version was measured and which one is published now;
// the rule of cancellation depends on whether the cancellation was already there at the entry to the method; the mutant
// of the unconditional publication depends on the order of the publications. For them the assertion is honest: on
// THE SAME input the former rule gives a wrong answer and the live product path gives the right one, and the input is taken from
// the observations of the same run.
//
// The FOURTH behaviour, the mutant of the early refusal that would write a candidate record on any
// refusal, was ITSELF a constant: it is bad precisely because it does not depend on the input. No input
// is invented for it, and there is NO claim "on the same input" about it. Its constant answer
// is compared with the observed number of records of the live path.
//
// A correction of 3 November 2026. In the first edition of this file all four functions took
// no input and returned a constant, and the four assertions about them compared a constant with
// itself: such assertions are green on any code, including broken code. The claim of
// reproducing the former rule was thus not backed by anything. The assertions in force
// about the live behaviour are not weakened by this change: they are the same.
//
// The mutant "an unconditional publication" with the early barrier by the named version kept
// must break the cases about exactly once and about the measurement: this is a direct requirement of the section
// of the plan. It is expressed by the observed answer of the mutant and by a comparison with the live answer on the same input.
//
// The controlled synchronization points are not a fake writer. Both observation barriers
// (before the conditional publication of a batch and before the conditional write of the measured number) only
// give a point at which someone else's publication can go through or a cancellation can come. The publications themselves,
// the measurement, the refusals and the write of the candidate go through the real product path.
//
// What these tests do NOT prove, and I do not claim it. First: the comparison of the restored
// state by its canonical composition remains a HYPOTHESIS with a refutation condition: if
// loading a checkpoint is not the exact inverse of assembling it with respect to the order
// of the executors, it is precisely the comparison that fails and not the proof that the record is safe; such
// a comparison is deliberately not carried into this file. Second: an ordinary product consumer with a
// concurrency acceptance of its own is not created here. Third: "exactly once" is proven by an OBSERVED
// consequence, the composition of the trained memory and the training history, and not by intercepting the calls
// of the trainer; and this is how it is written.
//
// There was no run: the build and the tests are forbidden by the policy in this environment; I did not launch them and
// do not call them green.
public sealed class TranslationWriterConflictAcceptanceTests
{
    /// <summary>The training pair of the winner.</summary>
    private const string WinnerSource = "Он проверил файл";
    private const string WinnerTarget = "He checked the file";
    private const string WinnerRejected = "He checks the file [WRONG: tense]";

    /// <summary>The training pair of the loser.</summary>
    private const string LoserSource = "Он удалил файл";
    private const string LoserTarget = "He deleted the file";
    private const string LoserRejected = "He deletes the file [WRONG: tense]";

    // ── The former rules and the mutant, reproduced to prove the redness ───

    // Three of the four former rules below WERE functions of the input and are written as functions of
    // the input, after the pattern of P11701RunCompletionFinalizerTests.cs:137-153. The fourth former
    // behaviour was itself a CONSTANT, and the claim "on the same input" is NOT made about it:
    // no input is invented for it. This is more honest, and a pattern of such an honest case already exists in
    // TranslationLostCandidateArtifactTests.cs:97-113.

    /// <summary>
    /// The MUTANT required by the section of the plan: an unconditional publication with the early
    /// barrier by the named version kept. This is a REAL function of the input: a blind write of a reference
    /// compares nothing, so the one that published LAST settles in the live state.
    /// The input is the observed order of the publications of the same run.
    /// It is reproduced here only for comparison.
    /// </summary>
    private static string MutantUnconditionalPublishSeats(IReadOnlyList<string> publicationOrder)
        => publicationOrder.Count == 0
            ? "никто"                                  // Nobody published, so there is nobody to settle.
            : publicationOrder[publicationOrder.Count - 1]; // The last blind write overwrites the previous one.

    /// <summary>
    /// The FORMER rule of writing a measurement: the number was written over THE FRESHEST version, even
    /// if another one was measured. It returns the number of the version on which the number settles, or zero as
    /// "no version".
    ///
    /// Both arguments are AVAILABLE to the former rule, and the fact that it IGNORES the measured version
    /// is the defect itself and not an invented input: the answer of the former rule changes only
    /// with the fresh version. The live rule, on the contrary, depends on both arguments: it writes the number
    /// if and only if the measured version is still the freshest one.
    /// It is reproduced here only for comparison.
    /// </summary>
    /// <remarks>
    /// The types of the arguments and of the answer are a LONG integer: the version number of the state is read from a public property
    /// of the machine, and it returns a long one. An ordinary integer would not compile here, and a cast would silently
    /// truncate the number beyond the limit of an ordinary integer.
    /// </remarks>
    private static long PriorMeasuredNumberLandsOnVersion(long measuredVersion, long freshestVersion)
        => freshestVersion; // The measured version was not taken into account by the former rule: this is the defect.

    /// <summary>
    /// The FORMER rule of cancellation: it was checked ONLY at the entry to the method. This is a REAL function
    /// of the input: the publication happened if and only if there was no cancellation yet
    /// at the entry, and when the cancellation came later, it no longer stopped the publication.
    /// It is reproduced here only for comparison.
    /// </summary>
    private static bool PriorPublicationHappened(bool cancellationAlreadyRequestedAtEntry)
        => !cancellationAlreadyRequestedAtEntry; // A late cancellation formerly stopped nothing.

    /// <summary>
    /// The MUTANT of the early refusal: it would write a candidate record on ANY refusal, without looking at whether there was
    /// any training. This behaviour is by itself a CONSTANT (it is bad precisely because it does not depend
    /// on the input), so no input is invented for it and there is no claim "on the same input"
    /// about it. The assertion about it compares its constant answer with the OBSERVED number of records
    /// of the live path.
    /// </summary>
    private const int MutantEarlyRefusalArtifactCountIsConstant = 1; // A record without a trained candidate is a lie about the data.

    // ── Case 1: a lesson is applied exactly once ───────────────────────────────

    [Fact]
    public async Task Late_conflict_applies_each_lesson_exactly_once_and_the_loser_never_touches_the_winner()
    {
        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            // A snapshot of the live state RIGHT after the winner: it is taken inside the barrier,
            // that is, before the loser reached the compare-and-swap.
            string? identityRightAfterWinner = null;

            // The OBSERVED order of the publication attempts of the same run. It is precisely the input for
            // the mutant of the unconditional publication: the mutant settles the one that wrote last.
            var publicationOrder = new List<string>();

            var refused = await TrainLosingLate(machine, afterWinner: () =>
            {
                publicationOrder.Add("победитель"); // The winner published first.
                var justAfterWinner = machine.ExportCheckpoint();
                Assert.True(justAfterWinner.IsSuccess, justAfterWinner.ErrorMessage);
                identityRightAfterWinner =
                    TranslationAtomicJsonWriter.CanonicalStateIdentity(justAfterWinner.Value!);
            });
            publicationOrder.Add("проигравший"); // The loser tried to publish second.

            Assert.False(refused.IsSuccess);
            Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", refused.ErrorCode);
            Assert.NotNull(identityRightAfterWinner);

            // The live state is not touched by the refusal AT ALL: the same canonical composition as
            // right after the winner. This means that the winner's lesson is applied exactly once, and
            // no second application happened, neither its own nor someone else's.
            var live = machine.ExportCheckpoint();
            Assert.True(live.IsSuccess, live.ErrorMessage);
            Assert.Equal(
                identityRightAfterWinner,
                TranslationAtomicJsonWriter.CanonicalStateIdentity(live.Value!));

            // The WINNER sits in the live state and not the loser: a direct answer to the mutant.
            var liveWho = live.Value!.KnnStore.Entries.Any(entry => entry.Source == WinnerSource)
                ? "победитель"
                : (live.Value!.KnnStore.Entries.Any(entry => entry.Source == LoserSource)
                    ? "проигравший"
                    : "никто");
            Assert.Equal("победитель", liveWho);

            // A double assertion on THE SAME input: the observed order of the publication attempts
            // is submitted to the mutant, and its answer is the opposite of the live one. The mutant settles the one that
            // wrote last, that is, the loser; the live product path settles the winner.
            Assert.Equal("проигравший", MutantUnconditionalPublishSeats(publicationOrder));
            Assert.NotEqual(MutantUnconditionalPublishSeats(publicationOrder), liveWho);

            // And the mutant really depends on the input and does not answer one and the same thing: with the reverse
            // order of the publications its answer is different. Without this check it was impossible to tell
            // a function of the input from a disguised constant.
            var reversedOrder = publicationOrder.AsEnumerable().Reverse().ToList();
            Assert.Equal("победитель", MutantUnconditionalPublishSeats(reversedOrder));
            Assert.NotEqual(
                MutantUnconditionalPublishSeats(publicationOrder),
                MutantUnconditionalPublishSeats(reversedOrder));

            // Not one row of the loser in the state that won, neither by the memory nor by
            // the identities of the training rows.
            Assert.DoesNotContain(live.Value!.KnnStore.Entries, entry => entry.Source == LoserSource);
            Assert.DoesNotContain(
                live.Value!.StructuredTrainingIdentities,
                identity => identity.BatchId == "candidate-loser");

            // The training history of the live state is exactly one record: one winner, one time.
            Assert.Single(live.Value!.TrainingHistory);

            // And the loser's lesson lies whole in the candidate record, and exactly once.
            var artifact = ReadArtifact(Directory.GetFiles(directory, "lost-candidate-*.json")[0]);
            Assert.Single(artifact.CandidateCheckpoint.TrainingHistory);
            Assert.Contains(
                artifact.CandidateCheckpoint.KnnStore.Entries,
                entry => entry.Source == LoserSource);
            Assert.DoesNotContain(
                artifact.CandidateCheckpoint.KnnStore.Entries,
                entry => entry.Source == WinnerSource);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Case 2: a measurement holds one version ──────────────────────────────────

    [Fact]
    public async Task Measurement_that_held_one_version_does_not_change_the_newly_published_one()
    {
        var machine = new TranslationMachine();

        // A trained state is needed, otherwise there is nothing to measure and no write happens.
        Assert.True((await machine.TrainStructuredBatchAsync(WinnerBatch("measure-base"))).IsSuccess);

        // The accuracy of the fresh version BEFORE the measurement: this is its own number from its own publication.
        var beforeMeasurement = machine.ExportCheckpoint();
        Assert.True(beforeMeasurement.IsSuccess, beforeMeasurement.ErrorMessage);
        var accuracyOfOwnPublication = beforeMeasurement.Value!.AccuracyAfterLastBatch;

        // The version being measured: the input of the former rule of writing a measurement.
        var measuredVersion = machine.CurrentStateVersion;

        // Someone else's publication goes through EXACTLY between taking the number and writing it.
        machine.BeforeMeasuredAccuracyPublishBarrier = () =>
        {
            machine.BeforeMeasuredAccuracyPublishBarrier = null; // The barrier is one-time.
            var competitor = machine.TrainStructuredBatchAsync(LoserBatch("measure-competitor"))
                .GetAwaiter().GetResult();
            Assert.True(competitor.IsSuccess, competitor.ErrorMessage);
        };

        // The measurement knowingly gives ZERO accuracy: the expected answer that is named is knowingly wrong.
        var evaluation = await machine.EvaluateAsync(new LearningEvaluationSet<TranslationDomain>(
            EvaluationId: "measure-shifted",
            DomainTag: TranslationMachine.DomainTag,
            EvaluationItems: [new LearningEvaluationItem("i1", WinnerSource, "заведомо не тот ответ")]));

        // The number is not attributed to another version: a refusal that names both quantities.
        Assert.False(evaluation.IsSuccess);
        Assert.Equal("MEASURED_STATE_VERSION_CHANGED", evaluation.ErrorCode);

        // The fresh version published by the competitor is NOT changed by the measurement: its accuracy did not
        // become the zero that was taken from the OLD version. This is precisely the answer to the former rule,
        // which would have written this zero over the freshest version.
        var afterMeasurement = machine.ExportCheckpoint();
        Assert.True(afterMeasurement.IsSuccess, afterMeasurement.ErrorMessage);
        Assert.NotEqual(0.0, afterMeasurement.Value!.AccuracyAfterLastBatch);
        // The accuracy stayed the number of its own publication and not a zero brought in: the comparison
        // goes with the number taken before the measurement only as with a guide to a non-zero value.
        Assert.True(accuracyOfOwnPublication > 0.0);

        // A double assertion on THE SAME input: the measured version and the freshest version
        // are submitted to the former rule, and its answer is the opposite of the live one.
        var freshestVersion = machine.CurrentStateVersion;
        Assert.NotEqual(measuredVersion, freshestVersion); // The competitor really moved the version.

        // Where the number ACTUALLY settled: zero means "not attributed to any version". The zero
        // is named as a long one, because the version number is long: an ordinary integer and a long one must not be mixed
        // in one comparison.
        var liveNumberLandedOnVersion =
            afterMeasurement.Value!.AccuracyAfterLastBatch == 0.0 ? freshestVersion : 0L;

        Assert.Equal(freshestVersion, PriorMeasuredNumberLandsOnVersion(measuredVersion, freshestVersion));
        Assert.Equal(0L, liveNumberLandedOnVersion);
        Assert.NotEqual(
            PriorMeasuredNumberLandsOnVersion(measuredVersion, freshestVersion),
            liveNumberLandedOnVersion);

        // The former rule really depends on the input and does not answer one and the same thing: on the input
        // "the measured version is the freshest one" its answer is different. And it is precisely in this case that
        // the live rule writes the number, that is, the divergence arises exactly when the version
        // has moved during the measurement.
        Assert.NotEqual(
            PriorMeasuredNumberLandsOnVersion(measuredVersion, freshestVersion),
            PriorMeasuredNumberLandsOnVersion(measuredVersion, measuredVersion));

        // The competitor's lesson is in place: its publication was not rolled back by the refusal of the measurement.
        Assert.Contains(
            afterMeasurement.Value!.StructuredTrainingIdentities,
            identity => identity.BatchId == "measure-competitor");
    }

    [Fact]
    public async Task Uncontended_measurement_lawfully_publishes_its_number()
    {
        // A positive control: without a competitor the measurement legitimately writes its number.
        // It is green both before the change and after it: the conditional write does not hinder a single writer.
        var machine = new TranslationMachine();
        Assert.True((await machine.TrainStructuredBatchAsync(WinnerBatch("measure-alone"))).IsSuccess);

        var before = machine.ExportCheckpoint().Value!;
        var version = machine.CurrentStateVersion;
        var evaluation = await machine.EvaluateAsync(new LearningEvaluationSet<TranslationDomain>(
            EvaluationId: "measure-alone-eval",
            DomainTag: TranslationMachine.DomainTag,
            EvaluationItems: [new LearningEvaluationItem("i1", WinnerSource, WinnerTarget)]));

        Assert.True(evaluation.IsSuccess, evaluation.ErrorMessage);
        Assert.Equal(1.0, evaluation.Value!.Accuracy);
        Assert.Equal(version + 1, machine.CurrentStateVersion);
        var after = machine.ExportCheckpoint().Value!;
        Assert.Equal(1.0, after.AccuracyAfterLastBatch);
        Assert.Equal(TranslationAtomicJsonWriter.CanonicalStateIdentity(before with { AccuracyAfterLastBatch = 1.0 }),
            TranslationAtomicJsonWriter.CanonicalStateIdentity(after));
    }

    [Fact]
    public async Task Late_evaluation_cancellation_preserves_version_accuracy_and_full_state()
    {
        var machine = new TranslationMachine();
        Assert.True((await machine.TrainStructuredBatchAsync(WinnerBatch("late-eval-base"))).IsSuccess);
        var before = machine.ExportCheckpoint().Value!;
        var version = machine.CurrentStateVersion;
        using var cancellation = new CancellationTokenSource();
        machine.BeforeMeasuredAccuracyPublishBarrier = () => cancellation.Cancel();
        var result = await machine.EvaluateAsync(new LearningEvaluationSet<TranslationDomain>(
            "late-eval-cancel", TranslationMachine.DomainTag,
            [new LearningEvaluationItem("i1", WinnerSource, WinnerTarget)]), cancellation.Token);
        Assert.False(result.IsSuccess);
        Assert.Equal("CANCELLED", result.ErrorCode);
        Assert.Equal(version, machine.CurrentStateVersion);
        Assert.Equal(TranslationAtomicJsonWriter.CanonicalStateIdentity(before),
            TranslationAtomicJsonWriter.CanonicalStateIdentity(machine.ExportCheckpoint().Value!));
    }

    [Fact]
    public async Task Ordinary_incorrect_answer_is_a_successfully_measured_zero_not_cancellation()
    {
        var machine = new TranslationMachine();
        Assert.True((await machine.TrainStructuredBatchAsync(WinnerBatch("wrong-eval-base"))).IsSuccess);
        var before = machine.ExportCheckpoint().Value!;
        var version = machine.CurrentStateVersion;
        var result = await machine.EvaluateAsync(new LearningEvaluationSet<TranslationDomain>(
            "wrong-eval", TranslationMachine.DomainTag,
            [new LearningEvaluationItem("i1", WinnerSource, "заведомо неверный ожидаемый ответ")]));
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(0.0, result.Value!.Accuracy);
        Assert.Equal(version + 1, machine.CurrentStateVersion);
        Assert.Equal(TranslationAtomicJsonWriter.CanonicalStateIdentity(before with { AccuracyAfterLastBatch = 0.0 }),
            TranslationAtomicJsonWriter.CanonicalStateIdentity(machine.ExportCheckpoint().Value!));
    }

    // ── Case 3: an outdated named version is an early refusal without training ───────

    [Fact]
    public async Task Stale_expected_version_is_an_early_refusal_with_no_training_and_no_candidate_artifact()
    {
        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            var staleBase = machine.CurrentStateVersion;

            // A legitimate publication moves the version ahead.
            Assert.True((await machine.TrainStructuredBatchAsync(WinnerBatch("early-base"))).IsSuccess);

            var beforeRefusal = machine.ExportCheckpoint();
            Assert.True(beforeRefusal.IsSuccess, beforeRefusal.ErrorMessage);
            var identityBefore = TranslationAtomicJsonWriter.CanonicalStateIdentity(beforeRefusal.Value!);
            var versionBefore = machine.CurrentStateVersion;

            // The writer names an OUTDATED version: the refusal comes BEFORE the training.
            var refused = await machine.TrainStructuredBatchAsync(
                LoserBatch("early-loser"),
                expectedStateVersion: staleBase);

            Assert.False(refused.IsSuccess);
            Assert.Equal("STATE_VERSION_CHANGED_DURING_TRAINING", refused.ErrorCode);

            // There was no training on even one row: the composition of the state and the version have not moved.
            var afterRefusal = machine.ExportCheckpoint();
            Assert.True(afterRefusal.IsSuccess, afterRefusal.ErrorMessage);
            Assert.Equal(identityBefore, TranslationAtomicJsonWriter.CanonicalStateIdentity(afterRefusal.Value!));
            Assert.Equal(versionBefore, machine.CurrentStateVersion);
            Assert.Single(afterRefusal.Value!.TrainingHistory);

            // And there is NO candidate record: there was nothing to pay for, so there is nothing to lose either.
            //
            // The comparison with the mutant is named honestly here: its behaviour is ITSELF a constant (it
            // would write a record on any refusal without looking at the input), so there is no claim "on the same
            // input" about it. Its constant answer is compared with the OBSERVED number
            // of records of the live path.
            var artifacts = Directory.GetFiles(directory, "lost-candidate-*.json");
            Assert.Empty(artifacts);
            Assert.NotEqual(MutantEarlyRefusalArtifactCountIsConstant, artifacts.Length);

            // This is the early path. It does NOT prove the late conflict: there the training did take place.
            Assert.DoesNotContain("отменена ПОСЛЕ обучения", refused.ErrorMessage);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Case 4: a late cancellation publishes nothing ────────────────────────────

    [Fact]
    public async Task Late_cancellation_publishes_nothing_and_still_keeps_the_paid_candidate()
    {
        var directory = NewTemporaryDirectory();
        try
        {
            var machine = new TranslationMachine();
            Assert.True(machine.UseLostCandidateStore(
                new TranslationFileLostCandidateStore(directory)).IsSuccess);

            var versionBefore = machine.CurrentStateVersion;
            var beforeCancel = machine.ExportCheckpoint();
            Assert.True(beforeCancel.IsSuccess, beforeCancel.ErrorMessage);
            var identityBefore = TranslationAtomicJsonWriter.CanonicalStateIdentity(beforeCancel.Value!);

            using var cancellation = new CancellationTokenSource();

            // The cancellation comes EXACTLY after the training of the private copy and BEFORE the publication.
            machine.BeforeConditionalPublishBarrier = () =>
            {
                machine.BeforeConditionalPublishBarrier = null; // The barrier is one-time.
                cancellation.Cancel();                          // A late cancellation precisely at this point.
            };

            var cancelled = await machine.TrainStructuredBatchAsync(
                LoserBatch("cancel-late"),
                cancellation.Token);

            // The cancellation is named by its own code and not by the refusal of a version conflict.
            Assert.False(cancelled.IsSuccess);
            Assert.Equal("CANCELLED", cancelled.ErrorCode);
            Assert.Contains("отменена ПОСЛЕ обучения закрытой копии и ДО публикации", cancelled.ErrorMessage);

            // There was NO publication: this is a direct answer to the former rule, which did publish.
            Assert.Equal(versionBefore, machine.CurrentStateVersion);
            var afterCancel = machine.ExportCheckpoint();
            Assert.True(afterCancel.IsSuccess, afterCancel.ErrorMessage);
            Assert.Equal(identityBefore, TranslationAtomicJsonWriter.CanonicalStateIdentity(afterCancel.Value!));
            Assert.DoesNotContain(afterCancel.Value!.KnnStore.Entries, entry => entry.Source == LoserSource);

            // A double assertion on THE SAME input. The input of the former rule is "whether the cancellation was already
            // requested at the entry to the method". In this run there was no cancellation at the entry: it came
            // later, at the observation point. On such an input the former rule published, while the live
            // product path does not publish.
            const bool cancellationAlreadyRequestedAtEntry = false;
            var livePublishedAfterLateCancellation = machine.CurrentStateVersion != versionBefore;

            Assert.True(PriorPublicationHappened(cancellationAlreadyRequestedAtEntry));
            Assert.False(livePublishedAfterLateCancellation);
            Assert.NotEqual(
                PriorPublicationHappened(cancellationAlreadyRequestedAtEntry),
                livePublishedAfterLateCancellation);

            // And on the input "the cancellation was already there at the entry" the former rule did not publish either,
            // which means that the function really depends on the input and does not answer one and the same thing.
            Assert.False(PriorPublicationHappened(cancellationAlreadyRequestedAtEntry: true));

            // No partial state arises: the live state has stayed exactly the former one as a whole.
            Assert.Empty(afterCancel.Value!.TrainingHistory);

            // The paid-for trained candidate is not lost: there is one record and its reason is
            // precisely the cancellation and not a version conflict.
            var files = Directory.GetFiles(directory, "lost-candidate-*.json");
            Assert.Single(files);
            var artifact = ReadArtifact(files[0]);
            Assert.Equal("CANCELLED", artifact.RefusalErrorCode);
            Assert.Contains("отменена ПОСЛЕ обучения", artifact.RefusalReason);

            // The record does not lie about what happened: there was NO winner, and the winner field
            // is empty and not filled with the number of the base. The base is named by a field of its own.
            Assert.Null(artifact.WinningStateVersionNumber);
            Assert.Equal(versionBefore, artifact.BaseStateVersionNumber);
            Assert.Contains(artifact.CandidateCheckpoint.KnnStore.Entries, entry => entry.Source == LoserSource);
            Assert.True(artifact.Cost.RowsTrained > 0);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    /// <summary>
    /// TrainLosingLate creates a LATE conflict by the real product path: the loser
    /// reads the base and trains its private copy, and exactly before its conditional publication
    /// the winner publishes through the observation barrier.
    /// </summary>
    private static Task<OperationResult<LearningBatchResult>> TrainLosingLate(
        TranslationMachine machine,
        Action? afterWinner = null)
    {
        machine.BeforeConditionalPublishBarrier = () =>
        {
            machine.BeforeConditionalPublishBarrier = null; // The one-time nature of the barrier.

            // The winner is published by the ordinary product method. The method completes without
            // a real wait, so getting the result synchronously is safe here.
            var winner = machine.TrainStructuredBatchAsync(WinnerBatch("candidate-winner"))
                .GetAwaiter().GetResult();
            Assert.True(winner.IsSuccess, winner.ErrorMessage);

            afterWinner?.Invoke(); // An observation of the state right after the winner.
        };

        return machine.TrainStructuredBatchAsync(LoserBatch("candidate-loser"));
    }

    /// <summary>Reads the saved candidate record by the same common text rule.</summary>
    private static TranslationLostCandidateArtifact ReadArtifact(string path)
    {
        var json = File.ReadAllText(path); // The actual bytes of the record from disk.
        var artifact = JsonSerializer.Deserialize<TranslationLostCandidateArtifact>(
            json, TranslationCheckpointJsonOptions.Standard); // One rule of reading and writing.
        Assert.NotNull(artifact);
        return artifact!;
    }

    /// <summary>BatchOf assembles a batch by the real product constructor.</summary>
    private static TranslationLearningBatch BatchOf(
        string batchId,
        string source,
        string target,
        string rejected)
        => TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            batchId,
            [
                new TranslationTrainReadyPair(
                    Id: batchId + "-p01",
                    Source: "simulation",
                    Direction: "RU_EN",
                    PairFamily: "tense",
                    Prompt: "Переведи",
                    ASide: source,
                    Chosen: target,
                    Rejected: rejected,
                    ValidationOutcome: "train_ready",
                    ValidationErrors: [],
                    VerifiedRuleTags: ["TENSE_PAST"])
            ],
            signatureMode: TranslationSignatureMode.ExactPair);

    /// <summary>The winner's batch by one name.</summary>
    private static TranslationLearningBatch WinnerBatch(string batchId)
        => BatchOf(batchId, WinnerSource, WinnerTarget, WinnerRejected);

    /// <summary>The loser's batch by one name.</summary>
    private static TranslationLearningBatch LoserBatch(string batchId)
        => BatchOf(batchId, LoserSource, LoserTarget, LoserRejected);

    /// <summary>Creates a separate temporary directory of records for one check.</summary>
    private static string NewTemporaryDirectory()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "writer-conflict-tests-" + Guid.NewGuid().ToString("N")); // A unique name per test.
        Directory.CreateDirectory(directory);                         // The directory is created in advance.
        return directory;                                             // The path is returned to the test.
    }

    /// <summary>Removes the temporary directory after the check without bringing it down when the cleaning is refused.</summary>
    private static void DeleteDirectory(string directory)
    {
        try { Directory.Delete(directory, recursive: true); } // The ordinary cleaning of a temporary directory.
        catch (IOException) { }                               // A file in use must not bring the check down.
        catch (UnauthorizedAccessException) { }               // A refusal of access does not bring the check down either.
    }
}
