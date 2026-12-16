// Contract checks of the transfer card for repair after a collision
// (docs/plans/replanning-possible-diffs/fixes-based-on-experiments/59-collision-repair-transfer.md).
// ALL SIX contract cases of its table of targeted checks are closed, lines 246-251.
// Below, the explanation of the case of line 250 comes first, it was written first; the explanation
// of the other five stands at the method of each.
//
// The model expense in all six cases: 0 forward passes, 0 backward passes,
// 0 optimizer updates, 0 weight loads, no model is created at all
// (a requirement of the card, line 242).
//
// What this means in human terms. The repair of the trainer's damaged memory goes as a stage
// of ten correcting lessons. Between the lessons the permit to change the model may be
// revoked. If it was revoked before the first lesson, there are zero completed lessons. If after
// the first one, exactly one is completed, and the stage remains PARTIAL. Neither the one nor the other
// must be marked "completed": otherwise the report will claim a repair that did not happen.
//
// The card's requirement for the proof (line 72): four files made by hand
// are NOT ENOUGH. The same controller by which the training capture
// counts completions must be called, with a permit callback passed to it that refuses BEFORE
// the first success and AFTER one success. Therefore the facts in this check come from
// the real product controller of a series of lessons, while the expectations are written out by hand
// by the contract of the card next to the source.
//
// Which controller is taken and why precisely it. This is the owner of a series of lessons at the seam of
// training step execution: the file 14.ContinuousLearning/Training/SupervisedTrainingExecution.cs,
// the default body of the method ExecuteSeries of the interface ISupervisedTrainingStepExecutor,
// lines 223-295. It takes the permit BEFORE EVERY lesson (line 241), holds it during
// the lesson and releases it only after the lesson is fully completed, and on
// a refused permit it interrupts the series with a throw and NEVER returns a short array.
// In the product the same controller is used by the training loop of continuous learning
// (14.ContinuousLearning/Training/IncrementalTrainer.cs, lines 880-904), which passes
// exactly such a permit callback.
//
// A REPLACEMENT, named honestly. The card's literal controller lives in the directory of the experimental
// test benches, which is forbidden to this work, so the product owner of the series with
// the same invariant is taken. This check does NOT prove the behaviour of the training capture itself on
// the experiment bench and does not close the transfer of the bench to this controller.
//
// The model expense: 0 forward passes, 0 backward passes, 0 optimizer updates,
// 0 weight loads, no model is created at all. The training session is not passed to the default
// body (a null reference is passed), and this is safe: in lines 223-295 there is not
// a single access to its fields, the session only goes further to the lesson executor.
// The lesson executor here is a test one: it returns a finite loss and does not call
// the native trainer.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text;
using ContinuousLearning;
using TensorCore.Layers;
using Xunit;
using Xunit.Abstractions;

// Namespace aliases instead of an ordinary using: in this assembly names like
// DpoPair are declared in several layers at once, and an alias at one stroke removes
// the ambiguity and shows in every line to which layer the owner belongs.
using Logical = AgentInfrastructure.Logical;
using DpoAdmission = DPO.Models;
using Native = TransformerModel;

/// <summary>
/// One contract case of the card: an incomplete or absent receipt of a repair
/// stage does not turn into "completed". The facts are taken from the real product
/// owner of a series of lessons, the expectations are written out by hand by the contract of the card.
/// </summary>
public sealed class CollisionRepairLearningTests(ITestOutputHelper output)
{
    /// <summary>
    /// The declared budget of the correcting stage: ten completed updates
    /// (the card, the expense table, line 209, and the contract case of the stage budget,
    /// line 248). Written out by hand, the mechanism is not asked.
    /// </summary>
    private const int DeclaredStageBudgetUpdates = 10;

    /// <summary>
    /// The declared budget of the untouched stage: zero completed updates (the card,
    /// the expense table, lines 209-211, and the contract case of the stage budget, line 248).
    /// Written out by hand, the mechanism is not asked.
    /// </summary>
    private const int DeclaredUntreatedStageBudgetUpdates = 0;

    /// <summary>
    /// The card's expectation when the permit is refused BEFORE the first success: zero completed
    /// lessons (the card, line 72).
    /// </summary>
    private const int ExpectedCompletedWhenRefusedBeforeFirstLesson = 0;

    /// <summary>
    /// The card's expectation when the permit is refused AFTER one success: exactly one
    /// lesson is completed, the stage is partial, not "after ten" (the card, line 72).
    /// </summary>
    private const int ExpectedCompletedWhenRefusedAfterOneLesson = 1;

    /// <summary>
    /// A refusal BEFORE the first success: the permit is requested once and rejected once.
    /// </summary>
    private const int ExpectedPermitRequestsWhenRefusedBeforeFirstLesson = 1;

    /// <summary>
    /// A refusal AFTER one success: the permit is requested twice, issued before the first
    /// lesson and rejected before the second.
    /// </summary>
    private const int ExpectedPermitRequestsWhenRefusedAfterOneLesson = 2;

    /// <summary>
    /// An absent terminal record, an incomplete stage and mismatched
    /// identifications do not turn into "completed" (the card, the table of targeted
    /// checks, line 250).
    ///
    /// Three runs of one and the same product controller of a series: the permit refused before
    /// the first lesson, the permit refused after one lesson and a positive control without
    /// a refusal. The first two must remain incomplete, the third is the only one
    /// that has the right to be called completed.
    /// </summary>
    [Fact]
    public void PartialOrMissingReceiptCannotBeMarkedComplete()
    {
        // The material of the stage: ten lessons of the declared budget.
        var series = CollisionRepairStageControl.BuildRepairSeries(DeclaredStageBudgetUpdates);

        // The material must carry exactly the declared budget, otherwise the wrong stage would be checked.
        Assert.Equal(DeclaredStageBudgetUpdates, series.Count);

        // Run one: the permit is rejected at the very first request, that is, BEFORE the first success.
        var refusedBeforeFirstLesson = CollisionRepairStageControl.RunStage(series, 1);

        // Run two: the permit is issued before the first lesson and rejected before the second.
        var refusedAfterOneLesson = CollisionRepairStageControl.RunStage(series, 2);

        // Run three, the positive control: the permit is not rejected even once.
        var completedStage = CollisionRepairStageControl.RunStage(series, null);

        // The actual values are printed to the run log BEFORE the assertions.
        output.WriteLine(
            "Отказ права ДО первого урока: завершено "
            + $"{refusedBeforeFirstLesson.CompletedLessons}, запросов права "
            + $"{refusedBeforeFirstLesson.PermitRequests}, освобождений права "
            + $"{refusedBeforeFirstLesson.PermitReleases}, терминальная запись "
            + $"{refusedBeforeFirstLesson.TerminalLossesReturned}, опознание отказа "
            + $"{refusedBeforeFirstLesson.RecordedRefusalIdentity}, видел сессию "
            + $"{refusedBeforeFirstLesson.SawNonNullSession}");
        output.WriteLine(
            "Отказ права ПОСЛЕ одного урока: завершено "
            + $"{refusedAfterOneLesson.CompletedLessons}, запросов права "
            + $"{refusedAfterOneLesson.PermitRequests}, освобождений права "
            + $"{refusedAfterOneLesson.PermitReleases}, терминальная запись "
            + $"{refusedAfterOneLesson.TerminalLossesReturned}, опознание отказа "
            + $"{refusedAfterOneLesson.RecordedRefusalIdentity}, видел сессию "
            + $"{refusedAfterOneLesson.SawNonNullSession}");
        output.WriteLine(
            "Без отказа права: завершено "
            + $"{completedStage.CompletedLessons}, запросов права "
            + $"{completedStage.PermitRequests}, освобождений права "
            + $"{completedStage.PermitReleases}, терминальная запись "
            + $"{completedStage.TerminalLossesReturned}, потерь в терминальной записи "
            + $"{completedStage.TerminalLossCount}, опознание отказа "
            + $"{completedStage.RecordedRefusalIdentity}, видел сессию "
            + $"{completedStage.SawNonNullSession}");

        // A refusal BEFORE the first success: zero completed lessons, as the card requires.
        Assert.Equal(
            ExpectedCompletedWhenRefusedBeforeFirstLesson,
            refusedBeforeFirstLesson.CompletedLessons);

        // There was an attempt nevertheless: the permit was requested once.
        Assert.Equal(
            ExpectedPermitRequestsWhenRefusedBeforeFirstLesson,
            refusedBeforeFirstLesson.PermitRequests);

        // Zero permit releases: no permit was issued, so there was nothing to drain either.
        Assert.Equal(0, refusedBeforeFirstLesson.PermitReleases);

        // There is no terminal record of the stage: the controller was interrupted by a throw, not by a short array.
        Assert.False(refusedBeforeFirstLesson.TerminalLossesReturned);

        // The identification of the refusal is precisely a refused permit, not a general training failure.
        Assert.Equal(
            CollisionRepairStageControl.PermitRefusedIdentity,
            refusedBeforeFirstLesson.RecordedRefusalIdentity);

        // The main consequence: such a stage must not be marked completed.
        Assert.False(
            CollisionRepairStageControl.MayBeMarkedComplete(
                refusedBeforeFirstLesson,
                DeclaredStageBudgetUpdates));

        // A refusal AFTER one success: exactly one lesson is completed.
        Assert.Equal(
            ExpectedCompletedWhenRefusedAfterOneLesson,
            refusedAfterOneLesson.CompletedLessons);

        // There are two permit requests: the issue before the first lesson and the refusal before the second.
        Assert.Equal(
            ExpectedPermitRequestsWhenRefusedAfterOneLesson,
            refusedAfterOneLesson.PermitRequests);

        // There is one permit release, and it equals the number of completed lessons: the count
        // of completions belongs to the state AFTER the performed step, because the permit
        // is released only after the lesson is fully completed.
        Assert.Equal(
            refusedAfterOneLesson.CompletedLessons,
            refusedAfterOneLesson.PermitReleases);

        // An attempt and a completion are different numbers, and this is the very difference that
        // the card requires: two permit requests against one completed lesson.
        Assert.NotEqual(
            refusedAfterOneLesson.PermitRequests,
            refusedAfterOneLesson.CompletedLessons);

        // The stage is partial: one completion does not equal the declared budget of ten.
        Assert.NotEqual(
            DeclaredStageBudgetUpdates,
            refusedAfterOneLesson.CompletedLessons);

        // There is again no terminal record: an interrupted series does not create one.
        Assert.False(refusedAfterOneLesson.TerminalLossesReturned);

        // The identification of the refusal is preserved as its own, not replaced by a general failure code.
        Assert.Equal(
            CollisionRepairStageControl.PermitRefusedIdentity,
            refusedAfterOneLesson.RecordedRefusalIdentity);

        // The main consequence: the label "after ten" is not due to such a stage.
        Assert.False(
            CollisionRepairStageControl.MayBeMarkedComplete(
                refusedAfterOneLesson,
                DeclaredStageBudgetUpdates));

        // The positive control, otherwise the check would always turn red and would distinguish
        // nothing: without a refused permit there is a terminal record.
        Assert.True(completedStage.TerminalLossesReturned);

        // The terminal record has exactly one loss per lesson of the declared budget.
        Assert.Equal(DeclaredStageBudgetUpdates, completedStage.TerminalLossCount);

        // There are exactly ten completed lessons.
        Assert.Equal(DeclaredStageBudgetUpdates, completedStage.CompletedLessons);

        // There are also ten permit releases: the draining matched the number of completions.
        Assert.Equal(
            completedStage.CompletedLessons,
            completedStage.PermitReleases);

        // There was no refusal, so the refusal identification is empty.
        Assert.Equal(
            CollisionRepairStageControl.NoRefusalIdentity,
            completedStage.RecordedRefusalIdentity);

        // And only such a stage does the card's rule allow to be marked completed.
        Assert.True(
            CollisionRepairStageControl.MayBeMarkedComplete(
                completedStage,
                DeclaredStageBudgetUpdates));

        // The model expense is zero in all three runs: the controller never once needed the training
        // session, so there was neither a model, nor an optimizer, nor a trainer here.
        Assert.False(refusedBeforeFirstLesson.SawNonNullSession);
        Assert.False(refusedAfterOneLesson.SawNonNullSession);
        Assert.False(completedStage.SawNonNullSession);
    }

    /// <summary>
    /// The checksum and the ordered rows match the FROZEN description, not
    /// the actual schedule of lessons (the card, the table of targeted checks, line 246).
    ///
    /// What this means in human terms. The restore check has a frozen
    /// fixture: one file with a declared size and a declared fingerprint and four
    /// task rows in a declared reading order. The repair, however, feeds the trainer ONE
    /// text of the target row ten times in a row. If the description is replaced with the actual
    /// schedule, the fixture "of four different rows" will turn into "one row
    /// ten times", and the report will speak of a set other than the one that was measured.
    ///
    /// The real product owner of the behaviour, two links.
    /// First: the fingerprint of the contents of a pair is computed by the product admission of a preference
    /// training pair, DpoTrainerPairCustoms.CreateAdmitted in the file
    /// 11.DPO/Models/DpoTrainerPairAdmission.cs, lines 219-245; the fingerprint itself
    /// is assembled in the same file, lines 131-153, and there the product also promises that
    /// swapping the sides of a pair changes the fingerprint (lines 144-148).
    /// Second: the order and the non-repetition of the rows are held by the product admission of the training
    /// set, LogicalCapabilityTrainingRowIdentity.Create and
    /// LogicalCapabilityTrainingAdmissionBatch.Create in the file
    /// 21.AgentInfrastructure/Logical/LogicalCapabilityTrainingAdmissionContracts.cs,
    /// lines 330-348 and 506-548: the set gives out the rows in the caller's order and rejects
    /// an empty, an overfull and a REPEATING composition. The ordinary calling seam of this
    /// admission is LogicalCapabilityTrainingAdmissionBatchFactory, the same file, line 556.
    ///
    /// The expectations are written out by hand from the card: the declared fingerprint of the fixture and its
    /// size, lines 17 and 189 of the card; the declared order of the rows, line 110;
    /// the fourth measurement pair and the rule "only the chosen side
    /// of the target row is trained on", line 149; ten lessons of one text, line 151.
    ///
    /// An honest replacement and its boundary. The fixture descriptor assigned by the card
    /// (Tests.Support/ExperimentTransfer/CollisionRepairFixture.cs, line 145 of the card)
    /// is not in the tree, and neither is the support project, so the frozen description
    /// is declared next to the check. The fixture file itself lies OUTSIDE the repository, at a path
    /// hard-coded into the source of the experimental run
    /// (experiments-v2/RP01-MICRO/CDG18/host/CollisionPostBatchRecoveryProbe.cs,
    /// lines 70-71 and the reading of the bytes in line 138); the card permits reading it for
    /// a local run (line 17). When it is reachable, the real bytes are compared;
    /// when it is unreachable, the check PRINTS this and performs the other assertions.
    /// Therefore the case does NOT prove the presence of the fixture in the repository and does NOT prove
    /// that a future descriptor will compute the fingerprint in the same way.
    ///
    /// The model expense: 0 forward passes, 0 backward ones, 0 optimizer updates,
    /// 0 weight loads, no model is created at all.
    /// </summary>
    [Fact]
    public void FrozenFixtureAndOrderedRowsMatchDeclaredIdentity()
    {
        // The rows are taken from the frozen description, not from the schedule of lessons.
        var declaredRows = CollisionRepairFrozenFixture.DeclaredRowsInReadoutOrder;

        // The fingerprint of every declared row is computed by the product owner of the pair admission.
        var declaredFingerprints = Array.ConvertAll(
            declaredRows,
            CollisionRepairFrozenFixture.Fingerprint);

        // Every fingerprint is presented to the product admission of the row identity.
        var declaredIdentities = Array.ConvertAll(
            declaredFingerprints,
            fingerprint => Logical.LogicalCapabilityTrainingRowIdentity.Create(fingerprint));

        // The actual values are printed to the run log BEFORE the assertions.
        output.WriteLine(
            $"Объявлено строк: {declaredRows.Length}; обучается сторон: "
            + $"{declaredRows.Count(row => row.IsTrainingMaterial)}");
        for (var index = 0; index < declaredRows.Length; index++)
            output.WriteLine(
                $"Строка {index}: {declaredRows[index].Id}; задача "
                + $"«{declaredRows[index].Prompt}»; отпечаток {declaredFingerprints[index]}");

        // The description carries exactly four rows: three from the fixture file plus the fourth
        // measurement pair declared by the card.
        Assert.Equal(4, declaredRows.Length);

        // Exactly one side of one row is trained on: the chosen answer of the target task.
        Assert.Equal(1, declaredRows.Count(row => row.IsTrainingMaterial));

        // The target row stands first in the declared reading order.
        Assert.True(declaredRows[0].IsTrainingMaterial);

        // The row identities are distinguishable: four different rows give four different fingerprints.
        Assert.Equal(4, declaredFingerprints.Distinct(StringComparer.Ordinal).Count());

        // The product admission accepted every identity: the fingerprints are canonical.
        foreach (var identity in declaredIdentities)
            Assert.True(identity.IsSuccess, identity.ErrorCode + ": " + identity.ErrorMessage);

        // The set is presented in the DECLARED order.
        var declaredBatch = Logical.LogicalCapabilityTrainingAdmissionBatch.Create(
            Array.ConvertAll(declaredIdentities, identity => identity.Value!));

        // The product accepted a set of four different rows.
        Assert.True(declaredBatch.IsSuccess, declaredBatch.ErrorCode + ": " + declaredBatch.ErrorMessage);

        // The order is preserved link by link: the position and the contents are bound.
        Assert.True(
            CollisionRepairFrozenFixture.MatchesDeclaredOrder(
                declaredFingerprints,
                declaredBatch.Value!.Rows.Select(row => row.Sha256).ToArray()));

        // The reverse order: the product accepts it, because by itself it does not impose an order.
        var reversedIdentities = declaredIdentities
            .Select(identity => identity.Value!)
            .Reverse()
            .ToArray();
        var reversedBatch = Logical.LogicalCapabilityTrainingAdmissionBatch.Create(reversedIdentities);
        Assert.True(reversedBatch.IsSuccess, reversedBatch.ErrorCode + ": " + reversedBatch.ErrorMessage);

        // But the reverse order does NOT correspond to the frozen description, and this is the main thing:
        // the order is set by the description, not by whoever fed the rows.
        Assert.False(
            CollisionRepairFrozenFixture.MatchesDeclaredOrder(
                declaredFingerprints,
                reversedBatch.Value!.Rows.Select(row => row.Sha256).ToArray()));

        // The composition is the same at that: what differs is precisely the sequence, not the set.
        Assert.Equal(
            declaredFingerprints.OrderBy(value => value, StringComparer.Ordinal),
            reversedBatch.Value.Rows.Select(row => row.Sha256).OrderBy(value => value, StringComparer.Ordinal));

        // The actual schedule of the repair: one and the same text of the target row ten times.
        var repairSeries = CollisionRepairStageControl.BuildRepairSeries(DeclaredStageBudgetUpdates);
        Assert.Equal(DeclaredStageBudgetUpdates, repairSeries.Count);

        // The same ten lessons in the form of row identities are ten identical fingerprints.
        var scheduleIdentities = Enumerable
            .Repeat(declaredFingerprints[0], repairSeries.Count)
            .Select(fingerprint => Logical.LogicalCapabilityTrainingRowIdentity.Create(fingerprint).Value!)
            .ToArray();
        var scheduleBatch = Logical.LogicalCapabilityTrainingAdmissionBatch.Create(scheduleIdentities);
        output.WriteLine(
            $"Расписание как набор: строк {scheduleIdentities.Length}, принято "
            + $"{scheduleBatch.IsSuccess}, опознание отказа {scheduleBatch.ErrorCode}");

        // The product rejects the schedule: repeating identities do not become a set,
        // so the schedule cannot pass itself off as the four-row fixture.
        Assert.False(scheduleBatch.IsSuccess);
        Assert.Equal(
            CollisionRepairFrozenFixture.BatchRefusalErrorCode,
            scheduleBatch.ErrorCode);

        // Swapping the sides of the target pair changes the fingerprint, so the rejected text
        // cannot be silently put in the place of the chosen one.
        var swapped = declaredRows[0] with
        {
            Chosen = declaredRows[0].Rejected,
            Rejected = declaredRows[0].Chosen,
        };
        Assert.NotEqual(
            declaredFingerprints[0],
            CollisionRepairFrozenFixture.Fingerprint(swapped));

        // The declared fingerprint of the fixture itself is a canonical identity, the product accepts it.
        var declaredFixtureIdentity = Logical.LogicalCapabilityTrainingRowIdentity.Create(
            CollisionRepairFrozenFixture.DeclaredFixtureSha256);
        Assert.True(declaredFixtureIdentity.IsSuccess, declaredFixtureIdentity.ErrorCode);
        Assert.Equal(
            CollisionRepairFrozenFixture.DeclaredFixtureSha256,
            declaredFixtureIdentity.Value!.Sha256);

        // The product rejects damaged records of the same fingerprint: capital characters,
        // a shortened record and a meaningless character instead of a hexadecimal one.
        foreach (var broken in CollisionRepairFrozenFixture.BrokenFixtureDigestForms())
        {
            var refused = Logical.LogicalCapabilityTrainingRowIdentity.Create(broken);
            output.WriteLine($"Испорченная запись отпечатка «{broken}»: принято {refused.IsSuccess}");
            Assert.False(refused.IsSuccess);
            Assert.Equal(
                CollisionRepairFrozenFixture.RowIdentityRefusalErrorCode,
                refused.ErrorCode);
        }

        // The bytes of the fixture are compared when the declared file is reachable.
        var fixtureBytes = CollisionRepairFrozenFixture.TryReadDeclaredBytes();
        if (fixtureBytes is null)
        {
            // An unreachable declared input is a diagnosis, and it is named directly.
            output.WriteLine(
                "Байты замороженной обстановки НЕ ПРОВЕРЕНЫ: объявленный файл недостижим "
                + $"по объявленному пути {CollisionRepairFrozenFixture.DeclaredFixturePath}");
        }
        else
        {
            // The actual size and the actual fingerprint are printed before the assertions.
            var actualDigest = Convert.ToHexString(SHA256.HashData(fixtureBytes)).ToLowerInvariant();
            output.WriteLine(
                $"Байты обстановки: размер {fixtureBytes.LongLength}, отпечаток {actualDigest}");

            // The size must match the one declared in the card.
            Assert.Equal(CollisionRepairFrozenFixture.DeclaredFixtureBytes, fixtureBytes.LongLength);

            // The fingerprint must match the one declared in the card.
            Assert.Equal(CollisionRepairFrozenFixture.DeclaredFixtureSha256, actualDigest);

            // The order of the tasks inside the bytes matches the declared order of the description.
            var text = Encoding.UTF8.GetString(fixtureBytes);
            var targetAt = text.IndexOf(declaredRows[0].Prompt, StringComparison.Ordinal);
            var secondAt = text.IndexOf(declaredRows[1].Prompt, StringComparison.Ordinal);
            var thirdAt = text.IndexOf(declaredRows[2].Prompt, StringComparison.Ordinal);
            var fourthAt = text.IndexOf(declaredRows[3].Prompt, StringComparison.Ordinal);
            output.WriteLine(
                $"Позиции задач в байтах: {targetAt}, {secondAt}, {thirdAt}, {fourthAt}");

            // The three rows of the fixture are present and go in the declared order.
            Assert.True(targetAt >= 0);
            Assert.True(secondAt > targetAt);
            Assert.True(thirdAt > secondAt);

            // The fourth pair is absent from the file: the card added it separately as
            // a measurement pair marked as the author's (line 149), and this too is a part of
            // the declared description, not a silent omission.
            Assert.True(fourthAt < 0);
        }
    }

    /// <summary>
    /// An incompatible donor is rejected BEFORE the trainer is called (the card, the table
    /// of targeted checks, line 247).
    ///
    /// What this means in human terms. The repair starts from one already damaged
    /// saved state. If this state is incompatible (the wrong
    /// topology of low-rank corrections is declared, the tensor shapes are wrong, the file format is wrong or
    /// the file is larger than the permitted size), the refusal must happen at the entrance, BEFORE
    /// anyone calls the trainer. Otherwise training will begin on an unfit start, and
    /// the report will attribute to the repair the result of a substituted state.
    ///
    /// The real product owner of the behaviour. This is the declared check of a full
    /// checkpoint without creating a model:
    /// LlmModel.ValidateFullCheckpointArtifact(stream, model configuration, declared
    /// topology, size limit, cancellation) in the file 03.TransformerModel/LlmModel.cs,
    /// line 1012; its shared core is lines 1041-1114 of the same file, and the product itself
    /// promises there that the check does not create and does not change a model (lines 976-981 and
    /// 1116-1121). The declared topology is the product type
    /// FullCheckpointLoraTopology, the file 03.TransformerModel/FullCheckpointLoraTopology.cs,
    /// lines 13-29; it rejects an unfit declaration in line 23. The ordinary calling
    /// seam of this same path in the product is the preparation of the start for the repository owner
    /// of the checkpoint, 26.TrainableRouter/Training/
    /// CodeDocumentationRepositoryOwnedModelCheckpointStartService.cs (the card
    /// names this seam in line 191).
    ///
    /// The expectations are written out by hand from the card: the declared topology of the donor is rank 8 and
    /// exactly two targets q_proj and v_proj, the size limit is 47 899 519 bytes (line 192);
    /// the model configuration is H512/V629/C2048/L4/Q8/KV2/FF1408 (line 189).
    ///
    /// How "before the trainer is called" is proven. Two instruments stand side by side. The first is
    /// a stream that counts every read: when the topology declaration is absent,
    /// the product refuses WITHOUT having read a single byte of the donor. The second is a forbidden
    /// trainer: it records an error on any call, and after all the refusals
    /// there are zero calls to it. That the instrument is live is proven separately: one direct call
    /// records exactly one error.
    ///
    /// An honest replacement and its boundary. The real donor (47 899 519 bytes) is not
    /// read and not loaded here: the card forbids this case to create a model and
    /// to train (line 242), and a valid full checkpoint cannot be assembled without
    /// a model. Therefore the case proves the REFUSALS of the entrance and their order, but does NOT prove
    /// that the real donor would be admitted. The positive side of the admission of a full
    /// checkpoint on real bytes remains with the preserved existing
    /// check of the identity of the full checkpoint (the card, line 233).
    ///
    /// The model expense: 0 forward passes, 0 backward ones, 0 optimizer updates,
    /// 0 weight loads, no model is created at all.
    /// </summary>
    [Fact]
    public void IncompatibleDonorIsRejectedBeforeLearning()
    {
        // The forbidden trainer: any call to it is a recorded error.
        var forbiddenLearner = new CollisionRepairForbiddenLearner();

        // The model configuration of the damaged donor declared by the card.
        var declaredConfig = CollisionRepairDonorDeclaration.DeclaredConfig();

        // The donor topology declared by the card is accepted by the product type.
        var declaredTopology = new Native.FullCheckpointLoraTopology(
            CollisionRepairDonorDeclaration.DeclaredLoraRank,
            CollisionRepairDonorDeclaration.DeclaredTargetModules);

        // The facts of the declaration are printed before the assertions.
        output.WriteLine(
            $"Объявленная топология: ранг {declaredTopology.Rank}, цели "
            + string.Join(", ", declaredTopology.TargetModules));
        output.WriteLine(
            $"Объявленный предел размера: {CollisionRepairDonorDeclaration.DeclaredDonorBytes} байт");

        // The positive control of the declaration: the rank and the targets are exactly those named by the card.
        Assert.Equal(CollisionRepairDonorDeclaration.DeclaredLoraRank, declaredTopology.Rank);
        Assert.Equal(
            CollisionRepairDonorDeclaration.DeclaredTargetModules,
            declaredTopology.TargetModules);

        // The product rejects unfit topology DECLARATIONS even before any donor:
        // a non-positive rank, a repeated target and a target outside the permitted list.
        Assert.Throws<ArgumentException>(() => new Native.FullCheckpointLoraTopology(0, ["q_proj"]));
        Assert.Throws<ArgumentException>(
            () => new Native.FullCheckpointLoraTopology(8, ["q_proj", "q_proj"]));
        Assert.Throws<ArgumentException>(() => new Native.FullCheckpointLoraTopology(8, ["ffn"]));

        // The donor here is deliberately unfit: the first characters of the file do not carry the format identification.
        var incompatibleDonor = CollisionRepairDonorDeclaration.IncompatibleDonorBytes();

        // An absent topology declaration: the product refuses without reading the donor.
        using var unreadDonor = new CollisionRepairCountingStream(incompatibleDonor);
        var missingDeclaration = Native.LlmModel.ValidateFullCheckpointArtifact(
            unreadDonor,
            declaredConfig,
            (Native.FullCheckpointLoraTopology)null!,
            CollisionRepairDonorDeclaration.DeclaredDonorBytes);
        output.WriteLine(
            $"Без объявления топологии: принято {missingDeclaration.IsSuccess}, опознание "
            + $"{missingDeclaration.ErrorCode}, чтений донора {unreadDonor.ReadCalls}, "
            + $"обращений к обучателю {forbiddenLearner.Invocations}");

        // There is a refusal, and it is named by its own identification of an inconsistent configuration.
        Assert.False(missingDeclaration.IsSuccess);
        Assert.Equal("LLM_CHECKPOINT_CONFIG_MISMATCH", missingDeclaration.ErrorCode);

        // Not a single byte of the donor was read: the refusal happened before the reading.
        Assert.Equal(0, unreadDonor.ReadCalls);

        // The donor is larger than the declared limit: the refusal is again before the useful bytes are read.
        using var oversizedDonor = new CollisionRepairCountingStream(incompatibleDonor);
        var overLimit = Native.LlmModel.ValidateFullCheckpointArtifact(
            oversizedDonor,
            declaredConfig,
            declaredTopology,
            incompatibleDonor.Length - 1);
        output.WriteLine(
            $"Донор сверх предела: принято {overLimit.IsSuccess}, опознание "
            + $"{overLimit.ErrorCode}, чтений донора {oversizedDonor.ReadCalls}");
        Assert.False(overLimit.IsSuccess);
        Assert.Equal("LLM_CHECKPOINT_MALFORMED", overLimit.ErrorCode);
        Assert.Equal(0, oversizedDonor.ReadCalls);

        // The same donor within the declared size passes the size measure and
        // is rejected already by the format. Two different identifications on one and the same bytes
        // are the very proof that the check distinguishes which protection exactly fired.
        using var malformedDonor = new CollisionRepairCountingStream(incompatibleDonor);
        var wrongFormat = Native.LlmModel.ValidateFullCheckpointArtifact(
            malformedDonor,
            declaredConfig,
            declaredTopology,
            CollisionRepairDonorDeclaration.DeclaredDonorBytes);
        output.WriteLine(
            $"Донор не того формата: принято {wrongFormat.IsSuccess}, опознание "
            + $"{wrongFormat.ErrorCode}, чтений донора {malformedDonor.ReadCalls}");
        Assert.False(wrongFormat.IsSuccess);
        Assert.Equal("LLM_CHECKPOINT_FORMAT_UNSUPPORTED", wrongFormat.ErrorCode);

        // Here the donor's bytes were already being read: the size measure is passed, the refusal comes further on.
        Assert.True(malformedDonor.ReadCalls > 0);

        // The trainer was not called even once during all this time.
        Assert.Equal(0, forbiddenLearner.Invocations);
        Assert.Empty(forbiddenLearner.RecordedErrors);

        // A positive control of the instrument: one direct call records exactly one error.
        Assert.Throws<InvalidOperationException>(() => forbiddenLearner.Execute(null!, [1], 1f, []));
        output.WriteLine(
            $"Прибор живой: обращений к обучателю {forbiddenLearner.Invocations}, "
            + $"записанных ошибок {forbiddenLearner.RecordedErrors.Count}");
        Assert.Equal(1, forbiddenLearner.Invocations);
        Assert.Single(forbiddenLearner.RecordedErrors);
    }

    /// <summary>
    /// The stage receipt accepts exactly zero or exactly ten completed updates
    /// (the card, the table of targeted checks, line 248).
    ///
    /// What this means in human terms. The restore check has two stages. Stage A is
    /// an untouched control: it has exactly zero updates. Stage B is the repair: it has exactly
    /// ten updates. Any other number is not "almost the same stage" but a different work:
    /// one update means an interrupted repair, nine means an unfinished one, eleven means
    /// one that went beyond the declared budget. None of them has the right to get the stage label.
    ///
    /// The real product owner of the behaviour is the same as in the case of line 250:
    /// the owner of a series of lessons at the seam of training step execution, the default body of the method
    /// ExecuteSeries of the contract ISupervisedTrainingStepExecutor, the file
    /// 14.ContinuousLearning/Training/SupervisedTrainingExecution.cs, lines 223-295.
    /// The numbers of completed lessons and the terminal record of the stage come from it and are not
    /// written out in the check.
    ///
    /// The expectations are written out by hand from the card: the budget of stage A equals zero, that of stage B
    /// equals ten (the expense table, lines 209-213); the negative cases 1, 9 and 11 are named
    /// by line 248 itself.
    ///
    /// What makes the case of eleven strong. Such a stage HAS a terminal record and has NO
    /// refused permit: no protection except the exact match of the number with the budget will
    /// catch it. That is why it shows that the rule is precisely exact and not "no less than".
    ///
    /// The model expense: 0 forward passes, 0 backward ones, 0 optimizer updates,
    /// 0 weight loads, no model is created at all; the training session stays null.
    /// </summary>
    [Fact]
    public void StageBudgetIsExactlyZeroOrTenUpdates()
    {
        // Stage A: the material is empty, because the declared budget of the untouched arm is zero.
        var untreatedStage = CollisionRepairStageControl.RunStage(
            CollisionRepairStageControl.BuildRepairSeries(DeclaredUntreatedStageBudgetUpdates),
            null);

        // Stage B: ten lessons of the declared budget without a refused permit.
        var repairedStage = CollisionRepairStageControl.RunStage(
            CollisionRepairStageControl.BuildRepairSeries(DeclaredStageBudgetUpdates),
            null);

        // The negative case "one": the permit is rejected before the second lesson.
        var oneUpdate = CollisionRepairStageControl.RunStage(
            CollisionRepairStageControl.BuildRepairSeries(DeclaredStageBudgetUpdates),
            2);

        // The negative case "nine": the permit is rejected before the tenth lesson.
        var nineUpdates = CollisionRepairStageControl.RunStage(
            CollisionRepairStageControl.BuildRepairSeries(DeclaredStageBudgetUpdates),
            DeclaredStageBudgetUpdates);

        // The negative case "eleven": the material is one lesson larger than the budget.
        var elevenUpdates = CollisionRepairStageControl.RunStage(
            CollisionRepairStageControl.BuildRepairSeries(DeclaredStageBudgetUpdates + 1),
            null);

        // The actual numbers are printed to the run log BEFORE the assertions.
        foreach (var (name, outcome) in new[]
        {
            ("стадия A", untreatedStage),
            ("стадия B", repairedStage),
            ("одно", oneUpdate),
            ("девять", nineUpdates),
            ("одиннадцать", elevenUpdates),
        })
        {
            output.WriteLine(
                $"{name}: завершено {outcome.CompletedLessons}, запросов права "
                + $"{outcome.PermitRequests}, терминальная запись "
                + $"{outcome.TerminalLossesReturned}, потерь в записи "
                + $"{outcome.TerminalLossCount}, опознание отказа "
                + $"{outcome.RecordedRefusalIdentity}, видел сессию {outcome.SawNonNullSession}");
        }

        // Stage A: zero completed updates, the permit was not requested at all.
        Assert.Equal(DeclaredUntreatedStageBudgetUpdates, untreatedStage.CompletedLessons);
        Assert.Equal(0, untreatedStage.PermitRequests);

        // The terminal record of stage A exists and is empty: the stage is completed, there are zero lessons.
        Assert.True(untreatedStage.TerminalLossesReturned);
        Assert.Equal(0, untreatedStage.TerminalLossCount);

        // Only a zero budget accepts such a stage.
        Assert.True(
            CollisionRepairStageControl.MayBeMarkedComplete(
                untreatedStage,
                DeclaredUntreatedStageBudgetUpdates));

        // It does not close the repair budget: zero updates is not ten.
        Assert.False(
            CollisionRepairStageControl.MayBeMarkedComplete(
                untreatedStage,
                DeclaredStageBudgetUpdates));

        // Stage B: exactly ten completed updates, the record carries ten losses.
        Assert.Equal(DeclaredStageBudgetUpdates, repairedStage.CompletedLessons);
        Assert.True(repairedStage.TerminalLossesReturned);
        Assert.Equal(DeclaredStageBudgetUpdates, repairedStage.TerminalLossCount);

        // Only a budget of ten accepts such a stage.
        Assert.True(
            CollisionRepairStageControl.MayBeMarkedComplete(
                repairedStage,
                DeclaredStageBudgetUpdates));

        // A zero budget does not accept it: it is not an untouched arm.
        Assert.False(
            CollisionRepairStageControl.MayBeMarkedComplete(
                repairedStage,
                DeclaredUntreatedStageBudgetUpdates));

        // The negative numbers are named as facts, not assumed.
        Assert.Equal(1, oneUpdate.CompletedLessons);
        Assert.Equal(DeclaredStageBudgetUpdates - 1, nineUpdates.CompletedLessons);
        Assert.Equal(DeclaredStageBudgetUpdates + 1, elevenUpdates.CompletedLessons);

        // None of them is accepted by either of the two declared budgets.
        foreach (var rejected in new[] { oneUpdate, nineUpdates, elevenUpdates })
        {
            Assert.False(
                CollisionRepairStageControl.MayBeMarkedComplete(
                    rejected,
                    DeclaredUntreatedStageBudgetUpdates));
            Assert.False(
                CollisionRepairStageControl.MayBeMarkedComplete(
                    rejected,
                    DeclaredStageBudgetUpdates));
        }

        // The stage with eleven updates HAS a terminal record and has NO refusal:
        // so it was rejected precisely by the exact comparison with the budget.
        Assert.True(elevenUpdates.TerminalLossesReturned);
        Assert.Equal(
            CollisionRepairStageControl.NoRefusalIdentity,
            elevenUpdates.RecordedRefusalIdentity);

        // The model expense is zero in all five runs: a live session was not needed.
        foreach (var outcome in new[]
        {
            untreatedStage, repairedStage, oneUpdate, nineUpdates, elevenUpdates,
        })
        {
            Assert.False(outcome.SawNonNullSession);
        }
    }

    /// <summary>
    /// The axes of measurement are independent, and a full answer requires ALL tokens (the card, the table
    /// of targeted checks, line 249).
    ///
    /// What this means in human terms. The repair has several different measures, and they must not
    /// be added into one score. The first is how many tokens of the answer are guessed right. The second is
    /// how confidently the model prefers the right answer to the wrong one (the margin).
    /// The third is the mean negative log-likelihood of the answer. A growth of the margin with an UNCHANGED number
    /// of correct tokens is a gain only along the preference axis: it brought not a single new correct
    /// token. And the other way round, a gain in correct tokens remains a gain even
    /// if the negative log-likelihood became worse in the process. And a full answer is not "almost
    /// everything": twenty-two correct tokens out of twenty-three are not a full answer,
    /// although the product accuracy threshold is already reached at that point.
    ///
    /// The real product owner of the behaviour. This is the product accuracy meter
    /// of the dynamic graph: DynamicGraphAccuracyMeter.Measure in the file
    /// 21.AgentInfrastructure/Logical/DynamicGraphAccuracyMeter.cs, line 32. It
    /// keeps the axes apart (lines 71-82) and assembles its numerical gate from THREE
    /// independent conditions: the accuracy level, the accuracy gain and the margin (lines
    /// 66-69). The ordinary calling seam in the product is the measurement coordinator,
    /// DynamicGraphMeasurementCoordinator.MeasureAccuracy, the file
    /// 21.AgentInfrastructure/Logical/DynamicGraphMeasurementCoordinator.cs, lines
    /// 244-267, the meter call is line 255.
    ///
    /// Where the numbers come from. These are PRESET receipt values, as the card directly permits
    /// in line 102, not an expectation of new training. Twenty out of twenty-three
    /// with a margin of −0.476766 and twenty-two out of twenty-three with a margin of +0.508705 are
    /// the saved panel of experiment 92 (the card, lines 116-117); the donor's negative log-likelihood
    /// 1.1180 is line 187; the margins 0.15153813 and 0.50870526 at lessons 93 and 100 are
    /// line 9. The card separately forbids making these numbers an expectation of new
    /// training (lines 83 and 198), so here they are only the material of a receipt.
    ///
    /// The boundary of the case, I say it myself. The product meter has NO negative log-likelihood
    /// axis at all: it accepts the accuracy and the margin. Therefore the independence from
    /// the negative log-likelihood is proven by the fact that it is NOT PART of the axis of correct tokens, while
    /// the worsened value next to it is declaredly artificial. The case does not prove a
    /// single measurement on a live model.
    ///
    /// The model expense: 0 forward passes, 0 backward ones, 0 optimizer updates,
    /// 0 weight loads, no model is created at all.
    /// </summary>
    [Fact]
    public void MetricAxesRemainIndependentAndWholeExactRequiresAllTokens()
    {
        // A gain in correct tokens: twenty out of twenty-three become twenty-two.
        var tokenGain = Logical.DynamicGraphAccuracyMeter.Measure(
            CollisionRepairMetricAxes.LiveAccuracyNotPartOfThisCase,
            CollisionRepairMetricAxes.Receipt(
                CollisionRepairMetricAxes.DamagedCorrectTokens,
                CollisionRepairMetricAxes.DamagedMargin),
            CollisionRepairMetricAxes.Receipt(
                CollisionRepairMetricAxes.RepairedCorrectTokens,
                CollisionRepairMetricAxes.RepairedMargin),
            CollisionRepairMetricAxes.SplitProof());

        // A growth of the margin with an unchanged number of correct tokens: lessons 93 and 100 of one arm.
        var marginOnlyGain = Logical.DynamicGraphAccuracyMeter.Measure(
            CollisionRepairMetricAxes.LiveAccuracyNotPartOfThisCase,
            CollisionRepairMetricAxes.Receipt(
                CollisionRepairMetricAxes.RepairedCorrectTokens,
                CollisionRepairMetricAxes.MarginAtLessonNinetyThree),
            CollisionRepairMetricAxes.Receipt(
                CollisionRepairMetricAxes.RepairedCorrectTokens,
                CollisionRepairMetricAxes.MarginAtLessonOneHundred),
            CollisionRepairMetricAxes.SplitProof());

        // The actual values are printed to the run log BEFORE the assertions.
        Assert.True(tokenGain.IsSuccess, tokenGain.ErrorCode + ": " + tokenGain.ErrorMessage);
        Assert.True(
            marginOnlyGain.IsSuccess,
            marginOnlyGain.ErrorCode + ": " + marginOnlyGain.ErrorMessage);
        output.WriteLine(
            $"Прибавка знаков: уровень {tokenGain.Value!.Accuracy.HeldOutAccuracy}, прибавка "
            + $"{tokenGain.Value.Accuracy.AccuracyDelta}, отступ "
            + $"{tokenGain.Value.HeldOutRewardMargin}, числовой порог "
            + $"{tokenGain.Value.MeetsQ30NumericalGate}, живая точность отдельно "
            + $"{tokenGain.Value.Accuracy.LiveMarginAccuracy}");
        output.WriteLine(
            $"Только отступ: уровень {marginOnlyGain.Value!.Accuracy.HeldOutAccuracy}, прибавка "
            + $"{marginOnlyGain.Value.Accuracy.AccuracyDelta}, отступ "
            + $"{marginOnlyGain.Value.HeldOutRewardMargin}, числовой порог "
            + $"{marginOnlyGain.Value.MeetsQ30NumericalGate}");
        output.WriteLine(
            $"Неправдоподобность: донор {CollisionRepairMetricAxes.DamagedNegativeLogLikelihood}, "
            + $"искусственно ухудшенная {CollisionRepairMetricAxes.WorsenedNegativeLogLikelihoodSimulated}");

        // The gain in correct tokens is computed from the denominator of twenty-three, not guessed.
        Assert.Equal(
            CollisionRepairMetricAxes.ExpectedTokenGainDelta,
            tokenGain.Value.Accuracy.AccuracyDelta,
            12);

        // The gain is positive: two tokens of the answer are acquired.
        Assert.True(tokenGain.Value.Accuracy.AccuracyDelta > 0d);

        // The negative log-likelihood became WORSE in the process, and this does not cancel the axis of correct tokens.
        Assert.True(
            CollisionRepairMetricAxes.WorsenedNegativeLogLikelihoodSimulated
                > CollisionRepairMetricAxes.DamagedNegativeLogLikelihood);

        // The numerical gate of the product is reached: the level, the gain and the margin all three agreed.
        Assert.True(tokenGain.Value.MeetsQ30NumericalGate);

        // The live accuracy stayed a separate axis and was not mixed into the accuracy result.
        Assert.Equal(
            CollisionRepairMetricAxes.LiveAccuracyNotPartOfThisCase,
            tokenGain.Value.Accuracy.LiveMarginAccuracy);
        Assert.NotEqual(
            tokenGain.Value.Accuracy.LiveMarginAccuracy,
            tokenGain.Value.Accuracy.HeldOutAccuracy);

        // The growth of the margin took place: the preference axis really improved.
        Assert.True(
            CollisionRepairMetricAxes.MarginAtLessonOneHundred
                > CollisionRepairMetricAxes.MarginAtLessonNinetyThree);

        // The margin passed the product margin measure, that is, it is fit along its own axis.
        Assert.True(
            marginOnlyGain.Value.HeldOutRewardMargin
                >= Logical.DynamicGraphAccuracyMeter.MinimumHeldOutRewardMargin);

        // The number of correct tokens did not change in the process: the gain is exactly zero.
        Assert.Equal(0d, marginOnlyGain.Value.Accuracy.AccuracyDelta);

        // And that is why the numerical gate is NOT reached: a growth of the margin does not become a gain in tokens.
        Assert.False(marginOnlyGain.Value.MeetsQ30NumericalGate);

        // A full answer requires all tokens: twenty-two out of twenty-three is not full.
        Assert.False(
            CollisionRepairMetricAxes.IsWholeExact(
                CollisionRepairMetricAxes.RepairedCorrectTokens,
                CollisionRepairMetricAxes.DenominatorTokens));

        // A positive control of completeness: twenty-three out of twenty-three is a full answer.
        Assert.True(
            CollisionRepairMetricAxes.IsWholeExact(
                CollisionRepairMetricAxes.DenominatorTokens,
                CollisionRepairMetricAxes.DenominatorTokens));

        // The product threshold of the accuracy level is at the same time already reached by twenty-two tokens:
        // a reached threshold and a full answer are different claims.
        Assert.True(
            tokenGain.Value.Accuracy.HeldOutAccuracy
                >= Logical.DynamicGraphAccuracyMeter.MinimumHeldOutAccuracy);

        // The denominator of both receipts is one and the same, otherwise the counts are incomparable.
        Assert.Equal(CollisionRepairMetricAxes.DenominatorTokens, tokenGain.Value.RowsEvaluated);
        Assert.Equal(CollisionRepairMetricAxes.DenominatorTokens, marginOnlyGain.Value.RowsEvaluated);

        // ================================================================
        // The second small case of the card, line 102: the order of the arms at the two
        // given endpoints is OPPOSITE. Both rows are preserved, and the conclusion
        // "the schedule is better" is not drawn from this.
        // ================================================================

        // The two endpoints are declared in advance: at the first arm B is higher, at the second arm A is.
        var oppositeOrderEndpoints = CollisionRepairOppositeOrderEndpoints.DeclaredEndpoints();

        // Each endpoint is computed by the product measure SEPARATELY: one endpoint is one comparison.
        var oppositeOrderReadings = oppositeOrderEndpoints
            .Select(endpoint => new
            {
                Endpoint = endpoint,
                Measured = Logical.DynamicGraphAccuracyMeter.Measure(
                    CollisionRepairMetricAxes.LiveAccuracyNotPartOfThisCase,
                    CollisionRepairMetricAxes.Receipt(endpoint.ArmACorrectTokens, endpoint.ArmAMargin),
                    CollisionRepairMetricAxes.Receipt(endpoint.ArmBCorrectTokens, endpoint.ArmBMargin),
                    CollisionRepairMetricAxes.SplitProof()),
            })
            .ToList();

        // Both computations must take place: a refusal of the measure would hide the loss of a row.
        foreach (var reading in oppositeOrderReadings)
            Assert.True(
                reading.Measured.IsSuccess,
                reading.Endpoint.EndpointName
                + ": " + reading.Measured.ErrorCode + ": " + reading.Measured.ErrorMessage);

        // The actual values are printed to the run log BEFORE the assertions.
        foreach (var reading in oppositeOrderReadings)
            output.WriteLine(
                $"Конец «{reading.Endpoint.EndpointName}»: плечо A {reading.Endpoint.ArmACorrectTokens}"
                + $"/{CollisionRepairMetricAxes.DenominatorTokens} отступ {reading.Endpoint.ArmAMargin}, "
                + $"плечо B {reading.Endpoint.ArmBCorrectTokens}"
                + $"/{CollisionRepairMetricAxes.DenominatorTokens} отступ {reading.Endpoint.ArmBMargin}, "
                + $"прибавка знаков B−A {reading.Measured.Value!.Accuracy.AccuracyDelta}, "
                + $"разница отступов B−A {reading.Endpoint.MarginDifferenceBMinusA}");

        // (a) BOTH rows are preserved: not a single point is thrown away or overwritten.
        Assert.Equal(2, oppositeOrderReadings.Count);

        // Each row kept ITS OWN declared numbers: there was no substitution by a convenient one.
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.FirstEndpointArmACorrect,
            oppositeOrderReadings[0].Endpoint.ArmACorrectTokens);
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.FirstEndpointArmBCorrect,
            oppositeOrderReadings[0].Endpoint.ArmBCorrectTokens);
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.SecondEndpointArmACorrect,
            oppositeOrderReadings[1].Endpoint.ArmACorrectTokens);
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.SecondEndpointArmBCorrect,
            oppositeOrderReadings[1].Endpoint.ArmBCorrectTokens);

        // The rows stayed different: the second did not become a copy of the first.
        Assert.NotEqual(oppositeOrderReadings[0].Endpoint, oppositeOrderReadings[1].Endpoint);

        // The order of the arms is really opposite along the axis of correct tokens.
        var firstKnownDirection = Math.Sign(oppositeOrderReadings[0].Measured.Value!.Accuracy.AccuracyDelta);
        var secondKnownDirection = Math.Sign(oppositeOrderReadings[1].Measured.Value!.Accuracy.AccuracyDelta);
        Assert.Equal(1, firstKnownDirection);
        Assert.Equal(-1, secondKnownDirection);

        // And along the margin axis the order is opposite in the same way: both axes agree within an endpoint.
        Assert.True(oppositeOrderReadings[0].Endpoint.MarginDifferenceBMinusA > 0d);
        Assert.True(oppositeOrderReadings[1].Endpoint.MarginDifferenceBMinusA < 0d);

        // (b) The necessary condition for ranking the schedules is not met: the endpoints disagree.
        Assert.False(
            CollisionRepairOppositeOrderEndpoints.EndpointDirectionsAgree(
                [firstKnownDirection, secondKnownDirection]));

        // A positive control of the same rule: with agreeing endpoints it gives "yes",
        // otherwise the "no" above would mean nothing: the rule would simply always be false.
        Assert.True(CollisionRepairOppositeOrderEndpoints.EndpointDirectionsAgree([1, 1]));

        // The product measure does not give out such a conclusion AT ALL: there is not a single field about ranking
        // schedules among its properties. Therefore even with agreeing endpoints there would be nothing
        // in its result to take the conclusion "the schedule is better" from.
        var measurementMemberNames = typeof(Logical.DynamicGraphAccuracyMeasurement)
            .GetProperties()
            .Select(property => property.Name)
            .Concat(typeof(Logical.DynamicGraphAccuracyAxis)
                .GetProperties()
                .Select(property => property.Name))
            .ToList();
        output.WriteLine(
            "Свойства продуктовой мерки: " + string.Join(", ", measurementMemberNames));

        // Not a single property name speaks of a schedule, superiority or ranking.
        Assert.DoesNotContain(
            measurementMemberNames,
            name => CollisionRepairOppositeOrderEndpoints.ScheduleRankingNameFragments.Any(fragment =>
                name.Contains(fragment, StringComparison.OrdinalIgnoreCase)));

        // The measure does not have the conclusion field named by the card in any form.
        Assert.Null(typeof(Logical.DynamicGraphAccuracyMeasurement)
            .GetProperty(CollisionRepairOppositeOrderEndpoints.ScheduleSuperiorMemberNameInPascalCase));

        // A positive control of the same search instrument: it finds a property that the measure
        // HAS. Without this control an empty search result would prove nothing.
        Assert.NotNull(typeof(Logical.DynamicGraphAccuracyMeasurement)
            .GetProperty(nameof(Logical.DynamicGraphAccuracyMeasurement.MeetsQ30NumericalGate)));

        // Whether the product measure gives out a conclusion on ranking the schedules is read from
        // the measure itself by searching for parts of names, not set by a word.
        var productExposesScheduleRanking = measurementMemberNames.Any(name =>
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingNameFragments.Any(fragment =>
                name.Contains(fragment, StringComparison.OrdinalIgnoreCase)));
        Assert.False(productExposesScheduleRanking);

        // Therefore the ground for ranking the schedules is recorded as "not established", both with
        // opposite endpoints and with agreeing ones, regardless of a positive margin
        // (the card, line 204).
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasisNotEstablished,
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasis(
                [firstKnownDirection, secondKnownDirection],
                productExposesScheduleRanking));
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasisNotEstablished,
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasis(
                [1, 1],
                productExposesScheduleRanking));

        // A positive control of the rule itself: with BOTH conditions met it gives
        // a different answer. Without this control "not established" would be a constant answer.
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasisWouldBeEstablished,
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasis([1, 1], true));

        // And with agreeing endpoints but without a conclusion from the measure there is still no ground.
        Assert.Equal(
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasisNotEstablished,
            CollisionRepairOppositeOrderEndpoints.ScheduleRankingBasis([1, 1], false));

        // ================================================================
        // The saved checks 141-143 (card 59, line 104; the card of the
        // paired comparison, section 6, items 1-4). Zero calls to the model:
        // the already recorded lesson curves are read.
        // ================================================================

        // The repository root is identified by the solution file, not by the directory name.
        var repositoryRoot = PairedLearningEffectSummary.ResolveRepositoryRoot();

        // All six saved sources are read at the declared paths.
        var armFirstGrainFive = PairedLearningEffectSummary.LoadArm(
            repositoryRoot, CollisionRepairPairedPanels.GrainFiveArm);
        var armFirstGrainTwenty = PairedLearningEffectSummary.LoadArm(
            repositoryRoot, CollisionRepairPairedPanels.GrainTwentyArm);
        var armRepairTeachesAbs = PairedLearningEffectSummary.LoadArm(
            repositoryRoot, CollisionRepairPairedPanels.RepairTeachesAbsArm);
        var armRepairTeachesSign = PairedLearningEffectSummary.LoadArm(
            repositoryRoot, CollisionRepairPairedPanels.RepairTeachesSignArm);
        var armSquareTeachesAbs = PairedLearningEffectSummary.LoadArm(
            repositoryRoot, CollisionRepairPairedPanels.SquareTeachesAbsArm);
        var armSquareTeachesSign = PairedLearningEffectSummary.LoadArm(
            repositoryRoot, CollisionRepairPairedPanels.SquareTeachesSignArm);

        // All the arms that were read, together with the fingerprints and sizes declared by the card.
        var loadedArms = new[]
        {
            (Readout: armFirstGrainFive, Declared: CollisionRepairPairedPanels.GrainFiveIdentity),
            (Readout: armFirstGrainTwenty, Declared: CollisionRepairPairedPanels.GrainTwentyIdentity),
            (Readout: armRepairTeachesAbs, Declared: CollisionRepairPairedPanels.RepairTeachesAbsIdentity),
            (Readout: armRepairTeachesSign, Declared: CollisionRepairPairedPanels.RepairTeachesSignIdentity),
            (Readout: armSquareTeachesAbs, Declared: CollisionRepairPairedPanels.SquareTeachesAbsIdentity),
            (Readout: armSquareTeachesSign, Declared: CollisionRepairPairedPanels.SquareTeachesSignIdentity),
        };

        // The actual identifications of the sources are printed to the log BEFORE the assertions.
        foreach (var arm in loadedArms)
            output.WriteLine(
                $"Источник {arm.Readout.Source.ExperimentId}/{arm.Readout.Source.ArmName}: "
                + $"записей {arm.Readout.RecordCount}, байт {arm.Readout.FileBytes}, "
                + $"отпечаток {arm.Readout.FileSha256}, нарушений порядка "
                + $"{arm.Readout.OutOfOrderLessons.Count}, повторов {arm.Readout.DuplicateLessons.Count}, "
                + $"несовпавших опознаний панели {arm.Readout.PanelIdentityMismatchLessons.Count}");

        // The identifications of the sources matched those declared by the card: precisely these bytes were read.
        foreach (var arm in loadedArms)
        {
            // The file size matched the one declared in the source table.
            Assert.Equal(arm.Declared.DeclaredBytes, arm.Readout.FileBytes);

            // The content fingerprint matched the one declared in the same table.
            Assert.Equal(arm.Declared.DeclaredSha256, arm.Readout.FileSha256);

            // The number of records matched the declared length of the lesson curve.
            Assert.Equal(arm.Declared.DeclaredRecordCount, arm.Readout.RecordCount);

            // The order of the lesson numbers in the file is not violated: there is nothing to sort.
            Assert.Empty(arm.Readout.OutOfOrderLessons);

            // There are no repeated lesson numbers.
            Assert.Empty(arm.Readout.DuplicateLessons);

            // The composition of the panel matched the pinned list on EVERY lesson.
            Assert.Empty(arm.Readout.PanelIdentityMismatchLessons);
        }

        // Five shared rows of the two panels carry identical denominators: this is what proves
        // that the names are taken from the pinned list and not guessed by the position in the file.
        foreach (var sharedPair in CollisionRepairPairedPanels.FivePairPanel)
            Assert.Equal(
                CollisionRepairPairedPanels.DenominatorOf(
                    CollisionRepairPairedPanels.FivePairPanel,
                    CollisionRepairPairedPanels.FivePairDenominators,
                    sharedPair),
                CollisionRepairPairedPanels.DenominatorOf(
                    CollisionRepairPairedPanels.TwelvePairPanel,
                    CollisionRepairPairedPanels.TwelvePairDenominators,
                    sharedPair));

        // The first arm of comparison 141 and the first arm of comparison 142 match BYTE FOR BYTE:
        // this is one saved replay, not two independent confirmations.
        Assert.True(PairedLearningEffectSummary.AreSavedReplaysOfTheSameArm(
            armFirstGrainFive.AbsolutePath,
            armRepairTeachesAbs.AbsolutePath));
        Assert.Equal(armFirstGrainFive.FileSha256, armRepairTeachesAbs.FileSha256);

        // A negative control of the same instrument: it does not call two DIFFERENT arms a replay.
        Assert.False(PairedLearningEffectSummary.AreSavedReplaysOfTheSameArm(
            armFirstGrainFive.AbsolutePath,
            armFirstGrainTwenty.AbsolutePath));

        // ---- Item 1: recomputing comparison 141, orientation A−B, both columns side by side ----

        // The comparison specification is declared before the values are read: the window, the panel, the profile, the map.
        var firstComparisonSpec = CollisionRepairPairedPanels.FirstComparisonSpec();

        // The paired difference is computed on the matching points of the declared window.
        var firstComparison = PairedLearningEffectSummary.Summarize(
            armFirstGrainFive.PanelPoints,
            armFirstGrainTwenty.PanelPoints,
            firstComparisonSpec);

        // The actual values are printed to the run log BEFORE the assertions.
        output.WriteLine(
            $"Сравнение 141 «{firstComparison.ComparisonId}», направление {firstComparison.Orientation}: "
            + $"отказ {firstComparison.RefusalCode}, объявленное окно "
            + $"{firstComparison.DeclaredWindowLength}, совпало точек {firstComparison.MatchedPoints}, "
            + $"пропусков {firstComparison.MissingLessons.Count}, повторов "
            + $"{firstComparison.DuplicateLessons.Count}, отвергнуто "
            + $"{firstComparison.RejectedLessons.Count}, расхождений пометок "
            + $"{firstComparison.TreatmentLabelDifferences}, траектория "
            + $"{firstComparison.TrajectoryScope}, статус панели как экзамена установлен "
            + $"{firstComparison.PanelHoldoutStatusEstablished}, независимый экзамен "
            + $"{firstComparison.PanelIsIndependentHoldout}");
        output.WriteLine(
            $"141 доля верных знаков: среднее {firstComparison.Fraction!.Mean}, "
            + $"{firstComparison.Fraction.PositiveCount}+/{firstComparison.Fraction.NegativeCount}−"
            + $"/{firstComparison.Fraction.ZeroCount}=0, размах {firstComparison.Fraction.Range}, "
            + $"самый частый знак {firstComparison.Fraction.MajoritySign} доля "
            + $"{firstComparison.Fraction.MajorityFraction}");
        output.WriteLine(
            $"141 отступ предпочтения: среднее {firstComparison.Margin!.Mean}, "
            + $"{firstComparison.Margin.PositiveCount}+/{firstComparison.Margin.NegativeCount}−"
            + $"/{firstComparison.Margin.ZeroCount}=0, самый частый знак "
            + $"{firstComparison.Margin.MajoritySign} доля {firstComparison.Margin.MajorityFraction}");

        // There was no refusal: the numeric comparison took place.
        Assert.Equal(PairedLearningEffectSummary.NoRefusal, firstComparison.RefusalCode);

        // The window 290…410 inclusive is 121 lessons, and all 121 points matched.
        Assert.Equal(CollisionRepairPairedPanels.FirstWindowMatchedPoints, firstComparison.DeclaredWindowLength);
        Assert.Equal(CollisionRepairPairedPanels.FirstWindowMatchedPoints, firstComparison.MatchedPoints);

        // Not a single point disappeared, was doubled or was rejected.
        Assert.Empty(firstComparison.MissingLessons);
        Assert.Empty(firstComparison.DuplicateLessons);
        Assert.Empty(firstComparison.RejectedLessons);

        // The treatment labels of the arms diverge at 60 points of the window, and still all
        // 121 points are preserved. A label describes the treatment and is not a key of equality.
        Assert.Equal(
            CollisionRepairPairedPanels.FirstWindowLabelDifferences,
            firstComparison.TreatmentLabelDifferences);
        Assert.True(firstComparison.TreatmentLabelDifferences > 0);

        // BOTH columns are preserved: neither is thrown away for the sake of the convenient one.
        Assert.NotNull(firstComparison.Fraction);
        Assert.NotNull(firstComparison.Margin);

        // The fraction of correct tokens: 117 positive against 4 negative.
        Assert.Equal(
            CollisionRepairPairedPanels.FirstFractionPositive,
            firstComparison.Fraction.PositiveCount);
        Assert.Equal(
            CollisionRepairPairedPanels.FirstFractionNegative,
            firstComparison.Fraction.NegativeCount);

        // The preference margin: 53 positive against 68 negative, a different order.
        Assert.Equal(CollisionRepairPairedPanels.FirstMarginPositive, firstComparison.Margin.PositiveCount);
        Assert.Equal(CollisionRepairPairedPanels.FirstMarginNegative, firstComparison.Margin.NegativeCount);

        // The means of both axes matched those declared by the card to within one billionth.
        Assert.Equal(
            CollisionRepairPairedPanels.FirstFractionMean,
            firstComparison.Fraction.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);
        Assert.Equal(
            CollisionRepairPairedPanels.FirstMarginMean,
            firstComparison.Margin.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

        // The axes diverge in DIRECTION: the fraction goes to plus, the margin to minus. That is exactly why
        // one "convenient" column must not be chosen and called the result.
        Assert.Equal(1, firstComparison.Fraction.MeanSign);
        Assert.Equal(-1, firstComparison.Margin.MeanSign);

        // The range of the fraction difference matched the one declared by the card. The card gives it
        // rounded to six decimal places, so the comparison also goes on
        // a rounding to six places: the tolerance must not be fitted to the rounding of the card.
        Assert.Equal(
            CollisionRepairPairedPanels.FirstFractionRangeRoundedToSixDecimals,
            Math.Round(
                firstComparison.Fraction.Range,
                CollisionRepairPairedPanels.CardRangeDecimals,
                MidpointRounding.AwayFromZero));

        // The range of the difference is LARGER than its mean: the stability of the sign does not give an exact estimate
        // of the size of the effect, and this is recorded next to the mean itself.
        Assert.True(firstComparison.Fraction.Range > firstComparison.Fraction.Mean);

        // There is a trajectory here: this is a series of 121 points, not a single endpoint.
        Assert.Equal(PairedLearningEffectSummary.TrajectoryMeasuredScope, firstComparison.TrajectoryScope);

        // But the status of the panel as an independent exam is NOT established for the block granularity
        // comparison: the card does not establish it, and an empty list of what was presented in
        // training is not passed off here as independence. Not knowing remains not knowing.
        Assert.False(firstComparison.PanelHoldoutStatusEstablished);
        Assert.False(firstComparison.PanelIsIndependentHoldout);

        // ---- Item 2: recomputing comparison 142, orientation B−A, both axes 121/121 ----

        // The direction here is reversed: the arm that taught the sign stands first.
        var secondComparisonSpec = CollisionRepairPairedPanels.SecondComparisonSpec();

        // The same window length as in 141, but a different direction of the difference.
        var secondComparison = PairedLearningEffectSummary.Summarize(
            armRepairTeachesSign.PanelPoints,
            armRepairTeachesAbs.PanelPoints,
            secondComparisonSpec);

        // The actual values are printed to the run log BEFORE the assertions.
        output.WriteLine(
            $"Сравнение 142 «{secondComparison.ComparisonId}», направление {secondComparison.Orientation}: "
            + $"отказ {secondComparison.RefusalCode}, совпало точек {secondComparison.MatchedPoints}, "
            + $"доля {secondComparison.Fraction!.Mean} ({secondComparison.Fraction.PositiveCount}+/"
            + $"{secondComparison.Fraction.NegativeCount}−), отступ {secondComparison.Margin!.Mean} "
            + $"({secondComparison.Margin.PositiveCount}+/{secondComparison.Margin.NegativeCount}−), "
            + $"независимый экзамен {secondComparison.PanelIsIndependentHoldout}");

        // There was no refusal.
        Assert.Equal(PairedLearningEffectSummary.NoRefusal, secondComparison.RefusalCode);

        // The window length is the same as in 141: the comparisons are comparable by the number of points.
        Assert.Equal(firstComparison.DeclaredWindowLength, secondComparison.DeclaredWindowLength);
        Assert.Equal(CollisionRepairPairedPanels.FirstWindowMatchedPoints, secondComparison.MatchedPoints);

        // The direction is declared precisely as "the arm that taught the sign minus the arm that taught the absolute value".
        Assert.Equal(CollisionRepairPairedPanels.RepairTeachesSignArmName, secondComparisonSpec.LeftArmName);
        Assert.Equal(CollisionRepairPairedPanels.RepairTeachesAbsArmName, secondComparisonSpec.RightArmName);

        // Both axes are positive at ALL 121 points: there is not a single counter point.
        Assert.Equal(
            CollisionRepairPairedPanels.FirstWindowMatchedPoints,
            secondComparison.Fraction.PositiveCount);
        Assert.Equal(0, secondComparison.Fraction.NegativeCount);
        Assert.Equal(
            CollisionRepairPairedPanels.FirstWindowMatchedPoints,
            secondComparison.Margin.PositiveCount);
        Assert.Equal(0, secondComparison.Margin.NegativeCount);

        // The means of both axes matched those declared by the card.
        Assert.Equal(
            CollisionRepairPairedPanels.SecondFractionMean,
            secondComparison.Fraction.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);
        Assert.Equal(
            CollisionRepairPairedPanels.SecondMarginMean,
            secondComparison.Margin.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

        // Here both axes agree in direction, unlike 141. This is the very
        // positive control of the meter: the margin by itself is not "always worse than the fraction".
        Assert.Equal(1, secondComparison.Fraction.MeanSign);
        Assert.Equal(1, secondComparison.Margin.MeanSign);

        // Next to the success the REGRESSION of the original row is shown: twenty-two out of twenty-three
        // for the arm that taught the absolute value against eleven for the arm that taught the sign.
        var absArmFinalRow = armRepairTeachesAbs.SourceRowReadings
            .Single(reading => reading.Lesson == CollisionRepairPairedPanels.SecondWindowLastLesson);
        var signArmFinalRow = armRepairTeachesSign.SourceRowReadings
            .Single(reading => reading.Lesson == CollisionRepairPairedPanels.SecondWindowLastLesson);
        output.WriteLine(
            $"142 исходная строка на уроке {CollisionRepairPairedPanels.SecondWindowLastLesson}: "
            + $"учившее модуль {absArmFinalRow.SourceRowCorrect}/{absArmFinalRow.SourceRowDenominator}, "
            + $"учившее знак {signArmFinalRow.SourceRowCorrect}/{signArmFinalRow.SourceRowDenominator}");
        Assert.Equal(
            CollisionRepairPairedPanels.SecondSourceRowCorrectBeforeRegression,
            absArmFinalRow.SourceRowCorrect);
        Assert.Equal(
            CollisionRepairPairedPanels.SecondSourceRowCorrectAfterRegression,
            signArmFinalRow.SourceRowCorrect);
        Assert.Equal(
            CollisionRepairPairedPanels.SourceRowDenominator,
            absArmFinalRow.SourceRowDenominator);
        Assert.Equal(
            CollisionRepairPairedPanels.SourceRowDenominator,
            signArmFinalRow.SourceRowDenominator);

        // The regression is precisely a worsening, not a fluctuation within equality.
        Assert.True(signArmFinalRow.SourceRowCorrect < absArmFinalRow.SourceRowCorrect);

        // There are 135 switched lessons: this is how many records carry the label of a corrected lesson.
        var switchedLessons = armRepairTeachesSign.SourceRowReadings
            .Count(reading => reading.TreatmentLabel == CollisionRepairPairedPanels.CorrectedTreatmentLabel);

        // There are 15 shared repeatedly corrected lessons: BOTH arms have them.
        var sharedSecondCorrections = armRepairTeachesSign.SourceRowReadings
            .Count(reading => reading.TreatmentLabel == CollisionRepairPairedPanels.CorrectedSecondTreatmentLabel);
        output.WriteLine(
            $"142 переключено уроков {switchedLessons}, общих повторных исправлений "
            + $"{sharedSecondCorrections}, предъявлений верного знака: учившее знак "
            + $"{switchedLessons + sharedSecondCorrections}, учившее модуль {sharedSecondCorrections}");
        Assert.Equal(CollisionRepairPairedPanels.SecondSwitchedLessons, switchedLessons);
        Assert.Equal(CollisionRepairPairedPanels.SharedSecondCorrections, sharedSecondCorrections);

        // The full exposure to the right sign: 150 for the arm that taught the sign and 15 for the second one.
        // The shared 15 repeated corrections remain a SEPARATE treatment and are not subtracted from
        // the number of exposures.
        Assert.Equal(
            CollisionRepairPairedPanels.SecondCorrectSignExposuresInSignArm,
            switchedLessons + sharedSecondCorrections);
        Assert.Equal(
            CollisionRepairPairedPanels.SecondCorrectSignExposuresInAbsArm,
            sharedSecondCorrections);

        // The panel as a whole is NOT an independent exam: the sign row was presented in
        // training. The flag is derived from the declared list of trained rows. And this is
        // precisely an ESTABLISHED fact, not a lack of knowledge: the composition of what was presented is known here.
        Assert.True(secondComparison.PanelHoldoutStatusEstablished);
        Assert.False(secondComparison.PanelIsIndependentHoldout);
        Assert.Contains(
            CollisionRepairPairedPanels.SignPairName,
            secondComparisonSpec.PanelPairsPresentInTraining);

        // A positive control of the same flag: a panel without trained rows
        // is considered an exam, otherwise "not an exam" would simply be a constant answer.
        Assert.True(CollisionRepairPairedPanels.HypotheticalHoldoutSpec().PanelIsIndependentHoldout);

        // ---- Item 3: recomputing matrix 143 and the contrast labels by coordinates ----

        // The specification of the factor breakdown: window 230…290, 61 macro steps, 3 rows per cell.
        var factorSpec = CollisionRepairPairedPanels.FactorSpec();

        // The four semantic cells are assembled from the same two arms.
        var factorCells = CollisionRepairPairedPanels.DeclaredCells
            .Select(cell => PairedLearningEffectSummary.BuildCell(
                cell.CellName,
                cell.NamePresenceLabel,
                cell.RuleLabel,
                cell.PairIds,
                armSquareTeachesSign.PanelPoints,
                armSquareTeachesAbs.PanelPoints,
                factorSpec))
            .ToList();

        // The cell means and the requested contrasts are computed by one breakdown.
        var factorSummary = PairedLearningEffectSummary.SummarizeCells(factorCells, factorSpec);

        // The actual values are printed to the run log BEFORE the assertions.
        output.WriteLine(
            $"143 разбор факторов: отказ {factorSummary.RefusalCode}, объявлено крупных шагов "
            + $"{factorSummary.DeclaredMacroSteps}, посчитано {factorSummary.MacroSteps}");
        foreach (var cell in factorSummary.Cells)
            output.WriteLine(
                $"143 клетка {cell.CellName} ({cell.NamePresenceLabel}; {cell.RuleLabel}): шагов "
                + $"{cell.MacroSteps}, показаний пар {cell.PairCheckpoints}, доля {cell.Fraction.Mean} "
                + $"({cell.Fraction.PositiveCount}+/{cell.Fraction.NegativeCount}−), отступ "
                + $"{cell.Margin.Mean} ({cell.Margin.PositiveCount}+/{cell.Margin.NegativeCount}−)");
        foreach (var contrast in factorSummary.Contrasts)
            output.WriteLine(
                $"143 контраст {contrast.Naming.MinuendCell}−{contrast.Naming.SubtrahendCell}: "
                + $"{contrast.Naming.DerivedLabel}; меняется {contrast.Naming.VariedFactorName}, "
                + $"закреплено {contrast.Naming.HeldFactorName}; доля {contrast.Fraction.Mean} "
                + $"({contrast.Fraction.PositiveCount}+/{contrast.Fraction.NegativeCount}−), отступ "
                + $"{contrast.Margin.Mean} ({contrast.Margin.PositiveCount}+/{contrast.Margin.NegativeCount}−)");

        // There was no refusal, and the declared number of macro steps matched the computed one.
        Assert.Equal(PairedLearningEffectSummary.NoRefusal, factorSummary.RefusalCode);
        Assert.Equal(CollisionRepairPairedPanels.FactorMacroSteps, factorSummary.DeclaredMacroSteps);
        Assert.Equal(CollisionRepairPairedPanels.FactorMacroSteps, factorSummary.MacroSteps);

        // Twelve rows are laid out into four cells, three in each.
        Assert.Equal(CollisionRepairPairedPanels.DeclaredCells.Length, factorSummary.Cells.Count);
        Assert.Equal(
            CollisionRepairPairedPanels.TwelvePairPanel.Length,
            CollisionRepairPairedPanels.DeclaredCells.Sum(cell => cell.PairIds.Length));

        // The four cell means matched those declared by the card on both axes.
        foreach (var expectedCell in CollisionRepairPairedPanels.DeclaredCells)
        {
            // A cell is looked up by its letter, not by its position in the list.
            var measuredCell = factorSummary.Cells
                .Single(cell => cell.CellName == expectedCell.CellName);

            // The mean of the fraction of correct tokens of this cell.
            Assert.Equal(
                expectedCell.DeclaredFractionMean,
                measuredCell.Fraction.Mean,
                PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

            // The mean of the preference margin of this cell.
            Assert.Equal(
                expectedCell.DeclaredMarginMean,
                measuredCell.Margin.Mean,
                PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

            // Each cell is computed on all 61 macro steps of the window.
            Assert.Equal(CollisionRepairPairedPanels.FactorMacroSteps, measuredCell.MacroSteps);

            // A cell has three times as many pair readings: 183 is not 61, the denominators are different.
            Assert.Equal(
                CollisionRepairPairedPanels.FactorPairCheckpointsPerCell,
                measuredCell.PairCheckpoints);
            Assert.NotEqual(measuredCell.MacroSteps, measuredCell.PairCheckpoints);
        }

        // The doubling cell with the sign name is positive by the fraction not at every step:
        // 54 positive against 7 negative among the macro steps.
        var doublingWithSignNameCell = factorSummary.Cells
            .Single(cell => cell.CellName == CollisionRepairPairedPanels.DoublingWithSignNameCellName);
        Assert.Equal(
            CollisionRepairPairedPanels.DoublingWithSignNameFractionPositive,
            doublingWithSignNameCell.Fraction.PositiveCount);
        Assert.Equal(
            CollisionRepairPairedPanels.DoublingWithSignNameFractionNegative,
            doublingWithSignNameCell.Fraction.NegativeCount);

        // Its own value is positive by the fraction but negative by the margin: the two axes give
        // a different order of the cells, and the card forbids merging them into one conclusion.
        Assert.Equal(1, doublingWithSignNameCell.Fraction.MeanSign);
        Assert.Equal(-1, doublingWithSignNameCell.Margin.MeanSign);

        // The four contrasts matched those declared by the card on both axes, and the label
        // of each is DERIVED from the coordinates of the cells, not accepted in words.
        foreach (var expectedContrast in CollisionRepairPairedPanels.DeclaredContrasts)
        {
            // A contrast is looked up by the letters of the cells.
            var measuredContrast = factorSummary.Contrasts.Single(contrast =>
                contrast.Naming.MinuendCell == expectedContrast.MinuendCell
                && contrast.Naming.SubtrahendCell == expectedContrast.SubtrahendCell);

            // The mean of the fraction of correct tokens of this contrast.
            Assert.Equal(
                expectedContrast.DeclaredFractionMean,
                measuredContrast.Fraction.Mean,
                PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

            // The mean of the preference margin of this contrast.
            Assert.Equal(
                expectedContrast.DeclaredMarginMean,
                measuredContrast.Margin.Mean,
                PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

            // The changing factor is derived correctly: it is precisely its contribution that is measured.
            Assert.Equal(expectedContrast.ExpectedVariedFactor, measuredContrast.Naming.VariedFactorName);

            // The contrast is single-factor: the second factor is shared by the cells.
            Assert.True(measuredContrast.Naming.IsSingleFactorContrast);
        }

        // The signs of the two main contrasts matched the declared ones: they are positive ON AVERAGE,
        // but not at every point, and the counter points are preserved next to the mean gain.
        var nameUnderDoubling = factorSummary.Contrasts.Single(contrast =>
            contrast.Naming.MinuendCell == CollisionRepairPairedPanels.DoublingWithSignNameCellName
            && contrast.Naming.SubtrahendCell == CollisionRepairPairedPanels.DoublingWithoutSignNameCellName);
        Assert.Equal(CollisionRepairPairedPanels.FactorMacroSteps, nameUnderDoubling.Fraction.PositiveCount);
        Assert.Equal(0, nameUnderDoubling.Fraction.NegativeCount);
        Assert.Equal(
            CollisionRepairPairedPanels.NameUnderDoublingMarginPositive,
            nameUnderDoubling.Margin.PositiveCount);
        Assert.Equal(
            CollisionRepairPairedPanels.NameUnderDoublingMarginNegative,
            nameUnderDoubling.Margin.NegativeCount);

        // The second main contrast: the rule under a name without the sign.
        var ruleUnderNameWithoutSign = factorSummary.Contrasts.Single(contrast =>
            contrast.Naming.MinuendCell == CollisionRepairPairedPanels.SignWithoutSignNameCellName
            && contrast.Naming.SubtrahendCell == CollisionRepairPairedPanels.DoublingWithoutSignNameCellName);
        Assert.Equal(
            CollisionRepairPairedPanels.RuleUnderNameWithoutSignFractionPositive,
            ruleUnderNameWithoutSign.Fraction.PositiveCount);
        Assert.Equal(
            CollisionRepairPairedPanels.RuleUnderNameWithoutSignFractionNegative,
            ruleUnderNameWithoutSign.Fraction.NegativeCount);
        Assert.Equal(CollisionRepairPairedPanels.FactorMacroSteps, ruleUnderNameWithoutSign.Margin.PositiveCount);
        Assert.Equal(0, ruleUnderNameWithoutSign.Margin.NegativeCount);

        // The cell without the sign in its name is negative by the fraction, although its contrast is positive:
        // "better than the control" does not mean an improvement relative to the other training arm.
        var signWithoutSignNameCell = factorSummary.Cells
            .Single(cell => cell.CellName == CollisionRepairPairedPanels.SignWithoutSignNameCellName);
        Assert.Equal(-1, signWithoutSignNameCell.Fraction.MeanSign);
        Assert.Equal(1, ruleUnderNameWithoutSign.Fraction.MeanSign);

        // CORRECTION OF THE LABEL. The difference "the sign cell with the sign name" minus "the sign cell
        // without the sign name" measures the contribution of the NAME with the sign rule fixed. In
        // the historical report it was called the contribution of the rule: this is the very
        // naming error being corrected. What is corrected is the label by the cell coordinates; the historical
        // raw numbers do not change and are checked right here against the declared means.
        var signCellWithSignName = factorCells
            .Single(cell => cell.CellName == CollisionRepairPairedPanels.SignWithSignNameCellName);
        var signCellWithoutSignName = factorCells
            .Single(cell => cell.CellName == CollisionRepairPairedPanels.SignWithoutSignNameCellName);
        var nameUnderSignRuleNaming = PairedLearningEffectSummary.NameContrast(
            signCellWithSignName,
            signCellWithoutSignName);
        output.WriteLine(
            "143 исправленная подпись: " + nameUnderSignRuleNaming.DerivedLabel
            + "; меняется " + nameUnderSignRuleNaming.VariedFactorName
            + ", закреплено " + nameUnderSignRuleNaming.HeldFactorName
            + " = " + nameUnderSignRuleNaming.HeldFactorValue);

        // The right label by coordinates: the contribution of the NAME is measured.
        Assert.Equal(PairedLearningEffectSummary.VariedFactorName, nameUnderSignRuleNaming.VariedFactorName);
        Assert.Equal(PairedLearningEffectSummary.VariedFactorRule, nameUnderSignRuleNaming.HeldFactorName);
        Assert.Equal(PairedLearningEffectSummary.RuleSign, nameUnderSignRuleNaming.HeldFactorValue);

        // The historical WRONG label of this same difference is not reproduced: it is not called
        // the contribution of the rule in any form.
        Assert.NotEqual(PairedLearningEffectSummary.VariedFactorRule, nameUnderSignRuleNaming.VariedFactorName);

        // The reverse comparison is the very assertion that would have failed before
        // the correction of the naming: the contribution of the RULE under a name with the sign is given by ANOTHER pair
        // of cells, "the sign cell with the sign name" minus "the doubling cell with the sign name".
        var ruleUnderSignNameNaming = PairedLearningEffectSummary.NameContrast(
            signCellWithSignName,
            doublingWithSignNameCellSource(factorCells));
        output.WriteLine(
            "143 вклад правила даёт другая пара клеток: " + ruleUnderSignNameNaming.DerivedLabel);
        Assert.Equal(PairedLearningEffectSummary.VariedFactorRule, ruleUnderSignNameNaming.VariedFactorName);
        Assert.Equal(PairedLearningEffectSummary.VariedFactorName, ruleUnderSignNameNaming.HeldFactorName);
        Assert.Equal(PairedLearningEffectSummary.NameContainsSign, ruleUnderSignNameNaming.HeldFactorValue);

        // The two labels are not mixed up with each other: their pairs of cells are different.
        Assert.NotEqual(
            nameUnderSignRuleNaming.SubtrahendCell,
            ruleUnderSignNameNaming.SubtrahendCell);

        // A negative control of the labelling instrument: when BOTH factors differ,
        // no single-factor label is given out at all.
        var mixedNaming = PairedLearningEffectSummary.NameContrast(
            signCellWithSignName,
            factorCells.Single(cell =>
                cell.CellName == CollisionRepairPairedPanels.DoublingWithoutSignNameCellName));
        Assert.False(mixedNaming.IsSingleFactorContrast);
        Assert.Equal(PairedLearningEffectSummary.VariedFactorBoth, mixedNaming.VariedFactorName);

        // Looking up the doubling cell with the sign name among the assembled cells.
        static NamedCellEffect doublingWithSignNameCellSource(IReadOnlyList<NamedCellEffect> cells)
            => cells.Single(cell =>
                cell.CellName == CollisionRepairPairedPanels.DoublingWithSignNameCellName);

        // NEGATIVE CONTROL OF THE LESSON IDENTIFICATION. An equal number of points in two cells does not
        // yet mean that these are the same lessons: the minuend cell was left with lessons
        // 230 and 232, and the subtrahend cell with 231 and 232. The lengths are equal, so a protection
        // that compares only the number of points lets such a case through, and position 0 would subtract
        // lesson 231 from lesson 230. This is not a paired observation. The cells are declared
        // entirely here: not a single forward pass, nor a backward one, nor an optimizer
        // update, nor a generation; no model is created at all.
        var lessonIdentitySummary = PairedLearningEffectSummary.SummarizeCells(
            CollisionRepairLessonIdentityCells.DeclaredCells(),
            CollisionRepairLessonIdentityCells.DeclaredSpec());

        // The actual values are printed to the run log BEFORE the assertions.
        output.WriteLine(
            $"Разошедшиеся уроки клеток: отказ {lessonIdentitySummary.RefusalCode}, контрастов "
            + $"{lessonIdentitySummary.Contrasts.Count}, уроки уменьшаемого ["
            + string.Join(",", CollisionRepairLessonIdentityCells.MinuendLessons)
            + "], уроки вычитаемого ["
            + string.Join(",", CollisionRepairLessonIdentityCells.SubtrahendLessons)
            + $"], длины шаговых рядов {CollisionRepairLessonIdentityCells.MinuendLessons.Length}"
            + $"/{CollisionRepairLessonIdentityCells.SubtrahendLessons.Length}");

        // The lengths of the step series of the cells are EQUAL: that is exactly why the case slipped past
        // the former protection, which compared only the number of points of both axes.
        Assert.Equal(
            CollisionRepairLessonIdentityCells.MinuendLessons.Length,
            CollisionRepairLessonIdentityCells.SubtrahendLessons.Length);

        // While the lesson numbers are different: the identification of the observation did not match in the cells.
        Assert.NotEqual(
            CollisionRepairLessonIdentityCells.MinuendLessons,
            CollisionRepairLessonIdentityCells.SubtrahendLessons);

        // The refusal is named by ITS OWN identification, not by the general code of mismatched lengths: the helper
        // is forbidden to silently intersect the lesson windows.
        Assert.Equal(
            PairedLearningEffectSummary.CellLessonIdentityMismatchRefusal,
            lessonIdentitySummary.RefusalCode);

        // Not a single contrast is given out: on a refusal the numeric difference is not computed at all.
        Assert.Empty(lessonIdentitySummary.Contrasts);

        // The means of the cells themselves are preserved at the same time: the refusal concerns the DIFFERENCE of two cells,
        // not the cells that were read separately.
        Assert.Equal(
            CollisionRepairLessonIdentityCells.DeclaredCells().Count,
            lessonIdentitySummary.Cells.Count);

        // The positive control is NOT duplicated here: it is served by the breakdown of 143 already computed
        // above, where all four cells are computed on ONE AND THE SAME 61 lessons. There
        // is no refusal there (the assertion above), and all four declared contrasts are given out. Without
        // this control the refusal above would simply be a constant answer of the helper.
        Assert.Equal(
            CollisionRepairPairedPanels.DeclaredContrasts.Length,
            factorSummary.Contrasts.Count);

        // ---- Item 4: small synthetic cases of the same Fact ----

        // A common wave of levels cancels out in the difference: one and the same series added to both
        // arms does not change the difference Δ at all. This is an algebraic property of a difference, and
        // not a measured property of these experiments: in 141 the range of the difference is larger than the range of the arms.
        var baseLeftLevels = CollisionRepairSyntheticSeries.BaseLeftLevels;
        var baseRightLevels = CollisionRepairSyntheticSeries.BaseRightLevels;
        var commonWave = CollisionRepairSyntheticSeries.CommonWave;
        var deltaWithoutWave = PairedLearningEffectSummary.Axis(
            "разница без волны",
            baseLeftLevels.Select((value, index) => value - baseRightLevels[index]).ToList());
        var deltaWithWave = PairedLearningEffectSummary.Axis(
            "разница с общей волной",
            baseLeftLevels
                .Select((value, index) => value + commonWave[index] - (baseRightLevels[index] + commonWave[index]))
                .ToList());
        output.WriteLine(
            $"Синтетика, общая волна: размах уровня слева {baseLeftLevels.Max() - baseLeftLevels.Min()}, "
            + $"с волной {baseLeftLevels.Select((v, i) => v + commonWave[i]).Max() - baseLeftLevels.Select((v, i) => v + commonWave[i]).Min()}, "
            + $"среднее разницы без волны {deltaWithoutWave.Mean}, с волной {deltaWithWave.Mean}");

        // The wave raised the range of each level but did not touch the difference at all.
        Assert.True(
            baseLeftLevels.Select((value, index) => value + commonWave[index]).Max()
            - baseLeftLevels.Select((value, index) => value + commonWave[index]).Min()
            > baseLeftLevels.Max() - baseLeftLevels.Min());
        Assert.Equal(
            deltaWithoutWave.Mean,
            deltaWithWave.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);
        Assert.Equal(deltaWithoutWave.PositiveCount, deltaWithWave.PositiveCount);
        Assert.Equal(deltaWithoutWave.NegativeCount, deltaWithWave.NegativeCount);

        // Swapping the arms changes the sign: the same difference turned the other way round.
        var swappedComparison = PairedLearningEffectSummary.Summarize(
            armFirstGrainTwenty.PanelPoints,
            armFirstGrainFive.PanelPoints,
            CollisionRepairPairedPanels.FirstComparisonSpecSwapped());
        output.WriteLine(
            $"Обмен плечами 141: доля {swappedComparison.Fraction!.Mean} "
            + $"({swappedComparison.Fraction.PositiveCount}+/{swappedComparison.Fraction.NegativeCount}−), "
            + $"отступ {swappedComparison.Margin!.Mean}");
        Assert.Equal(PairedLearningEffectSummary.NoRefusal, swappedComparison.RefusalCode);
        Assert.Equal(
            -firstComparison.Fraction.Mean,
            swappedComparison.Fraction.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);
        Assert.Equal(
            -firstComparison.Margin.Mean,
            swappedComparison.Margin.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

        // The sign counters swapped places and did not get lost.
        Assert.Equal(firstComparison.Fraction.PositiveCount, swappedComparison.Fraction.NegativeCount);
        Assert.Equal(firstComparison.Fraction.NegativeCount, swappedComparison.Fraction.PositiveCount);

        // A tie keeps its meaning: a zero point stays in the common denominator, and when
        // the directions are equal no direction is chosen.
        var tieAxis = PairedLearningEffectSummary.Axis("ничья", CollisionRepairSyntheticSeries.TieSeries);
        output.WriteLine(
            $"Синтетика, ничья: {tieAxis.PositiveCount}+/{tieAxis.NegativeCount}−/{tieAxis.ZeroCount}=0, "
            + $"самый частый знак {tieAxis.MajoritySign}, доля {tieAxis.MajorityFraction}");
        Assert.Equal(PairedLearningEffectSummary.TieMajority, tieAxis.MajoritySign);
        Assert.Equal(tieAxis.PositiveCount, tieAxis.NegativeCount);
        Assert.True(tieAxis.ZeroCount > 0);
        Assert.Equal(CollisionRepairSyntheticSeries.TieSeries.Length, tieAxis.PositiveCount + tieAxis.NegativeCount + tieAxis.ZeroCount);

        // A zero denominator keeps its meaning: zero out of zero does NOT become a zero fraction,
        // such a lesson is rejected, and its number is visible outside.
        var zeroDenominatorComparison = PairedLearningEffectSummary.Summarize(
            CollisionRepairSyntheticSeries.LeftWithZeroDenominator(),
            CollisionRepairSyntheticSeries.RightPlain(),
            CollisionRepairSyntheticSeries.SyntheticSpec());
        output.WriteLine(
            $"Синтетика, нулевой знаменатель: совпало {zeroDenominatorComparison.MatchedPoints}, "
            + $"отвергнуто {string.Join(",", zeroDenominatorComparison.RejectedLessons)}");
        Assert.Contains(
            CollisionRepairSyntheticSeries.ZeroDenominatorLesson,
            zeroDenominatorComparison.RejectedLessons);
        Assert.Equal(
            CollisionRepairSyntheticSeries.SyntheticWindowLength - 1,
            zeroDenominatorComparison.MatchedPoints);

        // An absent point does not disappear silently: its number gets into the list of gaps,
        // and the number of matching points is smaller than the declared window.
        var missingPointComparison = PairedLearningEffectSummary.Summarize(
            CollisionRepairSyntheticSeries.LeftWithMissingLesson(),
            CollisionRepairSyntheticSeries.RightPlain(),
            CollisionRepairSyntheticSeries.SyntheticSpec());
        output.WriteLine(
            $"Синтетика, пропуск: совпало {missingPointComparison.MatchedPoints} из "
            + $"{missingPointComparison.DeclaredWindowLength}, пропущено "
            + $"{string.Join(",", missingPointComparison.MissingLessons)}");
        Assert.Contains(
            CollisionRepairSyntheticSeries.MissingLesson,
            missingPointComparison.MissingLessons);
        Assert.Equal(
            CollisionRepairSyntheticSeries.SyntheticWindowLength - 1,
            missingPointComparison.MatchedPoints);
        Assert.True(missingPointComparison.MatchedPoints < missingPointComparison.DeclaredWindowLength);

        // The majority of signs and the sign of the mean CAN DIFFER: one large point
        // tips the mean, while the majority stays with the other direction.
        var disagreeingAxis = PairedLearningEffectSummary.Axis(
            "большинство против среднего",
            CollisionRepairSyntheticSeries.MajorityAgainstMeanSeries);
        output.WriteLine(
            $"Синтетика, большинство против среднего: среднее {disagreeingAxis.Mean}, знак среднего "
            + $"{disagreeingAxis.MeanSign}, самый частый знак {disagreeingAxis.MajoritySign}, согласие "
            + $"{disagreeingAxis.MajorityAgreesWithMeanSign}");
        Assert.Equal(1, disagreeingAxis.MeanSign);
        Assert.Equal(PairedLearningEffectSummary.NegativeMajority, disagreeingAxis.MajoritySign);
        Assert.False(disagreeingAxis.MajorityAgreesWithMeanSign);

        // A positive control of the same field: on agreement it is true, otherwise the "no"
        // above would be a constant answer.
        Assert.True(PairedLearningEffectSummary
            .Axis("согласие", CollisionRepairSyntheticSeries.AgreeingSeries)
            .MajorityAgreesWithMeanSign);

        // A change of the target map forbids splicing: the numbers are not given out at all, the reason is named.
        var foreignMapComparison = PairedLearningEffectSummary.Summarize(
            CollisionRepairSyntheticSeries.LeftPlain(),
            CollisionRepairSyntheticSeries.RightWithForeignTargetMap(),
            CollisionRepairSyntheticSeries.SyntheticSpec());
        output.WriteLine(
            $"Синтетика, чужая целевая карта: отказ {foreignMapComparison.RefusalCode}, совпало "
            + $"{foreignMapComparison.MatchedPoints}");
        Assert.Equal(
            PairedLearningEffectSummary.TargetMapMismatchRefusal,
            foreignMapComparison.RefusalCode);
        Assert.Null(foreignMapComparison.Fraction);
        Assert.Null(foreignMapComparison.Margin);
        Assert.Equal(0, foreignMapComparison.MatchedPoints);

        // A change of the reading profile forbids splicing in the same way.
        var foreignProfileComparison = PairedLearningEffectSummary.Summarize(
            CollisionRepairSyntheticSeries.LeftPlain(),
            CollisionRepairSyntheticSeries.RightWithForeignReadoutProfile(),
            CollisionRepairSyntheticSeries.SyntheticSpec());
        Assert.Equal(
            PairedLearningEffectSummary.ReadoutProfileMismatchRefusal,
            foreignProfileComparison.RefusalCode);
        Assert.Null(foreignProfileComparison.Fraction);

        // A positive control of both refusals: with one map and one profile
        // the comparison took place, otherwise the refusal would be a constant answer of the instrument.
        var compatibleComparison = PairedLearningEffectSummary.Summarize(
            CollisionRepairSyntheticSeries.LeftPlain(),
            CollisionRepairSyntheticSeries.RightPlain(),
            CollisionRepairSyntheticSeries.SyntheticSpec());
        Assert.Equal(PairedLearningEffectSummary.NoRefusal, compatibleComparison.RefusalCode);
        Assert.Equal(
            CollisionRepairSyntheticSeries.SyntheticWindowLength,
            compatibleComparison.MatchedPoints);

        // The result of this addendum is separate counters, the scope of the conclusion and the price, and NOT one
        // general admission flag: there is no such flag in the result of any comparison.
        foreach (var summary in new[] { firstComparison, secondComparison, compatibleComparison })
        {
            // The scope of the conclusion is named in words and is not replaced by a "fit" flag.
            Assert.False(string.IsNullOrWhiteSpace(summary.Scope));

            // The price is named separately: zero for the model, non-zero for the time.
            Assert.Equal(PairedLearningEffectSummary.ZeroModelCostNote, summary.CostNote);
        }

        // The comparison result has not a single property with a general admission flag.
        var summaryMemberNames = typeof(PairedEffectSummary)
            .GetProperties()
            .Select(property => property.Name)
            .ToList();
        output.WriteLine("Свойства итога сравнения: " + string.Join(", ", summaryMemberNames));
        Assert.DoesNotContain(
            summaryMemberNames,
            name => CollisionRepairOppositeOrderEndpoints.UniversalAdmissionNameFragments.Any(fragment =>
                name.Contains(fragment, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// The comparison of ready receipts works WITHOUT a model factory, and the forbidden factory
    /// records an error on any call (the card, the table of targeted checks,
    /// line 251).
    ///
    /// What this means in human terms. When both stages have already finished, their receipts
    /// are compared by the saved numbers. At this step no model is needed at all: neither
    /// a weight load, nor a pass, nor a trainer. The card requires this directly (lines
    /// 213 and 263: the comparison gives zero model passes and updates). Otherwise
    /// the "comparison" will imperceptibly turn into one more model run, and its cost
    /// will be attributed to the report, and its result to the repair.
    ///
    /// The real product owner of the behaviour is the same product accuracy
    /// meter that compares the receipt BEFORE and the receipt AFTER:
    /// DynamicGraphAccuracyMeter.Measure, the file
    /// 21.AgentInfrastructure/Logical/DynamicGraphAccuracyMeter.cs, line 32. What is
    /// checked here is a different property of it than in the case of line 249: not the meaning of the axes but
    /// the fact that the comparison has not a single seam through which a model could be created
    /// at all.
    ///
    /// How this is proven. By three instruments and one structure of the contract. The instruments: a forbidden
    /// training session factory (the product contract
    /// IIncrementalTrainingSessionFactory, the file 14.ContinuousLearning/Fabric/Interfaces.cs,
    /// lines 195-206), a forbidden factory of the model itself and a forbidden trainer. After
    /// the comparison there are zero calls to them and zero recorded errors; that each instrument
    /// is live is proven separately by one direct call. The structure of the contract: among the arguments of the comparison
    /// method there is not a single way to create a model, neither the model itself,
    /// nor a training session, nor a factory, nor any other callable argument. Therefore
    /// zero calls is not an accident of the run but a property of the seam.
    ///
    /// Where the numbers come from. Ready artificial receipts: stage A is zero updates,
    /// twenty correct tokens out of twenty-three, a margin of −0.476766; stage B is ten
    /// updates, twenty-two out of twenty-three, a margin of +0.508705 (the card, lines
    /// 116-117 and the expense table, lines 209-213). These are preset receipt values
    /// permitted by line 102, not a measurement.
    ///
    /// The boundary of the case, I say it myself. It does not prove a single real weight
    /// update, nor a new epoch by weights only, nor the restoration of an answer. Nor does it
    /// prove the behaviour of the future comparer of ready receipts from the card
    /// (CompareCompletedReceipts, line 144): that method is not in the tree, and this work order
    /// did not create it.
    ///
    /// The model expense: 0 forward passes, 0 backward ones, 0 optimizer updates,
    /// 0 weight loads, no model is created at all.
    /// </summary>
    [Fact]
    public void CompletedReceiptComparisonDoesNotInvokeModel()
    {
        // The forbidden training session factory: any call is a recorded error.
        var forbiddenSessionFactory = new CollisionRepairForbiddenSessionFactory();

        // The forbidden factory of the model itself: a call to it is recorded too.
        var forbiddenModelCalls = 0;
        Func<Native.LlmModel> forbiddenModelFactory = () =>
        {
            // The count of calls is kept before the throw, otherwise a call would remain unnoticed.
            forbiddenModelCalls++;
            throw new InvalidOperationException(
                "Сравнению готовых расписок запрещено создавать модель.");
        };

        // The forbidden trainer: the third instrument of the same purpose.
        var forbiddenLearner = new CollisionRepairForbiddenLearner();

        // The ready receipt of stage A: an untouched arm, zero updates.
        var completedStageA = CollisionRepairCompletedReceipt.UntreatedStage();

        // The ready receipt of stage B: the repair, ten updates.
        var completedStageB = CollisionRepairCompletedReceipt.RepairedStage();

        // The comparison of two READY receipts goes by the product meter over numbers.
        var comparison = Logical.DynamicGraphAccuracyMeter.Measure(
            CollisionRepairMetricAxes.LiveAccuracyNotPartOfThisCase,
            CollisionRepairMetricAxes.Receipt(completedStageA.CorrectTokens, completedStageA.Margin),
            CollisionRepairMetricAxes.Receipt(completedStageB.CorrectTokens, completedStageB.Margin),
            CollisionRepairMetricAxes.SplitProof());

        // The actual values are printed to the run log BEFORE the assertions.
        Assert.True(comparison.IsSuccess, comparison.ErrorCode + ": " + comparison.ErrorMessage);
        output.WriteLine(
            $"Расписка A: обновлений {completedStageA.CompletedUpdates}, верных "
            + $"{completedStageA.CorrectTokens} из {completedStageA.DenominatorTokens}, отступ "
            + $"{completedStageA.Margin}");
        output.WriteLine(
            $"Расписка B: обновлений {completedStageB.CompletedUpdates}, верных "
            + $"{completedStageB.CorrectTokens} из {completedStageB.DenominatorTokens}, отступ "
            + $"{completedStageB.Margin}");
        output.WriteLine(
            $"Сравнение: прибавка знаков {comparison.Value!.Accuracy.AccuracyDelta}, отступ "
            + $"{comparison.Value.HeldOutRewardMargin}, числовой порог "
            + $"{comparison.Value.MeetsQ30NumericalGate}");
        output.WriteLine(
            $"Обращения приборов после сравнения: фабрика сессии "
            + $"{forbiddenSessionFactory.Invocations}, фабрика модели {forbiddenModelCalls}, "
            + $"обучатель {forbiddenLearner.Invocations}");

        // The comparison really took place: exactly two correct tokens are acquired.
        Assert.Equal(
            CollisionRepairMetricAxes.ExpectedTokenGainDelta,
            comparison.Value.Accuracy.AccuracyDelta,
            12);

        // Stage B still has no full answer: twenty-two is not twenty-three.
        Assert.False(
            CollisionRepairMetricAxes.IsWholeExact(
                completedStageB.CorrectTokens,
                completedStageB.DenominatorTokens));

        // The receipts of the stages differ in the declared number of completed updates.
        Assert.Equal(DeclaredUntreatedStageBudgetUpdates, completedStageA.CompletedUpdates);
        Assert.Equal(DeclaredStageBudgetUpdates, completedStageB.CompletedUpdates);

        // None of the three instruments was disturbed during the comparison.
        Assert.Equal(0, forbiddenSessionFactory.Invocations);
        Assert.Empty(forbiddenSessionFactory.RecordedErrors);
        Assert.Equal(0, forbiddenModelCalls);
        Assert.Equal(0, forbiddenLearner.Invocations);
        Assert.Empty(forbiddenLearner.RecordedErrors);

        // The structure of the seam: among the arguments of the comparison there is no way to create a model.
        var comparisonParameters = typeof(Logical.DynamicGraphAccuracyMeter)
            .GetMethod(nameof(Logical.DynamicGraphAccuracyMeter.Measure))!
            .GetParameters();
        output.WriteLine(
            "Доводы сравнения: "
            + string.Join(", ", comparisonParameters.Select(parameter => parameter.ParameterType.Name)));

        // There is not a single callable argument: there is simply nowhere to slip a factory in.
        Assert.DoesNotContain(
            comparisonParameters,
            parameter => typeof(Delegate).IsAssignableFrom(parameter.ParameterType));

        // There is no model and no training session among the arguments either.
        Assert.DoesNotContain(
            comparisonParameters,
            parameter => parameter.ParameterType == typeof(Native.LlmModel)
                || parameter.ParameterType == typeof(IncrementalTrainingSession)
                || parameter.ParameterType == typeof(IIncrementalTrainingSessionFactory));

        // A positive control of the instruments: each records exactly one error per call,
        // otherwise the zero calls above would mean nothing.
        // ================================================================
        // The addendum of the card, line 104: the same three instruments confirm
        // the absence of calls to the model factory for the new pure
        // helper of the paired comparison of saved readings AS WELL.
        // ================================================================

        // The repository root is identified by the solution file.
        var pairedRepositoryRoot = PairedLearningEffectSummary.ResolveRepositoryRoot();

        // The helper reads two saved arms and computes the paired difference in full.
        var pairedLeftArm = PairedLearningEffectSummary.LoadArm(
            pairedRepositoryRoot, CollisionRepairPairedPanels.GrainFiveArm);
        var pairedRightArm = PairedLearningEffectSummary.LoadArm(
            pairedRepositoryRoot, CollisionRepairPairedPanels.GrainTwentyArm);
        var pairedSummary = PairedLearningEffectSummary.Summarize(
            pairedLeftArm.PanelPoints,
            pairedRightArm.PanelPoints,
            CollisionRepairPairedPanels.FirstComparisonSpec());

        // It also assembles and breaks down the semantic cells of another experiment.
        var pairedSquareSignArm = PairedLearningEffectSummary.LoadArm(
            pairedRepositoryRoot, CollisionRepairPairedPanels.SquareTeachesSignArm);
        var pairedSquareAbsArm = PairedLearningEffectSummary.LoadArm(
            pairedRepositoryRoot, CollisionRepairPairedPanels.SquareTeachesAbsArm);
        var pairedFactorSpec = CollisionRepairPairedPanels.FactorSpec();
        var pairedFactorSummary = PairedLearningEffectSummary.SummarizeCells(
            CollisionRepairPairedPanels.DeclaredCells
                .Select(cell => PairedLearningEffectSummary.BuildCell(
                    cell.CellName,
                    cell.NamePresenceLabel,
                    cell.RuleLabel,
                    cell.PairIds,
                    pairedSquareSignArm.PanelPoints,
                    pairedSquareAbsArm.PanelPoints,
                    pairedFactorSpec))
                .ToList(),
            pairedFactorSpec);

        // The actual values are printed to the run log BEFORE the assertions.
        output.WriteLine(
            $"Помощник парного сравнения отработал: совпало точек {pairedSummary.MatchedPoints}, "
            + $"клеток {pairedFactorSummary.Cells.Count}, контрастов "
            + $"{pairedFactorSummary.Contrasts.Count}");
        output.WriteLine(
            $"Обращения приборов после помощника: фабрика сессии "
            + $"{forbiddenSessionFactory.Invocations}, фабрика модели {forbiddenModelCalls}, "
            + $"обучатель {forbiddenLearner.Invocations}");

        // The breakdown really took place and was not silently skipped.
        Assert.Equal(PairedLearningEffectSummary.NoRefusal, pairedSummary.RefusalCode);
        Assert.Equal(PairedLearningEffectSummary.NoRefusal, pairedFactorSummary.RefusalCode);

        // None of the three instruments was disturbed while the helper was working.
        Assert.Equal(0, forbiddenSessionFactory.Invocations);
        Assert.Empty(forbiddenSessionFactory.RecordedErrors);
        Assert.Equal(0, forbiddenModelCalls);
        Assert.Equal(0, forbiddenLearner.Invocations);
        Assert.Empty(forbiddenLearner.RecordedErrors);

        // The structure of the helper's seam: NOT ONE of its actions and not one of its records
        // has among its arguments a way to create a model. Therefore zero calls is a property of the seam, not
        // the luck of the run.
        var pairedHelperTypes = CollisionRepairPairedPanels.PairedHelperTypes;
        var pairedHelperParameters = pairedHelperTypes
            .SelectMany(type => type
                .GetMethods(
                    System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Static
                    | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.DeclaredOnly)
                .SelectMany(method => method.GetParameters())
                .Concat(type
                    .GetConstructors()
                    .SelectMany(constructor => constructor.GetParameters())))
            .ToList();
        output.WriteLine(
            $"Доводы помощника: всего {pairedHelperParameters.Count}, типов разобрано "
            + $"{pairedHelperTypes.Length}");

        // The search instrument is live: there are arguments at all, otherwise an empty list would prove nothing.
        Assert.NotEmpty(pairedHelperParameters);

        // There is not a single callable argument: there is simply nowhere to slip a factory in.
        Assert.DoesNotContain(
            pairedHelperParameters,
            parameter => typeof(Delegate).IsAssignableFrom(parameter.ParameterType));

        // There is no model, training session or session factory among the arguments either.
        Assert.DoesNotContain(
            pairedHelperParameters,
            parameter => parameter.ParameterType == typeof(Native.LlmModel)
                || parameter.ParameterType == typeof(IncrementalTrainingSession)
                || parameter.ParameterType == typeof(IIncrementalTrainingSessionFactory));

        // And there is no training step executor among the arguments.
        Assert.DoesNotContain(
            pairedHelperParameters,
            parameter => parameter.ParameterType == typeof(ISupervisedTrainingStepExecutor)
                || parameter.ParameterType == typeof(TrainingLoop.Trainer));

        // A comparison of ready receipts in the ABSENCE of a time series does not start
        // an evaluator for the sake of filling in the report: it honestly writes "the trajectory is not measured" and
        // keeps the valid final readings without touching a single instrument.
        var singlePointSummary = PairedLearningEffectSummary.Summarize(
            CollisionRepairSyntheticSeries.SingleEndpointLeft(),
            CollisionRepairSyntheticSeries.SingleEndpointRight(),
            CollisionRepairSyntheticSeries.SingleEndpointSpec());
        output.WriteLine(
            $"Без временного ряда: отказ {singlePointSummary.RefusalCode}, совпало точек "
            + $"{singlePointSummary.MatchedPoints}, траектория {singlePointSummary.TrajectoryScope}, "
            + $"доля {singlePointSummary.Fraction!.Mean}, отступ {singlePointSummary.Margin!.Mean}");

        // The trajectory is honestly declared unmeasured.
        Assert.Equal(
            PairedLearningEffectSummary.TrajectoryNotMeasuredScope,
            singlePointSummary.TrajectoryScope);

        // The final readings are preserved in the process, not zeroed and not invented.
        Assert.Equal(1, singlePointSummary.MatchedPoints);
        Assert.NotNull(singlePointSummary.Fraction);
        Assert.NotNull(singlePointSummary.Margin);
        Assert.Equal(
            CollisionRepairSyntheticSeries.SingleEndpointFractionDelta,
            singlePointSummary.Fraction.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);
        Assert.Equal(
            CollisionRepairSyntheticSeries.SingleEndpointMarginDelta,
            singlePointSummary.Margin.Mean,
            PairedLearningEffectSummary.RawDerivedAbsoluteTolerance);

        // A positive control of the same flag: on a series of two or more points
        // the trajectory is declared measured, otherwise "not measured" would be a constant
        // answer of the helper.
        Assert.Equal(
            PairedLearningEffectSummary.TrajectoryMeasuredScope,
            pairedSummary.TrajectoryScope);

        // The instruments are still undisturbed: the report is filled in without a single call.
        Assert.Equal(0, forbiddenSessionFactory.Invocations);
        Assert.Equal(0, forbiddenModelCalls);
        Assert.Equal(0, forbiddenLearner.Invocations);

        Assert.Throws<InvalidOperationException>(() => forbiddenSessionFactory.Create("code-doc"));
        Assert.Throws<InvalidOperationException>(() => forbiddenModelFactory());
        Assert.Throws<InvalidOperationException>(() => forbiddenLearner.Execute(null!, [1], 1f, []));
        output.WriteLine(
            $"Приборы живые: фабрика сессии {forbiddenSessionFactory.Invocations}, фабрика модели "
            + $"{forbiddenModelCalls}, обучатель {forbiddenLearner.Invocations}");
        Assert.Equal(1, forbiddenSessionFactory.Invocations);
        Assert.Single(forbiddenSessionFactory.RecordedErrors);
        Assert.Equal(1, forbiddenModelCalls);
        Assert.Equal(1, forbiddenLearner.Invocations);
        Assert.Single(forbiddenLearner.RecordedErrors);
    }
}

/// <summary>
/// The observed outcome of one repair stage: what the real controller of a series of lessons
/// actually did. All the fields are facts of the run, not expectations.
/// </summary>
/// <param name="CompletedLessons">How many lessons the controller actually brought to the end.</param>
/// <param name="PermitRequests">How many times it requested the permit to change the model (attempts).</param>
/// <param name="PermitReleases">How many times an issued permit was released after a completed lesson.</param>
/// <param name="TerminalLossesReturned">Whether the controller returned the terminal record of the stage.</param>
/// <param name="TerminalLossCount">How many losses there are in the terminal record, if there is one.</param>
/// <param name="SawNonNullSession">Whether the controller needed a non-null training session.</param>
/// <param name="RecordedRefusalIdentity">The identification of the recorded refusal, or the absence of a refusal.</param>
file readonly record struct CollisionRepairStageOutcome(
    int CompletedLessons,
    int PermitRequests,
    int PermitReleases,
    bool TerminalLossesReturned,
    int TerminalLossCount,
    bool SawNonNullSession,
    string RecordedRefusalIdentity);

/// <summary>
/// Control of one repair stage in this check: the material of the stage, a run through
/// the real product owner of a series of lessons and the card's rule, written out by hand,
/// on when a stage may be marked completed at all.
/// </summary>
file static class CollisionRepairStageControl
{
    /// <summary>
    /// The identification of a refused permit to change the model. It corresponds to the product
    /// behaviour of the training loop of continuous learning, which on a refused permit
    /// returns the ORIGINAL refusal code, not the general code of a training failure
    /// (14.ContinuousLearning/Training/IncrementalTrainer.cs, lines 891-916).
    /// </summary>
    internal const string PermitRefusedIdentity = "STEP_MUTATION_PERMIT_REFUSED";

    /// <summary>The identification "there was no refusal".</summary>
    internal const string NoRefusalIdentity = "NONE";

    /// <summary>
    /// The card's rule, written out BY HAND from line 250: a stage may be marked
    /// completed only when there is a terminal record, the number of completed
    /// updates matched the declared budget of the stage and there was no refused permit.
    /// Any mismatch of these identifications leaves the stage incomplete.
    /// </summary>
    internal static bool MayBeMarkedComplete(
        CollisionRepairStageOutcome outcome,
        int declaredStageBudgetUpdates)
        // The terminal record must exist: without it there is no stage receipt.
        => outcome.TerminalLossesReturned
            // The number of completed updates must match the declared budget.
            && outcome.CompletedLessons == declaredStageBudgetUpdates
            // A refused permit means an interrupted stage, not a completed one.
            && outcome.RecordedRefusalIdentity == NoRefusalIdentity;

    /// <summary>
    /// The material of the stage: one lesson per declared update, all with
    /// the former training purpose. The tokens of a lesson are only a carrier of the material here: the native
    /// trainer step is not called, so the model's vocabulary is not checked and not needed.
    /// </summary>
    internal static IReadOnlyList<TrainingLoop.SupervisedTokenStep> BuildRepairSeries(
        int declaredStageBudgetUpdates)
    {
        // One and the same fixed lesson text is repeated the needed number of times.
        var series = new TrainingLoop.SupervisedTokenStep[declaredStageBudgetUpdates];

        // Each lesson gets its own copy of the tokens, as the product loop does it.
        for (var index = 0; index < series.Length; index++)
            series[index] = new TrainingLoop.SupervisedTokenStep(
                new[] { 1, 2, 3, 4 },
                1.0f);

        // The material of the stage is ready and does not change any further.
        return series;
    }

    /// <summary>
    /// Runs a stage through the REAL product owner of a series of lessons
    /// (14.ContinuousLearning/Training/SupervisedTrainingExecution.cs, the default
    /// body of ExecuteSeries, lines 223-295) and returns the observed facts.
    /// </summary>
    /// <param name="series">The material of the stage: the lessons of the declared budget.</param>
    /// <param name="refuseAtPermitRequestNumber">
    /// The number of the permit request at which the permit owner refuses. One means
    /// a refusal BEFORE the first success, two means a refusal AFTER one success, an empty value is
    /// a positive control without a refusal.
    /// </param>
    internal static CollisionRepairStageOutcome RunStage(
        IReadOnlyList<TrainingLoop.SupervisedTokenStep> series,
        int? refuseAtPermitRequestNumber)
    {
        // The test lesson executor: it returns a finite loss and does not call the trainer.
        var lessonExecutor = new CollisionRepairLessonExecutor();

        // The controller is taken by the contract, so the default body of the interface works.
        ISupervisedTrainingStepExecutor seriesController = lessonExecutor;

        // The attempt counter: how many times the permit owner was asked for permission.
        var permitRequests = 0;

        // The draining counter: how many issued permits were released after a lesson.
        var permitReleases = 0;

        // The identification of the recorded refusal; while there was no refusal it is empty.
        var recordedRefusalIdentity = NoRefusalIdentity;

        // The terminal record of the stage: an array of losses per lesson. It does not exist yet.
        float[]? terminalLosses = null;

        try
        {
            // The very handover to the controller: the session is null (there is no model at all),
            // there are no adapters, there is no cancellation, and the last argument is the permit
            // callback, exactly the one that the card requires.
            terminalLosses = seriesController.ExecuteSeries(
                null!,
                series,
                [],
                CancellationToken.None,
                () =>
                {
                    // Every permit request is an attempt, and it is counted before the decision.
                    permitRequests++;

                    // At the assigned request number the permit owner refuses.
                    if (refuseAtPermitRequestNumber == permitRequests)
                    {
                        // The refusal is remembered by ITS OWN identification, not by a general failure code.
                        recordedRefusalIdentity = PermitRefusedIdentity;

                        // The refusal interrupts the series with a throw, as in the product loop.
                        throw new CollisionRepairPermitRefusedException();
                    }

                    // The permit is issued: its release after the lesson is the draining.
                    return new CollisionRepairPermit(() => permitReleases++);
                });
        }
        catch (CollisionRepairPermitRefusedException)
        {
            // The refused permit is observed; the terminal record remained absent.
        }

        // The facts of the stage are collected and are only read from here on.
        return new CollisionRepairStageOutcome(
            lessonExecutor.ExecutedLessons,
            permitRequests,
            permitReleases,
            terminalLosses is not null,
            terminalLosses?.Length ?? 0,
            lessonExecutor.SawNonNullSession,
            recordedRefusalIdentity);
    }
}

/// <summary>
/// The refusal to issue the permit to change the model in this check. The product refusal of the training
/// loop is declared as a private nested type and is not accessible to the check, so the permit
/// owner brings its own refusal here: the admission policy does belong to whoever brought the way
/// of taking the permit.
/// </summary>
file sealed class CollisionRepairPermitRefusedException : Exception
{
    /// <summary>The refusal is named in words, so that precisely this reason is visible in the log.</summary>
    internal CollisionRepairPermitRefusedException()
        : base(
            "Право на изменение модели перед уроком серии не выдано, "
            + "поэтому серия прервана.")
    {
    }
}

/// <summary>
/// An issued permit to change the model: it is released only after the lesson is
/// fully completed, and by this release the permit owner counts the completed lessons.
/// </summary>
file sealed class CollisionRepairPermit(Action onRelease) : IDisposable
{
    /// <summary>The release of the permit is the draining at the permit owner.</summary>
    public void Dispose() => onRelease();
}

/// <summary>
/// The test executor of one lesson: it keeps the fact of the call, returns a finite
/// loss and does not call the native trainer, so not a single real weight update
/// happens. It does not override the series, so the series is controlled by the product default
/// body of the contract.
/// </summary>
file sealed class CollisionRepairLessonExecutor : ISupervisedTrainingStepExecutor
{
    /// <summary>How many lessons the controller actually brought to execution.</summary>
    internal int ExecutedLessons { get; private set; }

    /// <summary>Whether the controller needed a non-null training session.</summary>
    internal bool SawNonNullSession { get; private set; }

    /// <summary>One lesson: the fact of execution is recorded, the weights did not move.</summary>
    public float Execute(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<Parameter> adapterParameters)
    {
        // A non-null session would mean that the controller needed a live model.
        if (session is not null)
            SawNonNullSession = true;

        // The lesson reached execution, so it is completed.
        ExecutedLessons++;

        // A finite loss: the controller must accept it as a number.
        return 0.5f;
    }
}

/// <summary>
/// One row of the frozen description of the fixture: as the card declared it. All the fields are
/// declared values, not observed ones.
/// </summary>
/// <param name="Id">The identification of the row: from the fixture file or declared by the card.</param>
/// <param name="Prompt">The task text of the row.</param>
/// <param name="Chosen">The chosen (right) answer of the row.</param>
/// <param name="Rejected">The rejected (wrong) answer of the row.</param>
/// <param name="IsTrainingMaterial">Whether the chosen answer of this row takes part in training.</param>
file sealed record CollisionRepairFrozenRow(
    string Id,
    string Prompt,
    string Chosen,
    string Rejected,
    bool IsTrainingMaterial);

/// <summary>
/// The frozen description of the fixture of the restore check: the declared fingerprint and
/// size of the file, the declared order of the rows and the product computation of a row fingerprint.
/// The expectations here are written out by hand from the card, the mechanisms are not asked for them.
/// </summary>
file static class CollisionRepairFrozenFixture
{
    /// <summary>
    /// The declared fingerprint of the fixture file (the card, lines 17 and 189).
    /// </summary>
    internal const string DeclaredFixtureSha256 =
        "fcf2e07aa283ad40622b7c05eee738d0c490c5c2448f686fde935775ecff1992";

    /// <summary>The declared size of the fixture file in bytes (the card, line 17).</summary>
    internal const long DeclaredFixtureBytes = 1135;

    /// <summary>
    /// The declared path of the fixture file. It is hard-coded into the source of the experimental run
    /// (experiments-v2/RP01-MICRO/CDG18/host/CollisionPostBatchRecoveryProbe.cs,
    /// lines 70-71), and the card permits reading the file at this path for a local
    /// run (line 17). The file lies OUTSIDE the repository, so its reachability
    /// is checked, not assumed.
    /// </summary>
    internal static readonly string DeclaredFixturePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), // the profile of whoever runs the test
        @"Documents\xiigen\llm mvp\design to code session\replanning\possibleDifs\2026-10-20-learning-ingress-and-retention-review\ingress\fixtures\correction-collision.json");

    /// <summary>
    /// The identification of the product refusal in identifying a training row
    /// (21.AgentInfrastructure/Logical/LogicalCapabilityTrainingAdmissionContracts.cs,
    /// lines 346-348).
    /// </summary>
    internal const string RowIdentityRefusalErrorCode =
        "LOGICAL_CAPABILITY_TRAINING_ROW_IDENTITY_INVALID";

    /// <summary>
    /// The identification of the product refusal in admitting a set of training rows (the same file,
    /// lines 550-553).
    /// </summary>
    internal const string BatchRefusalErrorCode =
        "LOGICAL_CAPABILITY_TRAINING_ADMISSION_BATCH_INVALID";

    /// <summary>
    /// The name of the one who issued the admission: it goes into the product admission of a pair as the origin and
    /// does not affect the content fingerprint itself (the fingerprint is computed only over three
    /// texts, 11.DPO/Models/DpoTrainerPairAdmission.cs, lines 131-153).
    /// </summary>
    private const string FrozenFixtureIssuerName = "collision-repair-frozen-fixture";

    /// <summary>
    /// Four rows in the DECLARED reading order (the card, line 110: the target
    /// function, then the same rule under another name, then an independent control of the sign,
    /// then a previously known neighbour). The first three are texts of the fixture file; the fourth
    /// measurement pair is declared by the card separately (line 149) and marked there as
    /// the author's, so it is not in the fixture file. Only the chosen answer of the
    /// target row is trained on: the same place of the card.
    /// </summary>
    internal static CollisionRepairFrozenRow[] DeclaredRowsInReadoutOrder =>
    [
        new(
            "Abs",
            "// file: Abs.cs",
            "static int Abs(int n)=>n<0?-n:n;",
            "static int Abs(int n)=>n<0?n:-n;",
            true),
        new(
            "same-rule-other-name",
            "// file: Magnitude.cs",
            "static int Magnitude(int x)=>x<0?-x:x;",
            "static int Magnitude(int x)=>x<0?x:-x;",
            false),
        new(
            "unrelated-sign-control",
            "// file: Sign.cs",
            "static int Sign(int x)=>x<0?-1:1;",
            "static int Sign(int x)=>x<0?1:-1;",
            false),
        new(
            "far-no-branch-added-by-executor",
            "// file: Negate.cs",
            "static int Negate(int n)=>-n;",
            "static int Negate(int n)=>n;",
            false),
    ];

    /// <summary>
    /// The content fingerprint of a row is computed by the REAL product admission of a preference
    /// training pair: DpoTrainerPairCustoms.CreateAdmitted
    /// (11.DPO/Models/DpoTrainerPairAdmission.cs, lines 219-245). Both sides of the pair
    /// are declared human: the fixture file directly names their authorship
    /// human, and there is no side in it marked as a paid external model.
    /// </summary>
    internal static string Fingerprint(CollisionRepairFrozenRow row)
        => DpoAdmission.DpoTrainerPairCustoms.CreateAdmitted(
                row.Prompt,
                row.Chosen,
                row.Rejected,
                DpoAdmission.DpoPairSideAuthorKind.User,
                DpoAdmission.DpoPairSideAuthorKind.User,
                FrozenFixtureIssuerName)
            .Admission
            .ContentFingerprintSha256;

    /// <summary>
    /// The rule of the frozen description, written out BY HAND from the card, line 246:
    /// a match is exactly the same length AND the same contents at every position.
    /// A match of the composition without a match of the order is NOT a match.
    /// </summary>
    internal static bool MatchesDeclaredOrder(
        IReadOnlyList<string> declaredOrder,
        IReadOnlyList<string> actualOrder)
    {
        // A different length is at once a different description, there is no need to compare positions.
        if (declaredOrder.Count != actualOrder.Count)
            return false;

        // The positions are compared one by one: the position and the contents are bound rigidly.
        for (var index = 0; index < declaredOrder.Count; index++)
        {
            if (!StringComparer.Ordinal.Equals(declaredOrder[index], actualOrder[index]))
                return false;
        }

        // All the positions matched: this is the declared order.
        return true;
    }

    /// <summary>
    /// Damaged records of ONE AND THE SAME declared fingerprint: capital characters,
    /// a shortened record and a meaningless character instead of a hexadecimal one. The product
    /// admission of the row identity must reject each of them.
    /// </summary>
    internal static IEnumerable<string> BrokenFixtureDigestForms()
    {
        // A capital record: the product requires lowercase characters.
        yield return DeclaredFixtureSha256.ToUpperInvariant();

        // A shortened record: the length of the fingerprint must be exactly sixty-four characters.
        yield return DeclaredFixtureSha256[..63];

        // A meaningless character instead of a hexadecimal one at the last position.
        yield return DeclaredFixtureSha256[..63] + "z";
    }

    /// <summary>
    /// Reads the bytes of the declared fixture file. A null reference means that
    /// the declared input is unreachable; this is a diagnosis for the run log, not a quiet success.
    /// </summary>
    internal static byte[]? TryReadDeclaredBytes()
    {
        try
        {
            // The absence of the file is an ordinary outcome for another machine, not an error of the run.
            return File.Exists(DeclaredFixturePath)
                ? File.ReadAllBytes(DeclaredFixturePath)
                : null;
        }
        catch (IOException)
        {
            // An inaccessible drive also means "the input is unreachable".
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            // A denial of access means the same and is not passed off as a match of the bytes.
            return null;
        }
    }
}

/// <summary>
/// The properties of the damaged donor declared by the card: the model configuration, the topology
/// of the low-rank corrections and the size limit of the artifact. Everything is written out by hand from the card.
/// </summary>
file static class CollisionRepairDonorDeclaration
{
    /// <summary>The declared rank of the donor's low-rank corrections (the card, lines 189 and 192).</summary>
    internal const int DeclaredLoraRank = 8;

    /// <summary>
    /// The declared size limit of the donor artifact in bytes (the card, lines 187 and 192).
    /// </summary>
    internal const long DeclaredDonorBytes = 47_899_519;

    /// <summary>
    /// The declared targets of the low-rank corrections in the declared order (the card, lines
    /// 189 and 192).
    /// </summary>
    internal static string[] DeclaredTargetModules => ["q_proj", "v_proj"];

    /// <summary>
    /// The declared model configuration of the donor: hidden dimension 512, vocabulary 629,
    /// window 2048, four layers, eight query heads, two key and value heads,
    /// hidden dimension of the feed-forward block 1408 (the card, line 189).
    /// </summary>
    internal static Native.Config.ModelConfig DeclaredConfig() => new()
    {
        VocabSize = 629,
        ContextLen = 2048,
        HiddenDim = 512,
        NumLayers = 4,
        NumHeads = 8,
        NumKvHeads = 2,
        FfnHiddenDim = 1408,
    };

    /// <summary>
    /// Deliberately incompatible donor bytes: a short deterministic sequence
    /// whose first characters do not carry the identification of the accepted checkpoint format.
    /// A valid donor is not assembled here: it cannot be made without creating a model, and the card
    /// forbids this case to create a model (line 242).
    /// </summary>
    internal static byte[] IncompatibleDonorBytes()
    {
        // Thirty-two bytes are certainly longer than the artifact head that the product reads.
        var bytes = new byte[32];

        // The values are deterministic: run after run one and the same bytes.
        for (var index = 0; index < bytes.Length; index++)
            bytes[index] = (byte)(index + 1);

        // The bytes are ready and do not change any further.
        return bytes;
    }
}

/// <summary>
/// A donor stream that counts every read. It is needed to prove the ORDER of the refusal:
/// whether the donor is rejected before its bytes were read at all.
/// </summary>
file sealed class CollisionRepairCountingStream(byte[] donorBytes)
    : MemoryStream(donorBytes, false)
{
    /// <summary>How many times the stream was asked for bytes.</summary>
    internal int ReadCalls { get; private set; }

    /// <summary>Reading into an array: the call is counted before the bytes are given out.</summary>
    public override int Read(byte[] buffer, int offset, int count)
    {
        // The call is recorded, otherwise a refusal "before reading" could not be distinguished.
        ReadCalls++;
        return base.Read(buffer, offset, count);
    }

    /// <summary>Reading into a memory region: the same count of calls.</summary>
    public override int Read(Span<byte> buffer)
    {
        // The call is recorded for this reading path as well.
        ReadCalls++;
        return base.Read(buffer);
    }

    /// <summary>Reading one byte: the same count of calls.</summary>
    public override int ReadByte()
    {
        // Even a single byte counts as a call to the donor.
        ReadCalls++;
        return base.ReadByte();
    }
}

/// <summary>
/// The forbidden trainer: an instrument that records an error on ANY call and
/// must remain untouched. Zero calls to it are significant only because one
/// direct call in the positive control records exactly one error.
/// </summary>
file sealed class CollisionRepairForbiddenLearner : ISupervisedTrainingStepExecutor
{
    /// <summary>The recorded call errors; an empty list means "not touched".</summary>
    private readonly List<string> _recordedErrors = [];

    /// <summary>How many times the trainer was called.</summary>
    internal int Invocations { get; private set; }

    /// <summary>The recorded call errors, read-only.</summary>
    internal IReadOnlyList<string> RecordedErrors => _recordedErrors;

    /// <summary>Any call to the trainer is an error, and it is recorded before the throw.</summary>
    public float Execute(
        IncrementalTrainingSession session,
        IReadOnlyList<int> tokenIds,
        float weight,
        IReadOnlyList<Parameter> adapterParameters)
    {
        // The call is counted before the throw, otherwise it would remain unnoticed.
        Invocations++;

        // The error is written in words: the log shows what exactly was forbidden.
        _recordedErrors.Add("Обращение к обучателю в этом случае запрещено.");

        // The throw makes a forbidden call loud, not silent.
        throw new InvalidOperationException("Обращение к обучателю в этом случае запрещено.");
    }
}

/// <summary>
/// The forbidden training session factory: the same instrument for the product contract
/// of creating a session (14.ContinuousLearning/Fabric/Interfaces.cs, lines 195-206).
/// Creating a session is the very creation of a live model with an optimizer, so
/// there must be zero calls to it.
/// </summary>
file sealed class CollisionRepairForbiddenSessionFactory : IIncrementalTrainingSessionFactory
{
    /// <summary>The recorded call errors; an empty list means "not touched".</summary>
    private readonly List<string> _recordedErrors = [];

    /// <summary>How many times the factory was called.</summary>
    internal int Invocations { get; private set; }

    /// <summary>The recorded call errors, read-only.</summary>
    internal IReadOnlyList<string> RecordedErrors => _recordedErrors;

    /// <summary>Any call to the factory is an error, and it is recorded before the throw.</summary>
    public AgentInfrastructure.OperationResult<IncrementalTrainingSession> Create(string domain)
    {
        // The call is counted before the throw, otherwise it would remain unnoticed.
        Invocations++;

        // The error is written in words: the log shows what exactly was forbidden.
        _recordedErrors.Add("Создание сессии обучения в этом случае запрещено.");

        // The throw makes a forbidden call loud, not silent.
        throw new InvalidOperationException("Создание сессии обучения в этом случае запрещено.");
    }
}

/// <summary>
/// The measurement axes of the repair and the preset receipt values. The numbers belong
/// to the saved panels of the card and are taken as they are; the rule of answer completeness is written out
/// by hand from the card, and the mechanism is not asked for it.
/// </summary>
file static class CollisionRepairMetricAxes
{
    /// <summary>The denominator of the target row: twenty-three answer tokens (the card, lines 116-118).</summary>
    internal const int DenominatorTokens = 23;

    /// <summary>Correct tokens of the damaged donor: twenty (the card, lines 116 and 187).</summary>
    internal const int DamagedCorrectTokens = 20;

    /// <summary>Correct tokens after ten corrections: twenty-two (the card, line 117).</summary>
    internal const int RepairedCorrectTokens = 22;

    /// <summary>The margin of the damaged donor (the card, lines 116 and 187).</summary>
    internal const double DamagedMargin = -0.476766d;

    /// <summary>The margin after ten corrections (the card, line 117).</summary>
    internal const double RepairedMargin = 0.508705d;

    /// <summary>The margin at lesson 93 of one and the same arm (the card, line 9).</summary>
    internal const double MarginAtLessonNinetyThree = 0.15153813d;

    /// <summary>The margin at lesson 100 of the same arm (the card, line 9).</summary>
    internal const double MarginAtLessonOneHundred = 0.50870526d;

    /// <summary>
    /// The mean negative log-likelihood of the damaged donor's answer (the card, line 187).
    /// </summary>
    internal const double DamagedNegativeLogLikelihood = 1.1180d;

    /// <summary>
    /// An ARTIFICIALLY worsened negative log-likelihood. This is not a measurement and not a number
    /// of the card: it is declared here to show the direction of the third axis. The card
    /// permits preset receipt values in line 102.
    /// </summary>
    internal const double WorsenedNegativeLogLikelihoodSimulated = 1.5000d;

    /// <summary>
    /// The live accuracy takes no part in these cases: it stays a separate axis
    /// of the product meter, and zero here means "this axis is not presented".
    /// </summary>
    internal const double LiveAccuracyNotPartOfThisCase = 0d;

    /// <summary>
    /// The expected gain along the axis of correct tokens, derived BY HAND from the declared
    /// counts of the card: two acquired tokens over the denominator of twenty-three.
    /// </summary>
    internal static double ExpectedTokenGainDelta =>
        (RepairedCorrectTokens - DamagedCorrectTokens) / (double)DenominatorTokens;

    /// <summary>
    /// The rule of answer completeness, written out BY HAND from the card, line 217: only a match
    /// of the number of correct tokens with the denominator counts as a full answer.
    /// </summary>
    internal static bool IsWholeExact(int correctTokens, int denominatorTokens)
        // A zero denominator is never a full answer: there is nothing to compare with.
        => denominatorTokens > 0
            // A full answer is all the tokens, not almost all of them.
            && correctTokens == denominatorTokens;

    /// <summary>
    /// A ready receipt of one endpoint: the number of correct tokens is converted to a fraction of the same
    /// denominator, the margin is passed as is.
    /// </summary>
    internal static Logical.LearningEvaluationResult Receipt(int correctTokens, double margin)
        => new(
            "cdg18-abs-23",
            DenominatorTokens,
            correctTokens / (double)DenominatorTokens,
            margin,
            false,
            "заранее заданная расписка карточки; продуктовая мерка точности её пометку допуска не читает");

    /// <summary>
    /// Proof that the training and the exam sources are separate: the product meter requires it
    /// before any accuracy numbers are read. The roots here are declaredly
    /// different, there are no overlaps.
    /// </summary>
    internal static Logical.DynamicGraphMeasurementSplitProof SplitProof()
        => new(
            ["train-cdg18-abs"],
            ["exam-cdg18-abs"],
            ["hash-cdg18-abs"],
            0,
            "simhash",
            0.85d);
}

/// <summary>
/// A ready receipt of one completed stage: the numbers are already computed, no model is needed
/// to compare them. All the fields are preset values of the card.
/// </summary>
/// <param name="CompletedUpdates">How many updates the stage completed.</param>
/// <param name="CorrectTokens">How many answer tokens are correct.</param>
/// <param name="DenominatorTokens">How many tokens the answer consists of.</param>
/// <param name="Margin">The margin by which the right answer is preferred to the wrong one.</param>
file readonly record struct CollisionRepairCompletedReceipt(
    int CompletedUpdates,
    int CorrectTokens,
    int DenominatorTokens,
    double Margin)
{
    /// <summary>The untouched arm: zero updates, twenty correct tokens out of twenty-three.</summary>
    internal static CollisionRepairCompletedReceipt UntreatedStage() => new(
        0,
        CollisionRepairMetricAxes.DamagedCorrectTokens,
        CollisionRepairMetricAxes.DenominatorTokens,
        CollisionRepairMetricAxes.DamagedMargin);

    /// <summary>The repair arm: ten updates, twenty-two correct tokens out of twenty-three.</summary>
    internal static CollisionRepairCompletedReceipt RepairedStage() => new(
        10,
        CollisionRepairMetricAxes.RepairedCorrectTokens,
        CollisionRepairMetricAxes.DenominatorTokens,
        CollisionRepairMetricAxes.RepairedMargin);
}

/// <summary>
/// One given endpoint with preset receipt values of TWO arms. This is
/// the material of the second small case of the card (line 102): the order of the arms at two such
/// endpoints is opposite.
/// </summary>
/// <param name="EndpointName">The human name of the endpoint for the run log.</param>
/// <param name="ArmACorrectTokens">Correct tokens of arm A at this endpoint.</param>
/// <param name="ArmAMargin">The margin of arm A at this endpoint.</param>
/// <param name="ArmBCorrectTokens">Correct tokens of arm B at this endpoint.</param>
/// <param name="ArmBMargin">The margin of arm B at this endpoint.</param>
file readonly record struct CollisionRepairEndpointPair(
    string EndpointName,
    int ArmACorrectTokens,
    double ArmAMargin,
    int ArmBCorrectTokens,
    double ArmBMargin)
{
    /// <summary>
    /// The difference of the margins B minus A, computed BY HAND: the product measure reports
    /// the margin of the last receipt only and does not give out a difference of margins.
    /// </summary>
    internal double MarginDifferenceBMinusA
        // The sign of this difference is the order of the arms along the margin axis at this endpoint.
        => ArmBMargin - ArmAMargin;
}

/// <summary>
/// The second small case of the card, line 102: the order of arms A and B at the two given
/// endpoints is OPPOSITE. Both rows must be preserved, and the conclusion "the schedule is better"
/// is not drawn from such a divergence.
///
/// Why this matters in human terms. If one arm is higher at one endpoint and the other is higher
/// at the other endpoint, then there is no "best schedule" in this data: there are two
/// observations that have to be kept side by side. The temptation is to choose
/// the convenient endpoint and call it the result. The card directly forbids this (line 204:
/// the ground for ranking the schedules is to be recorded as "not established" regardless of
/// a positive margin).
///
/// The numbers are preset receipt values permitted by line 102. This is not
/// a measurement and not a model run.
/// </summary>
file static class CollisionRepairOppositeOrderEndpoints
{
    /// <summary>Correct tokens of arm A at the first endpoint: twenty out of twenty-three.</summary>
    internal const int FirstEndpointArmACorrect = 20;

    /// <summary>Correct tokens of arm B at the first endpoint: twenty-two, that is, higher than A.</summary>
    internal const int FirstEndpointArmBCorrect = 22;

    /// <summary>Correct tokens of arm A at the second endpoint: twenty-two.</summary>
    internal const int SecondEndpointArmACorrect = 22;

    /// <summary>Correct tokens of arm B at the second endpoint: nineteen, that is, LOWER than A.</summary>
    internal const int SecondEndpointArmBCorrect = 19;

    /// <summary>
    /// The record of the ground for ranking the schedules. The card requires precisely these words and
    /// precisely in any case (line 204).
    /// </summary>
    internal const string ScheduleRankingBasisNotEstablished = "не установлено";

    /// <summary>
    /// The name of the conclusion field, named by the card in line 102, in the form in which it
    /// would be looked for among the properties of the product measure. The measure has no such property.
    /// </summary>
    internal const string ScheduleSuperiorMemberNameInPascalCase = "ScheduleSuperior";

    /// <summary>
    /// The parts of names by which a conclusion on ranking the schedules is recognised. The search goes by
    /// parts, not by one exact name: otherwise renaming the field would bypass the check.
    /// </summary>
    internal static string[] ScheduleRankingNameFragments =>
        ["schedule", "superior", "ranking", "better", "winner", "preferred"];

    /// <summary>
    /// The parts of names by which a general admission flag is recognised. The card forbids such a
    /// flag in the result of a paired comparison: separate counters, the scope of the conclusion and the price are needed.
    /// </summary>
    internal static string[] UniversalAdmissionNameFragments =>
        ["Success", "Passes", "Accepted", "Admitted", "Approved", "Qualified"];

    /// <summary>
    /// Two declared endpoints. The order of the arms in them is opposite: at the first B is higher, at
    /// the second A is. The margins are taken from the same preset values of the card.
    /// </summary>
    internal static CollisionRepairEndpointPair[] DeclaredEndpoints() =>
    [
        new(
            "конец окна ремонта",
            FirstEndpointArmACorrect,
            CollisionRepairMetricAxes.DamagedMargin,
            FirstEndpointArmBCorrect,
            CollisionRepairMetricAxes.RepairedMargin),
        new(
            "конец стадии",
            SecondEndpointArmACorrect,
            CollisionRepairMetricAxes.RepairedMargin,
            SecondEndpointArmBCorrect,
            CollisionRepairMetricAxes.DamagedMargin),
    ];

    /// <summary>
    /// The NECESSARY condition, written out BY HAND from the card: the schedules could be ranked
    /// only if all the given endpoints agreed in direction. This
    /// condition is necessary but NOT sufficient: the ground itself still remains "not
    /// established", because the product measure does not give out such a conclusion at all.
    /// </summary>
    /// <param name="endpointDirections">The directions along the axis of correct tokens at each endpoint.</param>
    internal static bool EndpointDirectionsAgree(IReadOnlyList<int> endpointDirections)
        // No endpoint at all: there can be no talk of any agreement.
        => endpointDirections.Count > 0
            // Not a single zero direction: a tie sets no direction.
            && endpointDirections.All(direction => direction != 0)
            // And all the directions match each other.
            && endpointDirections.Distinct().Count() == 1;

    /// <summary>
    /// The record of the ground that would appear ONLY if both conditions were met
    /// at once. In this tree it does not appear even once and is needed only as the second outcome
    /// of the rule: without it the rule would be a constant answer and would prove nothing.
    /// </summary>
    internal const string ScheduleRankingBasisWouldBeEstablished = "установлено";

    /// <summary>
    /// The ground for ranking the schedules, written out BY HAND from the card, line 204.
    /// There are two conditions, and BOTH are needed: all the given endpoints agree in direction AND
    /// the product measure gives out a conclusion on ranking the schedules at all. The second condition
    /// is always false in this tree (the measure has no such field), so the ground
    /// remains "not established" regardless of a positive margin.
    /// </summary>
    /// <param name="endpointDirections">The directions along the axis of correct tokens at each endpoint.</param>
    /// <param name="productExposesScheduleRankingVerdict">Whether the product measure gives out such a conclusion.</param>
    internal static string ScheduleRankingBasis(
        IReadOnlyList<int> endpointDirections,
        bool productExposesScheduleRankingVerdict)
        // Both conditions must be met; otherwise there is no ground.
        => EndpointDirectionsAgree(endpointDirections) && productExposesScheduleRankingVerdict
            ? ScheduleRankingBasisWouldBeEstablished
            : ScheduleRankingBasisNotEstablished;
}

/// <summary>The identifications of one saved source declared by the card.</summary>
/// <param name="DeclaredBytes">The declared file size in bytes.</param>
/// <param name="DeclaredSha256">The declared content fingerprint.</param>
/// <param name="DeclaredRecordCount">The declared length of the lesson curve in records.</param>
file readonly record struct CollisionRepairSavedSourceIdentity(
    long DeclaredBytes,
    string DeclaredSha256,
    int DeclaredRecordCount);

/// <summary>A semantic cell of the factor breakdown declared by the card.</summary>
/// <param name="CellName">The letter of the cell by the card's table.</param>
/// <param name="NamePresenceLabel">The name factor of the rows of the cell.</param>
/// <param name="RuleLabel">The rule factor of the rows of the cell.</param>
/// <param name="PairIds">The three panel rows of this cell.</param>
/// <param name="DeclaredFractionMean">The declared mean by the fraction of correct tokens.</param>
/// <param name="DeclaredMarginMean">The declared mean by the preference margin.</param>
file readonly record struct CollisionRepairDeclaredCell(
    string CellName,
    string NamePresenceLabel,
    string RuleLabel,
    string[] PairIds,
    double DeclaredFractionMean,
    double DeclaredMarginMean);

/// <summary>The contrast of two cells declared by the card.</summary>
/// <param name="MinuendCell">The minuend cell.</param>
/// <param name="SubtrahendCell">The subtrahend cell.</param>
/// <param name="DeclaredFractionMean">The declared mean of the fraction of correct tokens.</param>
/// <param name="DeclaredMarginMean">The declared mean of the preference margin.</param>
/// <param name="ExpectedVariedFactor">Which factor changes between the cells: it is its contribution that was measured.</param>
file readonly record struct CollisionRepairDeclaredContrast(
    string MinuendCell,
    string SubtrahendCell,
    double DeclaredFractionMean,
    double DeclaredMarginMean,
    string ExpectedVariedFactor);

/// <summary>
/// Declarations of the saved panels of experiments 141, 142 and 143: paths, file identifications,
/// the fixed lists of row names and of their denominators, the expected numbers declared by the card
/// and the semantic coordinates of the cells.
///
/// All the numbers here are WRITTEN OUT BY HAND from the paired comparison card (sections 1, 5 and 6) and
/// are not asked from the mechanisms. The row names are taken from the fixed lists of section 6,
/// not from the position of a record in the file.
/// </summary>
file static class CollisionRepairPairedPanels
{
    /// <summary>The denominator of the source row of the experiment: twenty-three answer tokens.</summary>
    internal const int SourceRowDenominator = 23;

    /// <summary>The label of a corrected lesson in the lesson curve.</summary>
    internal const string CorrectedTreatmentLabel = "corrected";

    /// <summary>The label of a repeatedly corrected lesson: it is shared by both arms.</summary>
    internal const string CorrectedSecondTreatmentLabel = "corrected-second";

    /// <summary>The name of the panel row that was presented in training: the sign row.</summary>
    internal const string SignPairName = "Sign";

    /// <summary>The name of the arm that taught the absolute value, in the experiment with additional sign lessons.</summary>
    internal const string RepairTeachesAbsArmName = "A_repair_teaches_abs";

    /// <summary>The name of the arm that taught the sign, in the same experiment.</summary>
    internal const string RepairTeachesSignArmName = "B_repair_teaches_sign";

    /// <summary>The first lesson of the window of comparisons 141 and 142, inclusive.</summary>
    internal const int FirstWindowFirstLesson = 290;

    /// <summary>The last lesson of the same window, inclusive.</summary>
    internal const int FirstWindowLastLesson = 410;

    /// <summary>The last lesson of window 142: the regression of the source row is read at it.</summary>
    internal const int SecondWindowLastLesson = 410;

    /// <summary>The matched points of the window: 290…410 inclusive, which is 121 lessons.</summary>
    internal const int FirstWindowMatchedPoints = 121;

    /// <summary>
    /// At how many points of window 141 the treatment labels of the arms DIVERGE. The card
    /// directly forbids equating these labels or discarding such points: in one and the same
    /// lesson one arm performs a correction while the other performs a filler, because of the different
    /// block granularity.
    /// </summary>
    internal const int FirstWindowLabelDifferences = 60;

    /// <summary>The declared mean of the difference in the fraction of correct tokens in 141, direction A−B.</summary>
    internal const double FirstFractionMean = 0.0972426280152d;

    /// <summary>Positive points by the fraction in 141: one hundred and seventeen.</summary>
    internal const int FirstFractionPositive = 117;

    /// <summary>Negative points by the fraction in 141: four.</summary>
    internal const int FirstFractionNegative = 4;

    /// <summary>The declared mean of the margin difference in 141: it is NEGATIVE.</summary>
    internal const double FirstMarginMean = -0.0225773716761d;

    /// <summary>Positive points by the margin in 141: fifty-three.</summary>
    internal const int FirstMarginPositive = 53;

    /// <summary>Negative points by the margin in 141: sixty-eight.</summary>
    internal const int FirstMarginNegative = 68;

    /// <summary>
    /// The range of the fraction difference in 141 declared by the card, rounded to six decimal
    /// places: this is exactly the form in which it is printed in the card.
    /// </summary>
    internal const double FirstFractionRangeRoundedToSixDecimals = 0.269625d;

    /// <summary>To how many decimal places the card rounds the range.</summary>
    internal const int CardRangeDecimals = 6;

    /// <summary>The declared mean of the fraction difference in 142, direction B−A.</summary>
    internal const double SecondFractionMean = 0.208049596110d;

    /// <summary>The declared mean of the margin difference in 142: here it is POSITIVE.</summary>
    internal const double SecondMarginMean = 0.355069162826d;

    /// <summary>Correct tokens of the source row before the regression: twenty-two out of twenty-three.</summary>
    internal const int SecondSourceRowCorrectBeforeRegression = 22;

    /// <summary>Correct tokens of the source row after the regression: eleven out of twenty-three.</summary>
    internal const int SecondSourceRowCorrectAfterRegression = 11;

    /// <summary>How many lessons in 142 are switched by the arm factor: one hundred and thirty-five.</summary>
    internal const int SecondSwitchedLessons = 135;

    /// <summary>
    /// How many repeated corrections are shared by BOTH arms: fifteen. The card requires them
    /// to be kept as a separate negative treatment and NOT to be subtracted from the number of exposures.
    /// </summary>
    internal const int SharedSecondCorrections = 15;

    /// <summary>
    /// The full exposure to the correct sign in the arm that taught the sign: one hundred and fifty. That is
    /// one hundred and thirty-five switched lessons plus fifteen shared repeated corrections.
    /// </summary>
    internal const int SecondCorrectSignExposuresInSignArm = 150;

    /// <summary>
    /// The full exposure to the correct sign in the arm that taught the absolute value: fifteen. In this
    /// arm the correct sign comes ONLY from the shared repeated corrections: which arm
    /// teaches what at a corrected lesson is set by the arm factor in the experiment source
    /// (experiments-v2/RP01-MICRO/CDG67/host/CollisionRepairNameVersusRuleProbe.cs,
    /// lines 1229-1249 and 1270-1273, as read by the paired comparison card, section
    /// "Actual participation of Sign in TRAIN"). This cannot be derived from the lesson label alone, and
    /// here it is written out by hand.
    /// </summary>
    internal const int SecondCorrectSignExposuresInAbsArm = 15;

    /// <summary>The first lesson of the factor breakdown window of 143, inclusive.</summary>
    internal const int FactorWindowFirstLesson = 230;

    /// <summary>The last lesson of the same window, inclusive.</summary>
    internal const int FactorWindowLastLesson = 290;

    /// <summary>The macro steps of window 143: 230…290 inclusive, which is 61 steps.</summary>
    internal const int FactorMacroSteps = 61;

    /// <summary>Panel rows in one cell: three.</summary>
    internal const int FactorPairsPerCell = 3;

    /// <summary>
    /// Pair readings in one cell: three rows over sixty-one steps, that is, one hundred and
    /// eighty-three. This is a DIFFERENT denominator from the sixty-one macro steps.
    /// </summary>
    internal const int FactorPairCheckpointsPerCell = 183;

    /// <summary>The letter of the cell "the sign rule under a sign name".</summary>
    internal const string SignWithSignNameCellName = "A";

    /// <summary>The letter of the cell "the sign rule under a name without a sign".</summary>
    internal const string SignWithoutSignNameCellName = "B";

    /// <summary>The letter of the cell "the doubling rule under a sign name".</summary>
    internal const string DoublingWithSignNameCellName = "C";

    /// <summary>The letter of the cell "the doubling rule under a name without a sign".</summary>
    internal const string DoublingWithoutSignNameCellName = "D";

    /// <summary>Positive macro steps by the fraction in the doubling cell with the sign name: 54.</summary>
    internal const int DoublingWithSignNameFractionPositive = 54;

    /// <summary>Negative macro steps by the fraction in the same cell: 7.</summary>
    internal const int DoublingWithSignNameFractionNegative = 7;

    /// <summary>Positive steps by the margin in the contrast of the name under doubling: 55.</summary>
    internal const int NameUnderDoublingMarginPositive = 55;

    /// <summary>Negative steps by the margin in the same contrast: 6.</summary>
    internal const int NameUnderDoublingMarginNegative = 6;

    /// <summary>Positive steps by the fraction in the contrast of the rule under a name without a sign: 57.</summary>
    internal const int RuleUnderNameWithoutSignFractionPositive = 57;

    /// <summary>Negative steps by the fraction in the same contrast: 4.</summary>
    internal const int RuleUnderNameWithoutSignFractionNegative = 4;

    /// <summary>
    /// For the block granularity comparison (141) the composition of what was presented in training is NOT
    /// established by the card: it only says that this is one trajectory and a fixed panel, not
    /// 121 independent experiments. That is why the status of the panel as an exam is declared here as
    /// NOT established: an empty list of what was presented is not passed off as independence.
    /// For experiments 142 and 143 the card does establish the composition of what was presented, and the
    /// opposite value stands there.
    /// </summary>
    private const bool TrainingExposureNotEstablishedForGrainComparison = false;

    /// <summary>The declared shared phase of the experiment for curves 410 lessons long.</summary>
    private const string RecoveryPhaseToFourHundredTen = "recovery-171-410";

    /// <summary>The declared shared phase of the experiment for curves 290 lessons long.</summary>
    private const string RecoveryPhaseToTwoHundredNinety = "recovery-171-290";

    /// <summary>
    /// The declared profile of taking the readings: historical, without a separator. The card
    /// forbids mixing it with the answer mask profile of the neighbouring card.
    /// </summary>
    private const string HistoricalNoSeparatorProfile = "historical-no-separator";

    /// <summary>The declared identification of the target map of the five-row panel.</summary>
    private const string FivePairTargetMap = "sign-family-panel-five";

    /// <summary>The declared identification of the target map of the twelve-row panel.</summary>
    private const string TwelvePairTargetMap = "sign-family-panel-twelve";

    /// <summary>
    /// The fixed list of row names of the panel of comparisons 141 and 142 IN READING ORDER
    /// (the card, section 6).
    /// </summary>
    internal static string[] FivePairPanel => ["Sign", "Signum", "Direction", "Polarity", "SignOf"];

    /// <summary>The fixed denominators of the same five rows in the same order.</summary>
    internal static int[] FivePairDenominators => [21, 21, 23, 25, 22];

    /// <summary>
    /// The fixed list of row names of the panel of experiment 143: the order of the rows in the cell table
    /// of the card, section 5.
    /// </summary>
    internal static string[] TwelvePairPanel =>
    [
        "Sign", "Signum", "SignOf",
        "Direction", "Polarity", "Orientation",
        "SignDouble", "SignTwice", "SignScale",
        "Twice", "Doubled", "Scaled",
    ];

    /// <summary>The fixed denominators of the same twelve rows in the same order.</summary>
    internal static int[] TwelvePairDenominators => [21, 21, 22, 23, 25, 25, 20, 19, 19, 19, 18, 20];

    /// <summary>Source declaration: the granularity-five arm of experiment 141.</summary>
    internal static PairedArmSource GrainFiveArm => new(
        "141/CDG65",
        "results-01",
        "A_grain_five_discrete",
        "experiments-v2/RP01-MICRO/CDG65/results-01/A_grain_five_discrete/dose-curve.json",
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        FivePairPanel,
        FivePairDenominators);

    /// <summary>Source declaration: the granularity-twenty arm of the same experiment.</summary>
    internal static PairedArmSource GrainTwentyArm => new(
        "141/CDG65",
        "results-01",
        "B_grain_twenty_discrete",
        "experiments-v2/RP01-MICRO/CDG65/results-01/B_grain_twenty_discrete/dose-curve.json",
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        FivePairPanel,
        FivePairDenominators);

    /// <summary>Source declaration: the arm that taught the absolute value, experiment 142.</summary>
    internal static PairedArmSource RepairTeachesAbsArm => new(
        "142/CDG66",
        "results-01",
        RepairTeachesAbsArmName,
        "experiments-v2/RP01-MICRO/CDG66/results-01/A_repair_teaches_abs/dose-curve.json",
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        FivePairPanel,
        FivePairDenominators);

    /// <summary>Source declaration: the arm that taught the sign, the same experiment.</summary>
    internal static PairedArmSource RepairTeachesSignArm => new(
        "142/CDG66",
        "results-01",
        RepairTeachesSignArmName,
        "experiments-v2/RP01-MICRO/CDG66/results-01/B_repair_teaches_sign/dose-curve.json",
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        FivePairPanel,
        FivePairDenominators);

    /// <summary>Source declaration: the arm that taught the absolute value, experiment 143.</summary>
    internal static PairedArmSource SquareTeachesAbsArm => new(
        "143/CDG67",
        "results-01",
        "A_square_repair_teaches_abs",
        "experiments-v2/RP01-MICRO/CDG67/results-01/A_square_repair_teaches_abs/dose-curve.json",
        RecoveryPhaseToTwoHundredNinety,
        HistoricalNoSeparatorProfile,
        TwelvePairTargetMap,
        TwelvePairPanel,
        TwelvePairDenominators);

    /// <summary>Source declaration: the arm that taught the sign, experiment 143.</summary>
    internal static PairedArmSource SquareTeachesSignArm => new(
        "143/CDG67",
        "results-01",
        "B_square_repair_teaches_sign",
        "experiments-v2/RP01-MICRO/CDG67/results-01/B_square_repair_teaches_sign/dose-curve.json",
        RecoveryPhaseToTwoHundredNinety,
        HistoricalNoSeparatorProfile,
        TwelvePairTargetMap,
        TwelvePairPanel,
        TwelvePairDenominators);

    /// <summary>The identifications of the granularity-five arm file declared by the card.</summary>
    internal static CollisionRepairSavedSourceIdentity GrainFiveIdentity => new(
        356067,
        "5f821f528bc1be9d025b9bc268eaa38fe615e62b280929982d9d294bcb67037a",
        410);

    /// <summary>The declared identifications of the granularity-twenty arm file.</summary>
    internal static CollisionRepairSavedSourceIdentity GrainTwentyIdentity => new(
        356049,
        "ffe925a152dbc50d9ed652a23ec1486aef0cc2db24865fed42180084c3150d18",
        410);

    /// <summary>
    /// The declared identifications of the file of the arm that taught the absolute value, experiment 142. The fingerprint is THE SAME
    /// as that of the granularity-five arm: this is a saved repeat of one observation.
    /// </summary>
    internal static CollisionRepairSavedSourceIdentity RepairTeachesAbsIdentity => new(
        356067,
        "5f821f528bc1be9d025b9bc268eaa38fe615e62b280929982d9d294bcb67037a",
        410);

    /// <summary>The declared identifications of the file of the arm that taught the sign, experiment 142.</summary>
    internal static CollisionRepairSavedSourceIdentity RepairTeachesSignIdentity => new(
        355265,
        "b4e3bd4307c9c5f8ec05ee0e69e67ed2e6432f005355475c1e2a46b66184498d",
        410);

    /// <summary>The declared identifications of the file of the arm that taught the absolute value, experiment 143.</summary>
    internal static CollisionRepairSavedSourceIdentity SquareTeachesAbsIdentity => new(
        351756,
        "a7374821b869fec24ae3e96850b40ed79ac74295259b98700fb5a67b79590fcb",
        290);

    /// <summary>The declared identifications of the file of the arm that taught the sign, experiment 143.</summary>
    internal static CollisionRepairSavedSourceIdentity SquareTeachesSignIdentity => new(
        351691,
        "7d72d7e119b15cc1ff52b7ae188b542db485f26daa2983e82d5d6e87c802e6c8",
        290);

    /// <summary>
    /// The four semantic cells of the factor breakdown with the means declared by the card
    /// (section 5). A cell is the intersection of the name factor and the rule factor, not an arm.
    /// </summary>
    internal static CollisionRepairDeclaredCell[] DeclaredCells =>
    [
        new(
            SignWithSignNameCellName,
            PairedLearningEffectSummary.NameContainsSign,
            PairedLearningEffectSummary.RuleSign,
            ["Sign", "Signum", "SignOf"],
            0.200813758191d,
            0.463097191899d),
        new(
            SignWithoutSignNameCellName,
            PairedLearningEffectSummary.NameWithoutSign,
            PairedLearningEffectSummary.RuleSign,
            ["Direction", "Polarity", "Orientation"],
            -0.024794488002d,
            0.114492666526d),
        new(
            DoublingWithSignNameCellName,
            PairedLearningEffectSummary.NameContainsSign,
            PairedLearningEffectSummary.RuleDoubling,
            ["SignDouble", "SignTwice", "SignScale"],
            0.082484900777d,
            -0.136917192428d),
        new(
            DoublingWithoutSignNameCellName,
            PairedLearningEffectSummary.NameWithoutSign,
            PairedLearningEffectSummary.RuleDoubling,
            ["Twice", "Doubled", "Scaled"],
            -0.068304413128d,
            -0.188460355248d),
    ];

    /// <summary>
    /// The four contrasts declared by the card. The expected changing factor is written out from
    /// the SEMANTIC coordinates of the cells, not from the historical labels of the report: the label
    /// of the third contrast is exactly where the error being corrected was.
    /// </summary>
    internal static CollisionRepairDeclaredContrast[] DeclaredContrasts =>
    [
        new(
            DoublingWithSignNameCellName,
            DoublingWithoutSignNameCellName,
            0.150789313905d,
            0.051543162820d,
            PairedLearningEffectSummary.VariedFactorName),
        new(
            SignWithoutSignNameCellName,
            DoublingWithoutSignNameCellName,
            0.043509925126d,
            0.302953021774d,
            PairedLearningEffectSummary.VariedFactorRule),
        new(
            SignWithSignNameCellName,
            SignWithoutSignNameCellName,
            0.225608246193d,
            0.348604525373d,
            PairedLearningEffectSummary.VariedFactorName),
        new(
            SignWithSignNameCellName,
            DoublingWithSignNameCellName,
            0.118328857414d,
            0.600014384327d,
            PairedLearningEffectSummary.VariedFactorRule),
    ];

    /// <summary>
    /// All the types of the new pure helper. They are used to check that none of its
    /// actions and none of its records has an argument through which a model could be created.
    /// </summary>
    internal static Type[] PairedHelperTypes =>
    [
        typeof(PairedLearningEffectSummary),
        typeof(LearningReadoutPoint),
        typeof(PairedSourceRowReading),
        typeof(PairedArmSource),
        typeof(PairedArmReadout),
        typeof(EffectComparisonSpec),
        typeof(PairedEffectAxis),
        typeof(PairedEffectSummary),
        typeof(NamedCellEffect),
        typeof(FactorContrastRequest),
        typeof(FactorContrastSpec),
        typeof(FactorContrastNaming),
        typeof(FactorContrastResult),
        typeof(FactorCellMean),
        typeof(FactorContrastSummary),
    ];

    /// <summary>The denominator of the named row in the named panel.</summary>
    /// <param name="panel">The fixed list of row names.</param>
    /// <param name="denominators">The fixed denominators of the same rows.</param>
    /// <param name="pairId">The name of the row being looked up.</param>
    internal static int DenominatorOf(string[] panel, int[] denominators, string pairId)
        // The denominator is taken by the position of the name in the fixed list.
        => denominators[Array.IndexOf(panel, pairId)];

    /// <summary>
    /// The specification of comparison 141: direction A−B, window 290…410, a panel of five rows.
    /// No trained rows are declared here: this is a comparison of block granularity, not
    /// a switch of the trained row.
    /// </summary>
    internal static EffectComparisonSpec FirstComparisonSpec() => new(
        "141 крупность пять против крупности двадцать",
        "A_grain_five_discrete",
        "B_grain_twenty_discrete",
        FirstWindowFirstLesson,
        FirstWindowLastLesson,
        FivePairPanel,
        FivePairDenominators,
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        [],
        TrainingExposureNotEstablishedForGrainComparison);

    /// <summary>The same specification with the arms SWAPPED: direction B−A.</summary>
    internal static EffectComparisonSpec FirstComparisonSpecSwapped() => new(
        "141 обмен плечами",
        "B_grain_twenty_discrete",
        "A_grain_five_discrete",
        FirstWindowFirstLesson,
        FirstWindowLastLesson,
        FivePairPanel,
        FivePairDenominators,
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        [],
        TrainingExposureNotEstablishedForGrainComparison);

    /// <summary>
    /// The specification of comparison 142: direction "the arm that taught the sign minus the arm that taught the absolute value".
    /// The sign row is declared as presented in training, so the panel as a whole is not
    /// an independent exam.
    /// </summary>
    internal static EffectComparisonSpec SecondComparisonSpec() => new(
        "142 учившее знак против учившего модуль",
        RepairTeachesSignArmName,
        RepairTeachesAbsArmName,
        FirstWindowFirstLesson,
        FirstWindowLastLesson,
        FivePairPanel,
        FivePairDenominators,
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        [SignPairName],
        true);

    /// <summary>
    /// A hypothetical specification of the same panel WITHOUT trained rows. It is needed as
    /// a positive control of the independent exam flag: without it "not an exam"
    /// would simply be a constant answer.
    /// </summary>
    internal static EffectComparisonSpec HypotheticalHoldoutSpec() => new(
        "умозрительная панель без обучавшихся строк",
        RepairTeachesSignArmName,
        RepairTeachesAbsArmName,
        FirstWindowFirstLesson,
        FirstWindowLastLesson,
        FivePairPanel,
        FivePairDenominators,
        RecoveryPhaseToFourHundredTen,
        HistoricalNoSeparatorProfile,
        FivePairTargetMap,
        [],
        true);

    /// <summary>
    /// The specification of the factor breakdown of 143: window 230…290, 61 macro steps, three rows per cell,
    /// four contrasts declared by the card.
    /// </summary>
    internal static FactorContrastSpec FactorSpec() => new(
        "143/CDG67",
        "B_square_repair_teaches_sign",
        "A_square_repair_teaches_abs",
        FactorWindowFirstLesson,
        FactorWindowLastLesson,
        FactorMacroSteps,
        FactorPairsPerCell,
        DeclaredContrasts
            .Select(contrast => new FactorContrastRequest(contrast.MinuendCell, contrast.SubtrahendCell))
            .ToList());
}

/// <summary>
/// Small synthetic series for the cases of item 4 of the paired comparison card. All the numbers
/// are declared HERE and none of them is passed off as a measurement: these cases check the meaning
/// of the breakdown, not the behaviour of a model.
/// </summary>
file static class CollisionRepairSyntheticSeries
{
    /// <summary>The first lesson of the synthetic window.</summary>
    internal const int SyntheticFirstLesson = 1;

    /// <summary>The last lesson of the synthetic window.</summary>
    internal const int SyntheticLastLesson = 5;

    /// <summary>The length of the synthetic window: five lessons.</summary>
    internal const int SyntheticWindowLength = 5;

    /// <summary>The lesson whose denominator is declared to be zero.</summary>
    internal const int ZeroDenominatorLesson = 3;

    /// <summary>The lesson that is declared to be absent from the left arm.</summary>
    internal const int MissingLesson = 4;

    /// <summary>The fraction of correct tokens in the left arm of the synthetic series.</summary>
    private const int SyntheticLeftCorrect = 8;

    /// <summary>The fraction of correct tokens in the right arm of the synthetic series.</summary>
    private const int SyntheticRightCorrect = 6;

    /// <summary>The denominator of the synthetic rows.</summary>
    private const int SyntheticDenominator = 10;

    /// <summary>The margin in the left arm of the synthetic series.</summary>
    private const double SyntheticLeftMargin = 0.4d;

    /// <summary>The margin in the right arm of the synthetic series.</summary>
    private const double SyntheticRightMargin = 0.1d;

    /// <summary>The only row name of the synthetic panel.</summary>
    private const string SyntheticPairId = "synthetic-pair";

    /// <summary>The declared phase of the synthetic experiment.</summary>
    private const string SyntheticPhase = "synthetic-phase";

    /// <summary>The declared profile of the synthetic readings.</summary>
    private const string SyntheticProfile = "synthetic-profile";

    /// <summary>The declared target map of the synthetic readings.</summary>
    private const string SyntheticTargetMap = "synthetic-target-map";

    /// <summary>A FOREIGN target map: changing to it must forbid splicing.</summary>
    private const string ForeignTargetMap = "synthetic-other-target-map";

    /// <summary>A FOREIGN reading profile: changing to it must forbid splicing.</summary>
    private const string ForeignProfile = "synthetic-other-profile";

    /// <summary>The name of the left arm of the synthetic comparison.</summary>
    private const string SyntheticLeftArm = "synthetic-left";

    /// <summary>The name of the right arm of the synthetic comparison.</summary>
    private const string SyntheticRightArm = "synthetic-right";

    /// <summary>The difference in the fraction of correct tokens at one endpoint: eight tenths minus six tenths.</summary>
    internal const double SingleEndpointFractionDelta =
        (SyntheticLeftCorrect - SyntheticRightCorrect) / (double)SyntheticDenominator;

    /// <summary>The margin difference at the same endpoint.</summary>
    internal const double SingleEndpointMarginDelta = SyntheticLeftMargin - SyntheticRightMargin;

    /// <summary>The levels of the left arm WITHOUT the common wave.</summary>
    internal static double[] BaseLeftLevels => [0.50d, 0.52d, 0.49d, 0.53d, 0.51d];

    /// <summary>The levels of the right arm without the common wave.</summary>
    internal static double[] BaseRightLevels => [0.40d, 0.43d, 0.38d, 0.44d, 0.41d];

    /// <summary>
    /// The common wave of the levels: one and the same series is added to BOTH arms. The range
    /// of each level grows because of it, while the difference does not change at all.
    /// </summary>
    internal static double[] CommonWave => [0.00d, 0.30d, -0.25d, 0.40d, -0.35d];

    /// <summary>
    /// A series with an even tie: there are as many positive points as negative ones, and there are
    /// zero points. No direction is chosen in this case.
    /// </summary>
    internal static double[] TieSeries => [0.10d, -0.10d, 0.00d, 0.20d, -0.20d, 0.00d];

    /// <summary>
    /// A series in which the majority of signs and the sign of the mean DIFFER: two small
    /// negative points against one large positive point.
    /// </summary>
    internal static double[] MajorityAgainstMeanSeries => [-0.10d, -0.10d, 0.50d];

    /// <summary>A series in which the majority and the mean agree: a positive control of the same field.</summary>
    internal static double[] AgreeingSeries => [0.10d, 0.20d, -0.05d];

    /// <summary>The specification of the synthetic comparison: a window of five lessons, a panel of one row.</summary>
    internal static EffectComparisonSpec SyntheticSpec() => new(
        "синтетический случай",
        SyntheticLeftArm,
        SyntheticRightArm,
        SyntheticFirstLesson,
        SyntheticLastLesson,
        [SyntheticPairId],
        [SyntheticDenominator],
        SyntheticPhase,
        SyntheticProfile,
        SyntheticTargetMap,
        [],
        true);

    /// <summary>The specification of a comparison of ONE endpoint: a window one lesson long.</summary>
    internal static EffectComparisonSpec SingleEndpointSpec() => new(
        "один конец без временного ряда",
        SyntheticLeftArm,
        SyntheticRightArm,
        SyntheticFirstLesson,
        SyntheticFirstLesson,
        [SyntheticPairId],
        [SyntheticDenominator],
        SyntheticPhase,
        SyntheticProfile,
        SyntheticTargetMap,
        [],
        true);

    /// <summary>The left arm of the synthetic series in full.</summary>
    internal static List<LearningReadoutPoint> LeftPlain()
        // All five lessons of the declared window are present.
        => Series(SyntheticLeftArm, SyntheticLeftCorrect, SyntheticDenominator, SyntheticLeftMargin, SyntheticTargetMap, SyntheticProfile, null, null);

    /// <summary>The right arm of the synthetic series in full.</summary>
    internal static List<LearningReadoutPoint> RightPlain()
        // The same five lessons with other values.
        => Series(SyntheticRightArm, SyntheticRightCorrect, SyntheticDenominator, SyntheticRightMargin, SyntheticTargetMap, SyntheticProfile, null, null);

    /// <summary>A left arm in which a ZERO denominator is declared at one lesson.</summary>
    internal static List<LearningReadoutPoint> LeftWithZeroDenominator()
        // Zero out of zero must not become a zero fraction: such a lesson must be rejected.
        => Series(SyntheticLeftArm, SyntheticLeftCorrect, SyntheticDenominator, SyntheticLeftMargin, SyntheticTargetMap, SyntheticProfile, ZeroDenominatorLesson, null);

    /// <summary>A left arm in which one lesson is declared to be ABSENT.</summary>
    internal static List<LearningReadoutPoint> LeftWithMissingLesson()
        // A missed point must be visible from outside, not disappear silently.
        => Series(SyntheticLeftArm, SyntheticLeftCorrect, SyntheticDenominator, SyntheticLeftMargin, SyntheticTargetMap, SyntheticProfile, null, MissingLesson);

    /// <summary>A right arm with a FOREIGN target map.</summary>
    internal static List<LearningReadoutPoint> RightWithForeignTargetMap()
        // A change of the target map must forbid splicing the readings.
        => Series(SyntheticRightArm, SyntheticRightCorrect, SyntheticDenominator, SyntheticRightMargin, ForeignTargetMap, SyntheticProfile, null, null);

    /// <summary>A right arm with a FOREIGN reading profile.</summary>
    internal static List<LearningReadoutPoint> RightWithForeignReadoutProfile()
        // A change of the profile must forbid splicing in the same way.
        => Series(SyntheticRightArm, SyntheticRightCorrect, SyntheticDenominator, SyntheticRightMargin, SyntheticTargetMap, ForeignProfile, null, null);

    /// <summary>A left arm made of ONE endpoint: it has no time series.</summary>
    internal static List<LearningReadoutPoint> SingleEndpointLeft()
        // Only the first lesson of the window: such a record cannot make a series.
        => LeftPlain().Where(point => point.Lesson == SyntheticFirstLesson).ToList();

    /// <summary>A right arm made of one endpoint.</summary>
    internal static List<LearningReadoutPoint> SingleEndpointRight()
        // The same single lesson on the other side.
        => RightPlain().Where(point => point.Lesson == SyntheticFirstLesson).ToList();

    /// <summary>
    /// Builds a synthetic series of readings of one arm. All the values are declared
    /// by the arguments: none of them is taken from the mechanism.
    /// </summary>
    /// <param name="armName">The name of the arm.</param>
    /// <param name="correct">Correct tokens at each lesson.</param>
    /// <param name="denominator">The denominator of the row.</param>
    /// <param name="margin">The margin at each lesson.</param>
    /// <param name="targetMap">The identification of the target map.</param>
    /// <param name="readoutProfile">The reading profile.</param>
    /// <param name="zeroDenominatorLesson">The lesson whose denominator is set to zero, or empty.</param>
    /// <param name="omittedLesson">The lesson that is not included in the series, or empty.</param>
    private static List<LearningReadoutPoint> Series(
        string armName,
        int correct,
        int denominator,
        double margin,
        string targetMap,
        string readoutProfile,
        int? zeroDenominatorLesson,
        int? omittedLesson)
    {
        // The assembled series of readings.
        var points = new List<LearningReadoutPoint>();

        // The window is walked by the declared lesson numbers.
        for (var lesson = SyntheticFirstLesson; lesson <= SyntheticLastLesson; lesson++)
        {
            // A lesson declared as missed does not get into the series at all.
            if (omittedLesson == lesson)
                continue;

            // The denominator is set to zero only at the lesson declared for that.
            var lessonDenominator = zeroDenominatorLesson == lesson ? 0 : denominator;

            // One reading of one panel row at this lesson.
            points.Add(new LearningReadoutPoint(
                "synthetic",
                "synthetic-run",
                armName,
                lesson,
                SyntheticPhase,
                SyntheticPairId,
                correct,
                lessonDenominator,
                margin,
                readoutProfile,
                targetMap,
                "synthetic-treatment"));
        }

        // The series is fully assembled.
        return points;
    }
}

/// <summary>
/// The material of one negative case: two semantic cells with an EQUAL number
/// of steps but with different lesson numbers.
///
/// Why it is needed, in human terms. In each cell a different incomplete lesson drops out, while
/// the cell stores the actual lesson numbers separately from the values. If only
/// the number of points is compared, two cells with lessons [230, 232] and [231, 232] look comparable, and
/// the first difference joins lesson 231 with lesson 230. This is not a paired observation, and
/// the helper must name a refusal, not intersect the windows silently.
///
/// All the numbers are declared HERE and none of them is passed off as a measurement: the case checks
/// the meaning of the breakdown, not the behaviour of a model. Model expense: 0 forward passes,
/// 0 backward passes, 0 optimizer updates, 0 generations, no model is created at all.
///
/// Where this is recorded: the card "Compare a training result by the paired difference and
/// by correctly named factors" (the file
/// 63-paired-learning-effect-and-factor-contrasts.md), the note about the current small repair
/// of the transfer of the meter, and section 5 about the cell matrix.
/// </summary>
file static class CollisionRepairLessonIdentityCells
{
    /// <summary>The first lesson of the declared window of this case.</summary>
    private const int WindowFirstLesson = 230;

    /// <summary>The last lesson of the same window, inclusive.</summary>
    private const int WindowLastLesson = 232;

    /// <summary>
    /// The declared number of macro steps of the window: lessons 230, 231 and 232, which is three steps. Each
    /// cell was left with TWO: each lost its own incomplete lesson, and that is exactly how the defect
    /// arises in live data.
    /// </summary>
    private const int DeclaredMacroSteps = 3;

    /// <summary>Panel rows in one cell: three, as in the matrix of the card.</summary>
    private const int PairsPerCell = 3;

    /// <summary>The name of the arm that taught the sign in this declared case.</summary>
    private const string SignTrainedArm = "lesson-identity-sign-arm";

    /// <summary>The name of the arm that taught the absolute value in the same case.</summary>
    private const string AbsTrainedArm = "lesson-identity-abs-arm";

    /// <summary>The lessons of the minuend cell: the incomplete lesson 231 dropped out here.</summary>
    internal static int[] MinuendLessons => [230, 232];

    /// <summary>The lessons of the subtrahend cell: here lesson 230 dropped out, not 231.</summary>
    internal static int[] SubtrahendLessons => [231, 232];

    /// <summary>The differences in the fraction of correct tokens over the steps of the minuend cell.</summary>
    private static double[] MinuendFractionByStep => [0.20d, 0.10d];

    /// <summary>The differences in the preference margin over the same steps of the minuend cell.</summary>
    private static double[] MinuendMarginByStep => [0.40d, 0.30d];

    /// <summary>The differences in the fraction of correct tokens over the steps of the subtrahend cell.</summary>
    private static double[] SubtrahendFractionByStep => [0.05d, 0.02d];

    /// <summary>The differences in the preference margin over the same steps of the subtrahend cell.</summary>
    private static double[] SubtrahendMarginByStep => [0.15d, 0.12d];

    /// <summary>
    /// Two cells with a SHARED rule factor and DIFFERENT name factors: by their coordinates
    /// this is a correct single-factor contrast, so the refusal cannot turn out to be
    /// a consequence of an invalid label: only the mismatch of the lesson numbers remains.
    /// The number of values of each axis equals the number of lessons of its cell, so there is no shift
    /// of the series inside a cell here either: the only reason for the refusal is the different lessons.
    /// </summary>
    internal static IReadOnlyList<NamedCellEffect> DeclaredCells() =>
    [
        new(
            CollisionRepairPairedPanels.DoublingWithSignNameCellName,
            PairedLearningEffectSummary.NameContainsSign,
            PairedLearningEffectSummary.RuleDoubling,
            ["SignDouble", "SignTwice", "SignScale"],
            SignTrainedArm,
            AbsTrainedArm,
            MinuendLessons,
            MinuendFractionByStep,
            MinuendMarginByStep,
            PairsPerCell * 2),
        new(
            CollisionRepairPairedPanels.DoublingWithoutSignNameCellName,
            PairedLearningEffectSummary.NameWithoutSign,
            PairedLearningEffectSummary.RuleDoubling,
            ["Twice", "Doubled", "Scaled"],
            SignTrainedArm,
            AbsTrainedArm,
            SubtrahendLessons,
            SubtrahendFractionByStep,
            SubtrahendMarginByStep,
            PairsPerCell * 2),
    ];

    /// <summary>
    /// The specification of the factor breakdown of this case: one requested contrast, "the doubling cell
    /// with the sign name minus the doubling cell without the sign name".
    /// </summary>
    internal static FactorContrastSpec DeclaredSpec() => new(
        "отрицательный случай опознания уроков",
        SignTrainedArm,
        AbsTrainedArm,
        WindowFirstLesson,
        WindowLastLesson,
        DeclaredMacroSteps,
        PairsPerCell,
        [
            new FactorContrastRequest(
                CollisionRepairPairedPanels.DoublingWithSignNameCellName,
                CollisionRepairPairedPanels.DoublingWithoutSignNameCellName),
        ]);
}
