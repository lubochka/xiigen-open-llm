// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Coverage of the PATH from an ordinary output of an answer to an addressed correction
// (the narrow transfer Q12 of card 74, section "How to deliver a correction to the one whose answer
// the user saw"; the basis is experiment P11101, case case-U2).
//
// What is checked here, in human terms. The user asked a question and saw an answer. The answer was given by one
// of two registered recipients. Then the user confirmed a correction of THIS answer.
// The check looks at whether the lesson reached exactly the recipient whose answer was shown, and whether the
// neighbour stayed untouched.
//
// What this check is NOT, stated directly:
//   * this is NOT a general admission of domain ranking functions: not one catalog of principles is
//     created or switched on here;
//   * this is NOT a measurement of the benefit of training: not one accuracy is improved or claimed;
//   * this is NOT a proof of the byte-for-byte preservation of the state: the identity of the state is only
//     carried over and compared;
//   * the training writer is a composition of THIS check. It trains by the NATIVE training of the nearest-neighbour
//     block, but it keeps the owner's set of lessons itself, because the nearest-neighbour block has NO
//     native saving and loading. Retraining from the check's set is NOT a checkpoint
//     of the trainable block, and the absence of native saving is not covered up by it.
//
// The expense of native training: two preparatory trainings (one per recipient) and exactly one
// training of the corrected candidate. Three in total, the minimal set for one case.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure;
using AgentInfrastructure.Logical;
// The canonicalising query compiler is needed by the check so that the expectation of the original question is computed
// by the same product canonicalisation by which the output point computes it, and is not repeated as a string.
using SemanticCompilerAdapter;
using Xunit;

// The training and publication writer for THIS check.
//
// It performs the native training of the nearest-neighbour block on the corrected lesson and publishes ONLY
// the chosen owner, as a new version, into the same product unit registry.
internal sealed class Q12NativeTrainingWriter : IAddressedCorrectionWriter<string>
{
    // The product unit registry: the owner is read from it and is also published into it.
    private readonly InMemoryLogicalUnitRegistry _registry;

    // The set of lessons of each owner. It lives here because the nearest-neighbour block has no
    // native saving and loading from which it could be read back.
    private readonly Dictionary<string, List<LogicalKnnTrainingExample<string, string>>> _lessons;

    // A trained but not yet published set of lessons. It waits for a successful publication.
    private readonly Dictionary<string, List<LogicalKnnTrainingExample<string, string>>> _pending =
        new(StringComparer.Ordinal);

    // The query text declared by the composition of the check.
    //
    // In the product this task is NOT solved by this field: the original question belongs to a specific output
    // and not to the writer. The field is kept only as a value declared by the composition for comparison and no longer
    // takes part in assembling the corrected lesson.
    public string DeclaredQueryOfFixture { get; }

    // How many times the linkage asked to train the corrected candidate.
    public int TrainCallCount { get; private set; }

    // The unit object that the coordinator passed for training. This is the proof of addressing.
    public ILogicalUnit<string, string>? SelectedUnitPassedToTraining { get; private set; }

    // The original question actually received from the material of the completed output.
    public string? OriginalQueryReceivedFromDelivery { get; private set; }

    // The unit's raw answer actually received from the material of the completed output.
    public string? UnitAnswerReceivedFromDelivery { get; private set; }

    // The question that ACTUALLY ended up in the training example handed over for training.
    //
    // Why this is separate from the received receipt. A comparison of the input receipt alone does not distinguish
    // a substitution of the source: the writer could accept the output material and still assemble the lesson from its own
    // fallback text. Only the value inside the training example itself distinguishes this.
    public string? QueryInsideLessonPassedToTraining { get; private set; }

    // The writer is assembled from the registry, the set of lessons and the query text declared by the composition.
    public Q12NativeTrainingWriter(
        InMemoryLogicalUnitRegistry registry,
        Dictionary<string, List<LogicalKnnTrainingExample<string, string>>> lessons,
        string query)
    {
        // The registry is mandatory: without it there is nowhere to publish.
        _registry = registry;
        // The set of lessons is mandatory: without it there is nothing to retrain.
        _lessons = lessons;
        // The query text declared by the composition is kept only for comparison.
        DeclaredQueryOfFixture = query;
    }

    // Train the corrected candidate EXACTLY on the unit that answered.
    public OperationResult<AddressedCorrectionCandidate<string>> TrainCorrectedOwner(
        ILogicalUnit<string, string> selectedUnit,
        AddressedCorrectionOwnerIdentity owner,
        AddressedCorrectionAnsweredMaterial<string> answeredMaterial,
        string correctedExampleId,
        string correctedAnswer,
        CancellationToken cancellationToken)
    {
        // The number of calls and the passed object are remembered before any work.
        TrainCallCount++;
        // The passed owner object is that very proof of addressing that the test checks.
        SelectedUnitPassedToTraining = selectedUnit;
        // The original question and the former answer are remembered as exactly the values that came
        // from the output record: by them it is visible that the training example came from the product and not from the field.
        OriginalQueryReceivedFromDelivery = answeredMaterial.OriginalQuery;
        UnitAnswerReceivedFromDelivery = answeredMaterial.UnitAnswer;

        // The lessons of this owner are taken as they are; the lesson with the same example identity is replaced.
        var lessons = _lessons[owner.UnitId]
            .Where(lesson => !string.Equals(lesson.ExampleId, correctedExampleId, StringComparison.Ordinal))
            .ToList();

        // The corrected lesson answers THE SAME question that came from the output material.
        var correctedLesson = new LogicalKnnTrainingExample<string, string>(
            correctedExampleId,
            answeredMaterial.OriginalQuery,
            correctedAnswer,
            [],
            [owner.DomainTag],
            [$"evidence:{correctedExampleId}"]);
        lessons.Add(correctedLesson);

        // What is remembered is the question PRECISELY from the assembled training example and not from the input receipt:
        // by it the check distinguishes a substitution of the source of the material.
        QueryInsideLessonPassedToTraining = correctedLesson.Input;

        // Native training of the nearest-neighbour block: there are no external machine learning libraries.
        var trained = KnnLogicalUnit<string, string>.Train(
            owner.UnitId,
            owner.UnitRole,
            owner.DomainTag,
            lessons,
            text => text);

        // A refusal of the training is returned in the same envelope: no application mark arises in that case.
        if (!trained.IsSuccess)
            return trained.MapError<AddressedCorrectionCandidate<string>>();

        // The trained set waits for publication and becomes active only after it.
        _pending[owner.UnitId] = lessons;

        // The candidate stays in the hands of the linkage together with its future version.
        return OperationResult<AddressedCorrectionCandidate<string>>.Ok(
            new AddressedCorrectionCandidate<string>(owner, trained.Value!, NextVersion(owner.Version)));
    }

    // Publish ONLY the chosen owner as a new version.
    public OperationResult<AddressedCorrectionOwnerIdentity> PublishCorrectedOwner(
        AddressedCorrectionCandidate<string> candidate,
        CancellationToken cancellationToken)
    {
        // The publication goes by the ordinary path of registration in the product unit registry.
        var registered = _registry.Register<string, string>(
            candidate.Owner.UnitId,
            candidate.Owner.UnitRole,
            candidate.Owner.DomainTag,
            candidate.NextVersion,
            LogicalUnitTrustState.Trusted,
            isLearned: true,
            candidate.CorrectedUnit);

        // A refusal of the registration is returned as it is: there is no published owner.
        if (!registered.IsSuccess)
            return registered.MapError<AddressedCorrectionOwnerIdentity>();

        // The description of the published version comes from the registry itself.
        var descriptor = registered.Value!;

        // The published set becomes the owner's active set of lessons.
        _lessons[descriptor.UnitId] = _pending[descriptor.UnitId];

        // The identity of the published owner is assembled from its description in the registry.
        return OperationResult<AddressedCorrectionOwnerIdentity>.Ok(
            new AddressedCorrectionOwnerIdentity(
                descriptor.DomainTag,
                descriptor.DomainTag,
                descriptor.UnitId,
                descriptor.UnitRole,
                descriptor.Version,
                descriptor.RegistrationOrder,
                $"published-{descriptor.Version}-{descriptor.RegistrationOrder}"));
    }

    // The owner's next version. The rule is simple and predictable: the third component grows by one.
    private static string NextVersion(string version)
    {
        // The version is split by dots; an unusable form gets an explicit ending.
        var parts = version.Split('.');
        // Three components is the ordinary case, and only the last one grows.
        if (parts.Length == 3 && int.TryParse(parts[2], out var patch))
            return $"{parts[0]}.{parts[1]}.{patch + 1}";
        // Any other form of the version is supplemented with a correction mark.
        return version + "-corrected";
    }
}

// A check of the path "ordinary output -> confirmed correction -> chosen recipient".
public sealed class Q12AnsweredDeliveryCorrectionTests
{
    // A query that both recipients understand the same way. The same query text in two
    // owners is an ordinary thing, and it cannot be an address.
    private const string Query = "approve report";

    // The domain of both recipients. It is also the profile of the catalog of ranking rules.
    private const string DomainTag = "D08";

    // The role that both recipients occupy on the ordinary output path.
    private const string Role = DefaultLogicalCapabilityTrainer.GeneratedCapabilityUnitRole;

    // The run identity. It is taken from the basis experiment so that the trace is recognisable.
    private const string RunId = "P111-PRIMARY-01/attempt-0001";

    // The output identity: by it the correction finds exactly this output.
    private const string FlowId = "generated-capability-flow-q12";

    [Fact]
    public async Task Исправление_доходит_до_получателя_чей_ответ_увидел_пользователь()
    {
        // The product unit registry: one and the same for reading the owners and for the publication.
        var registry = new InMemoryLogicalUnitRegistry();

        // The set of lessons of each recipient before the correction: one lesson per owner.
        var lessons = new Dictionary<string, List<LogicalKnnTrainingExample<string, string>>>(StringComparer.Ordinal)
        {
            ["U1"] = [new LogicalKnnTrainingExample<string, string>("U1-R1", Query, "review", [], [DomainTag], ["evidence:U1-R1"])],
            ["U2"] = [new LogicalKnnTrainingExample<string, string>("U2-R1", Query, "archive", [], [DomainTag], ["evidence:U2-R1"])]
        };

        // Native training of the first recipient: to the same query it answers "review".
        var firstOwner = KnnLogicalUnit<string, string>.Train("U1", Role, DomainTag, lessons["U1"], text => text);
        Assert.True(firstOwner.IsSuccess, firstOwner.ErrorMessage);

        // Native training of the second recipient: to the same query it answers "archive".
        var secondOwner = KnnLogicalUnit<string, string>.Train("U2", Role, DomainTag, lessons["U2"], text => text);
        Assert.True(secondOwner.IsSuccess, secondOwner.ErrorMessage);

        // The order of registration matters: the ordinary output path takes the last one registered.
        Assert.True(registry.Register<string, string>("U1", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, firstOwner.Value!).IsSuccess);
        Assert.True(registry.Register<string, string>("U2", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, secondOwner.Value!).IsSuccess);

        // The owner directory is the product adapter to the same registry.
        var directory = new LogicalUnitRegistryAddressedCorrectionDirectory<string>(registry);

        // The training and publication writer of this check.
        var writer = new Q12NativeTrainingWriter(registry, lessons, Query);

        // The folder of durable application marks. This check has its own so as not to disturb the others.
        var journalRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-answered-delivery-journal",
            $"case-u2-{Guid.NewGuid():N}");

        // The existing coordinator of addressed correction. It is NOT rewritten by this check.
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The output ledger: it is the transferred path from an ordinary output to the coordinator.
        var ledger = new KnnAnsweredDeliveryLedger<string>(directory, coordinator);

        try
        {
            // The flags of the run include the choice of a trained unit: this is the ordinary product path.
            var flags = new LogicalExecutionFlags { UseLearnedUnitWhenAvailable = true };

            // THE ORDINARY PATH, part one: the recipient is chosen by the product flow factory and not by the test.
            var factory = new GeneratedCapabilityFlowFactory(
                "4",
                "4.1",
                "Backend Services",
                ["software-development"],
                ["IMPLEMENT"],
                DomainTag,
                Query,
                ledger);

            // The factory assembles the flow from the same registry in which both recipients live.
            var created = factory.Create(new LogicalFlowFactoryRequest(
                RunId,
                flags,
                registry,
                new Dictionary<string, object>(StringComparer.Ordinal)));
            Assert.True(created.IsSuccess, created.ErrorMessage);

            // The assembled flow must be a flow of the trained capability and not the fallback path:
            // otherwise the answer would not come from a trained recipient, and the check would mean nothing.
            var flow = Assert.IsType<GeneratedCapabilityFlow>(created.Value!);

            // THE ORDINARY PATH, part two: the answer is output by calling the flow and NOT by a direct call
            // of the coordinator of addressed correction.
            var served = await flow.ExecuteAsync(new LogicalFlowRequest<string>(
                RunId,
                FlowId,
                "generated-capability-q12",
                Query,
                flags,
                new Dictionary<string, object>(StringComparer.Ordinal)));
            Assert.True(served.IsSuccess, served.ErrorMessage);

            // The output point remembered the output: the flag is visible in the metrics of the run itself.
            Assert.Equal(bool.TrueString, served.Value!.Metrics["answered_delivery_recorded"]);

            // The recorded chosen recipient is the second owner: it is its answer that the user saw.
            Assert.Equal("U2", served.Value.Metrics["answered_delivery_owner_id"]);

            // The same chosen recipient is named by the ordinary output metric too.
            Assert.Equal("U2", served.Value.Metrics["retrieval_unit_id"]);

            // The identity of EXACTLY THIS output is returned to the caller: the confirmation is addressed
            // by it and not by the flow identity. Earlier the flow identity stood here, and with two outputs
            // of one run it pointed at the last of them.
            var deliveryId = served.Value.Metrics["answered_delivery_id"];
            Assert.False(string.IsNullOrWhiteSpace(deliveryId));

            // The answers of both recipients BEFORE the correction are read by the ordinary registry path.
            var secondBefore = await AnswerOf(directory, "U2", flags);
            var firstBefore = await AnswerOf(directory, "U1", flags);

            // The frozen expectations of the basis experiment before the correction.
            Assert.Equal("archive", secondBefore);
            Assert.Equal("review", firstBefore);

            // The confirmed correction comes BY THIS OUTPUT and goes into the existing coordinator.
            var receipt = await ledger.ApplyConfirmedCorrectionAsync(
                RunId,
                deliveryId,
                "fb-case-U2",
                "U2-R1",
                "archive then notify");
            Assert.True(receipt.IsSuccess, receipt.ErrorMessage);

            // The receipt names the chosen recipient and not the neighbour.
            Assert.Equal("U2", receipt.Value!.UnitId);
            Assert.Equal(DomainTag, receipt.Value.DomainTag);

            // The training happened exactly once and received the ACTUAL object of the chosen owner.
            Assert.Equal(1, writer.TrainCallCount);
            Assert.Same(secondOwner.Value, writer.SelectedUnitPassedToTraining);

            // Now we address BOTH recipients again by the ordinary registry path.
            var secondAfter = await AnswerOf(directory, "U2", flags);
            var firstAfter = await AnswerOf(directory, "U1", flags);

            // The first of three: the lesson is ACTUALLY applied, the original action is supplemented with "notify".
            Assert.Equal("archive then notify", secondAfter);
            Assert.NotEqual(secondBefore, secondAfter);

            // The second of three: the FOREIGN recipient did not change by a single character.
            Assert.Equal("review", firstAfter);
            Assert.Equal(firstBefore, firstAfter);

            // The third of three: its own restored answer is in place, so the owner's memory is not lost,
            // it still answers the same query.
            Assert.False(string.IsNullOrWhiteSpace(secondAfter));

            // The observations are saved as evidence in the project tree.
            WriteObservedEvidence(
                selectedOwnerId: served.Value.Metrics["answered_delivery_owner_id"],
                secondBefore: secondBefore,
                secondAfter: secondAfter,
                firstBefore: firstBefore,
                firstAfter: firstAfter,
                receiptUnitId: receipt.Value.UnitId,
                receiptPublishedVersion: receipt.Value.PublishedVersion,
                servedThroughOrdinaryPath: flow.GetType().Name,
                trainCallCount: writer.TrainCallCount);
        }
        finally
        {
            // The check cleans up the folder of its marks after itself.
            if (Directory.Exists(journalRoot))
                Directory.Delete(journalRoot, recursive: true);
        }
    }

    // The identity of the user's feedback in the scenario of two outputs of one run.
    private const string TwoDeliveriesFeedbackId = "fb-first-of-two-deliveries";

    // The assigned directory of observations of the scenario of two outputs. The former attempt is not overwritten:
    // the evidence sink itself redirects the run if this directory is already published or occupied.
    // Attempt 0002 is left as a historical one: its observations were recorded by a run before the check of the
    // training example was strengthened. The new observation is written into a free attempt and not over the former one.
    private const string TwoDeliveriesEvidenceAttempt = "attempt-0003";

    // A knowingly DIFFERENT fallback query text for the composition of the check.
    //
    // Why it is needed. If the composition of the check and the output material carry the same text, a substitution
    // of the source is unnoticeable: a lesson assembled from the writer's fallback text would match the lesson
    // assembled from the output material, and the check would stay green. With a different text such
    // a substitution is visible at once in the training example itself.
    private const string FixtureFallbackQuery = "запасной текст оснастки: в уроке его быть не должно";

    // THE DISCRIMINATING SCENARIO: two outputs in one run of one flow, the FIRST one is corrected.
    //
    // What is checked here, in human terms. The user received an answer twice within one and
    // the same run of one and the same flow: first the first recipient answered, then the second one.
    // Then the user confirmed a correction of the FIRST answer and not of the last one. The check looks at
    // whether the first output kept its own distinguishable record and whether the lesson reached precisely the first
    // recipient without touching the second one.
    //
    // Why the actual answers of both units are checked and not the number of calls to the writer. If
    // the writer writes nothing, the number of calls and the recipient identity in the receipt can still
    // stay right. Whose lesson was remembered is shown only by the answer to the same familiar
    // query, read by the ordinary registry path.
    [Fact]
    public async Task Исправление_первой_из_двух_выдач_одного_запуска_доходит_только_до_её_получателя()
    {
        // The product unit registry: one and the same for reading the owners and for the publication.
        var registry = new InMemoryLogicalUnitRegistry();

        // The set of lessons of each recipient before the correction: one lesson per owner.
        var lessons = new Dictionary<string, List<LogicalKnnTrainingExample<string, string>>>(StringComparer.Ordinal)
        {
            ["U1"] = [new LogicalKnnTrainingExample<string, string>("U1-R1", Query, "review", [], [DomainTag], ["evidence:U1-R1"])],
            ["U2"] = [new LogicalKnnTrainingExample<string, string>("U2-R1", Query, "archive", [], [DomainTag], ["evidence:U2-R1"])]
        };

        // Native training of the first recipient: to the same query it answers "review".
        var firstOwner = KnnLogicalUnit<string, string>.Train("U1", Role, DomainTag, lessons["U1"], text => text);
        Assert.True(firstOwner.IsSuccess, firstOwner.ErrorMessage);

        // Native training of the second recipient: to the same query it answers "archive".
        var secondOwner = KnnLogicalUnit<string, string>.Train("U2", Role, DomainTag, lessons["U2"], text => text);
        Assert.True(secondOwner.IsSuccess, secondOwner.ErrorMessage);

        // At first ONLY the first recipient is registered: it is its answer that the user will see in
        // the first output, because the ordinary output path takes the last one registered.
        Assert.True(registry.Register<string, string>("U1", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, firstOwner.Value!).IsSuccess);

        // The owner directory is the product adapter to the same registry.
        var directory = new LogicalUnitRegistryAddressedCorrectionDirectory<string>(registry);

        // The training and publication writer of this check receives a knowingly DIFFERENT fallback
        // query text: this way it is visible that the corrected lesson is assembled from the output material and not from it.
        var writer = new Q12NativeTrainingWriter(registry, lessons, FixtureFallbackQuery);

        // The folder of durable application marks. This scenario has its own so as not to disturb the others.
        var journalRoot = Path.Combine(
            Path.GetTempPath(),
            "llm-q12-two-deliveries-journal",
            $"first-of-two-{Guid.NewGuid():N}");

        // The existing coordinator of addressed correction. It is NOT rewritten by this check.
        var coordinator = new KnnAddressedCorrectionCoordinator<string>(directory, writer, journalRoot);

        // The output ledger: it is the path from an ordinary output to the coordinator.
        var ledger = new KnnAnsweredDeliveryLedger<string>(directory, coordinator);

        try
        {
            // The flags of the run include the choice of a trained unit: this is the ordinary product path.
            var flags = new LogicalExecutionFlags { UseLearnedUnitWhenAvailable = true };

            // The flow factory is one for both requests: the run and the flow identity of the outputs coincide.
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
            var firstServed = await ServeOneDelivery(factory, registry, flags);

            // It was precisely the first recipient that answered: this is visible by the ordinary output metric too.
            Assert.Equal("U1", firstServed.Metrics["retrieval_unit_id"]);
            Assert.Equal("U1", firstServed.Metrics["answered_delivery_owner_id"]);

            // The first output must have ITS OWN identity returned to the caller.
            Assert.True(
                firstServed.Metrics.TryGetValue("answered_delivery_id", out var firstDeliveryId),
                "Первая выдача не вернула вызывающей стороне своего опознания: в показателях " +
                "прогона нет строки опознания выдачи, поэтому исправить именно эту выдачу нечем.");
            Assert.False(string.IsNullOrWhiteSpace(firstDeliveryId));

            // The second recipient is published by an ordinary registration AFTER the first output, so
            // the ordinary output path will now choose precisely it.
            Assert.True(registry.Register<string, string>("U2", Role, DomainTag, "1.0.0", LogicalUnitTrustState.Trusted, true, secondOwner.Value!).IsSuccess);

            // OUTPUT TWO: the same run, the same flow identity, but the second recipient answers.
            var secondServed = await ServeOneDelivery(factory, registry, flags);

            // The answer was given by the second recipient.
            Assert.Equal("U2", secondServed.Metrics["retrieval_unit_id"]);
            Assert.Equal("U2", secondServed.Metrics["answered_delivery_owner_id"]);

            // And the second output has its own identity too.
            Assert.True(
                secondServed.Metrics.TryGetValue("answered_delivery_id", out var secondDeliveryId),
                "Вторая выдача не вернула вызывающей стороне своего опознания.");

            // Two outputs of one run of one flow must differ in identity.
            Assert.NotEqual(firstDeliveryId, secondDeliveryId);

            // THE FIRST record is not lost because of the second one: both outputs are read from the ledger by their own identities.
            var foundFirst = ledger.FindDelivery(RunId, firstDeliveryId!);
            Assert.True(foundFirst.IsSuccess, foundFirst.ErrorMessage);
            Assert.Equal("U1", foundFirst.Value!.Owner.UnitId);

            var foundSecond = ledger.FindDelivery(RunId, secondDeliveryId!);
            Assert.True(foundSecond.IsSuccess, foundSecond.ErrorMessage);
            Assert.Equal("U2", foundSecond.Value!.Owner.UnitId);

            // The unit's raw answer and the text actually shown to the user are stored SEPARATELY:
            // the first is needed by the trainer, the second for the confirmation by the user.
            Assert.Equal("review", foundFirst.Value.UnitAnswer);
            Assert.Equal(firstServed.FinalHumanResult, foundFirst.Value.ShownText);
            Assert.NotEqual(foundFirst.Value.UnitAnswer, foundFirst.Value.ShownText);

            // The record also holds the question that the unit ACTUALLY answered.
            //
            // Why it is not the user's raw input here. The ordinary output path first
            // brings the input to the canonical form and queries the unit already with this text. The writer
            // assembles the corrected lesson as an answer to the same question, so the record must hold
            // precisely the canonicalised text: a lesson recorded for the raw input would not be found on the next
            // ordinary request, because such a text does not reach the unit.
            //
            // The expectation is computed by the same product canonicalisation as at the output point and
            // is compared EXACTLY: there is neither trimming nor a "contains" comparison here.
            var askedQuestion = new SemanticTeachingPromptCompiler().Compile(Query);
            Assert.True(askedQuestion.IsSuccess, askedQuestion.ErrorMessage);
            Assert.Equal(askedQuestion.Value!.CanonicalText, foundFirst.Value.OriginalQuery);

            // The literal side of the same pair: what lies in the record is NOT the user's raw input.
            //
            // Why precisely it is needed. The equality above computes both sides by one and the same product
            // canonicalisation, so by itself it is self-confirming: with any behaviour of the
            // canonicalisation it will hold. This comparison is tied to a literal string of the check and
            // will therefore fail if the raw input is put into the record. The correctness of the
            // canonicalisation itself is not part of this piece of work and is not proven here.
            Assert.NotEqual(Query, foundFirst.Value.OriginalQuery);

            // The answers of both recipients BEFORE the correction are read by the ordinary registry path.
            var firstBefore = await AnswerOf(directory, "U1", flags);
            var secondBefore = await AnswerOf(directory, "U2", flags);

            // The expectations before the correction, declared in advance.
            Assert.Equal("review", firstBefore);
            Assert.Equal("archive", secondBefore);

            // The FIRST output is confirmed, the one that was before the last.
            var receipt = await ledger.ApplyConfirmedCorrectionAsync(
                RunId,
                firstDeliveryId!,
                TwoDeliveriesFeedbackId,
                "U1-R1",
                "review then sign");
            Assert.True(receipt.IsSuccess, receipt.ErrorMessage);

            // The receipt names the first recipient and not the last one that answered.
            Assert.Equal("U1", receipt.Value!.UnitId);
            Assert.Equal(DomainTag, receipt.Value.DomainTag);

            // Now we address BOTH recipients again by the ordinary registry path.
            var firstAfter = await AnswerOf(directory, "U1", flags);
            var secondAfter = await AnswerOf(directory, "U2", flags);

            // The first of three: the lesson is applied PRECISELY to the first recipient.
            Assert.Equal("review then sign", firstAfter);
            Assert.NotEqual(firstBefore, firstAfter);

            // The second of three: the second recipient did not change by a single character.
            Assert.Equal("archive", secondAfter);
            Assert.Equal(secondBefore, secondAfter);

            // The third of three: the training happened exactly once and received the ACTUAL object
            // of the first recipient. This is a supporting proof of addressing and not a replacement for the
            // comparison of the answers above.
            Assert.Equal(1, writer.TrainCallCount);
            Assert.Same(firstOwner.Value, writer.SelectedUnitPassedToTraining);

            // THE MAIN PROOF OF THE REQUIREMENT "the receipt reaches the lesson writer": the question
            // inside the training example actually handed over for training is taken from the material of this
            // output and not from the writer's fallback text.
            //
            // Why the value in the lesson is checked and not the input receipt. The writer could accept
            // the output material and still assemble the lesson from its own field; then the comparison of the input would stay
            // green, while a foreign question would get into the unit's memory. The fallback text here is knowingly
            // different, so such a substitution is visible.
            Assert.Equal(askedQuestion.Value.CanonicalText, writer.QueryInsideLessonPassedToTraining);
            Assert.NotEqual(FixtureFallbackQuery, writer.QueryInsideLessonPassedToTraining);
            Assert.NotEqual(writer.DeclaredQueryOfFixture, writer.QueryInsideLessonPassedToTraining);

            // The same receipt reached the writer at the input too: the question and the unit's former RAW answer.
            Assert.Equal(askedQuestion.Value.CanonicalText, writer.OriginalQueryReceivedFromDelivery);
            Assert.Equal("review", writer.UnitAnswerReceivedFromDelivery);

            // The observations are saved through the shared evidence sink into a free attempt
            // directory: the former published observations are not overwritten.
            WriteTwoDeliveriesObservedValues(
                firstDeliveryId!,
                secondDeliveryId!,
                foundFirst.Value.OriginalQuery,
                foundFirst.Value.UnitAnswer,
                foundFirst.Value.ShownText,
                firstBefore,
                firstAfter,
                secondBefore,
                secondAfter,
                receipt.Value.UnitId,
                receipt.Value.PublishedVersion,
                writer.TrainCallCount);
        }
        finally
        {
            // The folder of marks of this scenario is cleaned up after itself.
            if (Directory.Exists(journalRoot))
                Directory.Delete(journalRoot, recursive: true);
        }
    }

    // Output an answer ONCE by the ordinary product path: the flow is assembled by the product factory, and
    // it is also what chooses the recipient, not the check. The run and the flow identity of all the outputs of this
    // scenario are the same: this is exactly what used to make the ledger records collide.
    private static async Task<LogicalFlowResult> ServeOneDelivery(
        GeneratedCapabilityFlowFactory factory,
        InMemoryLogicalUnitRegistry registry,
        LogicalExecutionFlags flags)
    {
        // The factory assembles the flow from the same registry in which the recipients live.
        var created = factory.Create(new LogicalFlowFactoryRequest(
            RunId,
            flags,
            registry,
            new Dictionary<string, object>(StringComparer.Ordinal)));
        Assert.True(created.IsSuccess, created.ErrorMessage);

        // The assembled flow must be a flow of the trained capability and not the fallback path.
        var flow = Assert.IsType<GeneratedCapabilityFlow>(created.Value!);

        // The answer is output by calling the flow and NOT by a direct call of the correction coordinator.
        var served = await flow.ExecuteAsync(new LogicalFlowRequest<string>(
            RunId,
            FlowId,
            "generated-capability-q12",
            Query,
            flags,
            new Dictionary<string, object>(StringComparer.Ordinal)));
        Assert.True(served.IsSuccess, served.ErrorMessage);

        // What goes out is the result of the run: it has both the output metrics and the text shown.
        return served.Value!;
    }

    // Address one recipient by the ordinary path: reading the last version of the owner from the registry
    // by its identity and an ordinary call of its answer.
    private static async Task<string> AnswerOf(
        LogicalUnitRegistryAddressedCorrectionDirectory<string> directory,
        string unitId,
        LogicalExecutionFlags flags)
    {
        // The owner is read by the same product path by which the coordinator reads it.
        var resolved = directory.ResolveLatestOwnerById(unitId);
        Assert.True(resolved.IsSuccess, resolved.ErrorMessage);

        // The answer is requested with the ordinary envelope of a unit request.
        var answered = await resolved.Value!.Unit.ExecuteAsync(new LogicalUnitRequest<string>(
            RunId,
            unitId,
            Role,
            DomainTag,
            Query,
            flags,
            new Dictionary<string, object>(StringComparer.Ordinal)));
        Assert.True(answered.IsSuccess, answered.ErrorMessage);

        // What goes out is the actual answer of the recipient.
        return answered.Value!.Output;
    }

    // Save the observed values of the scenario of two outputs through the SHARED evidence sink.
    //
    // Why not a direct file write. A direct write into the assigned directory silently overwrites the already
    // published observation of the former attempt. The sink first asks the repository whether it tracks
    // files inside the assigned directory, and with a published or occupied directory it visibly
    // redirects the run into a fresh test results directory. So the former observations stay
    // intact, while the write location of this run is visible to a human in the output of the check.
    private static void WriteTwoDeliveriesObservedValues(
        string firstDeliveryId,
        string secondDeliveryId,
        string firstOriginalQuery,
        string firstUnitAnswer,
        string firstShownText,
        string firstBefore,
        string firstAfter,
        string secondBefore,
        string secondAfter,
        string receiptUnitId,
        string receiptPublishedVersion,
        int trainCallCount)
    {
        // The root of the working copy is looked for upwards from the build directory: there is no hard-coded path in the check.
        var root = FindWorkingCopyRoot();

        // Without a found root the observation is not written, but the check does not fail because of this either.
        if (root is null)
            return;

        // The assigned directory of observations of precisely this scenario.
        var declared = Path.Combine(
            root,
            "artifacts",
            "fbe",
            "Q12-ADDRESSED-DELIVERY",
            TwoDeliveriesEvidenceAttempt);

        // The attempt scope claims the write directory at once and closes the attempt on release.
        using var attempt = new ExperimentAttemptScope(
            root,
            declared,
            nameof(Q12AnsweredDeliveryCorrectionTests) + "-two-deliveries");

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона: две выдачи одного запуска, исправляется первая",
            string.Empty,
            "путь выдачи: поток обученной способности, собранный продуктовой фабрикой дважды",
            "запуск и опознание потока у обеих выдач одинаковые",
            string.Empty,
            $"опознание первой выдачи: {firstDeliveryId}",
            $"опознание второй выдачи: {secondDeliveryId}",
            "опознания двух выдач различаются: " +
                (!string.Equals(firstDeliveryId, secondDeliveryId, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            "первая выдача, вопрос, на который ответила единица (первые 60 знаков): " +
                (firstOriginalQuery.Length > 60 ? firstOriginalQuery[..60] : firstOriginalQuery),
            $"первая выдача, сырой ответ единицы: {firstUnitAnswer}",
            "первая выдача, показанный пользователю текст (первая строка): " +
                firstShownText.Split('\n')[0].TrimEnd('\r'),
            "сырой ответ и показанный текст различаются: " +
                (!string.Equals(firstUnitAnswer, firstShownText, StringComparison.Ordinal) ? "да" : "НЕТ"),
            string.Empty,
            $"получатель первой выдачи, ответ ДО исправления: {firstBefore}",
            $"получатель первой выдачи, ответ ПОСЛЕ исправления: {firstAfter}",
            $"получатель второй выдачи, ответ ДО исправления: {secondBefore}",
            $"получатель второй выдачи, ответ ПОСЛЕ исправления: {secondAfter}",
            string.Empty,
            $"квитанция координатора, владелец: {receiptUnitId}",
            $"квитанция координатора, опубликованная версия: {receiptPublishedVersion}",
            $"обучений исправленного кандидата: {trainCallCount}",
            string.Empty,
            "Урок применён к получателю ПЕРВОЙ выдачи: " +
                (!string.Equals(firstBefore, firstAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "Получатель второй выдачи не изменился: " +
                (string.Equals(secondBefore, secondAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
        };

        // The text is assembled with line breaks of the LF kind and ends with a line break: this is the evidence format.
        attempt.Evidence.WriteTextExactly(
            "03-observed-two-deliveries.md",
            string.Join('\n', lines) + '\n');
    }

    // Find the root of the working copy: the directory that holds both the capability training project and the evidence.
    private static string? FindWorkingCopyRoot()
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

    // Save the observed values as evidence next to the declared expectations.
    private static void WriteObservedEvidence(
        string selectedOwnerId,
        string secondBefore,
        string secondAfter,
        string firstBefore,
        string firstAfter,
        string receiptUnitId,
        string receiptPublishedVersion,
        string servedThroughOrdinaryPath,
        int trainCallCount)
    {
        // The root of the tree is looked for upwards from the build directory: there is no hard-coded path in the check.
        var root = new DirectoryInfo(AppContext.BaseDirectory);

        // The root is the directory that holds both the capability training project and the evidence.
        while (root is not null &&
               !(Directory.Exists(Path.Combine(root.FullName, "18.CapabilityTraining")) &&
                 Directory.Exists(Path.Combine(root.FullName, "artifacts"))))
            root = root.Parent;

        // Without a found root the evidence is not written, but the check does not fail because of this either.
        if (root is null)
            return;

        // The exact evidence directory of this work order.
        var evidenceDirectory = Path.Combine(
            root.FullName,
            "artifacts",
            "fbe",
            "Q12-ADDRESSED-DELIVERY",
            "attempt-0001");

        // The directory is created if it does not exist yet.
        Directory.CreateDirectory(evidenceDirectory);

        // The observations are written as simple lines "name: value" so that a human can read them.
        var lines = new[]
        {
            "# Наблюдённые значения прогона одного случая (case-U2 опыта P11101)",
            string.Empty,
            $"путь выдачи (собранный продуктовой фабрикой поток): {servedThroughOrdinaryPath}",
            $"выбранный получатель, записанный точкой выдачи: {selectedOwnerId}",
            string.Empty,
            $"получатель U2, ответ ДО исправления: {secondBefore}",
            $"получатель U2, ответ ПОСЛЕ исправления: {secondAfter}",
            $"получатель U1, ответ ДО исправления: {firstBefore}",
            $"получатель U1, ответ ПОСЛЕ исправления: {firstAfter}",
            string.Empty,
            $"квитанция координатора, владелец: {receiptUnitId}",
            $"квитанция координатора, опубликованная версия: {receiptPublishedVersion}",
            $"обучений исправленного кандидата: {trainCallCount}",
            string.Empty,
            "Чужой получатель не изменился: " + (string.Equals(firstBefore, firstAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "Урок фактически применён: " + (!string.Equals(secondBefore, secondAfter, StringComparison.Ordinal) ? "да" : "НЕТ"),
            "Свой восстановленный ответ на месте: " + (!string.IsNullOrWhiteSpace(secondAfter) ? "да" : "НЕТ")
        };

        // The observations file is put next to the expectations declared in advance.
        File.WriteAllLines(Path.Combine(evidenceDirectory, "04-observed-run-values.md"), lines);
    }
}
