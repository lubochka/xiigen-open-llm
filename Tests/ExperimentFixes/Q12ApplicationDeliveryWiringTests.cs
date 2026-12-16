// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Coverage of the APPLICATION POINT of addressed correction: one live output ledger for a shown answer and
// for its confirmation, a product lesson writer, and the consistency of the pair "the owner's published memory
// and its active set of lessons" with two confirmations in flight
// (the narrow transfer Q12 of card 74, section "The next change").
//
// What is checked here, in human terms. The first case: the user received an answer twice in one
// run of one flow, then confirmed a correction of the FIRST answer; the lesson must reach exactly
// the first recipient, and the neighbour must stay untouched. The second case: two corrections of one owner
// are trained but not yet published; each publication must fix as active exactly the set of
// lessons on which ITS OWN candidate was trained, otherwise the published memory and the active set of lessons
// diverge silently.
//
// How this check differs from the neighbouring Q12AnsweredDeliveryCorrectionTests. There the lesson writer
// was a composition of the check itself: it was declared, assembled and passed to the coordinator in the test. Here
// there is not one own implementation of the training boundary: in the first case the ledger and the writer come from
// the product application point, in the second one the product writer is created directly as a PRODUCT
// TYPE, because what is checked is its own design of the pending sets.
//
// What this check is NOT, stated directly:
//   * this is NOT a general admission of domain ranking functions: not one catalog of principles is
//     created or switched on here;
//   * this is NOT a measurement of the benefit of training: not one accuracy, speed or share of right answers is
//     improved or claimed;
//   * this is NOT a proof of the byte-for-byte preservation of the trained state and NOT a restoration
//     of a sealed carrier of the trained capability: there is not one manifest and not one signature
//     here;
//   * the lesson store is a product one, but it is not a checkpoint of the trainable block:
//     the nearest-neighbour block has no native saving and loading, and this check does NOT
//     cover that up;
//   * this is NOT a full proof that the corrected lesson is assembled from the question of the output. The first
//     owner now has TWO lessons, so the question of the replaced row is already distinguishable by the answer of the live
//     memory, but the direct proof of this requirement still belongs to the neighbouring test set.
//
// What is added by the third case, the preservation one. The first owner carries TWO active lessons, and
// what is checked is the preservation of the SECOND lesson of THE SAME owner: a wrong identity of the row being corrected
// must receive a named refusal and not silently delete the neighbouring row of the corpus. The former control
// of the neighbouring OWNER does not catch such a loss, because the row is lost inside one corpus.
// The honest limit is stated directly: the observable consequence is proven (the row and its answer are in place),
// while the strict order of calls "refusal before retraining" is not measured here by any instrument.
//
// The questions of the registered owner's active lessons are recorded in CANONICALISED text, the one with
// which the ordinary output point actually queries the unit. A lesson recorded for the raw
// input would not be found on an ordinary request, and its identity would look like the identity of another lesson
// on a legitimate correction. The corpus of the unregistered owner is not aligned: the product
// writer does not read it.
//
// The expense of native training for the whole file: six calls, and the added preservation does not change this
// number. The first case is two preparatory trainings and exactly one training of the corrected candidate;
// the second lesson of the first owner comes into THE SAME single preparatory training of this owner.
// The second case is one preparatory training and two trainings of corrected candidates. All
// the negative cases of the first case, including the wrong identity of the row, spend no training.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
// The assembly of the teaching session lives in the orchestrator model: it is precisely its ordinary variant of opening
// that is checked below as the product source of the confirmation point.
using OrchestratorModel.Logical;
// The canonicalising query compiler is needed so that the owner's active lessons are recorded for
// THE SAME question text with which the ordinary output point actually queries the unit, and not for the
// raw input, which does not reach the unit.
using SemanticCompilerAdapter;
using Xunit;
// The subject topic of the training is taken from the enumeration of the semantic compiler: the capability trainer
// accepts precisely it, and the restored capability lives under this same topic.
using Domain = SemanticCompiler29.Domain;

// The evidence attempt scope of this test file.
//
// Why a class fixture. The product evidence sink atomically occupies the attempt directory and
// writes the completion mark exactly once. The test harness builds the class fixture before
// the first case and releases it after the last one, so both cases write their observations into ONE
// attempt and not into two different ones, and the former published attempts are not overwritten.
public sealed class Q12ApplicationEvidenceAttemptFixture : IDisposable
{
    // The assigned directory of observations of this test file: ONE attempt for both cases.
    //
    // Why the directory must be empty before the run. The evidence sink redirects the write into a fresh
    // test results directory if the assigned directory is already occupied or published. A manual
    // write into it before the run would mean that the observations go past the assigned address.
    private const string DeclaredAttempt = "attempt-0004";

    // The claimed attempt scope, or an honest absence if the root of the working copy is not found.
    public ExperimentAttemptScope? Scope { get; }

    // The claim of the attempt directory is performed at once, before the data preparation and the training.
    public Q12ApplicationEvidenceAttemptFixture()
    {
        // The root of the working copy is looked for upwards from the build directory: there is no hard-coded path in the check.
        var root = Q12ApplicationDeliveryWiringTests.FindWorkingCopyRoot();

        // Without a found root the observations are not written, but the check does not fail because of this either.
        if (root is null)
            return;

        // The attempt scope claims the write directory at once and closes the attempt on release.
        Scope = new ExperimentAttemptScope(
            root,
            Path.Combine(root, "artifacts", "fbe", "Q12-ADDRESSED-DELIVERY", DeclaredAttempt),
            nameof(Q12ApplicationDeliveryWiringTests) + "-application-wiring");
    }

    // Releasing the scope writes the completion mark of the attempt exactly once.
    public void Dispose() => Scope?.Dispose();
}

// A check of the path "application point -> ordinary output -> confirmation -> chosen recipient" and
// of the consistency of the pair "published memory and active set of lessons".
public sealed class Q12ApplicationDeliveryWiringTests
    : IClassFixture<Q12ApplicationEvidenceAttemptFixture>
{
    // A query that both recipients understand the same way. The same query text in two
    // owners is an ordinary thing, and it cannot be an address.
    private const string Query = "approve report";

    // The domain of both recipients. It is also the profile of the catalog of ranking rules.
    private const string DomainTag = "D08";

    // The role that both recipients occupy on the ordinary output path.
    private const string Role = DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole;

    // The run identity. This check has its own so that its trace does not mix with the neighbouring one.
    private const string RunId = "P111-PRIMARY-01/application-wiring-0001";

    // The flow identity. One for both outputs: this is exactly what used to make the ledger records collide.
    private const string FlowId = "generated-capability-flow-q12-application";

    // The run identity of the case with a restored session. Its own, so that its ledger records do not
    // mix with the records of the neighbouring cases of this same file.
    private const string RestoredRunId = "P111-PRIMARY-01/restored-session-wiring-0001";

    // The work step on which the trainable capability of this case lives. The same as in the product
    // case of restoring a snapshot: it is served by the restored flow of the trained capability.
    private const string RestoredSubPhaseId = "4.1";

    // An ordinary request of the user, by which the orchestrator chooses this work step.
    private const string OrdinaryUserRequest =
        "Implement the backend service and provider connector for the integration layer.";

    // Two different corrected answers for the case of two confirmations in flight.
    private const string FirstCorrectedAnswer = "review then sign";
    private const string SecondCorrectedAnswer = "review then archive";

    // The SECOND lesson of the same first owner: another question and another answer.
    //
    // Why it is needed. The preservation of neighbouring material includes another lesson INSIDE the corpus of the same
    // owner: an unchanged answer of the neighbouring owner does not catch such a loss, because the row
    // is lost inside one corpus. While the owner had exactly one lesson, there was simply nothing to assert
    // the preservation of another lesson with.
    //
    // It costs no additional training: the owner is trained ONCE in any case, simply
    // the set of its lessons now has two rows instead of one.
    private const string SecondLessonPrompt = "Delete the cached translation index for the connector.";
    private const string SecondLessonAnswer = "purge cache";

    // The identities of the two active lessons of the first owner.
    private const string FirstLessonId = "U1-R1";
    private const string SecondLessonId = "U1-R2";

    // The effective settings of the ordinary session's owner. They are deliberately not equal to 64, 3 and 0.70:
    // a harness made only of default values would not show a loss of the settings on retraining.
    private const int OrdinaryOwnerVectorDimensions = 32;
    private const int OrdinaryOwnerK = 1;
    private const double OrdinaryOwnerLessonRequestConfidenceThreshold = 0.42;

    // The input feature of the first owner's lesson that is being REPLACED.
    //
    // Why it is non-empty. The actual input context of a lesson is a live input in use: the
    // nearest-neighbour block puts the features into its own half of the vector and normalises it. While
    // all the lessons of the harness had empty features, there was nothing to assert the preservation of the input
    // on a replacement with: a comparison of empty with empty holds with any behaviour of the writer.
    private const string FirstLessonPredicateId = "APPROVE_REPORT_INPUT";

    // The feedback identity for the negative case with the identity of ANOTHER lesson of the owner.
    //
    // Its own, because the delivery key is composed of the run, the feedback and the owner: a foreign
    // feedback would mix this refusal with other cases of the same run.
    private const string ForeignLessonFeedbackId = "fb-foreign-lesson-id-of-same-owner";

    // The evidence attempt scope, common to both cases of this file.
    private readonly Q12ApplicationEvidenceAttemptFixture _evidence;

    // The class fixture comes here from the test harness and is not created by the case.
    public Q12ApplicationDeliveryWiringTests(Q12ApplicationEvidenceAttemptFixture evidence)
        // The attempt scope is remembered for writing the observations of both cases.
        => _evidence = evidence;

    [Fact]
    public async Task Подтверждение_первой_выдачи_через_точку_приложения_меняет_только_её_владельца()
    {
        // The product unit registry: one and the same for reading the owners and for publishing the versions.
        var registry = new InMemoryLogicalUnitRegistry();

        // The product store of the owner's lessons. This case does not declare a lesson writer.
        var lessonStore = new KnnAddressedCorrectionLessonStore<string>();

        // The questions of the active lessons are canonicalised by THE SAME product canonicalisation with which the
        // ordinary output point queries the unit. Otherwise the lesson is recorded for a text that does not reach
        // the unit, and its identity would look like the identity of "another" lesson on a legitimate
        // correction. What is aligned is the corpus of the owner that is registered in the lesson
        // store: only its rows are replaced by the product writer.
        var firstLessonQuestion = CanonicalQuestionOf(Query);
        var secondLessonQuestion = CanonicalQuestionOf(SecondLessonPrompt);

        // The set of lessons of the first recipient: TWO lessons. To the common query it answers "review", to
        // its second question with its second answer. The second lesson is that very neighbouring material
        // inside ONE corpus whose preservation is checked below.
        var firstLessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new(FirstLessonId, firstLessonQuestion, "review", [FirstLessonPredicateId], [DomainTag], ["evidence:U1-R1"]),
            new(SecondLessonId, secondLessonQuestion, SecondLessonAnswer, [], [DomainTag], ["evidence:U1-R2"])
        };

        // The set of lessons of the second recipient: to the same query it answers "archive".
        //
        // Its question is deliberately left as before: this owner is not registered in the
        // lesson store at all, the product writer neither reads nor replaces its corpus, and
        // there would be nothing to align here.
        var secondLessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new("U2-R1", Query, "archive", [], [DomainTag], ["evidence:U2-R1"])
        };

        // ONLY the first recipient is registered in the lesson store.
        //
        // Why only it. This is the negative case below: a confirmation of the second recipient's
        // output must receive a named refusal of the store and not silently train anyone.
        Assert.True(
            lessonStore.RegisterOwner(
                "U1",
                Role,
                DomainTag,
                firstLessons,
                text => text,
                // This caller trains by the overload without three numbers, so the effective
                // settings are 64, 3 and 0.70. It is the caller that names them, the store does not substitute them itself.
                ContinuationOfDefaultStringOwner()).IsSuccess);

        // Native training of the first recipient. This is the first of the three trainings of this case.
        var firstOwner = KnnLogicalUnit<string, string>.Train("U1", Role, DomainTag, firstLessons, text => text);
        Assert.True(firstOwner.IsSuccess, firstOwner.ErrorMessage);

        // Native training of the second recipient. This is the second of the three trainings of this case.
        var secondOwner = KnnLogicalUnit<string, string>.Train("U2", Role, DomainTag, secondLessons, text => text);
        Assert.True(secondOwner.IsSuccess, secondOwner.ErrorMessage);

        // At first ONLY the first recipient is registered: it is its answer that the user will see in
        // the first output, because the ordinary output path takes the last one registered.
        Assert.True(registry.Register<string, string>(
            "U1", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, firstOwner.Value!).IsSuccess);

        // The folder of durable application marks. This case has its own so as not to disturb the others.
        var journalRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-application-wiring-journal",
            $"application-{Guid.NewGuid():N}");

        // THE APPLICATION POINT. It assembles the owner directory, the writer, the coordinator and the output ledger itself.
        var application = new AnsweredDeliveryCorrectionApplication<string>(registry, lessonStore, journalRoot);

        // The ledger is taken ONCE and further on serves both the output operations and the comparison of objects.
        var ledger = application.Ledger;

        try
        {
            // The flags of the run include the choice of a trained unit: this is the ordinary product path.
            var flags = new LogicalExecutionFlags { UseLearnedUnitWhenAvailable = true };

            // The flow factory receives the ledger FROM the application point and not one created by the check.
            var factory = new GeneratedCapabilityFlowFactory(
                "4",
                "4.1",
                "Backend Services",
                ["software-development"],
                ["IMPLEMENT"],
                DomainTag,
                Query,
                ledger);

            // OUTPUT ONE: the first recipient answers, there are no other registered ones yet.
            //
            // The actual input context of this output is named EXPLICITLY and equals the context that
            // is stored in the lesson being replaced. This is what the contract of the lesson writer requires: the corrected row
            // carries the context of the OUTPUT, and with another stored context of the lesson being replaced the writer
            // gives a named refusal even before the retraining. Without the named key the ordinary flow would have recorded
            // a KNOWN EMPTY input, and a legitimate correction of a non-empty lesson would have run into this
            // refusal. There is no fitting of the expectation here: the comparison of the corrected row's features below
            // stayed the same, the only thing that changes is the input with which the answer was output.
            var firstServed = await ServeOneDelivery(
                factory,
                registry,
                flags,
                knownInputPredicates: [FirstLessonPredicateId]);

            // It was precisely the first recipient that answered: this is visible by the ordinary output metric too.
            Assert.Equal("U1", firstServed.Metrics["retrieval_unit_id"]);
            Assert.Equal("U1", firstServed.Metrics["answered_delivery_owner_id"]);

            // The output point remembered the output through the ledger of the application point.
            Assert.Equal(bool.TrueString, firstServed.Metrics["answered_delivery_recorded"]);

            // The first output must have ITS OWN identity returned to the caller.
            Assert.True(
                firstServed.Metrics.TryGetValue("answered_delivery_id", out var firstDeliveryId),
                "Первая выдача не вернула вызывающей стороне своего опознания, поэтому исправить " +
                "именно эту выдачу нечем.");
            Assert.False(string.IsNullOrWhiteSpace(firstDeliveryId));

            // The second recipient is published by an ordinary registration AFTER the first output, so
            // the ordinary output path will now choose precisely it.
            Assert.True(registry.Register<string, string>(
                "U2", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, secondOwner.Value!).IsSuccess);

            // OUTPUT TWO: the same run, the same flow identity, but the second recipient answers.
            //
            // Both outputs have one and the same question, so their actual input context is also one
            // and the same: the input belongs to the output and not to the recipient that answered it.
            var secondServed = await ServeOneDelivery(
                factory,
                registry,
                flags,
                knownInputPredicates: [FirstLessonPredicateId]);

            // The answer was given by the second recipient.
            Assert.Equal("U2", secondServed.Metrics["retrieval_unit_id"]);
            Assert.Equal("U2", secondServed.Metrics["answered_delivery_owner_id"]);

            // And the second output has its own identity too, different from the first one.
            Assert.True(
                secondServed.Metrics.TryGetValue("answered_delivery_id", out var secondDeliveryId),
                "Вторая выдача не вернула вызывающей стороне своего опознания.");
            Assert.NotEqual(firstDeliveryId, secondDeliveryId);

            // The answers of both recipients BEFORE any confirmation are read by the ordinary registry path.
            var firstBefore = await AnswerOf(registry, "U1", flags);
            var secondBefore = await AnswerOf(registry, "U2", flags);

            // The expectations before the correction, declared in advance.
            Assert.Equal("review", firstBefore);
            Assert.Equal("archive", secondBefore);

            // NEGATIVE CASE ONE: a confirmation with an unknown output identity.
            //
            // There is nowhere to take the addressee of such a confirmation from, so the application point must
            // refuse with a NAMED code and not guess the recipient by the order of registration.
            var unknownDelivery = await application.ConfirmShownAnswerAsync(
                RunId,
                "нет-такой-выдачи",
                "fb-unknown-delivery",
                "U1-R1",
                FirstCorrectedAnswer);
            Assert.False(unknownDelivery.IsSuccess);
            Assert.Equal(
                KnnAnsweredDeliveryLedger<string>.UnknownDeliveryErrorCode,
                unknownDelivery.ErrorCode);

            // After the refusal both answers are still the former ones: not one memory is affected.
            Assert.Equal("review", await AnswerOf(registry, "U1", flags));
            Assert.Equal("archive", await AnswerOf(registry, "U2", flags));

            // NEGATIVE CASE TWO: a confirmation of an owner whose lessons are not registered in
            // the store. There is nothing to train and nothing to publish: the refusal comes from the store.
            var unregisteredOwner = await application.ConfirmShownAnswerAsync(
                RunId,
                secondDeliveryId!,
                "fb-unregistered-owner",
                "U2-R1",
                "archive then notify");
            Assert.False(unregisteredOwner.IsSuccess);
            Assert.Equal(
                KnnAddressedCorrectionLessonStore<string>.UnknownOwnerErrorCode,
                unregisteredOwner.ErrorCode);

            // And after this refusal both answers are the former ones too: there was no training and no publication.
            Assert.Equal("review", await AnswerOf(registry, "U1", flags));
            Assert.Equal("archive", await AnswerOf(registry, "U2", flags));

            // A PRECONDITION BY VALUE for the preservation of the SECOND lesson of the same owner: the live memory
            // answers its own question with its own answer. Without this reading the loss of the
            // second lesson could not be told from its preservation.
            var secondLessonBefore = await AnswerOf(registry, "U1", flags, question: secondLessonQuestion);
            Assert.Equal(SecondLessonAnswer, secondLessonBefore);

            // NEGATIVE CASE THREE: a confirmation of THE SAME first output, but with the identity of
            // ANOTHER lesson of THE SAME owner.
            //
            // What is checked here, in human terms. The identity of the row being corrected is set by the calling
            // side, and a wrong identity points at a lesson that does not belong to this output.
            // Formerly such a lesson was silently thrown out of the corpus, the owner was retrained already without it, and
            // the receipt looked successful. The former control of the neighbouring OWNER does not catch this:
            // a row is lost INSIDE the corpus of one and the same owner.
            // The outcome of this call is checked BELOW, after the assertions by value: an assertion about the
            // contract turns red before an assertion about the value and hides the real breakage. This is the same
            // discipline of order that the neighbouring cases of this file follow.
            var foreignLesson = await application.ConfirmShownAnswerAsync(
                RunId,
                firstDeliveryId!,
                ForeignLessonFeedbackId,
                SecondLessonId,
                FirstCorrectedAnswer);

            // The actual values are read BEFORE any assertions: the row of the active corpus and
            // the answers of the live memory of both owners.
            var preservedLesson = LessonOf(lessonStore, "U1", SecondLessonId);
            var secondLessonAfter = await AnswerOf(registry, "U1", flags, question: secondLessonQuestion);
            var firstLessonAfter = await AnswerOf(registry, "U1", flags);
            var neighbourOwnerAfter = await AnswerOf(registry, "U2", flags);

            // THE MAIN ASSERTION OF PRESERVATION, BY VALUE: the other lesson of the same owner is in place,
            // both as a row of the active corpus with its question and answer, and as the live memory's answer to
            // its own question.
            //
            // Why exactly this proves the absence of a silent deletion. If the row had been
            // thrown out and the owner retrained, then under this identity there would be a lesson with the question of the
            // output and the corrected answer, and the live memory would stop answering the second lesson's own
            // question with its answer. The honest limit is stated directly: what is proven is an
            // OBSERVABLE CONSEQUENCE, while the strict order of calls "refusal before retraining" is not measured
            // here by any instrument.
            Assert.Equal(secondLessonQuestion, preservedLesson.Input);
            Assert.Equal(SecondLessonAnswer, preservedLesson.Output);
            Assert.Equal(SecondLessonAnswer, secondLessonAfter);

            // The lesson being replaced is not touched either: the answer to the common query stayed the former one.
            Assert.Equal("review", firstLessonAfter);

            // And the former control of the neighbouring OWNER stays green next to the new one.
            Assert.Equal("archive", neighbourOwnerAfter);

            // Only AFTER the values is the contract checked: the refusal took place and it is NAMED, that is,
            // the reason is named and not a silent success returned.
            Assert.False(foreignLesson.IsSuccess);
            Assert.Equal(
                RegistryAddressedCorrectionWriter<string>.CorrectedExampleBelongsToAnotherLessonErrorCode,
                foreignLesson.ErrorCode);

            // THE POSITIVE CASE: the FIRST output is confirmed, the one that was before
            // the last. The confirmation goes THROUGH THE APPLICATION POINT and not by a direct call of the linkage.
            var receipt = await application.ConfirmShownAnswerAsync(
                RunId,
                firstDeliveryId!,
                "fb-first-of-two-deliveries",
                "U1-R1",
                FirstCorrectedAnswer);
            Assert.True(receipt.IsSuccess, receipt.ErrorMessage);

            // The receipt names the first recipient and not the last one that answered.
            Assert.Equal("U1", receipt.Value!.UnitId);
            Assert.Equal(DomainTag, receipt.Value.DomainTag);

            // The published version differs from the chosen one: the publication really took place.
            Assert.NotEqual(receipt.Value.SelectedVersion, receipt.Value.PublishedVersion);

            // Now we address BOTH recipients again by the ordinary registry path.
            var firstAfter = await AnswerOf(registry, "U1", flags);
            var secondAfter = await AnswerOf(registry, "U2", flags);

            // The first of three: the lesson is applied PRECISELY to the recipient of the first output.
            Assert.Equal(FirstCorrectedAnswer, firstAfter);
            Assert.NotEqual(firstBefore, firstAfter);

            // The second of three: the recipient of the second output did not change by a single character.
            Assert.Equal("archive", secondAfter);
            Assert.Equal(secondBefore, secondAfter);

            // PRESERVATION ON A LEGITIMATE CORRECTION: exactly one row of the corpus is replaced, while the other
            // lesson of the same owner stays both as a row of the corpus and as an answer of the live memory. Without this
            // assertion a legitimate replacement could carry the neighbouring row away with it and
            // stay unnoticed: the answer to the common query would look right meanwhile.
            var preservedAfterCorrection = LessonOf(lessonStore, "U1", SecondLessonId);
            Assert.Equal(secondLessonQuestion, preservedAfterCorrection.Input);
            Assert.Equal(SecondLessonAnswer, preservedAfterCorrection.Output);
            Assert.Equal(
                SecondLessonAnswer,
                await AnswerOf(registry, "U1", flags, question: secondLessonQuestion));

            // And the replaced row became a corrected one: in the active corpus its answer is that very
            // corrected order of actions that the user confirmed.
            var replacedAfterCorrection = LessonOf(lessonStore, "U1", FirstLessonId);
            Assert.Equal(FirstCorrectedAnswer, replacedAfterCorrection.Output);

            // PRESERVATION OF THE ACTUAL INPUT, BY VALUE: the corrected row carries THE SAME input
            // features that the replaced lesson carried.
            //
            // Why this is mandatory. The corrected row has the same question, so the input features
            // of the same question belong to it too. If the writer sets the context of the corrected row
            // to empty, it silently loses the input of the lesson being replaced: the trained memory begins to answer
            // the same question already without its features, and on the empty data of the harness this would be
            // invisible. So the feature here is deliberately non-empty.
            // The comparison of values stands first: it names both the expected and the received ones. The check of
            // non-emptiness goes next as a protection against self-confirmation: if the features turned out to be
            // empty on both sides, the equality would hold, while the assertion would mean nothing.
            Assert.Equal(new[] { FirstLessonPredicateId }, replacedAfterCorrection.PredicateIds);
            Assert.NotEmpty(replacedAfterCorrection.PredicateIds);

            // The third of three: the ledger property returns ONE AND THE SAME object on a repeated
            // reading.
            //
            // The honest limit of this comparison: by itself it compares the property with itself and
            // proves only the stability of the property, that is, that it reads a field and does not assemble a new
            // ledger on each reading. The functional proof that the ledger is the only one
            // is the second corruption trial: when the property gave out a second instance, the confirmation
            // did not find the output record and refused with the code "the output is not remembered".
            Assert.Same(ledger, application.Ledger);

            // The observations are saved by the product evidence sink into the common attempt.
            WriteObservedApplicationWiring(
                firstDeliveryId!,
                secondDeliveryId!,
                unknownDelivery.ErrorCode,
                unregisteredOwner.ErrorCode,
                firstBefore,
                firstAfter,
                secondBefore,
                secondAfter,
                receipt.Value.UnitId,
                receipt.Value.SelectedVersion,
                receipt.Value.PublishedVersion,
                ReferenceEquals(ledger, application.Ledger));
        }
        finally
        {
            // The folder of marks of this case is cleaned up after itself.
            if (Directory.Exists(journalRoot))
                Directory.Delete(journalRoot, recursive: true);
        }
    }

    // THE DISCRIMINATING CASE: two confirmations of one owner in flight.
    //
    // What is checked here, in human terms. Two corrections of one owner are trained but not yet
    // published. Each publication must fix as active exactly the set of lessons on
    // which ITS OWN candidate was trained. If the pending set lay under the identity of the owner, the second
    // training would overwrite the set of the first one: the first publication would register a memory trained
    // on the FIRST set but would fix the SECOND one as active, and the published memory would silently diverge from the
    // active set of lessons, while the lessons of the refused correction would go on living.
    //
    // Why the product writer is created directly here. What is checked is its OWN design of the
    // pending sets, while the application point does not expose such an entry: it has one confirmation
    // operation, which trains and publishes in one call. This is a product type and not an
    // own implementation of the training boundary inside the check.
    [Fact]
    public async Task Две_публикации_одного_владельца_закрепляют_каждая_свой_обученный_набор()
    {
        // The product unit registry: the owner is read from it and its versions are published into it.
        var registry = new InMemoryLogicalUnitRegistry();

        // The product store of the owner's lessons.
        var lessonStore = new KnnAddressedCorrectionLessonStore<string>();

        // The owner's set of lessons before the correction: one lesson, the answer "review".
        var lessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new("U1-R1", Query, "review", [], [DomainTag], ["evidence:U1-R1"])
        };

        // The owner and its active set of lessons are registered in the store.
        Assert.True(
            lessonStore.RegisterOwner(
                "U1",
                Role,
                DomainTag,
                lessons,
                text => text,
                // The preparation below omits three numbers. The caller names the resulting 64, 3 and 0.70.
                ContinuationOfDefaultStringOwner()).IsSuccess);

        // Native preparatory training: the only preparatory training of this case.
        var trained = KnnLogicalUnit<string, string>.Train("U1", Role, DomainTag, lessons, text => text);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The original version of the owner is published by an ordinary registration.
        var registered = registry.Register<string, string>(
            "U1", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, trained.Value!);
        Assert.True(registered.IsSuccess, registered.ErrorMessage);

        // The product lesson writer: native training through the store plus regular publication.
        var writer = new RegistryAddressedCorrectionWriter<string>(registry, lessonStore);

        // The owner's identity is assembled from its description in the registry.
        var owner = new AddressedCorrectionOwnerIdentity(
            DomainTag,
            DomainTag,
            "U1",
            Role,
            "1.0.0",
            registered.Value!.RegistrationOrder,
            "state-identity-for-two-candidates");

        // The material of the completed output is assembled by the product record: the question and the former answer.
        var material = new AddressedCorrectionAnsweredMaterial<string>(
            "delivery-two-candidates",
            Query,
            "review",
            "показанный пользователю текст первой выдачи",
            // This scenario is still about two candidates. The context of the output here is explicitly empty,
            // as in the registered lesson, and this is not an unknown context.
            []);

        // TRAINING OF THE FIRST candidate: the corrected answer "review then sign".
        var first = writer.TrainCorrectedOwner(
            trained.Value!, owner, material, "U1-R1", FirstCorrectedAnswer, CancellationToken.None);
        Assert.True(first.IsSuccess, first.ErrorMessage);

        // TRAINING OF THE SECOND candidate: the corrected answer "review then archive".
        var second = writer.TrainCorrectedOwner(
            trained.Value!, owner, material, "U1-R1", SecondCorrectedAnswer, CancellationToken.None);
        Assert.True(second.IsSuccess, second.ErrorMessage);

        // Two trainings gave TWO DIFFERENT candidate objects: it is they that serve as the keys of the sets.
        Assert.NotSame(first.Value, second.Value);

        // The flags of the run for an ordinary reading of the owner's answer.
        var flags = new LogicalExecutionFlags { UseLearnedUnitWhenAvailable = true };

        // PUBLICATION OF THE FIRST candidate.
        var publishedFirst = writer.PublishCorrectedOwner(first.Value!, CancellationToken.None);
        Assert.True(publishedFirst.IsSuccess, publishedFirst.ErrorMessage);

        // It is precisely this owner that is published.
        Assert.Equal("U1", publishedFirst.Value!.UnitId);

        // The active set of lessons corresponds to the FIRST corrected answer.
        var lessonAnswerAfterFirst = SingleLessonAnswerOf(lessonStore, "U1");
        Assert.Equal(FirstCorrectedAnswer, lessonAnswerAfterFirst);

        // And the owner's actual answer, read by the ordinary registry path, is the first one too.
        var unitAnswerAfterFirst = await AnswerOf(registry, "U1", flags);
        Assert.Equal(FirstCorrectedAnswer, unitAnswerAfterFirst);

        // PUBLICATION OF THE SECOND candidate.
        var publishedSecond = writer.PublishCorrectedOwner(second.Value!, CancellationToken.None);
        Assert.True(publishedSecond.IsSuccess, publishedSecond.ErrorMessage);

        // The same owner is published.
        Assert.Equal("U1", publishedSecond.Value!.UnitId);

        // Now the active set of lessons corresponds to the SECOND corrected answer.
        var lessonAnswerAfterSecond = SingleLessonAnswerOf(lessonStore, "U1");
        Assert.Equal(SecondCorrectedAnswer, lessonAnswerAfterSecond);

        // And the owner's actual answer is the second one too: the pair "memory and set of lessons" is consistent.
        var unitAnswerAfterSecond = await AnswerOf(registry, "U1", flags);
        Assert.Equal(SecondCorrectedAnswer, unitAnswerAfterSecond);

        // The observations are saved by the product evidence sink into the same attempt.
        WriteObservedTwoCandidates(
            lessonAnswerAfterFirst,
            unitAnswerAfterFirst,
            lessonAnswerAfterSecond,
            unitAnswerAfterSecond,
            publishedFirst.Value.Version,
            publishedSecond.Value.Version,
            !ReferenceEquals(first.Value, second.Value));
    }

    // THE GOOD EXAMPLE OF THE CARD: everything is taken from an ORDINARY teaching session.
    //
    // What is checked here, in human terms. An ordinary teaching session is opened by the training variant
    // of the session assembly. The check assembles NEITHER the output ledger nor the confirmation point by hand: it
    // takes them from the session. The user receives an answer twice by the live flow of the trained capability,
    // then belatedly confirms the FIRST answer. The lesson must reach exactly the owner of the first output,
    // and the neighbour must stay with its own former answer.
    //
    // Why the active sets of lessons are registered by the caller. In the product NOBODY yet performs the registration of an owner
    // in the lesson store: the session assembly creates the store empty and restores
    // neither the corpus nor the effective settings. So this harness names them, before the
    // two preparatory trainings, and this is said directly. A green run with a corpus that the harness
    // itself put in does not prove that each product host restores the corpus. If the
    // caller had not passed the state, the retraining would have to give a named refusal and not substitute
    // 64, 3 and 0.70.
    //
    // The honest limit of this check, stated directly. It proves that the training variant of the session
    // assembly gives out EXACTLY ONE confirmation point and that its single ledger brings the lesson from the
    // completed output to the chosen owner. It does NOT prove that the same ledger object
    // was received by both product recipients inside the session assembly, the restoration of registries and
    // the capability trainer: the output here goes through a factory assembled by the check on the session's
    // ledger, and not through a restored snapshot and not through a flow registered by the trainer.
    // This limit stays open and requires a case of its own.
    [Fact]
    public async Task Обычный_сеанс_отдаёт_одну_точку_подтверждения_и_её_журнал_доводит_урок_до_первой_выдачи()
    {
        // The checkpoint root of this case. Its own, so as not to disturb other runs.
        var checkpointRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-session-application-wiring",
            $"session-{Guid.NewGuid():N}");

        // The path of the saved state inside the same root. There is no file yet: the session opens with
        // empty registries, and this is the legitimate former case of an ordinary load.
        var snapshotPath = Path.Combine(checkpointRoot, "bundle-registry-snapshot.json");

        // The root is created in advance: the durable output marks live in its permanent subfolder.
        Directory.CreateDirectory(checkpointRoot);

        try
        {
            // AN ORDINARY TEACHING SESSION: the training variant of opening, not the "read-only" variant.
            var session = TeachingSessionBuilder.Open(
                new Q12NullSessionStorage(),
                "bundle-q12-application-wiring",
                checkpointRoot,
                snapshotPath);
            Assert.True(session.IsSuccess, session.ErrorMessage);

            // The confirmation point is taken FROM THE SESSION. The training variant must give it out: without it
            // there would be nothing to confirm a shown answer with on the live path.
            var application = session.Value!.ShownAnswerConfirmation;
            Assert.NotNull(application);

            // The output ledger and the lesson store are taken from THE SAME application point of the session.
            var ledger = application!.Ledger;
            var lessonStore = application.LessonStore;

            // The unit registry is the session's one too: the owners live in it and their versions go into it.
            var registry = session.Value.Units;

            // The question of the second lesson of the same owner. It is already in this harness: there is no new corpus.
            var secondLessonQuestion = CanonicalQuestionOf(SecondLessonPrompt);

            // An explicit ownership policy for a string answer. The "custom" kind in the manifest is distinguishable from
            // the immutable answer policy that the overload without a policy would choose itself.
            var answerSnapshot = KnnAnswerSnapshot.FromCopy<string>(answer => answer);

            // The set of lessons of the first owner: TWO lessons. To the common query it answers "review",
            // to its second question with its second answer. The second lesson is part of the same preparatory
            // training and costs no separate training.
            //
            // The question of the lesson is canonicalised by THE SAME product canonicalisation with which the ordinary output point
            // queries the unit: a lesson recorded for the raw input would not be found on an ordinary request,
            // and its identity would look like the identity of another lesson.
            var firstLessons = new List<LogicalKnnTrainingExample<string, string>>
            {
                new(FirstLessonId, CanonicalQuestionOf(Query), "review", [], [DomainTag], ["evidence:U1-R1"]),
                new(SecondLessonId, secondLessonQuestion, SecondLessonAnswer, [], [DomainTag], ["evidence:U1-R2"])
            };

            // The set of lessons of the second owner: to the same query it answers "archive".
            var secondLessons = new List<LogicalKnnTrainingExample<string, string>>
            {
                new("U2-R1", Query, "archive", [], [DomainTag], ["evidence:U2-R1"])
            };

            // The continuation state is named by THIS harness: the family of the nearest-neighbour block,
            // three effective settings that are not the defaults, and the same answer policy as in the training below.
            // The session assembly does not restore this state.
            var firstContinuation = new KnnOwnerContinuation<string>(
                KnnAddressedCorrectionLessonStore<string>.KnnOwnerFamily,
                OrdinaryOwnerVectorDimensions,
                OrdinaryOwnerK,
                OrdinaryOwnerLessonRequestConfidenceThreshold,
                answerSnapshot);

            // The active set and the state of the first owner are registered in the SESSION's store
            // before the two preparatory trainings. The product does not yet do this step, so the caller
            // does it, and this is not passed off as a restoration by each product host.
            Assert.True(
                lessonStore.RegisterOwner(
                    "U1",
                    Role,
                    DomainTag,
                    firstLessons,
                    text => text,
                    firstContinuation).IsSuccess);

            // Native training of the first owner: the first of the two preparatory trainings of this case.
            // The same width, number of neighbours, threshold and policy that are already named in the store.
            var firstOwner = KnnLogicalUnit<string, string>.Train(
                "U1",
                Role,
                DomainTag,
                firstLessons,
                text => text,
                answerSnapshot,
                OrdinaryOwnerVectorDimensions,
                OrdinaryOwnerK,
                OrdinaryOwnerLessonRequestConfidenceThreshold);
            Assert.True(firstOwner.IsSuccess, firstOwner.ErrorMessage);

            // The preparation really moved away from 64, 3 and 0.70. Otherwise the observation below would distinguish nothing.
            Assert.Equal(OrdinaryOwnerVectorDimensions, firstOwner.Value!.Manifest.VectorDimensions);
            Assert.Equal(OrdinaryOwnerK, firstOwner.Value.Manifest.K);
            Assert.Equal(
                OrdinaryOwnerLessonRequestConfidenceThreshold,
                firstOwner.Value.Manifest.LessonRequestConfidenceThreshold);
            Assert.Contains(
                "knn-answer-snapshot:custom",
                firstOwner.Value.Manifest.IngredientIds);

            // Native training of the second owner: the second preparatory training of this case.
            // The neighbour is not continued. The third training is the continuation of the first owner inside
            // the confirmation; there is no separate Train call for it in this method.
            var secondOwner = KnnLogicalUnit<string, string>.Train("U2", Role, DomainTag, secondLessons, text => text);
            Assert.True(secondOwner.IsSuccess, secondOwner.ErrorMessage);

            // First ONLY the first owner is published: it is its answer that the user will see first.
            Assert.True(registry.Register<string, string>(
                "U1", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, firstOwner.Value!).IsSuccess);

            // The flags of the run include the choice of a trained unit: this is the ordinary product path.
            var flags = new LogicalExecutionFlags { UseLearnedUnitWhenAvailable = true };

            // The flow factory receives the SESSION's ledger. The check creates not a single ledger of its own.
            var factory = new GeneratedCapabilityFlowFactory(
                "4",
                "4.1",
                "Backend Services",
                ["software-development"],
                ["IMPLEMENT"],
                DomainTag,
                Query,
                ledger);

            // OUTPUT ONE by the live flow: the first owner answers, there are no others yet.
            // The input of this output is explicitly empty: the product stores an absent key as an unknown
            // context, and it does not reach the training. An empty array is the known empty input of the lesson.
            var firstServed = await ServeOneDelivery(factory, registry, flags, knownInputPredicates: []);
            Assert.True(
                firstServed.Metrics.TryGetValue("answered_delivery_id", out var firstDeliveryId),
                "Первая выдача не вернула своего опознания, поэтому исправлять именно её нечем.");

            // The second owner is published by an ordinary registration AFTER the first output.
            Assert.True(registry.Register<string, string>(
                "U2", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, secondOwner.Value!).IsSuccess);

            // OUTPUT TWO by the live flow: now it is the second owner that answers.
            // The same known empty input as in the neighbour's lesson. This is not an unknown context.
            var secondServed = await ServeOneDelivery(factory, registry, flags, knownInputPredicates: []);
            Assert.True(
                secondServed.Metrics.TryGetValue("answered_delivery_id", out var secondDeliveryId),
                "Вторая выдача не вернула своего опознания.");

            // A PRECONDITION BY VALUE, read BEFORE the confirmation: each owner has its own
            // former answer. Without this reading there would be nothing to tell the change of the answer below by.
            var firstBefore = await AnswerOf(registry, "U1", flags);
            var secondBefore = await AnswerOf(registry, "U2", flags);
            Assert.Equal("review", firstBefore);
            Assert.Equal("archive", secondBefore);

            // A LATE CONFIRMATION OF THE FIRST output through the SESSION's application point. The outcome of this
            // call is checked BELOW, after the assertions by value: an assertion about the contract
            // turns red before an assertion about the value and hides the real breakage.
            var receipt = await application.ConfirmShownAnswerAsync(
                RunId,
                firstDeliveryId!,
                "fb-session-first-of-two-deliveries",
                "U1-R1",
                FirstCorrectedAnswer);

            // The actual answers of both owners are read by the regular path of reading an answer.
            var firstAfter = await AnswerOf(registry, "U1", flags);
            var secondAfter = await AnswerOf(registry, "U2", flags);

            // THE CENTRAL ASSERTION BY VALUE: the answer of the owner of the first output became
            // the corrected order of actions.
            Assert.Equal(FirstCorrectedAnswer, firstAfter);

            // The second assertion by value: the neighbour stayed with its own former answer.
            Assert.Equal("archive", secondAfter);
            Assert.Equal(secondBefore, secondAfter);

            // Only AFTER the values is the contract checked: the confirmation succeeded, and the receipt
            // names the same owner and not the last one that answered.
            Assert.True(receipt.IsSuccess, receipt.ErrorMessage);
            Assert.Equal("U1", receipt.Value!.UnitId);
            Assert.Equal(DomainTag, receipt.Value.DomainTag);

            // The identities of the two outputs differ: otherwise the wrong output would be corrected.
            Assert.NotEqual(firstDeliveryId, secondDeliveryId);

            // The continued owner is read from the session's registry after the single correction.
            var continuedEntry = registry.ResolveLatestById<string, string>("U1");
            Assert.True(continuedEntry.IsSuccess, continuedEntry.ErrorMessage);

            // The family stayed the nearest-neighbour block: this is the same kind as in the original owner.
            var continuedOwner = Assert.IsType<KnnLogicalUnit<string, string>>(continuedEntry.Value!.Unit);

            // The identity and the three effective settings matched the original owner.
            Assert.Equal(firstOwner.Value.Manifest.UnitId, continuedOwner.Manifest.UnitId);
            Assert.Equal("U1", continuedOwner.Manifest.UnitId);
            Assert.Equal(firstOwner.Value.Manifest.VectorDimensions, continuedOwner.Manifest.VectorDimensions);
            Assert.Equal(firstOwner.Value.Manifest.K, continuedOwner.Manifest.K);
            Assert.Equal(
                firstOwner.Value.Manifest.LessonRequestConfidenceThreshold,
                continuedOwner.Manifest.LessonRequestConfidenceThreshold);
            Assert.Equal(OrdinaryOwnerVectorDimensions, continuedOwner.Manifest.VectorDimensions);
            Assert.Equal(OrdinaryOwnerK, continuedOwner.Manifest.K);
            Assert.Equal(
                OrdinaryOwnerLessonRequestConfidenceThreshold,
                continuedOwner.Manifest.LessonRequestConfidenceThreshold);

            // The family flag of the nearest-neighbour block is in place both in the original and in the continued one.
            Assert.Contains("knn-nearest-neighbour-selection", firstOwner.Value.Manifest.IngredientIds);
            Assert.Contains("knn-nearest-neighbour-selection", continuedOwner.Manifest.IngredientIds);

            // The ownership policy stayed the explicit policy of the harness and not the immutable answer policy.
            Assert.Contains("knn-answer-snapshot:custom", continuedOwner.Manifest.IngredientIds);
            Assert.Equal(
                SnapshotKindOf(firstOwner.Value.Manifest),
                SnapshotKindOf(continuedOwner.Manifest));

            // The other lesson of the same owner is read by the ordinary path and keeps its own answer.
            Assert.Equal(
                SecondLessonAnswer,
                await AnswerOf(registry, "U1", flags, question: secondLessonQuestion));
        }
        finally
        {
            // The checkpoint root of this case is cleaned up after itself together with the output marks.
            if (Directory.Exists(checkpointRoot))
                Directory.Delete(checkpointRoot, recursive: true);
        }
    }

    // CLOSING THE OPEN LIMIT NAMED ABOVE: the output is made by the session's RESTORED flow.
    //
    // What is checked here, in human terms. The first ordinary teaching session trains a capability
    // with the regular capability trainer and saves a snapshot. The second ordinary session is opened on the same
    // snapshot path and RESTORES the flow of the trained capability; it is into this restoration
    // call that the session assembly passes the output ledger of its single confirmation point.
    // Then the user receives an answer twice by this restored flow and belatedly confirms
    // the FIRST answer. The lesson must reach exactly the owner of the first output, and the neighbour must stay with
    // its own former answer.
    //
    // How this case differs from the neighbouring case of the same file. There the flow factory was assembled by the
    // check itself on the session's ledger, so a divergence of the ledgers in the PRODUCT recipients was not
    // covered by that check: the corruption "its own application point for the restoration branch" turned
    // nothing red. Here the check does not assemble a flow factory AT ALL: it was created by the restoration of the snapshot,
    // and the flow is taken by the product resolution by work step from the session's flow registry.
    //
    // Why the active sets of lessons are registered by the caller. In the product NOBODY yet does the registration of an owner in
    // the lesson store: the session assembly creates the store empty. So here the
    // caller does it, and this is said directly and not passed off as a product step.
    //
    // The honest limit of this case, stated directly. It does NOT prove that the ordinary path of the orchestrator's
    // assistant gives the caller the ability to confirm an output: the assistant creates the run identity
    // itself and does not return it to the outside, while the output record lies in the ledger under the composite address
    // "run and output". So there is nothing to confirm the assistant's output with from outside, and this is an open gap
    // of the product and not a property of this check. The observation of this gap is taken below by a separate
    // step and recorded in the evidence, but it is NOT fixed here by an assertion.
    [Fact]
    public async Task Восстановленный_поток_сеанса_доводит_урок_до_владельца_первой_выдачи()
    {
        // The checkpoint root of this case. Its own, so as not to disturb other runs.
        var checkpointRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-restored-session-wiring",
            $"session-{Guid.NewGuid():N}");

        // The path of the saved state inside the same root: the first session will create it, the second will read it.
        var snapshotPath = Path.Combine(checkpointRoot, "bundle-registry-snapshot.json");

        // The root is created in advance: the durable output marks live in its permanent subfolder.
        Directory.CreateDirectory(checkpointRoot);

        // The right of admission to capability training: without it the regular trainer refuses by design.
        var admissionAuthority = new RecordingLogicalCapabilityTrainingAdmissionAuthority();

        // The right of replay verification is issued by the same authority: the restoration of a sealed
        // capability requires it as a separate input.
        var replayVerification =
            LogicalCapabilityReplayVerificationCapability.Issue(admissionAuthority);
        Assert.True(replayVerification.IsSuccess, replayVerification.ErrorMessage);

        try
        {
            // SESSION ONE: an ordinary opening of the training variant with both rights.
            var firstSession = TeachingSessionBuilder.Open(
                new Q12NullSessionStorage(),
                "bundle-q12-restored-wiring",
                checkpointRoot,
                snapshotPath,
                admissionAuthority,
                replayVerification.Value!);
            Assert.True(firstSession.IsSuccess, firstSession.ErrorMessage);

            // The work step is resolved by the live topology of this session.
            var subPhase = firstSession.Value!.Topology.ResolveSubPhase(RestoredSubPhaseId);
            Assert.True(subPhase.IsSuccess, subPhase.ErrorMessage);

            // TRAINING AND REGISTRATION of the capability by the regular trainer on the registries of THIS session.
            var trainedCapability = await new DefaultLogicalCapabilityTrainer(
                checkpointRoot,
                admissionAuthority: admissionAuthority).TrainAndRegisterAsync(
                new LogicalCapabilityTrainingRequest(
                    "q12-restored-wiring-training",
                    BuildOrdinaryOrchestratorRequest("q12-restored-wiring-training"),
                    [BuildKnowledgeEdgeBranchForSubPhase(
                        RestoredSubPhaseId,
                        subPhase.Value!.SubPhase)],
                    firstSession.Value.Topology,
                    firstSession.Value.Flows,
                    firstSession.Value.Units)
                {
                    Domain = Domain.PLAN
                });
            Assert.True(trainedCapability.IsSuccess, trainedCapability.ErrorMessage);
            Assert.True(trainedCapability.Value!.CapabilityRegistered);

            // The state is saved by the ordinary saving of the session's snapshot.
            var saved = firstSession.Value.SaveSnapshot(1);
            Assert.True(saved.IsSuccess, saved.ErrorMessage);
            Assert.True(File.Exists(snapshotPath));

            // SESSION TWO on the same snapshot path: it restores the flow of the trained capability, and
            // the session assembly passes into this branch the output ledger of its confirmation point.
            var secondSession = TeachingSessionBuilder.Open(
                new Q12NullSessionStorage(),
                "bundle-q12-restored-wiring",
                checkpointRoot,
                snapshotPath,
                admissionAuthority,
                replayVerification.Value!);
            Assert.True(secondSession.IsSuccess, secondSession.ErrorMessage);

            // The confirmation point is taken FROM THIS session: it is its ledger that the restoration received.
            var application = secondSession.Value!.ShownAnswerConfirmation;
            Assert.NotNull(application);

            // The lesson store is the session's one too, from the same application point.
            var lessonStore = application!.LessonStore;

            // The session's unit registry: the restored capability lives in it, and the versions of the owners
            // are published into it.
            var registry = secondSession.Value.Units;

            // The role and the domain are taken from the RESTORED capability and not assigned by the check:
            // the flow is the product, the owners are the data of the case, and it is the data that must be fitted.
            var restoredDescriptors = registry.ListDescriptors()
                .Where(descriptor => string.Equals(descriptor.UnitRole, Role, StringComparison.Ordinal))
                .ToList();
            var restoredDescriptor = Assert.Single(restoredDescriptors);

            // The subject topic of the restored capability is also the topic of both owners below.
            var restoredDomain = restoredDescriptor.DomainTag;

            // The set of lessons of the first owner: to the common query it answers "review".
            //
            // The question of the lesson is canonicalised by the same product canonicalisation with which the restored flow
            // queries the unit: otherwise the lesson is recorded for a text that does not reach the unit.
            var firstLessons = new List<LogicalKnnTrainingExample<string, string>>
            {
                new("U1-R1", CanonicalQuestionOf(Query), "review", [], [restoredDomain], ["evidence:U1-R1"])
            };

            // The set of lessons of the second owner: to the same query it answers "archive".
            var secondLessons = new List<LogicalKnnTrainingExample<string, string>>
            {
                new("U2-R1", Query, "archive", [], [restoredDomain], ["evidence:U2-R1"])
            };

            // The active set of lessons of the first owner is registered in the SESSION's store.
            Assert.True(
                lessonStore.RegisterOwner(
                    "U1",
                    Role,
                    restoredDomain,
                    firstLessons,
                    text => text,
                    // The preparation below omits three numbers. The caller names the resulting 64, 3 and 0.70.
                    ContinuationOfDefaultStringOwner()).IsSuccess);

            // Native training of the first owner: the first of the three trainings of this case.
            var firstOwner = KnnLogicalUnit<string, string>.Train(
                "U1", Role, restoredDomain, firstLessons, text => text);
            Assert.True(firstOwner.IsSuccess, firstOwner.ErrorMessage);

            // Native training of the second owner: the second of the three trainings of this case.
            var secondOwner = KnnLogicalUnit<string, string>.Train(
                "U2", Role, restoredDomain, secondLessons, text => text);
            Assert.True(secondOwner.IsSuccess, secondOwner.ErrorMessage);

            // First ONLY the first owner is published: the restored flow takes the last one
            // registered, so the first output will come precisely from it.
            Assert.True(registry.Register<string, string>(
                "U1", Role, restoredDomain, "1.0.0", LogicalUnitTrustState.Trusted, true, firstOwner.Value!).IsSuccess);

            // The flags of the run include the choice of a trained unit: this is the ordinary product path.
            var flags = new LogicalExecutionFlags { UseLearnedUnitWhenAvailable = true };

            // OUTPUT ONE by the restored flow: the first owner answers.
            var firstServed = await ServeOneRestoredDelivery(
                secondSession.Value.Flows, registry, flags);

            // The metrics of the first output are ONLY read, without assertions: any assertion about
            // the metrics is an assertion about the contract, and put here it would turn red
            // before the assertion about the value and would hide the real breakage. The absence of a metric
            // does not bring the case down: instead of the output identity a knowingly non-existent address will go further,
            // the confirmation will honestly refuse, and it is the assertion about the value that will turn red.
            var firstDeliveryId = ReadDeliveryIdOrAbsent(firstServed);
            var firstDeliveryOwnerId = ReadMetricOrAbsent(firstServed, "answered_delivery_owner_id");
            var firstDeliveryRecorded = ReadMetricOrAbsent(firstServed, "answered_delivery_recorded");

            // The second owner is published by an ordinary registration AFTER the first output.
            Assert.True(registry.Register<string, string>(
                "U2", Role, restoredDomain, "1.0.0", LogicalUnitTrustState.Trusted, true, secondOwner.Value!).IsSuccess);

            // OUTPUT TWO by the same restored flow: now it is the second owner that answers.
            var secondServed = await ServeOneRestoredDelivery(
                secondSession.Value.Flows, registry, flags);

            // The metrics of the second output are only read too, for the same reason of order.
            var secondDeliveryId = ReadDeliveryIdOrAbsent(secondServed);
            var secondDeliveryOwnerId = ReadMetricOrAbsent(secondServed, "answered_delivery_owner_id");

            // A PRECONDITION BY VALUE, read BEFORE the confirmation: each owner has its own
            // former answer. Without this reading there would be nothing to tell the change of the answer below by.
            var firstBefore = await AnswerOf(registry, "U1", flags, restoredDomain);
            var secondBefore = await AnswerOf(registry, "U2", flags, restoredDomain);
            Assert.Equal("review", firstBefore);
            Assert.Equal("archive", secondBefore);

            // A LATE CONFIRMATION OF THE FIRST output through the SESSION's application point. The outcome of this
            // call is checked BELOW, after the assertions by value: an assertion about the contract
            // turns red before an assertion about the value and hides the real breakage.
            var receipt = await application.ConfirmShownAnswerAsync(
                RestoredRunId,
                firstDeliveryId,
                "fb-restored-first-of-two-deliveries",
                "U1-R1",
                FirstCorrectedAnswer);

            // The actual answers of both owners are read by the regular path of reading an answer.
            var firstAfter = await AnswerOf(registry, "U1", flags, restoredDomain);
            var secondAfter = await AnswerOf(registry, "U2", flags, restoredDomain);

            // THE CENTRAL ASSERTION BY VALUE: the answer of the owner of the first output became
            // the corrected order of actions. It is this one that must turn red if the ledger
            // of the restored flow turns out not to be the ledger through which the confirmation goes.
            Assert.Equal(FirstCorrectedAnswer, firstAfter);

            // The second assertion by value: the neighbour stayed with its own former answer.
            Assert.Equal("archive", secondAfter);
            Assert.Equal(secondBefore, secondAfter);

            // Only AFTER the values is the contract checked: the confirmation succeeded, and the receipt
            // names the same owner and not the last one that answered.
            Assert.True(receipt.IsSuccess, receipt.ErrorMessage);
            Assert.Equal("U1", receipt.Value!.UnitId);
            Assert.Equal(restoredDomain, receipt.Value.DomainTag);

            // And only now comes the contract of the output metrics: each output named its own owner,
            // the first output was remembered, and the identities of the two outputs differ.
            Assert.Equal("U1", firstDeliveryOwnerId);
            Assert.Equal("U2", secondDeliveryOwnerId);
            Assert.Equal(bool.TrueString, firstDeliveryRecorded);
            Assert.NotEqual(firstDeliveryId, secondDeliveryId);

            // AN OBSERVATION of the ordinary path of the orchestrator's assistant. There are deliberately no assertions here:
            // the assistant does not return the run identity, so there is nothing to confirm its output with from
            // outside, and fixing this gap by an expectation would be fitting to the defect.
            var assistantRun = await secondSession.Value.Assistant.RunAsync(OrdinaryUserRequest);

            // The flag that the assistant remembered the output is read as an observation, if it exists at all.
            var assistantRecorded = assistantRun.IsSuccess &&
                assistantRun.Value!.Metrics.TryGetValue("answered_delivery_recorded", out var recordedFlag)
                    ? recordedFlag
                    : "нет признака";

            // The identity of the assistant's output is also only observed.
            var assistantDeliveryId = assistantRun.IsSuccess &&
                assistantRun.Value!.Metrics.TryGetValue("answered_delivery_id", out var assistantDelivery)
                    ? assistantDelivery
                    : "нет опознания";

            // The observations are saved by the product evidence sink into the common attempt.
            WriteObservedRestoredSessionWiring(
                restoredDescriptor.UnitId,
                restoredDomain,
                firstDeliveryId,
                secondDeliveryId,
                firstBefore,
                firstAfter,
                secondBefore,
                secondAfter,
                receipt.IsSuccess,
                receipt.Value!.UnitId,
                receipt.Value.SelectedVersion,
                receipt.Value.PublishedVersion,
                assistantRun.IsSuccess,
                assistantRecorded,
                assistantDeliveryId);
        }
        finally
        {
            // The checkpoint root of this case is cleaned up after itself together with the output marks.
            if (Directory.Exists(checkpointRoot))
                Directory.Delete(checkpointRoot, recursive: true);
        }
    }

    // THE SERVING BOUNDARY: the read-only path does not receive a confirmation point.
    //
    // What is checked here, in human terms. The previous change declared in words that on the read-only
    // serving paths the product receives not a single new object. This case
    // locks that declaration with a value: a session opened by the "read-only" variant has an empty
    // confirmation point, while the training variant has one.
    [Fact]
    public void Сеанс_только_для_чтения_не_получает_точки_подтверждения()
    {
        // Its own checkpoint root and state path: again there is no state file.
        var checkpointRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-session-readonly-boundary",
            $"session-{Guid.NewGuid():N}");
        var snapshotPath = Path.Combine(checkpointRoot, "bundle-registry-snapshot.json");
        Directory.CreateDirectory(checkpointRoot);

        try
        {
            // THE "READ-ONLY" VARIANT: capability training is not switched on here.
            var serving = TeachingSessionBuilder.OpenReadOnlyServing(
                new Q12NullSessionStorage(),
                "bundle-q12-readonly-boundary",
                checkpointRoot,
                snapshotPath);
            Assert.True(serving.IsSuccess, serving.ErrorMessage);

            // There is no confirmation point on this path at all: the product receives not a single new object
            // here, and the serving behaviour stays the former one.
            Assert.Null(serving.Value!.ShownAnswerConfirmation);

            // The training variant of the same session, on the contrary, gives out a confirmation point. Without this
            // half the comparison would prove only that the property can be empty.
            var teaching = TeachingSessionBuilder.Open(
                new Q12NullSessionStorage(),
                "bundle-q12-readonly-boundary",
                checkpointRoot,
                snapshotPath);
            Assert.True(teaching.IsSuccess, teaching.ErrorMessage);
            Assert.NotNull(teaching.Value!.ShownAnswerConfirmation);
        }
        finally
        {
            // The root of this case is cleaned up after itself.
            if (Directory.Exists(checkpointRoot))
                Directory.Delete(checkpointRoot, recursive: true);
        }
    }

    // THE OWNERSHIP BOUNDARY OF THE LESSON'S ARRAYS: the store does not share the feature arrays with the caller.
    //
    // What is checked here, in human terms. One owner receives two lessons with non-empty
    // features, domain labels and evidence. After the registration a corruption of the caller's arrays
    // does not change the corpus. After a reading a corruption of the returned arrays does not change the corpus. After
    // the fixing a corruption of the passed arrays does not change the corpus. The second lesson of the same owner
    // keeps its identities. Native training is not called here even once.
    [Fact]
    public void Хранилище_уроков_не_делит_массивы_признаков_с_вызывающей_стороной()
    {
        // The product lesson store. The writer and native training are not part of this case.
        var lessonStore = new KnnAddressedCorrectionLessonStore<string>();

        // The identities and the texts of the two lessons. They stay the same after each corruption of the arrays.
        const string OwnerId = "U-owned-arrays";
        const string FirstLessonIdLocal = "owned-1";
        const string SecondLessonIdLocal = "owned-2";
        const string FirstQuestion = "question-one";
        const string SecondQuestion = "question-two";
        const string FirstAnswer = "answer-one";
        const string SecondAnswer = "answer-two";
        const string CorrectedFirstAnswer = "answer-one-corrected";

        // The non-empty arrays of the first lesson. Their content is substituted below on the caller's side.
        var firstPredicate = "approve-input";
        var firstDomain = "domain-one";
        var firstEvidence = "evidence:owned-1";
        var firstPredicates = new[] { firstPredicate };
        var firstDomains = new[] { firstDomain };
        var firstEvidenceIds = new[] { firstEvidence };

        // The non-empty arrays of the second lesson. They are different, so that the loss of its identities would be visible.
        var secondPredicate = "purge-input";
        var secondDomain = "domain-two";
        var secondEvidence = "evidence:owned-2";
        var secondPredicates = new[] { secondPredicate };
        var secondDomains = new[] { secondDomain };
        var secondEvidenceIds = new[] { secondEvidence };

        // Two lessons of one owner, in the order of the corpus: first the first one, then the second.
        var registeredLessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new(FirstLessonIdLocal, FirstQuestion, FirstAnswer, firstPredicates, firstDomains, firstEvidenceIds),
            new(SecondLessonIdLocal, SecondQuestion, SecondAnswer, secondPredicates, secondDomains, secondEvidenceIds)
        };

        // The registration puts the set into the product store and does not call native training.
        var registered = lessonStore.RegisterOwner(OwnerId, Role, DomainTag, registeredLessons, text => text);
        Assert.True(registered.IsSuccess, registered.ErrorMessage);
        Assert.Equal(2, registered.Value);

        // The reading goes by the same product helper with which the neighbouring cases read a row of the corpus.
        var storedFirst = LessonOf(lessonStore, OwnerId, FirstLessonIdLocal);
        var storedSecond = LessonOf(lessonStore, OwnerId, SecondLessonIdLocal);

        // The returned arrays are neither the caller's arrays nor the arrays of the neighbouring lesson.
        Assert.NotSame(firstPredicates, storedFirst.PredicateIds);
        Assert.NotSame(firstDomains, storedFirst.DomainTags);
        Assert.NotSame(firstEvidenceIds, storedFirst.EvidenceIds);
        Assert.NotSame(secondPredicates, storedSecond.PredicateIds);
        Assert.NotSame(secondDomains, storedSecond.DomainTags);
        Assert.NotSame(secondEvidenceIds, storedSecond.EvidenceIds);
        Assert.NotSame(storedFirst.PredicateIds, storedSecond.PredicateIds);

        // A corruption of the arrays that were registered. The corpus must no longer see these writes.
        firstPredicates[0] = "approve-input-caller-mutated";
        firstDomains[0] = "domain-one-caller-mutated";
        firstEvidenceIds[0] = "evidence:owned-1-caller-mutated";
        secondPredicates[0] = "purge-input-caller-mutated";
        secondDomains[0] = "domain-two-caller-mutated";
        secondEvidenceIds[0] = "evidence:owned-2-caller-mutated";

        // A repeated reading after the corruption of the registration. Both lessons are read by their own identities.
        var afterCallerFirst = LessonOf(lessonStore, OwnerId, FirstLessonIdLocal);
        var afterCallerSecond = LessonOf(lessonStore, OwnerId, SecondLessonIdLocal);

        // The first lesson kept its identity, question, answer and its three original strings.
        Assert.Equal(FirstLessonIdLocal, afterCallerFirst.ExampleId);
        Assert.Equal(FirstQuestion, afterCallerFirst.Input);
        Assert.Equal(FirstAnswer, afterCallerFirst.Output);
        Assert.Same(firstPredicate, Assert.Single(afterCallerFirst.PredicateIds));
        Assert.Same(firstDomain, Assert.Single(afterCallerFirst.DomainTags));
        Assert.Same(firstEvidence, Assert.Single(afterCallerFirst.EvidenceIds));

        // The second lesson of the same owner kept its own identities and not the identities of the first one.
        Assert.Equal(SecondLessonIdLocal, afterCallerSecond.ExampleId);
        Assert.Equal(SecondQuestion, afterCallerSecond.Input);
        Assert.Equal(SecondAnswer, afterCallerSecond.Output);
        Assert.Same(secondPredicate, Assert.Single(afterCallerSecond.PredicateIds));
        Assert.Same(secondDomain, Assert.Single(afterCallerSecond.DomainTags));
        Assert.Same(secondEvidence, Assert.Single(afterCallerSecond.EvidenceIds));

        // A corruption of the arrays that the store has just returned. This is no longer the corpus.
        afterCallerFirst.PredicateIds[0] = "approve-input-read-mutated";
        afterCallerFirst.DomainTags[0] = "domain-one-read-mutated";
        afterCallerFirst.EvidenceIds[0] = "evidence:owned-1-read-mutated";
        afterCallerSecond.PredicateIds[0] = "purge-input-read-mutated";
        afterCallerSecond.DomainTags[0] = "domain-two-read-mutated";
        afterCallerSecond.EvidenceIds[0] = "evidence:owned-2-read-mutated";

        // A reading after the corruption of the returned arrays. The corpus must again be the original one.
        var afterReadFirst = LessonOf(lessonStore, OwnerId, FirstLessonIdLocal);
        var afterReadSecond = LessonOf(lessonStore, OwnerId, SecondLessonIdLocal);
        Assert.NotSame(afterCallerFirst.PredicateIds, afterReadFirst.PredicateIds);
        Assert.Same(firstPredicate, Assert.Single(afterReadFirst.PredicateIds));
        Assert.Same(firstDomain, Assert.Single(afterReadFirst.DomainTags));
        Assert.Same(firstEvidence, Assert.Single(afterReadFirst.EvidenceIds));
        Assert.Same(secondPredicate, Assert.Single(afterReadSecond.PredicateIds));
        Assert.Same(secondDomain, Assert.Single(afterReadSecond.DomainTags));
        Assert.Same(secondEvidence, Assert.Single(afterReadSecond.EvidenceIds));

        // The set for the fixing: the first row corrects the answer and keeps its features,
        // the second row stays a lesson of the same owner with its own identities.
        var commitFirstPredicate = "approve-input";
        var commitFirstDomain = "domain-one";
        var commitFirstEvidence = "evidence:owned-1";
        var commitSecondPredicate = "purge-input";
        var commitSecondDomain = "domain-two";
        var commitSecondEvidence = "evidence:owned-2";
        var commitFirstPredicates = new[] { commitFirstPredicate };
        var commitFirstDomains = new[] { commitFirstDomain };
        var commitFirstEvidenceIds = new[] { commitFirstEvidence };
        var commitSecondPredicates = new[] { commitSecondPredicate };
        var commitSecondDomains = new[] { commitSecondDomain };
        var commitSecondEvidenceIds = new[] { commitSecondEvidence };
        var committedLessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new(
                FirstLessonIdLocal,
                FirstQuestion,
                CorrectedFirstAnswer,
                commitFirstPredicates,
                commitFirstDomains,
                commitFirstEvidenceIds),
            new(
                SecondLessonIdLocal,
                SecondQuestion,
                SecondAnswer,
                commitSecondPredicates,
                commitSecondDomains,
                commitSecondEvidenceIds)
        };

        // The fixing replaces the active set and does not call native training either.
        var committed = lessonStore.CommitOwnerLessons(OwnerId, committedLessons);
        Assert.True(committed.IsSuccess, committed.ErrorMessage);
        Assert.Equal(2, committed.Value);

        // A corruption of the arrays that have just been passed for the fixing.
        commitFirstPredicates[0] = "approve-input-commit-mutated";
        commitFirstDomains[0] = "domain-one-commit-mutated";
        commitFirstEvidenceIds[0] = "evidence:owned-1-commit-mutated";
        commitSecondPredicates[0] = "purge-input-commit-mutated";
        commitSecondDomains[0] = "domain-two-commit-mutated";
        commitSecondEvidenceIds[0] = "evidence:owned-2-commit-mutated";

        // A reading after the corruption of the fixed arrays. The corrected row and the neighbour are read separately.
        var afterCommitFirst = LessonOf(lessonStore, OwnerId, FirstLessonIdLocal);
        var afterCommitSecond = LessonOf(lessonStore, OwnerId, SecondLessonIdLocal);

        // The corrected row holds the new answer and the former features and not the corrupted arrays.
        Assert.Equal(CorrectedFirstAnswer, afterCommitFirst.Output);
        Assert.Equal(FirstQuestion, afterCommitFirst.Input);
        Assert.NotSame(commitFirstPredicates, afterCommitFirst.PredicateIds);
        Assert.Same(commitFirstPredicate, Assert.Single(afterCommitFirst.PredicateIds));
        Assert.Same(commitFirstDomain, Assert.Single(afterCommitFirst.DomainTags));
        Assert.Same(commitFirstEvidence, Assert.Single(afterCommitFirst.EvidenceIds));

        // The second lesson of the same owner stayed with its identities, question and answer.
        Assert.Equal(SecondLessonIdLocal, afterCommitSecond.ExampleId);
        Assert.Equal(SecondQuestion, afterCommitSecond.Input);
        Assert.Equal(SecondAnswer, afterCommitSecond.Output);
        Assert.NotSame(commitSecondPredicates, afterCommitSecond.PredicateIds);
        Assert.NotSame(afterCommitFirst.PredicateIds, afterCommitSecond.PredicateIds);
        Assert.Same(commitSecondPredicate, Assert.Single(afterCommitSecond.PredicateIds));
        Assert.Same(commitSecondDomain, Assert.Single(afterCommitSecond.DomainTags));
        Assert.Same(commitSecondEvidence, Assert.Single(afterCommitSecond.EvidenceIds));

        // The order of the corpus is the same in which the set was fixed: the corrected lesson, then the neighbour.
        var order = lessonStore.ReadOwnerLessons(OwnerId);
        Assert.True(order.IsSuccess, order.ErrorMessage);
        Assert.Equal(
            new[] { FirstLessonIdLocal, SecondLessonIdLocal },
            order.Value!.Select(row => row.ExampleId).ToArray());
    }

    // THE TRANSFER: the scale of the two channels is preserved when the memory is continued together with an explicit snapshot
    // of answer ownership (the card "separate normalisation of the channels: a measured geometry and a conditional
    // transfer", the file codex-133-p113-channel-balance-disposition-2026-11-02.md in the folder
    // docs/plans/replanning-possible-diffs/fixes-based-on-experiments, into the card on transferring
    // the design of the neighbours' owner, the file 74-knn-domain-constructor-transfer.md in the same place).
    //
    // WHAT IS CHECKED HERE, IN HUMAN TERMS. The owner was trained with balanced halves: this is
    // a named scale at which the word channel and the feature channel each receive half
    // of the energy, so the nearest neighbour is chosen by the meaning of the query and not by the length of its text. Then
    // the user corrected one answer, and the owner's memory was rebuilt as a whole from the corpus.
    // The rebuilt owner must stay in THE SAME geometry. Otherwise one correction would silently
    // return it to the former common norm, where a long question leaves the feature channel
    // about one thousandth of the energy, and from then on the owner would answer by the length of the text.
    //
    // WHY THE LESSONS ARE EXACTLY THESE. Both lessons have a common long text. The first one has the feature "first
    // a review", and it is what the diagnostic question asks about. The second one has the opposite feature, while the
    // tail of its text matches the diagnostic question word for word. So by the feature
    // the first lesson is right, and by the text the second one: with balanced halves the feature wins,
    // with the former common norm the text wins. The pair of feature names is taken from the permanent coverage
    // of the channel balance: with a channel width of 32 these two names land in DIFFERENT slots, and there this
    // is checked by an instrument. A collision of names in one slot is a separate defect, not of this work.
    //
    // WHAT THIS CHECK IS NOT, stated directly:
    //   * the advantage of equal channel weights is NOT measured and NOT claimed here: the card keeps the
    //     general replacement on hold and names the price, and the numbers of the experiment are not re-measured here;
    //   * this is NOT a checkpoint of the trainable block: no trained state is saved to disk;
    //   * this check does NOT present a product caller of the common nearest-neighbour unit:
    //     the owner and its continuation state are registered here by the harness itself.
    [Fact]
    public async Task Перестройка_владельца_после_коррекции_сохраняет_названный_масштаб_каналов()
    {
        // The owner identity of this case. Its own, so that its memory does not mix with the neighbouring ones.
        const string OwnerId = "U-CHANNEL-SCALE";

        // The identities of the owner's two active lessons.
        const string ReviewLessonId = "UCS-R1";
        const string EditLessonId = "UCS-R2";

        // The feature "first a review, then an edit": it is what the question below asks about.
        const string ReviewFirstPredicate = "ORDER_REVIEW_THEN_EDIT";

        // The opposite feature "first an edit, then a review", in its own slot of the channel.
        const string EditFirstPredicate = "ORDER_EDIT_THEN_REVIEW";

        // The former answer of the lesson being corrected, the answer of the neighbouring lesson and the corrected answer.
        const string ReviewAnswer = "сначала обзор";
        const string EditAnswer = "сначала правка";
        const string CorrectedReviewAnswer = "сначала обзор, потом подпись";

        // A vector width of 64 gives 32 slots per channel: exactly the geometry in which the permanent
        // coverage of the channel balance proved by an instrument that the two features above do not collide.
        const int VectorWidth = 64;

        // One neighbour: what is checked is precisely the choice of the nearest lesson and not the form of the list of neighbours.
        const int Neighbours = 1;

        // The long common text of both lessons: eighty repeats of one word. It is exactly what drowned
        // the feature channel with the former common norm.
        var filler = string.Join(' ', Enumerable.Repeat("module", 80));

        // The question of the lesson with the needed feature. It is the one that the user will correct.
        var reviewQuestion = filler + " review";

        // The question of the lesson with the opposite feature. The diagnostic question below matches it
        // word for word, so by the text this lesson is nearer, and by the feature the first one.
        var editQuestion = filler + " " + string.Join(' ', Enumerable.Repeat("edit", 12));

        // The owner's two active lessons: distinguishable both by the feature and by the answer.
        var lessons = new List<LogicalKnnTrainingExample<string, string>>
        {
            new(
                ReviewLessonId,
                reviewQuestion,
                ReviewAnswer,
                [ReviewFirstPredicate],
                [DomainTag],
                ["evidence:" + ReviewLessonId]),
            new(
                EditLessonId,
                editQuestion,
                EditAnswer,
                [EditFirstPredicate],
                [DomainTag],
                ["evidence:" + EditLessonId])
        };

        // The answer ownership policy is named EXPLICITLY: the simultaneous presence of an explicit snapshot and
        // of a named scale was the very training entry that did not publicly exist.
        var answerSnapshot = KnnAnswerSnapshot.KnownImmutable<string>();

        // The product unit registry: the owner is read from it and its versions are published into it.
        var registry = new InMemoryLogicalUnitRegistry();

        // The product store of the owner's lessons.
        var lessonStore = new KnnAddressedCorrectionLessonStore<string>();

        // The owner is registered together with the set of lessons, the text selector and the continuation
        // state, which names the three effective settings and BOTH named policies:
        // who owns the value of the answer and in what geometry the two channels of the vector stand.
        Assert.True(
            lessonStore.RegisterOwner(
                OwnerId,
                Role,
                DomainTag,
                lessons,
                text => text,
                new KnnOwnerContinuation<string>(
                    KnnAddressedCorrectionLessonStore<string>.KnnOwnerFamily,
                    VectorDimensions: VectorWidth,
                    K: Neighbours,
                    LessonRequestConfidenceThreshold: 0.70,
                    AnswerSnapshot: answerSnapshot,
                    VectorizationPolicy: KnnVectorizationPolicy.BalancedHalvesV1)).IsSuccess);

        // NATIVE training of the original owner through the entry that accepts at the same time an explicit
        // snapshot of answer ownership and the mandatory scale of equal halves.
        var trained = KnnLogicalUnit<string, string>.TrainWithVectorizationPolicy(
            OwnerId,
            Role,
            DomainTag,
            lessons,
            text => text,
            answerSnapshot,
            KnnVectorizationPolicy.BalancedHalvesV1,
            vectorDimensions: VectorWidth,
            k: Neighbours);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The original version of the owner is published by an ordinary registration of a unit.
        var registered = registry.Register<string, string>(
            OwnerId, Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, trained.Value!);
        Assert.True(registered.IsSuccess, registered.ErrorMessage);

        // The product lesson writer: native training through the store plus regular publication.
        var writer = new RegistryAddressedCorrectionWriter<string>(registry, lessonStore);

        // The owner's identity is assembled from its description in the registry.
        var owner = new AddressedCorrectionOwnerIdentity(
            DomainTag,
            DomainTag,
            OwnerId,
            Role,
            "1.0.0",
            registered.Value!.RegistrationOrder,
            "state-identity-for-channel-scale");

        // The material of the completed output: the question of the lesson being corrected, its former answer and THE SAME
        // actual input context that is stored in this lesson.
        var material = new AddressedCorrectionAnsweredMaterial<string>(
            "delivery-channel-scale",
            reviewQuestion,
            ReviewAnswer,
            "показанный пользователю текст выдачи",
            [ReviewFirstPredicate]);

        // ONE correction by the existing route: the training of the corrected candidate by the writer.
        var candidate = writer.TrainCorrectedOwner(
            trained.Value!,
            owner,
            material,
            ReviewLessonId,
            CorrectedReviewAnswer,
            CancellationToken.None);
        Assert.True(candidate.IsSuccess, candidate.ErrorMessage);

        // And its regular publication as a new version of the same owner.
        var published = writer.PublishCorrectedOwner(candidate.Value!, CancellationToken.None);
        Assert.True(published.IsSuccess, published.ErrorMessage);

        // The rebuilt owner is read from the registry by the same product path by which the
        // addressed correction linkage reads it.
        var continuedEntry = registry.ResolveLatestById<string, string>(OwnerId);
        Assert.True(continuedEntry.IsSuccess, continuedEntry.ErrorMessage);

        // The family stayed the nearest-neighbour block: this is the same kind as in the original owner.
        var continuedOwner = Assert.IsType<KnnLogicalUnit<string, string>>(continuedEntry.Value!.Unit);

        // ASSERTION ONE. The manifest of the rebuilt owner carries the identity of balanced
        // halves, and the historical common norm is not there: without this line a trained memory of equal
        // halves cannot be told apart from outside from the former one with one and the same vector width.
        Assert.Equal(
            $"knn-vectorization-policy:{KnnVectorizationPolicy.BalancedHalvesPolicyId}",
            VectorizationPolicyKindOf(continuedOwner.Manifest));
        Assert.DoesNotContain(
            $"knn-vectorization-policy:{KnnVectorizationPolicy.JointL2PolicyId}",
            continuedOwner.Manifest.IngredientIds);

        // ASSERTION TWO. The kind of the answer ownership policy matched the original owner: who
        // owns the value of the answer is a question separate from the scale in which the channels stand, and
        // the transfer of the scale has no right to substitute the kind of ownership.
        Assert.Equal(
            SnapshotKindOf(trained.Value!.Manifest),
            SnapshotKindOf(continuedOwner.Manifest));

        // ASSERTION THREE, the observable consequence of the preserved geometry. On the diagnostic
        // query the lesson of the ASKED feature is chosen, and its corrected answer is returned. The text of this
        // query matches word for word the lesson of the OPPOSITE feature, so with the former
        // common norm the neighbour would win here, and its former answer would be returned.
        var answered = await continuedOwner.ExecuteAsync(new LogicalUnitRequest<string>(
            RunId,
            OwnerId,
            Role,
            DomainTag,
            // The text of the question is as in the lesson with the opposite feature.
            editQuestion,
            new LogicalExecutionFlags { UseLearnedUnitWhenAvailable = true },
            // The feature of the query is as in the corrected lesson: the task is set by the feature and not by the length of the text.
            new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["predicate_ids"] = new[] { ReviewFirstPredicate }
            }));
        Assert.True(answered.IsSuccess, answered.ErrorMessage);
        Assert.Equal(CorrectedReviewAnswer, answered.Value!.Output);

        // A control of the same observation from the other side: the answer of the neighbouring lesson did not get here.
        Assert.NotEqual(EditAnswer, answered.Value.Output);
    }

    // The line of the named scale of the two channels that native training wrote into the manifest.
    //
    // The helper is made on the model of the neighbouring helper that reads the kind of the answer ownership policy: the kind
    // is compared as a whole line and not as a substring, otherwise the identity of the former norm would pass as the
    // identity of equal halves.
    private static string VectorizationPolicyKindOf(LogicalKnnModelManifest manifest)
    {
        // The manifest has exactly one line of the named scale. Its absence is a defect of the manifest.
        var kind = manifest.IngredientIds.Single(
            id => id.StartsWith("knn-vectorization-policy:", StringComparison.Ordinal));

        // What goes out is this whole line, so that the scale is compared directly.
        return kind;
    }

    // A session store that stores nothing: the session assembly needs the boundary interface itself, while
    // saving the conversation state has nothing to do with this delivery check.
    private sealed class Q12NullSessionStorage : ISessionStorage
    {
        // Saving the conversation state succeeds and writes nothing.
        public Task<OperationResult<bool>> SaveAsync(string sessionId, AgentState state)
            => Task.FromResult(OperationResult<bool>.Ok(true));

        // There is no reading of the conversation state: an honest named refusal instead of an invented state.
        public Task<OperationResult<AgentState>> LoadAsync(string sessionId)
            => Task.FromResult(OperationResult<AgentState>.Fail("Not persisted.", "NULL_STORAGE"));

        // The list of conversations is empty: this check does not create them.
        public Task<OperationResult<IReadOnlyList<string>>> ListSessionsAsync()
            => Task.FromResult(OperationResult<IReadOnlyList<string>>.Ok(Array.Empty<string>()));
    }

    // Output an answer ONCE by the ordinary product path: the flow is assembled by the product factory, and
    // it is also what chooses the recipient, not the check.
    private static async Task<LogicalFlowResult> ServeOneDelivery(
        GeneratedCapabilityFlowFactory factory,
        InMemoryLogicalUnitRegistry registry,
        LogicalExecutionFlags flags,
        string[]? knownInputPredicates = null)
    {
        // The output metadata. Without the features key the ordinary flow records a KNOWN EMPTY input and
        // not an unknown context: only an unsupported carrier of features stays unknown.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal);

        // The named input is put in as it is, including a known empty array.
        if (knownInputPredicates is not null)
            metadata["predicate_ids"] = knownInputPredicates;

        // The factory assembles the flow from the same registry in which the recipients live.
        var created = factory.Create(new LogicalFlowFactoryRequest(
            RunId,
            flags,
            registry,
            metadata));
        Assert.True(created.IsSuccess, created.ErrorMessage);

        // The assembled flow must be a flow of the trained capability and not the fallback path: otherwise
        // the answer would not come from a trained recipient, and the check would mean nothing.
        var flow = Assert.IsType<GeneratedCapabilityFlow>(created.Value!);

        // The answer is output by calling the flow and NOT by a direct call of the application point.
        // The same dictionary of features goes into the flow request: the output record reads it and not the factory's dictionary.
        var served = await flow.ExecuteAsync(new LogicalFlowRequest<string>(
            RunId,
            FlowId,
            "generated-capability-q12-application",
            Query,
            flags,
            metadata));
        Assert.True(served.IsSuccess, served.ErrorMessage);

        // What goes out is the result of the run: it has both the output metrics and the text shown.
        return served.Value!;
    }

    // Output an answer ONCE by the session's RESTORED flow.
    //
    // Not a single line here creates a flow factory: it was created by the restoration of the snapshot, and the flow
    // is taken by the product resolution by work step from the flow registry of this same session, by the very
    // path by which the orchestrator resolves it too.
    //
    // The run identity is set by the caller, because the output record lies in the ledger under the composite
    // address "run and output": without a known run there would be nothing to confirm the output with.
    private static async Task<LogicalFlowResult> ServeOneRestoredDelivery(
        InMemoryLogicalFlowRegistry flows,
        InMemoryLogicalUnitRegistry registry,
        LogicalExecutionFlags flags)
    {
        // The flow for the work step is resolved by the product member of the flow registry.
        var binding = flows.ResolveBindingBySubPhase(
            RestoredSubPhaseId,
            new LogicalFlowFactoryRequest(
                RestoredRunId,
                flags,
                registry,
                new Dictionary<string, object>(StringComparer.Ordinal)));
        Assert.True(binding.IsSuccess, binding.ErrorMessage);

        // The resolved flow must be a flow of the trained capability and not the fallback path: otherwise
        // the answer would not come from a trained owner, and the check would mean nothing.
        var flow = Assert.IsType<GeneratedCapabilityFlow>(binding.Value!.Flow);

        // The answer is output by an ordinary call of the flow.
        var served = await flow.ExecuteAsync(new LogicalFlowRequest<string>(
            RestoredRunId,
            binding.Value.FlowId,
            binding.Value.ScenarioId,
            Query,
            flags,
            new Dictionary<string, object>(StringComparer.Ordinal)));
        Assert.True(served.IsSuccess, served.ErrorMessage);

        // What goes out is the result of the run: it has both the output metrics and the text shown.
        return served.Value!;
    }

    // Read the output identity from the metrics of the run WITHOUT an assertion.
    //
    // Why this way. An assertion about the presence of a metric is an assertion about the contract. Put before
    // the assertions about the value, it would turn red first and would hide the real breakage, while a hard
    // read by key would bring the case down with an exception altogether. So the absence of the identity becomes
    // a knowingly non-existent address: a confirmation by it will honestly refuse, the owner's answer
    // will stay the former one, and it is the assertion about the value that will turn red.
    private static string ReadDeliveryIdOrAbsent(LogicalFlowResult served)
        // The knowingly non-existent output address is named directly so that it is visible in the evidence.
        => ReadMetricOrAbsent(served, "answered_delivery_id", "нет-такой-выдачи");

    // Read one metric of the run without an assertion and without an exception.
    private static string ReadMetricOrAbsent(
        LogicalFlowResult served,
        string metricName,
        string absentValue = "нет показателя")
        // An absent metric is returned as a named value and not as an exception.
        => served.Metrics.TryGetValue(metricName, out var value) ? value : absentValue;

    // Assemble an ordinary request to the orchestrator for training a capability.
    private static LogicalOrchestratorRequest BuildOrdinaryOrchestratorRequest(string runId)
        // The request names an ordinary scenario of the orchestrator and an ordinary request of the user.
        => new(
            runId,
            AdaptiveLogicalOrchestrator.ScenarioId,
            OrdinaryUserRequest,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>());

    // Assemble a knowledge edge branch about a missing capability for one work step.
    //
    // This is the input of the regular capability trainer: it is by such a branch that it trains a new capability.
    private static LogicalFlowResult BuildKnowledgeEdgeBranchForSubPhase(
        string subPhaseId,
        LogicalSubPhase attestedSubPhase)
    {
        // The branch describes exactly one missing capability on the named work step.
        var branch = new LogicalFlowResult(
            AdaptiveLogicalOrchestrator.KnowledgeEdgeFlowId,
            $"generated-capability-{subPhaseId}",
            "KNOWLEDGE_EDGE",
            $"Missing capability for {subPhaseId}.",
            new LogicalFlowSummary(
                "knowledge-edge",
                1,
                0,
                0,
                "knowledge_edge",
                false,
                false,
                false,
                "TRAIN_CAPABILITY",
                1,
                subPhaseId,
                "Missing capability.",
                0,
                0),
            new Dictionary<string, string>
            {
                ["missing_sub_phase"] = subPhaseId,
                ["knowledge_edge"] = true.ToString()
            },
            [],
            []);

        // The provenance of the training content is issued by the test authority of rights: without it
        // the trainer would refuse even before the training.
        return branch with
        {
            TrainingContentProvenance = LogicalCapabilityTrainingAuthorityTestFactory
                .IssueSingle(
                    branch,
                    new LogicalTrainingContentDeterministicInputs(
                        OrdinaryUserRequest,
                        Domain.PLAN.ToString(),
                        attestedSubPhase.PhaseId,
                        attestedSubPhase.SubPhaseId,
                        attestedSubPhase.Name,
                        attestedSubPhase.Purpose,
                        attestedSubPhase.PredicateIds,
                        attestedSubPhase.DomainIds))
        };
    }

    // The continuation state for a caller whose Train omits the three numbers.
    //
    // The effective settings of such a training are a width of 64, three neighbours and a threshold of 0.70, and for a string the
    // immutable answer policy. The store does not substitute these values itself: the caller
    // names them, because this is exactly how its original owner was trained.
    private static KnnOwnerContinuation<string> ContinuationOfDefaultStringOwner()
        => new(
            KnnAddressedCorrectionLessonStore<string>.KnnOwnerFamily,
            VectorDimensions: 64,
            K: 3,
            LessonRequestConfidenceThreshold: 0.70,
            AnswerSnapshot: KnnAnswerSnapshot.KnownImmutable<string>());

    // The kind of the answer ownership policy that native training wrote into the manifest.
    private static string SnapshotKindOf(LogicalKnnModelManifest manifest)
    {
        // The manifest has exactly one line of the policy kind. Its absence is a defect of the manifest.
        var kind = manifest.IngredientIds.Single(
            id => id.StartsWith("knn-answer-snapshot:", StringComparison.Ordinal));

        // What goes out is this whole line, so that the original and the continued owner are compared directly.
        return kind;
    }

    // Address one recipient by the ORDINARY path: the last version of the owner from the registry by its
    // identity and an ordinary call of its answer.
    //
    // The subject topic comes as a separate optional input: in the case with a restored session
    // it is taken from the restored capability, and in the former cases it stays the former default.
    //
    // The text of the question also comes as an optional input: by default the common query of the
    // case is asked, while the preservation of the owner's SECOND lesson has to be asked about with its own question,
    // otherwise the nearest neighbour of the first lesson will answer and the preservation of the second will stay unchecked.
    private static async Task<string> AnswerOf(
        InMemoryLogicalUnitRegistry registry,
        string unitId,
        LogicalExecutionFlags flags,
        string? domainTag = null,
        string? question = null)
    {
        // The owner is read by the same product path by which the correction linkage reads it.
        var resolved = registry.ResolveLatestById<string, string>(unitId);
        Assert.True(resolved.IsSuccess, resolved.ErrorMessage);

        // The answer is requested with the ordinary envelope of a unit request.
        var answered = await resolved.Value!.Unit.ExecuteAsync(new LogicalUnitRequest<string>(
            RunId,
            unitId,
            Role,
            domainTag ?? DomainTag,
            // By default the common query of the case is asked; the second lesson is asked with its own question.
            question ?? Query,
            flags,
            new Dictionary<string, object>(StringComparer.Ordinal)));
        Assert.True(answered.IsSuccess, answered.ErrorMessage);

        // What goes out is the actual answer of the recipient.
        return answered.Value!.Output;
    }

    // Bring the text of the user's request to THE SAME form with which the ordinary output point actually
    // queries the trained unit.
    //
    // Why the data of the check needs this. The output point first brings the input to the canonical form and
    // only then queries the unit, and it is precisely the canonicalised text that it puts into the output record. A lesson
    // recorded for the raw input would not be found on the next ordinary request, because
    // such a text does not reach the unit. So the owner's active lessons are recorded for the
    // canonicalised text, and it is taken by the PRODUCT canonicalisation and not by a string written nearby:
    // an own constant would diverge from the product at the very first change of the canonicalisation rule.
    private static string CanonicalQuestionOf(string prompt)
    {
        // The canonicalisation is performed by the same product compiler with which the output point does it.
        var compiled = new SemanticTeachingPromptCompiler().Compile(prompt);
        Assert.True(compiled.IsSuccess, compiled.ErrorMessage);

        // What goes out is the canonical text of the question that the unit will answer.
        return compiled.Value!.CanonicalText;
    }

    // Read one row of the owner's active corpus by its identity.
    //
    // The absence of the row is named directly as a failure of the case: it is its disappearance that is the loss
    // of another lesson that the check must catch.
    private static LogicalKnnTrainingExample<string, string> LessonOf(
        IAddressedCorrectionLessonStore<string> lessonStore,
        string unitId,
        string exampleId)
    {
        // The active set of lessons is read by the product member of the store.
        var read = lessonStore.ReadOwnerLessons(unitId);
        Assert.True(read.IsSuccess, read.ErrorMessage);

        // A row with this identity must exist: its loss is the defect under check.
        var lesson = read.Value!
            .SingleOrDefault(row => string.Equals(row.ExampleId, exampleId, StringComparison.Ordinal));
        Assert.NotNull(lesson);

        // What goes out is the found row of the corpus.
        return lesson!;
    }

    // Read the answer of the owner's ONLY active lesson from the lesson store.
    private static string SingleLessonAnswerOf(
        IAddressedCorrectionLessonStore<string> lessonStore,
        string unitId)
    {
        // The active set of lessons is read by the product member of the store.
        var read = lessonStore.ReadOwnerLessons(unitId);
        Assert.True(read.IsSuccess, read.ErrorMessage);

        // This owner has exactly one lesson: the corrected one replaces the former one by the same identity.
        var lesson = Assert.Single(read.Value!);

        // What goes out is the answer of the active lesson.
        return lesson.Output;
    }

    // Save the observations of the first case by the product evidence sink.
    private void WriteObservedApplicationWiring(
        string firstDeliveryId,
        string secondDeliveryId,
        string unknownDeliveryRefusalCode,
        string unregisteredOwnerRefusalCode,
        string firstBefore,
        string firstAfter,
        string secondBefore,
        string secondAfter,
        string receiptUnitId,
        string receiptSelectedVersion,
        string receiptPublishedVersion,
        bool ledgerPropertyReturnsSameObject)
    {
        // Without a claimed attempt scope the observations are not written, but the check does not fail.
        if (_evidence.Scope is null)
            return;

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: точка приложения, один журнал на выдачу и подтверждение",
            string.Empty,
            "путь выдачи: поток обученной способности, собранный продуктовой фабрикой дважды",
            "журнал выдач и писатель урока: из продуктовой точки приложения, не из состава проверки",
            "запуск и опознание потока у обеих выдач одинаковые",
            string.Empty,
            $"опознание первой выдачи: {firstDeliveryId}",
            $"опознание второй выдачи: {secondDeliveryId}",
            "опознания двух выдач различаются: " +
                (!string.Equals(firstDeliveryId, secondDeliveryId, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "пометка о порядке прогона: номер в опознании выдачи берётся из счётчика, общего на весь",
            "процесс, поэтому конкретные номера зависят от того, сколько выдач уже было в этом",
            "процессе; значение имеет только их различие, а не сами числа",
            string.Empty,
            $"отказ подтверждения с неизвестной выдачей: {unknownDeliveryRefusalCode}",
            $"отказ подтверждения владельца без уроков в хранилище: {unregisteredOwnerRefusalCode}",
            string.Empty,
            $"получатель первой выдачи, ответ ДО исправления: {firstBefore}",
            $"получатель первой выдачи, ответ ПОСЛЕ исправления: {firstAfter}",
            $"получатель второй выдачи, ответ ДО исправления: {secondBefore}",
            $"получатель второй выдачи, ответ ПОСЛЕ исправления: {secondAfter}",
            string.Empty,
            $"квитанция связки, владелец: {receiptUnitId}",
            $"квитанция связки, выбранная версия: {receiptSelectedVersion}",
            $"квитанция связки, опубликованная версия: {receiptPublishedVersion}",
            "обучений исправленного кандидата в этом случае: 1",
            "обучений подготовки получателей в этом случае: 2",
            string.Empty,
            "Урок применён к получателю ПЕРВОЙ выдачи: " +
                (!string.Equals(firstBefore, firstAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "Получатель второй выдачи не изменился: " +
                (string.Equals(secondBefore, secondAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "Свойство журнала возвращает один и тот же объект при повторном чтении: " +
                (ledgerPropertyReturnsSameObject ? "да" : "НЕТ"),
            "граница этого сравнения: оно доказывает только устойчивость свойства; функциональное",
            "доказательство единственности журнала — вторая проба порчей, где второй экземпляр",
            "журнала привёл к отказу «выдача не запомнена»",
        };

        // The text is written by the sink byte for byte as given: line breaks of the LF kind and a final LF.
        _evidence.Scope.Evidence.WriteTextExactly(
            "05-observed-application-wiring.md",
            string.Join('\n', lines) + '\n');
    }

    // Save the observations of the case of two confirmations in flight.
    private void WriteObservedTwoCandidates(
        string lessonAnswerAfterFirst,
        string unitAnswerAfterFirst,
        string lessonAnswerAfterSecond,
        string unitAnswerAfterSecond,
        string publishedFirstVersion,
        string publishedSecondVersion,
        bool candidatesAreDistinctObjects)
    {
        // Without a claimed attempt scope the observations are not written, but the check does not fail.
        if (_evidence.Scope is null)
            return;

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: два подтверждения одного владельца в полёте",
            string.Empty,
            "писатель урока: продуктовый тип, созданный напрямую, потому что проверяется его",
            "собственное устройство ожидающих наборов уроков",
            "обучений подготовки владельца: 1",
            "обучений исправленных кандидатов: 2",
            string.Empty,
            "два обучения дали разные объекты кандидата: " +
                (candidatesAreDistinctObjects ? "да" : "НЕТ"),
            string.Empty,
            $"после публикации ПЕРВОГО кандидата, действующий урок владельца: {lessonAnswerAfterFirst}",
            $"после публикации ПЕРВОГО кандидата, фактический ответ владельца: {unitAnswerAfterFirst}",
            $"опубликованная версия первого кандидата: {publishedFirstVersion}",
            "пара «память и набор уроков» согласована после первой публикации: " +
                (string.Equals(lessonAnswerAfterFirst, unitAnswerAfterFirst, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            $"после публикации ВТОРОГО кандидата, действующий урок владельца: {lessonAnswerAfterSecond}",
            $"после публикации ВТОРОГО кандидата, фактический ответ владельца: {unitAnswerAfterSecond}",
            $"опубликованная версия второго кандидата: {publishedSecondVersion}",
            "пара «память и набор уроков» согласована после второй публикации: " +
                (string.Equals(lessonAnswerAfterSecond, unitAnswerAfterSecond, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            "что этот случай доказывает: каждая публикация закрепляет действующим ровно тот набор",
            "уроков, на котором обучен её кандидат, поэтому опубликованная память и действующий",
            "набор уроков не расходятся молча",
            "что он НЕ доказывает: атомарность пары «публикация версии и закрепление набора» — при",
            "отказе закрепления версия остаётся опубликованной, и это открытая граница",
        };

        // The text is written by the sink byte for byte as given.
        _evidence.Scope.Evidence.WriteTextExactly(
            "08-observed-two-candidates.md",
            string.Join('\n', lines) + '\n');
    }

    // Save the observations of the case with the session's restored flow.
    private void WriteObservedRestoredSessionWiring(
        string restoredUnitId,
        string restoredDomain,
        string firstDeliveryId,
        string secondDeliveryId,
        string firstBefore,
        string firstAfter,
        string secondBefore,
        string secondAfter,
        bool receiptSucceeded,
        string receiptUnitId,
        string receiptSelectedVersion,
        string receiptPublishedVersion,
        bool assistantRunSucceeded,
        string assistantRecordedFlag,
        string assistantDeliveryId)
    {
        // Without a claimed attempt scope the observations are not written, but the check does not fail.
        if (_evidence.Scope is null)
            return;

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: выдача восстановленным потоком учебного сеанса",
            string.Empty,
            "путь выдачи: поток обученной способности, восстановленный из снимка второго сеанса и",
            "разрешённый продуктовым членом реестра потоков по шагу работ; фабрику потока проверка",
            "не собирала ни одной строкой",
            $"восстановленная способность, опознание единицы: {restoredUnitId}",
            $"восстановленная способность, предметная тема: {restoredDomain}",
            string.Empty,
            $"опознание первой выдачи: {firstDeliveryId}",
            $"опознание второй выдачи: {secondDeliveryId}",
            "опознания двух выдач различаются: " +
                (!string.Equals(firstDeliveryId, secondDeliveryId, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            $"владелец первой выдачи, ответ ДО исправления: {firstBefore}",
            $"владелец первой выдачи, ответ ПОСЛЕ исправления: {firstAfter}",
            $"владелец второй выдачи, ответ ДО исправления: {secondBefore}",
            $"владелец второй выдачи, ответ ПОСЛЕ исправления: {secondAfter}",
            string.Empty,
            $"подтверждение удалось: {(receiptSucceeded ? "да" : "НЕТ")}",
            $"квитанция, владелец: {receiptUnitId}",
            $"квитанция, выбранная версия: {receiptSelectedVersion}",
            $"квитанция, опубликованная версия: {receiptPublishedVersion}",
            "обучений владельцев в этом случае: 2; обучений исправленного кандидата: 1",
            "обучений способности штатным обучателем: 1",
            string.Empty,
            "Урок применён к владельцу ПЕРВОЙ выдачи: " +
                (!string.Equals(firstBefore, firstAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "Владелец второй выдачи не изменился: " +
                (string.Equals(secondBefore, secondAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            "наблюдение обычного пути помощника дирижёра, без утверждений:",
            $"  прогон помощника удался: {(assistantRunSucceeded ? "да" : "НЕТ")}",
            $"  признак запоминания выдачи: {assistantRecordedFlag}",
            $"  опознание выдачи помощника: {assistantDeliveryId}",
            "  открытый разрыв продукта, названный прямо: помощник сам создаёт опознание запуска и",
            "  наружу его НЕ возвращает, а запись о выдаче лежит в журнале под составным адресом",
            "  «запуск и выдача»; поэтому подтвердить выдачу помощника извне нечем",
        };

        // The text is written by the sink byte for byte as given: line breaks of the LF kind and a final LF.
        _evidence.Scope.Evidence.WriteTextExactly(
            "09-observed-restored-session-wiring.md",
            string.Join('\n', lines) + '\n');
    }

    // Find the root of the working copy: the directory that holds both the capability training project and the evidence.
    //
    // It is open to the test assembly, because the attempt scope of this file is a separate class fixture.
    internal static string? FindWorkingCopyRoot()
    {
        // The search goes upwards from the build directory, so the launch location does not matter.
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        // The climb continues until both identifying directories are found in one place.
        while (current is not null &&
               !(Directory.Exists(Path.Combine(current.FullName, "18.CapabilityTraining")) &&
                 Directory.Exists(Path.Combine(current.FullName, "artifacts"))))
            current = current.Parent;

        // What goes out is either the found root or an honest absence.
        return current?.FullName;
    }
}
