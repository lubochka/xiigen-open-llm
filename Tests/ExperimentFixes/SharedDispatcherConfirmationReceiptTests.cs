// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// One request of the common dispatcher: the shown familiar translation and the delivered task text
// become a receipt of the existing confirmation owner. There is no training at this transition.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using OrchestratorModel.Logical;
using ProductHost.LearnedDomainServing;
using ProjectWikiDomain;
using TranslationDomain;
using Xunit;

public sealed class SharedDispatcherConfirmationReceiptTests
{
    // The wording chooses the topic. It must not get into the receipt: it is not the task text.
    private const string TopicSelectionPrompt = "translate a Russian greeting into English please";

    // A familiar row of the saved translator. It is taken from the accepted set and not made up.
    private const string FamiliarRowId = "product-b001-001";

    // The mark of a fallback answer. If it is there, this is not a saved familiar translation.
    private const string BootstrapFallbackMark = ":BOOTSTRAP]";

    // The right answer of the confirmation. It is knowingly different from the shown one, otherwise the training pair
    // degenerates and the immutability of the versions stops being a protection.
    private const string CorrectedAnswerDifferentFromShown =
        "Hi there! I have just joined, what is your line of work?";

    // The second familiar row is taken with ANOTHER direction: the lesson address is made up of the
    // executor of the direction and of the topic, so the two outputs get different addresses.
    private const string SecondFamiliarRowIdOtherDirection = "product-b001-016";

    [Fact(Timeout = 600_000)]
    public async Task SharedDispatcherConfirmationReceipt_FromShownAnswerAndDeliveredTaskInput()
    {
        // The repository root: the paths of the saved state are counted from it.
        var repositoryRoot = FindRepositoryRoot();

        // The memory of topic selection is already saved. This transition does not train it.
        var selectorPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "topic-translation-selector.checkpoint.json");

        // The translator state is already saved. It is loaded twice: the owner and a foreign machine.
        var translationPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "translation.checkpoint.json");

        // Without these files there is nowhere to take a familiar translation from, and training instead is forbidden.
        Assert.True(File.Exists(selectorPath), $"нет сохранённой памяти выбора темы: {selectorPath}");
        Assert.True(File.Exists(translationPath), $"нет сохранённого переводчика: {translationPath}");

        // The memory of topic selection is read from disk.
        var selectorLoad = await OrchestrationPlanMachine.LoadCheckpointAsync(selectorPath);
        Assert.True(selectorLoad.IsSuccess, selectorLoad.ErrorMessage);
        var selector = selectorLoad.Value!.Machine;

        // The machine that will show the familiar translation.
        var issuingLoad = await TranslationMachine.LoadCheckpointAsync(translationPath);
        Assert.True(issuingLoad.IsSuccess, issuingLoad.ErrorMessage);
        var issuingMachine = issuingLoad.Value!.Machine;

        // The second load of the same file is another instance of the same version.
        var foreignLoad = await TranslationMachine.LoadCheckpointAsync(translationPath);
        Assert.True(foreignLoad.IsSuccess, foreignLoad.ErrorMessage);
        var foreignMachine = foreignLoad.Value!.Machine;

        // These are different objects. A matching version does not make them the owner.
        Assert.False(ReferenceEquals(issuingMachine, foreignMachine));
        Assert.Equal(issuingMachine.CurrentStateVersion, foreignMachine.CurrentStateVersion);

        // The versions before the only request. After the refusal they must stay the same.
        var issuingVersionBefore = issuingMachine.CurrentStateVersion;
        var foreignVersionBefore = foreignMachine.CurrentStateVersion;

        // The familiar row is read from the accepted set. No new batch is built from it.
        var rows = TranslationStructuredBatchBuilder.ParseJsonl(File.ReadAllText(Path.Combine(
            repositoryRoot,
            "27.TranslationDomain", "TrainingData",
            "product-prompt-b001-all-directions-train-ready.jsonl")));
        var familiar = Assert.Single(rows, row => string.Equals(row.Id, FamiliarRowId, StringComparison.Ordinal));
        var deliveredTaskInput = familiar.ASide;

        // The adapter is the same product one with which the composition supplies a real machine.
        var translationRecipient = LearnedDomainMachineRecipient<TranslationDomain>.Create(issuingMachine);
        Assert.True(translationRecipient.IsSuccess, translationRecipient.ErrorMessage);

        // A catalog of two rows. There is one recipient in the composition: the machine that will show the answer.
        var catalog = LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection();
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            LearnedDomainServingCompositionRoot.CreateSessionStateAbsentStorage(),
            selector,
            catalog,
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    translationRecipient.Value!)
            });
        Assert.True(assistant.IsSuccess, assistant.ErrorMessage);

        // One request. The wording chooses the topic, while the translator receives the task text.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            TopicSelectionPrompt,
            deliveredTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["source_language"] = "ru",
                ["target_language"] = "en",
                ["topic_domain"] = "general"
            }));
        Assert.True(run.IsSuccess, run.ErrorMessage);

        // The shown answer is what the dispatcher returned, and it is a saved familiar translation.
        var shownAnswer = run.Value!.FinalHumanResult;
        Assert.False(string.IsNullOrWhiteSpace(shownAnswer));
        Assert.DoesNotContain(BootstrapFallbackMark, shownAnswer);
        Assert.Equal(familiar.Chosen, shownAnswer);
        Assert.NotEqual(TopicSelectionPrompt, shownAnswer);

        // The delivered task text is visible in the metrics of the answer and does not equal the topic wording.
        Assert.Equal(
            deliveredTaskInput,
            run.Value.Metrics[LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey]);
        Assert.NotEqual(
            TopicSelectionPrompt,
            run.Value.Metrics[LearnedPromptDomainDispatchFlow.DeliveredTaskInputMetricKey]);

        // The owner is the existing handler of this entry, and it received the output identifier.
        var owner = assistant.Value.SharedDispatcherConfirmation;
        var deliveryId = assistant.Value.SharedDispatcherConfirmationDeliveryId;
        Assert.False(string.IsNullOrWhiteSpace(deliveryId));

        // The receipt is read from the owner. This call does not teach the machine.
        var receiptResult = owner.ReadShownReceipt(deliveryId!);
        Assert.True(receiptResult.IsSuccess, receiptResult.ErrorMessage);
        var receipt = receiptResult.Value!;

        // The lesson address is the delivered task text and not the wording that chose the topic.
        Assert.Equal(deliveredTaskInput, receipt.OriginalRequest);
        Assert.NotEqual(TopicSelectionPrompt, receipt.OriginalRequest);

        // The rejected side is the answer actually shown.
        Assert.Equal(shownAnswer, receipt.ShownAnswer);

        // The direction, the topic and the version are taken from the metrics of this output.
        Assert.Equal(
            run.Value.Metrics[TranslationIssuedAnswerReceipt.DirectionMetricKey],
            receipt.Direction.ToString());
        Assert.Equal(
            run.Value.Metrics[TranslationIssuedAnswerReceipt.TopicMetricKey],
            receipt.TopicDomain);
        Assert.Equal(
            run.Value.Metrics[TranslationMachine.StateVersionMetricKey],
            receipt.ReceiverStateVersion.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(issuingVersionBefore, receipt.ReceiverStateVersion);

        // The confirmation is presented to another machine of the same version, and the corrected answer differs from the shown one.
        var refused = await owner.ConfirmCorrectedAnswerAsync(
            foreignMachine,
            deliveryId!,
            new TranslationOrdinaryConfirmation(
                CorrectedAnswerDifferentFromShown,
                new[] { "greeting" },
                "TRANSLATE_OP",
                0.5,
                "чужая машина не должна дойти до записи урока",
                "English greeting",
                Array.Empty<string>()),
            "shared-dispatcher-foreign-machine");

        // The existing comparison of the instance identity refuses before the write.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            TranslationOrdinaryConfirmationApplication.ReceiverIsNotTheIssuingMachineErrorCode,
            refused.ErrorCode);

        // Neither the owner nor the foreign machine changed the version: there were no training calls at this transition.
        Assert.Equal(issuingVersionBefore, issuingMachine.CurrentStateVersion);
        Assert.Equal(foreignVersionBefore, foreignMachine.CurrentStateVersion);
    }

    // This check closes a named remainder of the card: the confirmation of a corrected answer
    // reaches the existing owner THROUGH the product method of the same common entry and not
    // by a direct call of the owner from a test file.
    //
    // Why a refusal is expected here and not an accepted lesson. The card permits exactly one familiar
    // translation from a ready state and the building of a receipt, and directly requires zero trainings. So
    // the confirmation is presented to a FOREIGN machine of the same version: the owner refuses before the lesson is written.
    // It is precisely this refusal that proves the route. The code "the recipient is not the machine that gave out the answer"
    // can be returned by the owner ONLY after it has found the receipt by the named output
    // identifier: the search in its catalog stands in the code before the comparison of the machine.
    //
    // The output is named by the caller with an opaque identifier, and a string that was sent in
    // does not become authoritative: this is checked right here by a separate call with an unknown
    // identifier, which is rejected by the owner itself.
    [Fact(Timeout = 600_000)]
    public async Task Подтверждение_через_продуктовый_метод_общего_входа_адресовано_названной_выдаче_и_не_учит()
    {
        // The repository root: the paths of the saved state are counted from it.
        var repositoryRoot = FindRepositoryRoot();

        // The memory of topic selection is already saved; this transition does not train it.
        var selectorPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "topic-translation-selector.checkpoint.json");

        // The translator state is already saved; it is loaded twice: the owner and a foreign machine.
        var translationPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "translation.checkpoint.json");

        // Without these files there is nowhere to take a familiar translation from, and training instead is forbidden.
        Assert.True(File.Exists(selectorPath), $"нет сохранённой памяти выбора темы: {selectorPath}");
        Assert.True(File.Exists(translationPath), $"нет сохранённого переводчика: {translationPath}");

        // The memory of topic selection is read from disk.
        var selectorLoad = await OrchestrationPlanMachine.LoadCheckpointAsync(selectorPath);
        Assert.True(selectorLoad.IsSuccess, selectorLoad.ErrorMessage);
        var selector = selectorLoad.Value!.Machine;

        // The machine that will show the familiar translation.
        var issuingLoad = await TranslationMachine.LoadCheckpointAsync(translationPath);
        Assert.True(issuingLoad.IsSuccess, issuingLoad.ErrorMessage);
        var issuingMachine = issuingLoad.Value!.Machine;

        // The second load of the same file is another instance of the same version.
        var foreignLoad = await TranslationMachine.LoadCheckpointAsync(translationPath);
        Assert.True(foreignLoad.IsSuccess, foreignLoad.ErrorMessage);
        var foreignMachine = foreignLoad.Value!.Machine;

        // These are different objects; a matching version does not make them the owner.
        Assert.False(ReferenceEquals(issuingMachine, foreignMachine));

        // The versions before the only request: after the refusal they must stay the same.
        var issuingVersionBefore = issuingMachine.CurrentStateVersion;
        var foreignVersionBefore = foreignMachine.CurrentStateVersion;

        // The familiar row is read from the accepted set; no new batch is built from it.
        var rows = TranslationStructuredBatchBuilder.ParseJsonl(File.ReadAllText(Path.Combine(
            repositoryRoot,
            "27.TranslationDomain", "TrainingData",
            "product-prompt-b001-all-directions-train-ready.jsonl")));
        var familiar = Assert.Single(rows, row => string.Equals(row.Id, FamiliarRowId, StringComparison.Ordinal));
        var deliveredTaskInput = familiar.ASide;

        // The adapter is the same product one with which the composition supplies a real machine.
        var translationRecipient = LearnedDomainMachineRecipient<TranslationDomain>.Create(issuingMachine);
        Assert.True(translationRecipient.IsSuccess, translationRecipient.ErrorMessage);

        // A confirmation record. The right answer is KNOWINGLY DIFFERENT from the shown one: otherwise the pair
        // degenerates into "a correction by itself", and the closing checks of the immutability of the versions
        // stop guarding anything.
        var confirmation = new TranslationOrdinaryConfirmation(
            CorrectedAnswerDifferentFromShown,
            new[] { "greeting" },
            "TRANSLATE_OP",
            0.5,
            "подтверждение через продуктовый метод общего входа",
            "English greeting",
            Array.Empty<string>());

        // The working composition: the same catalog and the same only real recipient.
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            LearnedDomainServingCompositionRoot.CreateSessionStateAbsentStorage(),
            selector,
            LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection(),
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    translationRecipient.Value!)
            });
        Assert.True(assistant.IsSuccess, assistant.ErrorMessage);

        // One ordinary run: the wording chooses the topic, the translator receives the task text.
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            TopicSelectionPrompt,
            deliveredTaskInput,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["source_language"] = "ru",
                ["target_language"] = "en",
                ["topic_domain"] = "general"
            }));
        Assert.True(run.IsSuccess, run.ErrorMessage);

        // A saved familiar translation is shown and not a fallback answer.
        var shownAnswer = run.Value!.FinalHumanResult;
        Assert.DoesNotContain(BootstrapFallbackMark, shownAnswer);
        Assert.Equal(familiar.Chosen, shownAnswer);

        // The right answer and the shown one are really different: the pair is not a degenerate one.
        Assert.NotEqual(CorrectedAnswerDifferentFromShown, shownAnswer);

        // The caller receives the identifier of this output right after the answer is shown.
        var shownDeliveryId = assistant.Value.SharedDispatcherConfirmationDeliveryId;
        Assert.False(string.IsNullOrWhiteSpace(shownDeliveryId));

        // An unknown identifier is rejected by THE OWNER ITSELF: only the owner has the catalog of outputs, and
        // a string that was sent in does not become authoritative.
        var unknownDelivery = await assistant.Value.ConfirmShownTranslationAnswerAsync(
            issuingMachine,
            "delivery-identifier-this-application-never-issued",
            confirmation,
            "shared-dispatcher-product-caller-unknown-delivery");
        Assert.False(unknownDelivery.IsSuccess);
        Assert.Equal(
            TranslationOrdinaryConfirmationApplication.UnknownDeliveryIdErrorCode,
            unknownDelivery.ErrorCode);

        // The confirmation goes THROUGH the product method of the entry, the output is named by its identifier.
        var refusedThroughProductCaller = await assistant.Value.ConfirmShownTranslationAnswerAsync(
            foreignMachine,
            shownDeliveryId!,
            confirmation,
            "shared-dispatcher-product-caller-foreign-machine");

        // A refusal precisely by the instance identity proves the route: the product method reached the
        // owner AND the receipt was found by the named output identifier.
        Assert.False(refusedThroughProductCaller.IsSuccess);
        Assert.Equal(
            TranslationOrdinaryConfirmationApplication.ReceiverIsNotTheIssuingMachineErrorCode,
            refusedThroughProductCaller.ErrorCode);

        // The receipt under the named identifier really relates to the shown answer.
        var receipt = assistant.Value.SharedDispatcherConfirmation.ReadShownReceipt(shownDeliveryId!);
        Assert.True(receipt.IsSuccess, receipt.ErrorMessage);
        Assert.Equal(shownAnswer, receipt.Value!.ShownAnswer);
        Assert.Equal(deliveredTaskInput, receipt.Value.OriginalRequest);

        // There are no training calls on this path: not one of the two machines changed its version.
        Assert.Equal(issuingVersionBefore, issuingMachine.CurrentStateVersion);
        Assert.Equal(foreignVersionBefore, foreignMachine.CurrentStateVersion);
    }

    // This check closes the hole in addressing that the review found: the entry can show SEVERAL
    // translations, while it is not necessarily the last one that is confirmed.
    //
    // Why the hole is possible. The entry's identifier field stores the LAST output and is overwritten on
    // each showing, while the owner accumulates all the outputs in its catalog. The comparison of the machine does not
    // catch this: through both showings ONE AND THE SAME translator instance answers, so the identity
    // matches for both outputs. If one addressed by the entry's field, the confirmation of the first answer
    // would assemble a pair from the second receipt.
    //
    // How this is measured without training. The two showings go in DIFFERENT directions, and the lesson address
    // is made up of the executor of the direction and of the topic, so the two receipts have different addresses.
    // The owner issues the refusal by the machine identity BEFORE the pair is assembled and names in its message the lesson
    // address of PRECISELY THE RECEIPT FOUND. So the message of the refusal is the meter of the addressing, and
    // there is no training on this path in any branch.
    [Fact(Timeout = 600_000)]
    public async Task Подтверждение_первой_из_двух_выдач_адресовано_её_квитанции_а_не_последней()
    {
        // The repository root: the paths of the saved state are counted from it.
        var repositoryRoot = FindRepositoryRoot();

        // The memory of topic selection is already saved; this transition does not train it.
        var selectorPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "topic-translation-selector.checkpoint.json");

        // The translator state is already saved; it is loaded twice: the owner and a foreign machine.
        var translationPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "translation.checkpoint.json");

        // Without these files there is nowhere to take a familiar translation from, and training instead is forbidden.
        Assert.True(File.Exists(selectorPath), $"нет сохранённой памяти выбора темы: {selectorPath}");
        Assert.True(File.Exists(translationPath), $"нет сохранённого переводчика: {translationPath}");

        // The memory of topic selection is read from disk.
        var selectorLoad = await OrchestrationPlanMachine.LoadCheckpointAsync(selectorPath);
        Assert.True(selectorLoad.IsSuccess, selectorLoad.ErrorMessage);
        var selector = selectorLoad.Value!.Machine;

        // One and the same translator instance will answer BOTH showings.
        var issuingLoad = await TranslationMachine.LoadCheckpointAsync(translationPath);
        Assert.True(issuingLoad.IsSuccess, issuingLoad.ErrorMessage);
        var issuingMachine = issuingLoad.Value!.Machine;

        // A foreign machine is needed so that the owner refuses before the pair is assembled and names the address of the receipt.
        var foreignLoad = await TranslationMachine.LoadCheckpointAsync(translationPath);
        Assert.True(foreignLoad.IsSuccess, foreignLoad.ErrorMessage);
        var foreignMachine = foreignLoad.Value!.Machine;

        // The versions before the showings: after the refusal they must stay the same.
        var issuingVersionBefore = issuingMachine.CurrentStateVersion;
        var foreignVersionBefore = foreignMachine.CurrentStateVersion;

        // Both familiar rows are read from the accepted set; no new batch is built from them.
        var rows = TranslationStructuredBatchBuilder.ParseJsonl(File.ReadAllText(Path.Combine(
            repositoryRoot,
            "27.TranslationDomain", "TrainingData",
            "product-prompt-b001-all-directions-train-ready.jsonl")));
        var firstRow = Assert.Single(rows, row => string.Equals(row.Id, FamiliarRowId, StringComparison.Ordinal));
        var secondRow = Assert.Single(
            rows,
            row => string.Equals(row.Id, SecondFamiliarRowIdOtherDirection, StringComparison.Ordinal));

        // The adapter is the same product one with which the composition supplies a real machine.
        var translationRecipient = LearnedDomainMachineRecipient<TranslationDomain>.Create(issuingMachine);
        Assert.True(translationRecipient.IsSuccess, translationRecipient.ErrorMessage);

        // ONE composition is assembled: both showings go through one and the same entry and one owner.
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            LearnedDomainServingCompositionRoot.CreateSessionStateAbsentStorage(),
            selector,
            LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection(),
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    translationRecipient.Value!)
            });
        Assert.True(assistant.IsSuccess, assistant.ErrorMessage);

        // THE FIRST showing: a Russian input, the direction into English.
        var firstRun = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            TopicSelectionPrompt,
            firstRow.ASide,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["source_language"] = "ru",
                ["target_language"] = "en",
                ["topic_domain"] = "general"
            }));
        Assert.True(firstRun.IsSuccess, firstRun.ErrorMessage);

        // The first showing is a saved familiar translation and not a fallback answer.
        Assert.DoesNotContain(BootstrapFallbackMark, firstRun.Value!.FinalHumanResult);
        Assert.Equal(firstRow.Chosen, firstRun.Value.FinalHumanResult);

        // The caller receives the identifier of THE FIRST output right after the first showing.
        var firstDeliveryId = assistant.Value.SharedDispatcherConfirmationDeliveryId;
        Assert.False(string.IsNullOrWhiteSpace(firstDeliveryId));

        // THE SECOND showing: another direction, and so another lesson address.
        var secondRun = await assistant.Value.RunAsync(new LearnedPromptDomainRequest(
            TopicSelectionPrompt,
            secondRow.ASide,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            }));
        Assert.True(secondRun.IsSuccess, secondRun.ErrorMessage);

        // The identifier of THE SECOND output, and it must differ from the first one.
        var secondDeliveryId = assistant.Value.SharedDispatcherConfirmationDeliveryId;
        Assert.False(string.IsNullOrWhiteSpace(secondDeliveryId));
        Assert.NotEqual(firstDeliveryId, secondDeliveryId);

        // Here is the hole: the entry's field stores THE LAST output, that is, the second one. It must not be used
        // for addressing, and the confirmation below names the first output by its own identifier.
        Assert.Equal(secondDeliveryId, assistant.Value.SharedDispatcherConfirmationDeliveryId);

        // Both receipts lie with the owner, and their lesson addresses are DIFFERENT: this is the premise of the measurement.
        var owner = assistant.Value.SharedDispatcherConfirmation;
        var firstReceipt = owner.ReadShownReceipt(firstDeliveryId!);
        Assert.True(firstReceipt.IsSuccess, firstReceipt.ErrorMessage);
        var secondReceipt = owner.ReadShownReceipt(secondDeliveryId!);
        Assert.True(secondReceipt.IsSuccess, secondReceipt.ErrorMessage);
        // The anchor of the addressing: the found receipts have their own delivered task text and their own direction.
        Assert.Equal(firstRow.ASide, firstReceipt.Value!.OriginalRequest);
        Assert.Equal(secondRow.ASide, secondReceipt.Value!.OriginalRequest);
        Assert.Equal(
            firstRun.Value.Metrics[TranslationIssuedAnswerReceipt.DirectionMetricKey],
            firstReceipt.Value.Direction.ToString());
        var firstLessonAddress = firstReceipt.Value.IssuedLessonAddress;
        var secondLessonAddress = secondReceipt.Value!.IssuedLessonAddress;
        Assert.NotEqual(firstLessonAddress, secondLessonAddress);

        // What is confirmed is THE FIRST output, named by its own identifier, through the product method.
        var confirmation = new TranslationOrdinaryConfirmation(
            CorrectedAnswerDifferentFromShown,
            new[] { "greeting" },
            "TRANSLATE_OP",
            0.5,
            "подтверждение первой из двух выдач одного входа",
            "English greeting",
            Array.Empty<string>());
        var refused = await assistant.Value.ConfirmShownTranslationAnswerAsync(
            foreignMachine,
            firstDeliveryId!,
            confirmation,
            "shared-dispatcher-first-of-two-issuances");

        // The owner refuses by the machine identity, before the pair is assembled and before any write.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            TranslationOrdinaryConfirmationApplication.ReceiverIsNotTheIssuingMachineErrorCode,
            refused.ErrorCode);

        // THE MAIN ASSERTION of the addressing reads the owner's RECEIPT itself and not the free text of the refusal:
        // the receipt found by the identifier of THE FIRST output carries the lesson address of the first one and not of the second one.
        var addressedReceipt = owner.ReadShownReceipt(firstDeliveryId!);
        Assert.True(addressedReceipt.IsSuccess, addressedReceipt.ErrorMessage);
        Assert.Equal(firstRow.ASide, addressedReceipt.Value!.OriginalRequest);
        Assert.NotEqual(secondLessonAddress, addressedReceipt.Value.IssuedLessonAddress);

        // The additional comparison by the text of the refusal stays, but it no longer serves as the main proof.
        Assert.Contains(firstLessonAddress, refused.ErrorMessage);
        Assert.DoesNotContain(secondLessonAddress, refused.ErrorMessage);

        // There are no training calls on this path: not one of the two machines changed its version.
        Assert.Equal(issuingVersionBefore, issuingMachine.CurrentStateVersion);
        Assert.Equal(foreignVersionBefore, foreignMachine.CurrentStateVersion);
    }

    // An empty output identifier is a separate refusal branch in the owner, and before this check there was
    // not a single assertion on its code in the whole project. The named reason is important by itself:
    // "the identifier was not passed" and "the identifier is unknown" are different errors of the caller, and
    // they must not be confused in a report. There is no showing here at all: the refusal comes before any work with
    // the catalog of outputs, so there is no training on this path either.
    [Fact(Timeout = 600_000)]
    public async Task Пустой_опознаватель_выдачи_отклонён_именованным_отказом_владельца()
    {
        // The repository root: the paths of the saved state are counted from it.
        var repositoryRoot = FindRepositoryRoot();

        // The memory of topic selection is needed only to assemble the composition; there is nothing to train it with here.
        var selectorPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "topic-translation-selector.checkpoint.json");

        // The translation machine is needed as an ARGUMENT of the confirmation: the owner compares the machine before anything else.
        var translationPath = Path.Combine(
            repositoryRoot,
            "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E",
            "translation-recipient", "translation.checkpoint.json");

        // Without these files the composition cannot be assembled, and replacing them with training is forbidden.
        Assert.True(File.Exists(selectorPath), $"нет сохранённой памяти выбора темы: {selectorPath}");
        Assert.True(File.Exists(translationPath), $"нет сохранённого переводчика: {translationPath}");

        // The memory of topic selection is read from disk.
        var selectorLoad = await OrchestrationPlanMachine.LoadCheckpointAsync(selectorPath);
        Assert.True(selectorLoad.IsSuccess, selectorLoad.ErrorMessage);

        // The translator is read from disk.
        var machineLoad = await TranslationMachine.LoadCheckpointAsync(translationPath);
        Assert.True(machineLoad.IsSuccess, machineLoad.ErrorMessage);
        var machine = machineLoad.Value!.Machine;

        // The version before the call: after the named refusal it must stay the same.
        var versionBefore = machine.CurrentStateVersion;

        // The adapter is the same product one with which the composition supplies a real machine.
        var translationRecipient = LearnedDomainMachineRecipient<TranslationDomain>.Create(machine);
        Assert.True(translationRecipient.IsSuccess, translationRecipient.ErrorMessage);

        // The composition is assembled, but this entry has shown NOT A SINGLE translation.
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            LearnedDomainServingCompositionRoot.CreateSessionStateAbsentStorage(),
            selectorLoad.Value!.Machine,
            LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection(),
            new[]
            {
                new LearnedDomainRecipientRegistration(
                    LearnedDomainTargetCatalog.TranslationBindingId,
                    LearnedDomainTargetCatalog.TranslationDomainTag,
                    LearnedDomainPayloadContract.PlainTaskText,
                    translationRecipient.Value!)
            });
        Assert.True(assistant.IsSuccess, assistant.ErrorMessage);

        // The confirmation is presented with an EMPTY output identifier.
        var refused = await assistant.Value!.ConfirmShownTranslationAnswerAsync(
            machine,
            string.Empty,
            new TranslationOrdinaryConfirmation(
                CorrectedAnswerDifferentFromShown,
                new[] { "greeting" },
                "TRANSLATE_OP",
                0.5,
                "подтверждение без опознавателя выдачи",
                "English greeting",
                Array.Empty<string>()),
            "shared-dispatcher-empty-delivery-identifier");

        // The owner names the reason exactly: the output identifier was not passed.
        Assert.False(refused.IsSuccess);
        Assert.Equal(
            TranslationOrdinaryConfirmationApplication.DeliveryIdRequiredErrorCode,
            refused.ErrorCode);

        // There is no training on this path: the version of the recipient did not change.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);
    }

    // An ordinary run that showed a translation gives the identifier of this output in ITS OWN result:
    // the common property remembers only the last output and is overwritten with simultaneous requests.
    [Fact(Timeout = 600_000)]
    public async Task Опознаватель_показанной_выдачи_приезжает_в_результате_прогона_и_годится_для_подтверждения()
    {
        var fixtures = Path.Combine(FindRepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", "E2E", "translation-recipient");
        var selectorLoad = await OrchestrationPlanMachine.LoadCheckpointAsync(Path.Combine(fixtures, "topic-translation-selector.checkpoint.json"));
        var issuingLoad = await TranslationMachine.LoadCheckpointAsync(Path.Combine(fixtures, "translation.checkpoint.json"));
        Assert.True(selectorLoad.IsSuccess && issuingLoad.IsSuccess, selectorLoad.ErrorMessage + issuingLoad.ErrorMessage);
        var familiar = Assert.Single(
            TranslationStructuredBatchBuilder.ParseJsonl(File.ReadAllText(Path.Combine(FindRepositoryRoot(), "27.TranslationDomain", "TrainingData", "product-prompt-b001-all-directions-train-ready.jsonl"))),
            row => string.Equals(row.Id, FamiliarRowId, StringComparison.Ordinal));
        var recipient = LearnedDomainMachineRecipient<TranslationDomain>.Create(issuingLoad.Value!.Machine);
        Assert.True(recipient.IsSuccess, recipient.ErrorMessage);
        var assistant = LogicalOrchestratorAssistant.CreateWithLearnedDomainDispatch(
            LearnedDomainServingCompositionRoot.CreateSessionStateAbsentStorage(), selectorLoad.Value!.Machine,
            LearnedDomainTargetCatalog.CreateOrchestrationAndTranslationConnection(),
            new[] { new LearnedDomainRecipientRegistration(
                LearnedDomainTargetCatalog.TranslationBindingId, LearnedDomainTargetCatalog.TranslationDomainTag,
                LearnedDomainPayloadContract.PlainTaskText, recipient.Value!) });
        Assert.True(assistant.IsSuccess, assistant.ErrorMessage);
        var run = await assistant.Value!.RunAsync(new LearnedPromptDomainRequest(
            TopicSelectionPrompt, familiar.ASide, new Dictionary<string, string>(StringComparer.Ordinal)
            { ["source_language"] = "ru", ["target_language"] = "en", ["topic_domain"] = "general" }));
        Assert.True(run.IsSuccess, run.ErrorMessage);
        Assert.Equal(familiar.Chosen, run.Value!.FinalHumanResult);
        // In substance: the identifier is in the result, it matched the common property, the confirmation passed.
        Assert.False(string.IsNullOrWhiteSpace(run.Value.ShownDeliveryId));
        Assert.Equal(assistant.Value.SharedDispatcherConfirmationDeliveryId, run.Value.ShownDeliveryId);
        var confirmed = await assistant.Value.ConfirmShownTranslationAnswerAsync(
            issuingLoad.Value!.Machine, run.Value.ShownDeliveryId!, new TranslationOrdinaryConfirmation(
                CorrectedAnswerDifferentFromShown, new[] { "greeting" }, "TRANSLATE_OP", 0.5,
                "подтверждение опознавателем из результата прогона", "English greeting", Array.Empty<string>()),
            "shared-dispatcher-delivery-id-from-run-result");
        Assert.True(confirmed.IsSuccess, confirmed.ErrorMessage);
    }

    // The repository root is looked for upwards from the build directory by the agent file.
    private static string FindRepositoryRoot()
    {
        // The search begins from the directory of the built test assembly.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // The first directory with the agent file is the repository root.
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
                return directory.FullName;

            directory = directory.Parent;
        }

        // Without the root the saved state cannot be found.
        throw new DirectoryNotFoundException("Корень хранилища с файлом AGENTS.md не найден.");
    }
}
