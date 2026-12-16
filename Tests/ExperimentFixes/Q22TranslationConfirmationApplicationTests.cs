// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Acceptance of the TRANSLATION CONFIRMATION APPLICATION POINT: one product handler takes the receipt
// on output, remembers it under the output identifier and, on a confirmation of THE SAME output, brings
// the correction to the translation unit through the already existing delivery adapter.
// The basis is row 2 of the owner's repair queue of 15 November 2026 and the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 106-feedback-and-transition-memory-plan-2026-10-30.md, section q22-delivery, paragraph
// "The next change".
//
// What was broken, in human terms. The delivery adapter and the intake were already in the product, but
// only a test file called them: all three explicit creations of the adapter lay in one test
// file, and the receipt of the shown output was assembled by the training harness itself. The product
// receipt snapshot did not have a single product caller either. So with an ordinary confirmation from the
// application a correcting answer did not become a translator lesson.
//
// What is checked here. That the NEW product handler
// `OrchestratorModel.Logical.TranslationOrdinaryConfirmationApplication` really closes the
// chain: gave out an answer -> remembered the receipt of THIS output -> accepted the confirmation -> corrected
// the translator's answer in ITS topic. The proof is the READ answer of the unit and not the success
// of the delivery.
//
// Why the OBJECT is measured and not the negation. In the eighth row of the experiment, the one being corrected, both versions
// of the answer are negative: "не" ("not") stands both in "Анна не открыла дверь" ("Anna did not open the door") and in "Анна не открыла окно" ("Anna did not open the window").
// A check by one common feature would let through an answer opposite in meaning. So
// only the object proves anything: the door goes away, the window appears, the negation is preserved.
//
// Where the settings of the training pair producer come from. The logical structure of the query, the confidence
// of the shown answer, the reason of the missing coverage, the expected form of the answer and the arbiter constraints
// are set HERE and passed into the product by the actual confirmation call. The product keeps no
// constants of its own for them: if it did, a substitution of a value inside the product seam would
// not turn a single check red; this is exactly the defect that the independent check found
// on 15 November in the neighbouring work item.
//
// What these checks do NOT prove, stated directly:
//   * they do NOT prove the AUTHENTICITY of the receipt. The handler's receipt memory proves only that
//     the confirmation belongs to an output made by THIS SAME object in this process. The server-side
//     immutable catalog of issued and test records is a separate contract under design, and
//     this slice does not begin it;
//   * they do NOT prove the single delivery of one lesson identifier: there is no protection against a simultaneous
//     repeat in the product, and it is not checked here;
//   * they do NOT prove the authenticity of the OUTPUT IDENTIFIER. The fourth case below proves only
//     that a confirmation presented to ANOTHER instance of the translation machine is rejected before any write.
//     Anyone who has a reference to the same machine and the same output identifier will still
//     pass the comparison: a forgery of the identifier is not checked here;
//   * they do NOT change the non-strict comparison of state versions at the intake of the translation assembly: it is
//     exactly what let a foreign machine through with EQUAL versions, and this is a separate product question;
//   * they do NOT prove the existence of a LIVE user-facing caller of the application point itself:
//     the handler is in the product, but not a single application interface calls it yet;
//   * they are NOT a measurement of the benefit of training: not one accuracy, speed or share of right
//     answers is improved or claimed here;
//   * they do NOT prove generalisation. After the correction the corrected row becomes a TRAINING one, and its
//     repeated reading is a reading of the learned correction and not an answer on held-out data;
//   * the record type `external_answer_adapted_for_dpo` is not a check of the meaning: the same type
//     is given both to a right and to a wrong external answer. This is the format of an accepted candidate.
//
// The expense of native training for the whole file: five batches of eight initial lessons each (one for each
// cold machine: one in each of the first three cases and two in the fourth one) and three corrected lessons.
// The refusal arms spend no training. The training dose assigned by the card in advance (ten lessons,
// sixty flow calls, eight examiner calls, two saves and three loads)
// belongs to the repeat experiment P4201 and is neither spent nor reopened by this file: here
// a product junction is checked, and a cold machine per case is the same order as in the current
// delivery acceptance file.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using OrchestratorModel.Logical;
using TranslationDomain;
using Xunit;

// The evidence attempt scope of this test file.
//
// Why a class fixture. The product evidence sink atomically occupies the attempt directory and
// writes the completion mark exactly once. The test harness builds the class fixture before
// the first case and releases it after the last one, so all the cases write their observations into ONE
// attempt and not into three different ones, and the former published attempt is not overwritten.
public sealed class Q22ConfirmationApplicationEvidenceAttemptFixture : IDisposable
{
    // The assigned directory of observations of this test file: ONE attempt for all the cases.
    //
    // Why the attempt number changed to the third. Attempt 0002 is already closed by a completion file and carries
    // the observations of the former slice: it must not be written to again, otherwise the sink would redirect the run into
    // the service results directory, and the observations of the fourth case would not lie next to the others.
    private const string DeclaredAttempt = "attempt-0003";

    // The claimed attempt scope, or an honest absence if the root of the working copy is not found.
    public ExperimentAttemptScope? Scope { get; }

    // The claim of the attempt directory is performed at once, before the data preparation and the training.
    public Q22ConfirmationApplicationEvidenceAttemptFixture()
    {
        // The root of the working copy is looked for upwards from the build directory: there is no hard-coded path in the check.
        var root = Q22TranslationConfirmationApplicationTests.FindWorkingCopyRoot();

        // Without a found root the observations are not written, but the check does not fail because of this either.
        if (root is null)
            return;

        // The attempt scope claims the write directory at once and closes the attempt on release.
        Scope = new ExperimentAttemptScope(
            root,
            Path.Combine(root, "artifacts", "fbe", "Q22-CORRECTION-DELIVERY", DeclaredAttempt),
            nameof(Q22TranslationConfirmationApplicationTests) + "-confirmation-application");
    }

    // Releasing the scope writes the completion mark of the attempt exactly once.
    public void Dispose() => Scope?.Dispose();
}

// A check of the path "ordinary output -> remembered receipt -> confirmation -> corrected answer
// of the translator in its own topic".
public sealed class Q22TranslationConfirmationApplicationTests
    : IClassFixture<Q22ConfirmationApplicationEvidenceAttemptFixture>
{
    // Topic is the topic of the query. The topic is part of the address of the unit's exact memory, so it is one and the same in
    // the training and in the reading; this slice introduces no new topics.
    private const string Topic = "general";

    // SubstitutedTopic is a FOREIGN topic from the owner's observation: the query was not asked in it and the answer
    // was not shown in it. It serves the isolation between topics.
    private const string SubstitutedTopic = "other";

    // RequiredMarker is the Russian sign of negation. It is in BOTH versions of the answer, so by
    // itself it proves nothing and stands next to the object.
    private const string RequiredMarker = "не";

    // CorrectedSubject is the OBJECT of the verified right answer of the eighth row of the experiment. It is exactly what
    // is lost in the shown answer, and it is exactly what proves that the correction was learned.
    private const string CorrectedSubject = "окно";

    // IssuedSubject is the object of the WRONG shown answer: it is taken from a foreign row.
    private const string IssuedSubject = "дверь";

    // DesignatedDirection is the direction of the assigned trainable unit.
    private const TranslationDirection DesignatedDirection = TranslationDirection.EN_RU;

    // TrainRows is a training set of eight rows, verbatim the same as in the current delivery acceptance
    // file and in the repeat experiment P4201.
    private static readonly (string Id, string SourceEn, string GoldRu)[] TrainRows =
    [
        ("t1", "Anna opened the door", "Анна открыла дверь"),
        ("t2", "Anna closed the window", "Анна закрыла окно"),
        ("t3", "Boris opened the window", "Борис открыл окно"),
        ("t4", "Boris closed the door", "Борис закрыл дверь"),
        ("t5", "Anna did not open the door", "Анна не открыла дверь"),
        ("t6", "Anna did not close the window", "Анна не закрыла окно"),
        ("t7", "Boris did not open the window", "Борис не открыл окно"),
        ("t8", "Boris did not close the door", "Борис не закрыл дверь")
    ];

    // ExamRow is the EIGHTH row of the experiment (e5): the very one on which the owner observed the loss of the object.
    // The right answer is stored here, in the training harness, and not in the product function of choosing
    // the answer. Required is the named semantic features of the right answer: the negation AND the object.
    private static readonly (string Id, string SourceEn, string GoldRu, string[] Required) ExamRow =
        ("e5", "Anna did not open the window", "Анна не открыла окно", [RequiredMarker, CorrectedSubject]);

    // LessonJson is the settings for writing the training texts: enumerations are written as words, the way the
    // recipient of the training reads them.
    private static readonly JsonSerializerOptions LessonJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // The evidence attempt scope, common to all the cases of this file.
    private readonly Q22ConfirmationApplicationEvidenceAttemptFixture _evidence;

    // The class fixture comes here from the test harness and is not created by the case.
    public Q22TranslationConfirmationApplicationTests(Q22ConfirmationApplicationEvidenceAttemptFixture evidence)
        // The attempt scope is remembered for writing the observations of all the cases.
        => _evidence = evidence;

    // THE MAIN CASE. One confirmation through the product application point changes the OBJECT of the answer
    // of the assigned unit in the ORIGINAL topic; the address of the lesson is the address of its own topic; the recorded reason
    // is named by the real examiner and contains the lost object; the foreign topic is not touched;
    // the retention of the eight training rows is complete.
    [Fact]
    public async Task Подтверждение_через_точку_приложения_меняет_предмет_ответа_в_своей_теме()
    {
        // A cold translation machine with eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();

        // The product application point: it is precisely its absence that was the break in the chain.
        var application = new TranslationOrdinaryConfirmationApplication();

        // The answer to THE SAME query in a FOREIGN topic is read BEFORE the lesson: without this number the words "the foreign topic
        // is not touched" would be a statement without a basis.
        var foreignTopicBefore = await ReadThroughProductAsync(
            machine, ExamRow.SourceEn, "q22app-01-foreign-before", SubstitutedTopic);

        // The retention of the training rows BEFORE the lesson: without this number the word "stayed" below would be
        // a statement without a basis.
        var retainedBefore = await CountCorrectTrainRowsAsync(machine, "q22app-01-before");
        Assert.Equal(TrainRows.Length, retainedBefore);

        // AN ORDINARY OUTPUT through the product application point: it also takes and remembers the receipt.
        var issued = await application.IssueAsync(
            machine,
            ExamRow.SourceEn,
            Topic,
            "en",
            "ru",
            "r34fb-q22app-01",
            "выдача-1");
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        // The shown answer is read from the outcome of the output once: further on it is only compared.
        var shownAnswer = issued.Value!.ShownAnswer;

        // THE PRECONDITIONS of the measurement: the answer is non-empty, it is not the right one, and it is precisely the OBJECT that is lost.
        // The negation proves nothing here: it is in both versions.
        Assert.False(string.IsNullOrWhiteSpace(shownAnswer));
        Assert.NotEqual(ExamRow.GoldRu, shownAnswer);
        Assert.True(
            shownAnswer.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"предпосылка не выполнена: в показанном ответе '{shownAnswer}' нет чужого предмета " +
            $"'{IssuedSubject}', на котором и видна потеря предмета");
        Assert.True(
            !shownAnswer.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"предпосылка не выполнена: в показанном ответе '{shownAnswer}' уже есть предмет " +
            $"'{CorrectedSubject}', значит исправлять нечего и проверка ничего не измерит");

        // THE CONFIRMATION of the same output. All five settings of the training pair producer are set by THIS
        // check and passed into the product by the actual call.
        var confirmed = await application.ConfirmCorrectedAnswerAsync(
            machine,
            "выдача-1",
            BuildConfirmation(ExamRow.GoldRu),
            "q22app-01-подтверждение");

        // A PRECONDITION and not a proof: the delivery did not refuse and reached the assigned unit.
        Assert.True(confirmed.IsSuccess, confirmed.ErrorMessage);
        Assert.Contains(
            TranslationUnitIds.ExecutorFor(DesignatedDirection), confirmed.Value!.Batch.PromotedUnitIds);

        // THE PROOF (assertion 1). The unit's actual answer, read by the regular path in the
        // ORIGINAL topic: the object changed from the foreign one to the right one, the negation is preserved.
        var ownTopicAfter = await ReadThroughProductAsync(
            machine, ExamRow.SourceEn, "q22app-01-own-after", Topic);
        Assert.True(
            ownTopicAfter.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"в исходной теме после подтверждения нет предмета '{CorrectedSubject}': '{ownTopicAfter}'");
        Assert.True(
            !ownTopicAfter.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"в исходной теме после подтверждения остался чужой предмет '{IssuedSubject}': '{ownTopicAfter}'");
        Assert.True(
            ownTopicAfter.Contains(RequiredMarker, StringComparison.OrdinalIgnoreCase),
            $"в исходной теме после подтверждения потеряно отрицание '{RequiredMarker}': '{ownTopicAfter}'");
        Assert.Equal(ExamRow.GoldRu, ownTopicAfter);

        // Assertion 2. The address of the recorded lesson is the address of ITS OWN topic, and it is named by the outcome of the delivery.
        Assert.Equal(
            $"{TranslationUnitIds.ExecutorFor(DesignatedDirection)}@{Topic}",
            confirmed.Value.IssuedLessonAddress);

        // The same address was returned to the caller already at the output: the confirmation did not choose it.
        Assert.Equal(issued.Value.IssuedLessonAddress, confirmed.Value.IssuedLessonAddress);

        // Assertion 3. The recorded reason of the correction is named by the REAL answer examiner and
        // contains the lost OBJECT and not only the negation, which is in both versions.
        var recordedReason = confirmed.Value.RecordedVerificationProvenance;
        Assert.True(
            recordedReason.Contains("Проверяющий ответа продукта", StringComparison.Ordinal),
            $"записанная причина '{recordedReason}' не названа продуктовым проверяющим ответа");
        Assert.True(
            recordedReason.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"в записанной причине '{recordedReason}' не назван потерянный предмет " +
            $"'{CorrectedSubject}': причина не отражает фактическую ошибку ответа");

        // Assertion 4. The same query in a FOREIGN topic is the same before and after the lesson: the lesson of its own topic
        // did not leak into the foreign one.
        var foreignTopicAfter = await ReadThroughProductAsync(
            machine, ExamRow.SourceEn, "q22app-01-foreign-after", SubstitutedTopic);
        Assert.Equal(foreignTopicBefore, foreignTopicAfter);
        Assert.True(
            !foreignTopicAfter.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"урок своей темы протёк в чужую тему '{SubstitutedTopic}': '{foreignTopicAfter}'");

        // Assertion 5. The retention of the eight training rows stayed complete.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(machine, "q22app-01-after"));

        // The observations are saved by the product evidence sink into the common attempt.
        WriteObservedConfirmationApplication(
            shownAnswer,
            ownTopicAfter,
            confirmed.Value.IssuedLessonAddress,
            recordedReason,
            foreignTopicBefore,
            foreignTopicAfter,
            retainedBefore);
    }

    // THE NEGATIVE CASE (assertion 6). A confirmation by an UNKNOWN output identifier
    // receives a named refusal BEFORE the training: the state version does not change, and the answer of the ordinary path
    // stays the former one. The product is forbidden to guess the last output.
    [Fact]
    public async Task Подтверждение_по_неизвестному_опознавателю_выдачи_отклонено_до_обучения()
    {
        // A cold translation machine with eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();

        // The product application point.
        var application = new TranslationOrdinaryConfirmationApplication();

        // One real output is made and remembered: its receipt IS in the memory.
        var issued = await application.IssueAsync(
            machine, ExamRow.SourceEn, Topic, "en", "ru", "r34fb-q22app-02", "выдача-настоящая");
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        // The snapshots BEFORE the confirmation attempt: the state version and the retention of the training rows.
        var versionBefore = machine.CurrentStateVersion;
        var retainedBefore = await CountCorrectTrainRowsAsync(machine, "q22app-02-before");

        // The confirmation names an output that this application point did not make. All
        // the other fields are usable, so the refusal can come only from the lookup of the receipt.
        var refused = await application.ConfirmCorrectedAnswerAsync(
            machine,
            "нет-такой-выдачи",
            BuildConfirmation(ExamRow.GoldRu),
            "q22app-02-подтверждение");

        // The refusal is named, and it is precisely the refusal about an unknown output identifier.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            TranslationOrdinaryConfirmationApplication.UnknownDeliveryIdErrorCode,
            refused.ErrorCode);

        // No new version of the state was published: the refusal happened BEFORE any write into the memory.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);

        // The answer of the ordinary path to the same row did not change by a single character.
        var afterRefusal = await ReadThroughProductAsync(
            machine, ExamRow.SourceEn, "q22app-02-after", Topic);
        Assert.Equal(issued.Value!.ShownAnswer, afterRefusal);

        // The retention of the eight training rows did not change.
        Assert.Equal(retainedBefore, await CountCorrectTrainRowsAsync(machine, "q22app-02-retained"));

        // The observations are saved by the product evidence sink into the same attempt.
        WriteObservedUnknownDeliveryRefusal(
            refused.ErrorCode, refused.ErrorMessage, issued.Value.ShownAnswer, afterRefusal,
            versionBefore, machine.CurrentStateVersion);
    }

    // THE DISCRIMINATING CASE (assertion 7). Two outputs in ONE run with different topics;
    // the FIRST one is confirmed. The lesson must go to the address of the FIRST output and not of the last one: if
    // the receipt memory gave out the last one remembered, the address of the lesson would turn out to be foreign.
    [Fact]
    public async Task Две_выдачи_одного_запуска_учат_по_адресу_подтверждённой_первой()
    {
        // A cold translation machine with eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();

        // One product application point for both outputs: it is precisely its receipt memory that is checked.
        var application = new TranslationOrdinaryConfirmationApplication();

        // OUTPUT ONE: the same query in ITS OWN topic.
        var first = await application.IssueAsync(
            machine, ExamRow.SourceEn, Topic, "en", "ru", "r34fb-q22app-03", "выдача-первая");
        Assert.True(first.IsSuccess, first.ErrorMessage);

        // OUTPUT TWO: the same query, but in a FOREIGN topic, so its lesson address is DIFFERENT.
        var second = await application.IssueAsync(
            machine, ExamRow.SourceEn, SubstitutedTopic, "en", "ru", "r34fb-q22app-03", "выдача-вторая");
        Assert.True(second.IsSuccess, second.ErrorMessage);

        // THE PRECONDITION of discrimination: the addresses of the two outputs are really different, otherwise the case would
        // measure nothing: the last receipt would look the same as the first one.
        Assert.NotEqual(first.Value!.IssuedLessonAddress, second.Value!.IssuedLessonAddress);

        // The answer in the foreign topic before the lesson: it must stay the former one.
        var foreignBefore = await ReadThroughProductAsync(
            machine, ExamRow.SourceEn, "q22app-03-foreign-before", SubstitutedTopic);

        // The FIRST output is confirmed, the one that has stopped being the last.
        var confirmed = await application.ConfirmCorrectedAnswerAsync(
            machine,
            "выдача-первая",
            BuildConfirmation(ExamRow.GoldRu),
            "q22app-03-подтверждение");
        Assert.True(confirmed.IsSuccess, confirmed.ErrorMessage);

        // THE MAIN MEASUREMENT OF THE CASE: the lesson is recorded at the address of the FIRST output.
        Assert.Equal(first.Value.IssuedLessonAddress, confirmed.Value!.IssuedLessonAddress);
        Assert.Equal(
            $"{TranslationUnitIds.ExecutorFor(DesignatedDirection)}@{Topic}",
            confirmed.Value.IssuedLessonAddress);

        // The reverse side of the same: the address of the LAST output did not become a lesson.
        Assert.NotEqual(second.Value.IssuedLessonAddress, confirmed.Value.IssuedLessonAddress);

        // The answer in the topic of the FIRST output is corrected: the object changed to the right one.
        var ownAfter = await ReadThroughProductAsync(
            machine, ExamRow.SourceEn, "q22app-03-own-after", Topic);
        Assert.Equal(ExamRow.GoldRu, ownAfter);

        // The answer in the topic of the LAST output did not change by a single character.
        var foreignAfter = await ReadThroughProductAsync(
            machine, ExamRow.SourceEn, "q22app-03-foreign-after", SubstitutedTopic);
        Assert.Equal(foreignBefore, foreignAfter);

        // The retention of the eight training rows stayed complete.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(machine, "q22app-03-after"));

        // The observations are saved by the product evidence sink into the same attempt.
        WriteObservedTwoIssuances(
            first.Value.IssuedLessonAddress,
            second.Value.IssuedLessonAddress,
            confirmed.Value.IssuedLessonAddress,
            ownAfter,
            foreignBefore,
            foreignAfter);
    }

    // THE DISCRIMINATING CASE OF TWO MACHINES (assertions 8 and 9) is the good example of the card. Through ONE and the same
    // session one shown answer is confirmed; the window is read from the owner of the output and the door from the
    // foreign machine.
    //
    // What exactly it distinguishes. The two translation machines are prepared INDEPENDENTLY and identically, so the versions
    // of their state are EQUAL. The intake of the translation assembly compares versions non-strictly ("the receipt
    // is not newer than the current version of the recipient"), and with equal versions a foreign machine passed its admission.
    // The owner's observation of 15 November 2026: the answer was shown by the first machine, the confirmation
    // was presented to the second one, it returned success, and the lesson went to the second one: the first still had "дверь" ("door")
    // (version 2), the second got "окно" ("window") (version 3).
    //
    // Why the object is checked BY MEANING and not by a verbatim string. The right answer may be
    // said in another word order ("Анна окно не открыла", the same statement with the window placed first), and a verbatim comparison would reject
    // an answer that is right in meaning. So the object and the negation are measured: the window is there, the door is not, "не" ("not") is in place.
    [Fact]
    public async Task Подтверждение_чужой_машине_отклонено_а_владелец_выдачи_учится()
    {
        // The OWNER machine of the output: it is the one that will show the answer.
        var issuingMachine = await ColdMachineWithEightLessonsAsync();

        // The FOREIGN machine: prepared independently and in exactly the same way, it did not show the output.
        var foreignMachine = await ColdMachineWithEightLessonsAsync();

        // THE PRECONDITION of discrimination: the state versions of the two machines are EQUAL. With equal versions the non-strict
        // comparison of versions at the intake does not stop a foreign machine, so the case measures
        // precisely the comparison of ownership and not the comparison of versions.
        Assert.Equal(issuingMachine.CurrentStateVersion, foreignMachine.CurrentStateVersion);

        // One product application point for both machines: this is the "same session" of the card.
        var application = new TranslationOrdinaryConfirmationApplication();

        // The foreign machine's answer BEFORE everything: without this number the words "the foreign one still has the door" would be
        // a statement without a basis.
        var foreignBefore = await ReadThroughProductAsync(
            foreignMachine, ExamRow.SourceEn, "q22app-04-foreign-before", Topic);

        // THE OUTPUT is shown by the owner machine: its receipt is remembered together with the machine itself.
        var issued = await application.IssueAsync(
            issuingMachine, ExamRow.SourceEn, Topic, "en", "ru", "r34fb-q22app-04", "выдача-владельца");
        Assert.True(issued.IsSuccess, issued.ErrorMessage);

        // The shown answer is read once: further on it is only compared.
        var shownAnswer = issued.Value!.ShownAnswer;

        // THE PRECONDITION of the measurement: what is shown is precisely the wrong answer with a foreign object, otherwise
        // there would be nothing to correct.
        Assert.True(
            shownAnswer.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase) &&
            !shownAnswer.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"предпосылка не выполнена: показанный ответ '{shownAnswer}' не несёт потери предмета");

        // THE PRECONDITION of discrimination: both machines answer this row THE SAME way, so after the lesson
        // the difference between them is created only by the lesson itself.
        Assert.Equal(shownAnswer, foreignBefore);

        // The snapshots of the state versions BEFORE the confirmation attempt by the foreign machine.
        var issuingVersionBefore = issuingMachine.CurrentStateVersion;
        var foreignVersionBefore = foreignMachine.CurrentStateVersion;

        // ARM ONE: the confirmation is presented to the FOREIGN machine. The output identifier is real,
        // the receipt is in the memory, all the fields of the confirmation are usable, so the refusal can come
        // only from the comparison of the output's ownership.
        var refused = await application.ConfirmCorrectedAnswerAsync(
            foreignMachine,
            "выдача-владельца",
            BuildConfirmation(ExamRow.GoldRu),
            "q22app-04-подтверждение-чужой");

        // THE CENTRAL ASSERTION OF THE REFUSAL ARM stands FIRST and measures the VALUE: the foreign machine was NOT
        // trained. The order is chosen deliberately: if the protection disappears, the first to turn red will be precisely
        // the actual answer of the foreign machine and not the refusal code: a broken product invariant is visible by
        // the value and not by a label.
        var foreignAfterRefusal = await ReadThroughProductAsync(
            foreignMachine, ExamRow.SourceEn, "q22app-04-foreign-after-refusal", Topic);
        Assert.True(
            !foreignAfterRefusal.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"чужая машина получила правильный предмет '{CorrectedSubject}' без своей выдачи: " +
            $"'{foreignAfterRefusal}'");
        Assert.Equal(foreignBefore, foreignAfterRefusal);
        Assert.Equal(foreignVersionBefore, foreignMachine.CurrentStateVersion);

        // And the owner of the output did not change either: the refusal happened BEFORE any write and not instead of it.
        var issuingAfterRefusal = await ReadThroughProductAsync(
            issuingMachine, ExamRow.SourceEn, "q22app-04-issuing-after-refusal", Topic);
        Assert.Equal(shownAnswer, issuingAfterRefusal);
        Assert.Equal(issuingVersionBefore, issuingMachine.CurrentStateVersion);

        // Only after the values is the refusal contract checked: it is named and is precisely about a foreign
        // recipient of the confirmation.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            TranslationOrdinaryConfirmationApplication.ReceiverIsNotTheIssuingMachineErrorCode,
            refused.ErrorCode);

        // The text of the refusal names BOTH sides by values: the lesson address of the shown output and the current
        // state version of the presented machine. The verbatim wording is not checked here.
        Assert.Contains(issued.Value.IssuedLessonAddress, refused.ErrorMessage);
        Assert.Contains(
            foreignVersionBefore.ToString(System.Globalization.CultureInfo.InvariantCulture),
            refused.ErrorMessage);

        // ARM TWO, the discriminating one: the same confirmation is presented to the OWNER of the output. If the
        // comparison rejected everyone, this arm would turn red, and the check would not distinguish the owner from
        // a foreign one.
        var confirmed = await application.ConfirmCorrectedAnswerAsync(
            issuingMachine,
            "выдача-владельца",
            BuildConfirmation(ExamRow.GoldRu),
            "q22app-04-подтверждение-владельца");
        Assert.True(confirmed.IsSuccess, confirmed.ErrorMessage);

        // THE PROOF: the answer of the OWNER of the output is corrected BY MEANING: the object became the right one,
        // the foreign object went away, the negation is preserved. A verbatim string is not required.
        var issuingAfterLesson = await ReadThroughProductAsync(
            issuingMachine, ExamRow.SourceEn, "q22app-04-issuing-after-lesson", Topic);
        Assert.True(
            issuingAfterLesson.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"у владельца выдачи после урока нет предмета '{CorrectedSubject}': '{issuingAfterLesson}'");
        Assert.True(
            !issuingAfterLesson.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"у владельца выдачи после урока остался чужой предмет '{IssuedSubject}': " +
            $"'{issuingAfterLesson}'");
        Assert.True(
            issuingAfterLesson.Contains(RequiredMarker, StringComparison.OrdinalIgnoreCase),
            $"у владельца выдачи после урока потеряно отрицание '{RequiredMarker}': " +
            $"'{issuingAfterLesson}'");

        // The lesson is recorded at the address of the output, taken at the output itself: the confirmation did not choose the address.
        Assert.Equal(issued.Value.IssuedLessonAddress, confirmed.Value!.IssuedLessonAddress);

        // THE PROOF of the reverse side: the answer of the FOREIGN machine is still the former one, with the door.
        var foreignAfterLesson = await ReadThroughProductAsync(
            foreignMachine, ExamRow.SourceEn, "q22app-04-foreign-after-lesson", Topic);
        Assert.Equal(foreignBefore, foreignAfterLesson);
        Assert.True(
            foreignAfterLesson.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"у чужой машины пропал прежний предмет '{IssuedSubject}': '{foreignAfterLesson}'");
        Assert.Equal(foreignVersionBefore, foreignMachine.CurrentStateVersion);

        // The retention of the eight training rows is complete in both machines: the lesson displaced nothing.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(issuingMachine, "q22app-04-own"));
        Assert.Equal(
            TrainRows.Length, await CountCorrectTrainRowsAsync(foreignMachine, "q22app-04-foreign"));

        // The observations are saved by the product evidence sink into the same attempt.
        WriteObservedReceiverMismatch(
            issuingVersionBefore,
            foreignVersionBefore,
            shownAnswer,
            foreignBefore,
            refused.ErrorCode,
            refused.ErrorMessage,
            foreignAfterRefusal,
            issuingAfterLesson,
            foreignAfterLesson,
            issuingMachine.CurrentStateVersion,
            foreignMachine.CurrentStateVersion);
    }

    // ── The common harness ────────────────────────────────────────────────────────

    // BuildConfirmation assembles the confirmation record. All five settings of the training
    // pair producer are set HERE and passed into the product: the product keeps no constants of its own for them.
    private static TranslationOrdinaryConfirmation BuildConfirmation(string confirmedCorrectAnswer)
        => new(
            // The confirmed right answer: the good side of the future lesson.
            ConfirmedCorrectAnswer: confirmedCorrectAnswer,
            // The named semantic features of the right answer: the negation AND the object.
            RequiredMeaningMarkers: ExamRow.Required,
            // The logical structure of the query in the same form as in the ordinary flow.
            CompiledLogicalStructure: "TRANSLATE_OP",
            // The confidence of the shown answer, named by the confirming side.
            ShownAnswerConfidence: 0.50,
            // The reason of the missing coverage in human words.
            MissingCompetence: $"The internal model is missing coverage for {RequiredMarker}.",
            // The expected form of the answer: which answer can be adapted back into the ordinary flow.
            RequiredAnswerShape: "Russian sentence that keeps the negation of the English source.",
            // The arbiter constraints: for this row of the experiment not one arbiter rule is applicable.
            ArbiterConstraints: []);

    // ColdMachineWithEightLessonsAsync creates a cold translation machine and trains it with eight
    // common lessons through the already existing product training entry.
    private static async Task<TranslationMachine> ColdMachineWithEightLessonsAsync()
    {
        // A cold machine: no state from the past checks.
        var machine = new TranslationMachine();

        // The parser is the product one, the same whose signature the recipient of the training reads.
        var tokenizer = new TranslationSemanticTokenizer();

        // The eight lessons are assembled into one batch.
        var examples = TrainRows
            .Select(r => BuildSeedLesson($"t-enru-{r.Id}", r.SourceEn, r.GoldRu, tokenizer))
            .ToList();

        // The batch is fed into the existing receiver of batch training.
        var batch = new TranslationLearningBatch(
            BatchId: "q22app-base-eight",
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["T-ENRU"]);
        var result = await machine.TrainStructuredBatchAsync(batch);

        // Without an accepted batch any further measurement is meaningless.
        Assert.True(result.IsSuccess, result.ErrorMessage);

        // What goes out is the cold machine after training.
        return machine;
    }

    // BuildSeedLesson assembles ONE initial lesson of the executor unit in exactly the form
    // that the recipient of the training reads, and verbatim the same way as the current delivery acceptance
    // file. The rejected side here is the untranslated source, because an initial lesson
    // did not yet have an answer that had been output; in a product correction what stands there is the answer actually
    // output.
    private static TranslationLearningExample BuildSeedLesson(
        string lessonId,
        string sourceEn,
        string goldRu,
        TranslationSemanticTokenizer tokenizer)
    {
        // The structural signature is taken from the product semantic parser.
        var sequence = tokenizer.Tokenize(sourceEn, "en");

        // The input of the lesson: the source text, the language of the source and the topic of the query.
        var input = new ExecutorInput(sourceEn, "en", Topic);

        // The good side: the verified right translation without invented correspondences.
        var chosen = new ExecutorOutput(goldRu, 0.93, null, null);

        // The rejected side of the initial lesson: the untranslated source.
        var rejected = new ExecutorOutput(sourceEn, 0.31, null, null);

        // The lesson is assembled in the same form as in the current delivery acceptance file.
        return new TranslationLearningExample(
            ExampleId: lessonId,
            UnitId: TranslationUnitIds.ExecutorFor(DesignatedDirection),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(input, LessonJson),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, LessonJson),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, LessonJson),
            RejectedType: "t_enru_untranslated_source",
            SemanticSignature: sequence.Signature,
            SourceId: "T-ENRU",
            HeldOut: false);
    }

    // ReadThroughProductAsync reads the answer by the REAL product reader: the orchestrator of the translation
    // machine, the routing flow, the trained direction adapter and the output of the executor
    // unit. The harness does not read an internal dictionary.
    private static async Task<string> ReadThroughProductAsync(
        TranslationMachine machine,
        string sourceText,
        string probeId,
        string topicDomain)
    {
        // The orchestrator is given out by the machine itself: the product has no other entry.
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        // The user's query with its own direction and its own topic.
        var request = new LogicalOrchestratorRequest(
            RunId: $"r34fb-{probeId}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: sourceText,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = topicDomain
            });

        // The result of the ordinary path is read once, and only the text of the answer goes out.
        var result = await orchestrator.Value!.RunAsync(request);
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!.FinalHumanResult;
    }

    // CountCorrectTrainRowsAsync counts how many of the eight training rows are read correctly
    // by the real product reader. This is the measure of the retention of what was learned.
    private static async Task<int> CountCorrectTrainRowsAsync(TranslationMachine machine, string probePrefix)
    {
        // The counter of right answers on the training rows.
        var correct = 0;

        // Each training row is read by the ordinary path in its own topic.
        foreach (var row in TrainRows)
        {
            // The product's answer to this training row.
            var answer = await ReadThroughProductAsync(machine, row.SourceEn, $"{probePrefix}-{row.Id}", Topic);

            // A match with the verified right translation increases the count.
            if (string.Equals(answer, row.GoldRu, StringComparison.Ordinal))
                correct++;
        }

        // What goes out is the number of training rows read correctly.
        return correct;
    }

    // ── Recording the observations ────────────────────────────────────────────────

    // Save the observations of the main case by the product evidence sink.
    private void WriteObservedConfirmationApplication(
        string shownAnswer,
        string ownTopicAfter,
        string lessonAddress,
        string recordedReason,
        string foreignTopicBefore,
        string foreignTopicAfter,
        int retainedBefore)
    {
        // Without a claimed attempt scope the observations are not written, but the check does not fail.
        if (_evidence.Scope is null)
            return;

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: точка приложения подтверждения перевода",
            string.Empty,
            "путь выдачи: продуктовая точка приложения, обычный дирижёр машины перевода",
            "квитанция показанной выдачи: снята продуктовым снимком внутри точки приложения",
            "настройки производителя учебной пары: заданы проверкой и переданы в продукт вызовом",
            string.Empty,
            $"запрос: {ExamRow.SourceEn}",
            $"тема выдачи: {Topic}",
            $"показанный ответ до подтверждения: {shownAnswer}",
            $"ответ в исходной теме после подтверждения: {ownTopicAfter}",
            $"проверенный правильный ответ: {ExamRow.GoldRu}",
            string.Empty,
            "предмет сменился с чужого на правильный: " +
                (ownTopicAfter.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase) &&
                 !ownTopicAfter.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase) ? "да" : "НЕТ"),
            "отрицание сохранено: " +
                (ownTopicAfter.Contains(RequiredMarker, StringComparison.OrdinalIgnoreCase) ? "да" : "НЕТ"),
            string.Empty,
            $"адрес записанного урока: {lessonAddress}",
            $"записанная причина исправления: {recordedReason}",
            "причину назвал продуктовый проверяющий ответа: " +
                (recordedReason.Contains("Проверяющий ответа продукта", StringComparison.Ordinal) ? "да" : "НЕТ"),
            "в причине назван потерянный предмет: " +
                (recordedReason.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase) ? "да" : "НЕТ"),
            string.Empty,
            $"чужая тема '{SubstitutedTopic}', ответ до урока: {foreignTopicBefore}",
            $"чужая тема '{SubstitutedTopic}', ответ после урока: {foreignTopicAfter}",
            "чужая тема не тронута: " +
                (string.Equals(foreignTopicBefore, foreignTopicAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            $"удержание учебных строк до урока: {retainedBefore} из {TrainRows.Length}",
            "обучений подготовки в этом случае: 8 начальных уроков одной партией",
            "обучений исправленного кандидата в этом случае: 1",
            string.Empty,
            "что этот случай доказывает: одно подтверждение через продуктовую точку приложения",
            "меняет предмет ответа назначенной единицы в её собственной теме, адрес урока — адрес",
            "своей темы, а причина исправления записана настоящим проверяющим ответа",
            "что он НЕ доказывает: подлинность квитанции, однократность доставки одного",
            "опознавателя урока, существование живого пользовательского вызывающего самой точки",
            "приложения и обобщение на незнакомых фразах",
        };

        // The text is written by the sink byte for byte as given: line breaks of the LF kind and a final LF.
        _evidence.Scope.Evidence.WriteTextExactly(
            "01-observed-confirmation-application.md",
            string.Join('\n', lines) + '\n');
    }

    // Save the observations of the negative case by the product evidence sink.
    private void WriteObservedUnknownDeliveryRefusal(
        string refusalCode,
        string refusalMessage,
        string shownAnswer,
        string afterRefusal,
        long versionBefore,
        long versionAfter)
    {
        // Without a claimed attempt scope the observations are not written, but the check does not fail.
        if (_evidence.Scope is null)
            return;

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: подтверждение по неизвестному опознавателю выдачи",
            string.Empty,
            "в памяти точки приложения есть квитанция настоящей выдачи 'выдача-настоящая'",
            "подтверждение называет выдачу 'нет-такой-выдачи', которой точка приложения не делала",
            "все остальные поля подтверждения пригодны, поэтому отказ может прийти только от",
            "поиска квитанции",
            string.Empty,
            $"код отказа: {refusalCode}",
            $"текст отказа: {refusalMessage}",
            string.Empty,
            $"версия состояния до попытки: {versionBefore}",
            $"версия состояния после попытки: {versionAfter}",
            "новой версии состояния не публиковалось: " +
                (versionBefore == versionAfter ? "да" : "НЕТ"),
            string.Empty,
            $"показанный ответ настоящей выдачи: {shownAnswer}",
            $"ответ обычного пути после отказа: {afterRefusal}",
            "ответ не изменился: " +
                (string.Equals(shownAnswer, afterRefusal, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "обучений в этом случае: 8 начальных уроков подготовки, исправленных уроков 0",
            string.Empty,
            "что этот случай доказывает: продукт не угадывает последнюю выдачу и отказывает",
            "именованным кодом ДО любой записи в память",
        };

        // The text is written by the sink byte for byte as given.
        _evidence.Scope.Evidence.WriteTextExactly(
            "02-observed-unknown-delivery-refusal.md",
            string.Join('\n', lines) + '\n');
    }

    // Save the observations of the discriminating case of two outputs by the product evidence sink.
    private void WriteObservedTwoIssuances(
        string firstAddress,
        string secondAddress,
        string confirmedAddress,
        string ownAfter,
        string foreignBefore,
        string foreignAfter)
    {
        // Without a claimed attempt scope the observations are not written, but the check does not fail.
        if (_evidence.Scope is null)
            return;

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: две выдачи одного запуска, подтверждается первая",
            string.Empty,
            "обе выдачи сделаны ОДНОЙ точкой приложения в одном запуске; различается только тема",
            $"запрос обеих выдач: {ExamRow.SourceEn}",
            string.Empty,
            $"адрес первой выдачи (тема '{Topic}'): {firstAddress}",
            $"адрес второй выдачи (тема '{SubstitutedTopic}'): {secondAddress}",
            "адреса двух выдач различаются: " +
                (!string.Equals(firstAddress, secondAddress, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            "подтверждена ПЕРВАЯ выдача, то есть та, которая перестала быть последней",
            $"адрес записанного урока: {confirmedAddress}",
            "урок ушёл по адресу ПЕРВОЙ выдачи: " +
                (string.Equals(firstAddress, confirmedAddress, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "адрес последней выдачи уроком не стал: " +
                (!string.Equals(secondAddress, confirmedAddress, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            $"ответ в теме первой выдачи после урока: {ownAfter}",
            $"ответ в теме последней выдачи до урока: {foreignBefore}",
            $"ответ в теме последней выдачи после урока: {foreignAfter}",
            "тема последней выдачи не тронута: " +
                (string.Equals(foreignBefore, foreignAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "обучений в этом случае: 8 начальных уроков подготовки и 1 исправленный урок",
            string.Empty,
            "что этот случай доказывает: память квитанций точки приложения адресна — она отдаёт",
            "квитанцию названной выдачи, а не последнюю запомненную",
            "что он НЕ доказывает: подлинность квитанции и защиту от одновременного повтора",
        };

        // The text is written by the sink byte for byte as given.
        _evidence.Scope.Evidence.WriteTextExactly(
            "03-observed-two-issuances.md",
            string.Join('\n', lines) + '\n');
    }

    // Save the observations of the case of two machines by the product evidence sink.
    private void WriteObservedReceiverMismatch(
        long issuingVersionBefore,
        long foreignVersionBefore,
        string shownAnswer,
        string foreignBefore,
        string refusalCode,
        string refusalMessage,
        string foreignAfterRefusal,
        string issuingAfterLesson,
        string foreignAfterLesson,
        long issuingVersionAfter,
        long foreignVersionAfter)
    {
        // Without a claimed attempt scope the observations are not written, but the check does not fail.
        if (_evidence.Scope is null)
            return;

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: подтверждение чужой машине отклонено, владелец учится",
            string.Empty,
            "две машины перевода подготовлены НЕЗАВИСИМО и одинаково, тема одна и та же",
            "выдачу показала машина-владелец; подтверждение сначала предъявлено ЧУЖОЙ машине",
            "это тот же сеанс: одна точка приложения на обе машины",
            string.Empty,
            $"запрос: {ExamRow.SourceEn}",
            $"тема: {Topic}",
            $"версия состояния владельца до урока: {issuingVersionBefore}",
            $"версия состояния чужой машины до урока: {foreignVersionBefore}",
            "версии равны, поэтому нестрогое сравнение версий в месте приёма чужую машину не " +
                "остановило бы: " + (issuingVersionBefore == foreignVersionBefore ? "да" : "НЕТ"),
            string.Empty,
            $"показанный ответ владельца: {shownAnswer}",
            $"ответ чужой машины до урока: {foreignBefore}",
            "обе машины отвечали одинаково: " +
                (string.Equals(shownAnswer, foreignBefore, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            "## плечо первое: подтверждение предъявлено чужой машине",
            $"код отказа: {refusalCode}",
            $"текст отказа: {refusalMessage}",
            $"ответ чужой машины после отказа: {foreignAfterRefusal}",
            "чужая машина не училась: " +
                (string.Equals(foreignBefore, foreignAfterRefusal, StringComparison.Ordinal) ? "да" : "НЕТ"),
            $"версия состояния чужой машины после отказа: {foreignVersionAfter}",
            "новой версии у чужой машины не публиковалось: " +
                (foreignVersionBefore == foreignVersionAfter ? "да" : "НЕТ"),
            string.Empty,
            "## плечо второе: то же подтверждение предъявлено владельцу выдачи",
            $"ответ владельца после урока: {issuingAfterLesson}",
            "у владельца появился правильный предмет и ушёл чужой: " +
                (issuingAfterLesson.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase) &&
                 !issuingAfterLesson.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase) ? "да" : "НЕТ"),
            "отрицание у владельца сохранено: " +
                (issuingAfterLesson.Contains(RequiredMarker, StringComparison.OrdinalIgnoreCase) ? "да" : "НЕТ"),
            $"версия состояния владельца после урока: {issuingVersionAfter}",
            $"ответ чужой машины после урока владельца: {foreignAfterLesson}",
            "у чужой машины остался прежний предмет: " +
                (foreignAfterLesson.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase) ? "да" : "НЕТ"),
            string.Empty,
            "предмет проверяется ПО СМЫСЛУ: окно есть, двери нет, отрицание на месте; дословная",
            "строка не требуется, потому что правильный ответ может быть сказан другим порядком слов",
            string.Empty,
            "обучений подготовки в этом случае: 8 начальных уроков на каждую из двух машин",
            "обучений исправленного кандидата в этом случае: 1, и только у владельца выдачи",
            string.Empty,
            "что этот случай доказывает: подтверждение, предъявленное другому экземпляру машины",
            "перевода, отклоняется ДО любой записи, а владелец показанного ответа после того же",
            "подтверждения действительно учится",
            "что он НЕ доказывает: подлинность опознавателя выдачи, однократность доставки одного",
            "опознавателя урока и нестрогое сравнение версий в месте приёма переводческой сборки",
        };

        // The text is written by the sink byte for byte as given: line breaks of the LF kind and a final LF.
        _evidence.Scope.Evidence.WriteTextExactly(
            "04-observed-receiver-mismatch.md",
            string.Join('\n', lines) + '\n');
    }

    // Find the root of the working copy: the directory that holds both the translation assembly and the evidence.
    //
    // It is open to the test assembly, because the attempt scope of this file is a separate class fixture.
    internal static string? FindWorkingCopyRoot()
    {
        // The search goes upwards from the build directory, so the launch location does not matter.
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        // The climb continues until both identifying directories are found in one place.
        while (current is not null &&
               !(Directory.Exists(Path.Combine(current.FullName, "27.TranslationDomain")) &&
                 Directory.Exists(Path.Combine(current.FullName, "artifacts"))))
            current = current.Parent;

        // What goes out is either the found root or an honest absence.
        return current?.FullName;
    }
}
