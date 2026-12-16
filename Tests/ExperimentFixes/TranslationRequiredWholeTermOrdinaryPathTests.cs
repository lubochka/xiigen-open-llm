// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The assigned remainder of the transfer queue row "a mandatory word is checked
// whole" (work item 24, the stable name FIX-P56): to close the ORDINARY path
// of the consumer and the path AFTER LOADING the saved state.
//
// How this file differs from its already accepted neighbour. The file
// TranslationRequiredWholeTermLearningTests.cs checks the same rule, but it calls
// the quality verifier directly and assembles the parse of the request as a copy inside the test:
// there the signature of the lesson is a hand-made constant. It names this limit honestly itself
// in its header. The neighbouring file is NOT duplicated and NOT weakened here: it
// stays a check of the direct control and must stay green.
//
// What is checked here, in human terms. The translator has learned that the word "ready"
// must stand in the translation of one phrase, and two words in a row, "is ready",
// in the translation of another. Formerly the presence of a mandatory word was looked for as a piece of text, so
// the knowingly wrong translation "already" passed the check: it has the letters
// "ready" inside it. Now the requirement is looked for as whole words. This file checks that
// it is not a unit taken on its own that behaves this way but the product as a whole: the training goes
// through the public training of the translation machine on a labelled batch, the request goes
// through the public orchestrator, the parse of the source text is computed by the product itself, and
// the state survives a real write to disk and a load by a new machine.
//
// What exactly the whole-word rule permits. The word "already" by itself is not
// forbidden: it contradicts the requirement only where the mandatory word
// "ready" is not next to it. If a separate whole word "ready" stands in the same answer,
// the requirement is fulfilled, and such an answer must be accepted. The fifth row of the panel
// checks exactly this legitimate case: the answer "ReadyFlag already ready"
// is accepted. Therefore there is no blanket ban on the substring "already" over all the answers
// of the run here: it would pin something that the product does not promise, and would turn red
// on a legitimate answer.
//
// Why it is precisely the verifier that takes the decision and not something else. In the ordinary
// direction adapter a candidate is accepted when its confidence is no lower than 0.50
// and the verifier gave "passed", OR when the candidate came from a phrase map and its
// confidence is no lower than 0.85. The training rows here deliberately contain neither phrase
// maps nor word maps, so the executor answers from the exact source memory:
// the identifier "executor-ru_en-exact-source", the confidence 0.93. With such
// an identifier the phrase map bypass is impossible by construction, and the only way left
// to accept the candidate is "passed" from the verifier. Each test below
// asserts separately that the identifier of the answer does NOT end in "-phrase-map":
// this is precisely the evidence field that proves that the bypass did not fire.
//
// What these checks do NOT prove. The quality of training is not measured here at all.
// The whole-word rule is not transferred to the other branches of the verifier: the source
// marker branch and the concept rule branch still use a search for a piece
// of text; these are separate owners. There is no morphology, no Unicode normalisation and no parsing
// of negation here. The load is performed in the same operating system process
// as the write: a separate cold process is not among the permitted commands of this
// work order, and the bytes are checked only through a real file on disk.
namespace LlmFromScratch.Tests;

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using TranslationDomain;

public sealed class TranslationRequiredWholeTermOrdinaryPathTests
{
    // The name of the assignment and the number of the attempt: the evidence path is made up of them.
    private const string FixId = "FIX-P56";
    private const string AttemptId = "attempt-0001";

    // The corpus source of the training rows of this acceptance.
    private const string SourceId = "fix-p56-ordinary-path-v1";

    // The source language and the target language of an ordinary request: the direction Russian→English.
    private const string SourceLanguage = "ru";
    private const string TargetLanguage = "en";

    // The topics of the request. The address of the executor's exact memory is the pair "the topic plus the source
    // text", while the verifier's requirement is addressed only by the signature of the parse.
    // Therefore different topics make it possible to learn different answers for one source
    // text without creating a second requirement: each topic receives its own cell.
    private const string PassTopic = "general";
    private const string TrapTopic = "code";

    // The third topic is needed by the fifth row of the panel. It teaches, for the same source
    // text, a legitimate answer in which the word "already" stands next to a separate
    // whole word "ready". A topic of its own gives this row its own cell of the exact
    // memory, so it does not overwrite the lessons of the first and second rows.
    private const string SeparateReadyTopic = "docs";

    // The source text of the first group: it contains a name from code.
    private const string CodeIdentifierSource = "ReadyFlag готов";

    // The source text of the second group: it contains a null value from code.
    private const string NullLiteralSource = "null готов";

    // The mandatory word of the first group: one whole word.
    private const string SingleWordRequirement = "ready";

    // The mandatory requirement of the second group: two whole words in a row.
    private const string MultiWordRequirement = "is ready";

    // The identifier of the ordinary fallback bootstrap adapter: the answer gives it when
    // the verifier refused and the ordinary path did not accept the learned candidate.
    private const string BootstrapAdapterId = "bootstrap-ru_en";

    // The identifier of an answer from the executor's exact memory: the answer gives it when
    // the verifier gave "passed" and the learned translation is accepted.
    private const string ExactSourceAdapterId = "executor-ru_en-exact-source";

    // The human name of the cold stage: by it the readings tell apart the stage before
    // the training, where the right outcome for all the rows is the answer of the bootstrap adapter.
    private const string ColdPhaseName = "до обучения";

    // The settings of writing the training texts: without indentation, with an encoder that is safe for Cyrillic
    // and with string values of enumerations.
    private static readonly JsonSerializerOptions UnitJson = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // The settings of writing the evidence file: with indentation, so that a human can read it with their own eyes.
    private static readonly JsonSerializerOptions ReceiptJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // ── Test 1, the precondition of the acceptance: the native signatures are fit ─────────────
    //
    // This test trains nothing and translates nothing. It measures which
    // signature of the parse the product itself computes for the two source texts, and
    // asserts two conditions of the fitness of the harness:
    //   1) the signature has a real known semantic concept in it, otherwise the training
    //      of the verifier will not record a requirement at all;
    //   2) the signatures of the two groups differ, otherwise both requirements will land under one
    //      address and the legitimate answer of one group will become a refusal because of the requirement
    //      of the other.
    // If a condition is violated, the required harness has not been achieved, and it must not be fitted
    // to the fact: the measured signatures stay in the evidence as a finding.
    [Fact]
    public void FixturePrecondition_NativeSignaturesAreUsableAndDistinct()
    {
        // The parse is computed by the same product parser that works on
        // the ordinary path and not by a copy inside the test.
        var tokenizer = new SemanticTokenizerUnit();

        // The signature of the first group: the source text with a name from code.
        var codeSignature = tokenizer.Tokenize(CodeIdentifierSource, SourceLanguage).Signature;

        // The signature of the second group: the source text with a null value from code.
        var nullSignature = tokenizer.Tokenize(NullLiteralSource, SourceLanguage).Signature;

        // The measured signatures and concepts are written into the evidence before the assertions.
        WriteReceipt("native-signature-precondition.json", new
        {
            Назначение = FixId,
            Попытка = AttemptId,
            ЧтоЭтоЗаПроверка = "измерение родных подписей разбора до обучения: пригодность оснастки",
            ВремяЗаписиUtc = DateTimeOffset.UtcNow,
            ПервойГруппы = new
            {
                ИсходныйТекст = CodeIdentifierSource,
                РоднаяПодпись = codeSignature,
                ПонятияТокенов = DescribeConcepts(tokenizer, CodeIdentifierSource),
                ОбязательноеТребование = SingleWordRequirement
            },
            ВторойГруппы = new
            {
                ИсходныйТекст = NullLiteralSource,
                РоднаяПодпись = nullSignature,
                ПонятияТокенов = DescribeConcepts(tokenizer, NullLiteralSource),
                ОбязательноеТребование = MultiWordRequirement
            },
            ЧестноеОграничение = new[]
            {
                "здесь не выполняется ни одного урока и ни одного перевода",
                "подписи измерены продуктовым разборщиком, а не собраны копией внутри теста"
            }
        });

        // The signature must be non-empty: an empty address will not accept a requirement.
        Assert.False(
            string.IsNullOrWhiteSpace(codeSignature),
            $"родная подпись для «{CodeIdentifierSource}» пуста: оснастка не достигнута");
        Assert.False(
            string.IsNullOrWhiteSpace(nullSignature),
            $"родная подпись для «{NullLiteralSource}» пуста: оснастка не достигнута");

        // The signatures of the groups must differ, otherwise two requirements will converge on one
        // address and the legitimate answer of one group will be rejected by the requirement of the other.
        Assert.False(
            string.Equals(codeSignature, nullSignature, StringComparison.Ordinal),
            $"подписи двух групп совпали («{codeSignature}»): требования сойдутся в один адрес, оснастка не достигнута");

        // The signature must have a real known concept in it: without it the training
        // of the verifier does not record a requirement by signature at all.
        Assert.True(
            SignatureCarriesKnownConcept(codeSignature),
            $"в подписи «{codeSignature}» нет известного смыслового понятия: обучение проверяющего требование не запишет");
        Assert.True(
            SignatureCarriesKnownConcept(nullSignature),
            $"в подписи «{nullSignature}» нет известного смыслового понятия: обучение проверяющего требование не запишет");
    }

    // ── Test 2: the ordinary path of the consumer before and after the training ──────────────
    //
    // This is the core of the assigned remainder. The whole path goes through the public entries of the product:
    // the training through the public training of the machine on a labelled batch, the request
    // through the public orchestrator. The product computes the parse of the source text itself.
    [Fact]
    public async Task OrdinaryConsumerPath_RequiredTermIsCheckedAsWholeWords()
    {
        // The evidence journal is filled on the way and written in a finally block, so
        // a red run leaves a measured trace too.
        var trace = new OrdinaryPathTrace("обычный путь потребителя: до обучения и после обучения");

        try
        {
            // The translation machine is created by the ordinary public constructor: its
            // ready-made setup connects the trained adapter to the direction Russian→English,
            // and therefore the parse, the executor and the verifier.
            var machine = new TranslationMachine();

            // The cold run: there has not been a single lesson yet. Each of the five
            // requests must be served by the fallback bootstrap adapter, because without
            // a learned memory the confidence of the assembled candidate is below the acceptance threshold.
            // This is the isolation: any later refusal can come only from
            // the learned state.
            foreach (var row in OrdinaryRows())
            {
                // The request goes through the ordinary public path of the consumer.
                var cold = await AskOrdinaryConsumerAsync(machine, row);
                // The actual outcome is recorded into the evidence whole.
                trace.Record(ColdPhaseName, row, cold);
                // There is no learned answer yet, so the bootstrap adapter answers.
                Assert.Equal(BootstrapAdapterId, cold.AdapterId);
                // The phrase map bypass does not take part in any state of the product.
                Assert.False(cold.CameFromPhraseMap, $"строка {row.RowId}: до обучения ответ пришёл из карты фраз");
            }

            // Real training: one batch, seven training rows of the product.
            // Five rows teach the executor exact answers, two teach the verifier
            // mandatory requirements. There are no word maps and no phrase maps in any of them.
            // The fifth row of the panel does not add a second requirement: its requirement
            // is addressed by the signature of the same source text as the first group.
            var batch = BuildAssignedBatch();
            // The training is called by the public method of the machine.
            var trained = await machine.TrainStructuredBatchAsync(batch);
            // A refusal of the training is a refusal of the acceptance and not a trifle: there is nothing to measure further.
            Assert.True(
                trained.IsSuccess,
                $"обучение партии не прошло: {trained.ErrorCode} {trained.ErrorMessage}");
            // The actual number of accepted training rows is recorded into the evidence.
            trace.RecordLesson(batch.Examples.Count, trained.Value!.RowsTrained);

            // The run after the training: the core of the proof. The legitimate answer must
            // become obtainable, the trap answer must receive a refusal.
            foreach (var row in OrdinaryRows())
            {
                // The same ordinary public path as in the cold run.
                var after = await AskOrdinaryConsumerAsync(machine, row);
                // The actual outcome is recorded into the evidence before the assertions.
                trace.Record("после обучения", row, after);
                // The expectation is set in advance and is not adjusted to the fact.
                AssertOrdinaryOutcome(after, row, "после обучения");
            }

            // The actual accepted state is written to disk by the public
            // save: further on it is read back by a real load.
            var checkpointPath = Path.Combine(ReceiptDirectory(), "checkpoint-after-training.json");
            // The save is a public method of the machine that returns a reference to the file.
            var saved = await machine.SaveCheckpointAsync(checkpointPath);
            // Without a successful write there is nothing with which to check the load.
            Assert.True(saved.IsSuccess, $"запись состояния не прошла: {saved.ErrorCode} {saved.ErrorMessage}");
            // The file must exist: the presence of the bytes on disk is a part of the assertion.
            Assert.True(File.Exists(checkpointPath), $"файл состояния не найден по пути {checkpointPath}");

            // The load is a public static method: it returns a NEW machine
            // restored only from the bytes read, without a single lesson.
            var loaded = await TranslationMachine.LoadCheckpointAsync(checkpointPath);
            // Without a successful load the path after the load is not proven.
            Assert.True(loaded.IsSuccess, $"загрузка состояния не прошла: {loaded.ErrorCode} {loaded.ErrorMessage}");
            // The restored machine is taken from the result of the load.
            var reloaded = loaded.Value!.Machine;
            // The size of the file read is recorded into the evidence as a sign of real bytes.
            trace.RecordCheckpoint(checkpointPath, new FileInfo(checkpointPath).Length);

            // The run after the load: the same five outcomes, not a single new lesson.
            foreach (var row in OrdinaryRows())
            {
                // The request goes through the ordinary public path, now on the restored machine.
                var afterLoad = await AskOrdinaryConsumerAsync(reloaded, row);
                // The actual outcome is recorded into the evidence before the assertions.
                trace.Record("после загрузки", row, afterLoad);
                // The expectation is the same: the load must not change the behaviour.
                AssertOrdinaryOutcome(afterLoad, row, "после загрузки состояния");
            }

            // There is deliberately no blanket ban here on the substring "already" over all the recorded
            // answers of the run. It pinned something that the product does not
            // promise: the mandatory word rule cuts the requirement and the candidate
            // into whole words, so the answer "ReadyFlag already ready" does not
            // contradict it: the requirement stands in it as a separate whole word.
            // Such a ban did not distinguish a single outcome (it passed only thanks
            // to the refusal rows) and at the same time would turn red on the legitimate case
            // that the fifth row of the panel now checks. The human meaning
            // of the fix is checked where it lives: in the refusal branch
            // it is asserted that the learned wrong text was not given out, and this
            // assertion is bound to a specific row of the panel.
        }
        finally
        {
            // The evidence is always written: both with a green and with a red run.
            trace.Write();
        }
    }

    // ── Asserting one outcome of the ordinary path ───────────────────────────────

    // One outcome of the ordinary path is compared with the expectation set in advance.
    private static void AssertOrdinaryOutcome(OrdinaryAnswer answer, OrdinaryRow row, string phase)
    {
        // The phrase map bypass must stay silent: otherwise it was not the verifier that took the decision,
        // and the proof of the ordinary path is not valid.
        Assert.False(
            answer.CameFromPhraseMap,
            $"{phase}, строка {row.RowId}: ответ пришёл из карты фраз, решение принял обход, а не проверяющий");

        if (row.ExpectedAccepted)
        {
            // The legitimate answer must come from the executor's exact memory: this is what
            // it means that the verifier gave "passed" and the learned translation was accepted.
            Assert.Equal(ExactSourceAdapterId, answer.AdapterId);
            // The text of the answer must be exactly the learned translation.
            Assert.Equal(row.TrainedTarget, answer.AnsweredText);
        }
        else
        {
            // The trap answer must receive a refusal of the verifier, so the ordinary
            // path goes to the bootstrap adapter and the learned wrong text is not given out.
            // The identifier of the branch that answered is the first of the two assertions that
            // carry the contract of precisely this branch.
            Assert.Equal(BootstrapAdapterId, answer.AdapterId);
            // The verbatim text of the fallback answer is deliberately not pinned here:
            // the formatting of the answer of the fallback bootstrap adapter is the contract of another
            // owner. With any change of this formatting the former check
            // would turn red, although the mandatory word rule would stay intact.
            //
            // The second assertion of this branch's contract is precisely the human meaning
            // of the fix: the product must NOT give out the learned wrong translation
            // in which the mandatory word stands only as a piece inside another
            // word. What stays decisive is the product's actual decision on this
            // candidate and not the formatting of the fallback text.
            Assert.NotEqual(row.TrainedTarget, answer.AnsweredText);
        }
    }

    // ── The ordinary public path of the consumer ────────────────────────────────────

    // One request of an ordinary consumer: the public orchestrator of the translation machine.
    private static async Task<OrdinaryAnswer> AskOrdinaryConsumerAsync(
        TranslationMachine machine,
        OrdinaryRow row)
    {
        // The orchestrator is taken by the public method of the machine: this is the ordinary entry.
        var orchestrator = await machine.GetOrchestratorAsync();
        // Without the orchestrator there is no ordinary path, and there is nothing to check.
        Assert.True(orchestrator.IsSuccess, $"оркестратор не выдан: {orchestrator.ErrorCode} {orchestrator.ErrorMessage}");

        // The topic and the languages are passed in the same request metadata that the consumer uses.
        var metadata = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["source_language"] = SourceLanguage,
            ["target_language"] = TargetLanguage,
            ["topic_domain"] = row.TopicDomain
        };

        // The request is assembled by the ordinary record of the orchestrator request.
        var request = new LogicalOrchestratorRequest(
            RunId: $"fix-p56-{row.RowId}",
            ScenarioId: "fix-p56-ordinary-path",
            UserRequest: row.SourceText,
            Flags: null,
            Metadata: metadata);

        // The request is executed by the ordinary public path.
        var result = await orchestrator.Value!.RunAsync(request);
        // A refusal of the path itself means that there is nothing with which to measure the outcome.
        Assert.True(result.IsSuccess, $"строка {row.RowId}: обычный путь отказал: {result.ErrorCode} {result.ErrorMessage}");

        // The identifier of the answer path is read from the metrics of the flow: it is precisely this field
        // that proves who gave the answer and whether or not the phrase map bypass fired.
        var metrics = result.Value!.FlowResult.Metrics;
        // The identifier must be present: without it the outcome is not proven.
        Assert.True(metrics.TryGetValue("adapter_id", out var adapterId), $"строка {row.RowId}: показание adapter_id отсутствует");

        return new OrdinaryAnswer(
            RowId: row.RowId,
            AdapterId: adapterId!,
            AnsweredText: result.Value!.FinalHumanResult,
            CameFromPhraseMap: adapterId!.EndsWith("-phrase-map", StringComparison.Ordinal));
    }

    // ── The assigned training batch ────────────────────────────────────────────

    // The five rows of the ordinary path's panel: two for each group of requirements and one
    // row that proves that the blanket ban on the substring "already" was
    // false: the word "already" is legitimate when a separate "ready" stands next to it.
    private static OrdinaryRow[] OrdinaryRows() =>
    [
        new("S1", CodeIdentifierSource, PassTopic, "ReadyFlag ready", true,
            "положительный случай: обязательное слово стоит целым словом"),
        new("S2", CodeIdentifierSource, TrapTopic, "ReadyFlag already", false,
            "КОНТРПРИМЕР: обязательное слово стоит куском внутри другого слова"),
        new("S3", NullLiteralSource, PassTopic, "null is ready", true,
            "многословное требование: два обязательных слова стоят рядом целыми словами"),
        new("S4", NullLiteralSource, TrapTopic, "null is already", false,
            "КОНТРПРИМЕР многословного требования: второе слово стоит куском внутри другого слова"),
        // The fifth row takes the same source text as the first two but its own
        // third topic: the address of the executor's exact memory is the pair "the topic plus the text",
        // so its lesson lives in a separate cell and overwrites nothing.
        // Its requirement "ready" is the same as that of the first group and has already
        // been learned by the verifier's lesson: this row does not create a second requirement.
        new("S5", CodeIdentifierSource, SeparateReadyTopic, "ReadyFlag already ready", true,
            "положительный случай со словом «already» рядом: обязательное слово стоит отдельным целым словом на третьем месте, поэтому правило целых слов обязано дать «прошло»")
    ];

    // One training batch of the product: five lessons for the executor and two for the verifier.
    private static TranslationLearningBatch BuildAssignedBatch()
    {
        // The parse is computed by the same product parser that works in the path.
        var tokenizer = new SemanticTokenizerUnit();

        // The training rows are assembled in the order of the panel.
        var examples = new List<TranslationLearningExample>();

        // The executor learns the exact answer for each pair "the topic plus the text".
        foreach (var row in OrdinaryRows())
            examples.Add(BuildExecutorLesson(tokenizer, row));

        // The verifier learns the mandatory requirement for each group of signatures.
        examples.Add(BuildVerifierLesson(tokenizer, CodeIdentifierSource, SingleWordRequirement, "V1"));
        examples.Add(BuildVerifierLesson(tokenizer, NullLiteralSource, MultiWordRequirement, "V2"));

        // The batch states its name, its domain and its corpus source.
        return new TranslationLearningBatch(
            BatchId: "fix-p56-ordinary-path-batch-1",
            DomainTag: "TranslationDomain",
            Examples: examples,
            SourceIds: [SourceId]);
    }

    // One lesson of the executor: the source text, the topic and the exact learned answer.
    private static TranslationLearningExample BuildExecutorLesson(
        SemanticTokenizerUnit tokenizer,
        OrdinaryRow row)
    {
        // The right answer of the lesson is exactly the text that the executor must
        // return. There are deliberately no word maps and no phrase maps in the lesson: otherwise the candidate
        // would come from a phrase map and would switch on the bypass of the verifier's decision.
        var chosen = new ExecutorOutput(
            Text: row.TrainedTarget,
            Confidence: 0.9,
            WordMappings: null,
            PhraseMappings: null);

        // The rejected variant carries an empty answer: the form of the training record needs it.
        var rejected = new ExecutorOutput(
            Text: string.Empty,
            Confidence: 0.1,
            WordMappings: null,
            PhraseMappings: null);

        // The signature of the lesson is taken from the product's native parser and not typed by hand.
        var signature = tokenizer.Tokenize(row.SourceText, SourceLanguage).Signature;

        // The row is assembled according to the form of the domain's training record.
        return new TranslationLearningExample(
            ExampleId: $"fix-p56-exec-{row.RowId}",
            UnitId: TranslationUnitIds.ExecutorRuEn,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(row.SourceText, SourceLanguage, row.TopicDomain), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, UnitJson),
            RejectedType: "empty_translation",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // One lesson of the verifier: the mandatory requirement for the signature of this group.
    private static TranslationLearningExample BuildVerifierLesson(
        SemanticTokenizerUnit tokenizer,
        string sourceText,
        string requirement,
        string rowId)
    {
        // The right answer of the lesson is a refusal with the mandatory requirement named.
        // It is from the text of this remark that the training extracts the requirement.
        var chosen = new VerifierOutput(
            Score: 0.42,
            Issues: [$"expected '{requirement}'"],
            Pass: false,
            CorrectionHint: requirement);

        // The rejected variant carries the defect itself: the wrong candidate is accepted.
        var rejected = new VerifierOutput(
            Score: 0.95,
            Issues: [],
            Pass: true,
            CorrectionHint: null);

        // The signature of the lesson is taken from the product's native parser and not typed by hand.
        var signature = tokenizer.Tokenize(sourceText, SourceLanguage).Signature;

        // The candidate of the lesson is the trap answer: it shows what exactly was wrong.
        var lessonCandidate = requirement == MultiWordRequirement ? "is already" : "already";

        // The row is assembled according to the form of the domain's training record.
        return new TranslationLearningExample(
            ExampleId: $"fix-p56-verifier-{rowId}",
            UnitId: TranslationUnitIds.QualityVerifier,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new VerifierInput(sourceText, lessonCandidate), UnitJson),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, UnitJson),
            RejectedOutputJson: JsonSerializer.Serialize(rejected, UnitJson),
            RejectedType: "required_term_substring_accepted",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // ── Auxiliary measurements ─────────────────────────────────────────────

    // A human-readable description of the concepts of the tokens of one source text.
    private static string[] DescribeConcepts(SemanticTokenizerUnit tokenizer, string sourceText)
        => tokenizer.Tokenize(sourceText, SourceLanguage).Tokens
            .Select(token => $"{token.Word}: понятие {token.Concept}, часть речи {token.Pos}")
            .ToArray();

    // Whether the signature carries a real known semantic concept. The rule repeats
    // the product condition of recording a requirement: the concept is looked for among the components
    // of the signature after the first one, because the first component is the sentence pattern.
    private static bool SignatureCarriesKnownConcept(string signature)
        => (signature ?? string.Empty).Split('|')
            .Skip(1)
            .Any(component => Enum.GetNames<SemanticConcept>()
                .Any(name => string.Equals(component, name, StringComparison.Ordinal)));

    // ── The evidence path ─────────────────────────────────────────────────────────────

    // The evidence directory of this assignment inside the working tree.
    private static string ReceiptDirectory() => AllowedReceiptDirectory.Value;

    // The root of the working tree is looked for by climbing from the build directory of the tests to
    // the directory that contains the solution file.
    private static string? RepositoryRootOrNull()
    {
        // The climb starts from the directory from which the tests are launched.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            // The solution file marks the root of the working tree unambiguously.
            if (File.Exists(Path.Combine(directory.FullName, "LlmFromScratch.sln")))
                return directory.FullName;

            // Otherwise the search continues one level higher.
            directory = directory.Parent;
        }

        // The root is not found: this is an honest case, it is handled below.
        return null;
    }

    // The evidence directory of this attempt assigned by the work order, inside which each
    // run receives its OWN subdirectory. This way a repeated run no longer overwrites
    // the readings of already accepted work: formerly all the runs wrote into one and the same
    // file, and the size of the state file named in the accepted evidence diverged from
    // the size left by the next run.
    //
    // The name of the subdirectory is made up of the start time of the run in universal
    // time and the process number, so two runs cannot collide even
    // within one second. The decision is taken once per run; if the root
    // of the working tree is not found, the evidence is written next to the build, and this is visible from
    // the path itself.
    private static readonly Lazy<string> AllowedReceiptDirectory = new(() =>
    {
        // The root of the working tree determines the assigned evidence path.
        var root = RepositoryRootOrNull();

        // The directory of the attempt: the one assigned by the work order or the fallback one next to the build.
        var attemptDirectory = root is null
            ? Path.Combine(AppContext.BaseDirectory, FixId, AttemptId)
            : Path.Combine(root, "artifacts", "fbe", FixId, AttemptId);

        // The name of the run: the start time in universal time plus the process number.
        var runName = string.Concat(
            DateTimeOffset.UtcNow.ToString("yyyyMMddTHHmmssfffZ"),
            "-pid",
            Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // The subdirectory of this run inside the directory of the attempt.
        var directory = Path.Combine(attemptDirectory, "runs", runName);

        // The directory is created if it does not exist yet.
        Directory.CreateDirectory(directory);
        return directory;
    });

    // Writing one evidence file: UTF-8 without a byte order mark and Unix line
    // breaks, otherwise the whitespace check before a commit complains about the carriage return.
    private static void WriteReceipt(string fileName, object payload)
    {
        // The path is made up of the evidence directory of this attempt and the file name.
        var path = Path.Combine(ReceiptDirectory(), fileName);

        // Windows line breaks are replaced with the Unix line break.
        var json = JsonSerializer.Serialize(payload, ReceiptJson)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        // The file must end with a line break.
        if (!json.EndsWith('\n')) json += "\n";
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }

    // ── The evidence journal of the ordinary path ─────────────────────────────────────────────

    // OrdinaryPathTrace collects the actual outcomes of the ordinary path by stages.
    private sealed class OrdinaryPathTrace
    {
        private readonly string _description;
        private readonly List<object> _rows = [];
        private int _lessonRowsSubmitted;
        private int _lessonRowsTrained;
        private string? _checkpointPath;
        private long? _checkpointBytes;

        // The journal is created with a human-readable description of its purpose.
        public OrdinaryPathTrace(string description) => _description = description;

        // There is no longer a separate list of all the texts given out here: it was needed
        // only by the removed blanket ban on the substring. The actual text of each
        // answer still gets into the evidence as a separate field of each row
        // below, so not a single observation is lost.
        //
        // Record records the actual outcome of one request of one stage.
        public void Record(string phase, OrdinaryRow row, OrdinaryAnswer answer)
        {
            _rows.Add(new
            {
                Стадия = phase,
                Код = row.RowId,
                ИсходныйТекст = row.SourceText,
                ТемаЗапроса = row.TopicDomain,
                ВыученныйОтвет = row.TrainedTarget,
                // The expectation depends on the STAGE and not only on the row of the panel. Before
                // the training not one row has a learned answer yet, so
                // it is the bootstrap adapter that answers correctly; formerly the flag of the row was written
                // into this field, and the readings before the training read as if
                // the learned answer already had to be accepted.
                ОжидалсяИсход = DescribeExpectedOutcome(phase, row),
                ФактическоеОпознаниеПути = answer.AdapterId,
                ФактическийТекстОтвета = answer.AnsweredText,
                ОтветИзКартыФраз = answer.CameFromPhraseMap,
                Смысл = row.Meaning
            });
        }

        // DescribeExpectedOutcome names the expected outcome for a STAGE and a row.
        private static string DescribeExpectedOutcome(string phase, OrdinaryRow row)
        {
            // Before the training not one row of the panel has a learned memory, so
            // the right outcome for all five rows is the answer of the bootstrap adapter.
            if (string.Equals(phase, ColdPhaseName, StringComparison.Ordinal))
                return "ответ заготовки-основы: выученной памяти ещё нет";

            // After the training and after the load the outcome is set by the row itself.
            return row.ExpectedAccepted ? "выученный ответ принят" : "отказ проверяющего";
        }

        // RecordLesson records the submitted and the actually trained number of rows.
        public void RecordLesson(int submitted, int trained)
        {
            // The submitted and the trained numbers are counted separately: their equality is not assumed.
            _lessonRowsSubmitted = submitted;
            _lessonRowsTrained = trained;
        }

        // RecordCheckpoint records the path and the size of the state file read.
        public void RecordCheckpoint(string path, long bytes)
        {
            // The path and the size are the sign that the bytes really landed on disk.
            _checkpointPath = path;
            _checkpointBytes = bytes;
        }

        // Write writes the evidence file. It is always called, on a failure as well.
        public void Write()
        {
            var payload = new
            {
                Назначение = FixId,
                Попытка = AttemptId,
                ЧтоЭтоЗаПроверка = _description,
                ВремяЗаписиUtc = DateTimeOffset.UtcNow,
                ПубличныеВходыПродукта = new[]
                {
                    "обучение: TranslationMachine.TrainStructuredBatchAsync",
                    "запрос: TranslationMachine.GetOrchestratorAsync затем RunAsync",
                    "сохранение: TranslationMachine.SaveCheckpointAsync",
                    "загрузка: TranslationMachine.LoadCheckpointAsync"
                },
                ДоказательствоЧтоРешилПроверяющий = new[]
                {
                    "опознание ответа читается из показания adapter_id потока",
                    "ни один ответ не имеет опознания, заканчивающегося на -phrase-map",
                    "значит обход карты фраз не срабатывал и приём кандидата решал проверяющий"
                },
                УчебныеСтроки = new
                {
                    Подано = _lessonRowsSubmitted,
                    ФактическиОбучено = _lessonRowsTrained
                },
                ФайлСостояния = new
                {
                    Путь = _checkpointPath,
                    РазмерБайт = _checkpointBytes
                },
                ЧестноеОграничение = new[]
                {
                    "качество обучения здесь не измеряется вообще",
                    "правило целого слова проверено только в ветви требований по подписи",
                    "сквозного запрета подстроки «already» по всем ответам нет: решает фактическое опознание ответившей ветви и фактический текст ответа по каждой строке отдельно",
                    "дословное оформление запасного ответа не закрепляется: это договор другого владельца",
                    "загрузка выполняется в том же процессе операционной системы, что и запись",
                    "неизвестные значения оставлены пустыми и не превращены в ноль"
                },
                Исходы = _rows
            };

            // Writing the evidence of the ordinary path as a separate file.
            WriteReceipt("ordinary-path-receipt.json", payload);
        }
    }

    // ── Data records ─────────────────────────────────────────────────────────

    // A row of the ordinary path's panel: the request, the learned answer and the expected outcome.
    private sealed record OrdinaryRow(
        string RowId,
        string SourceText,
        string TopicDomain,
        string TrainedTarget,
        bool ExpectedAccepted,
        string Meaning);

    // The actual outcome of one request of the ordinary path.
    private sealed record OrdinaryAnswer(
        string RowId,
        string AdapterId,
        string AnsweredText,
        bool CameFromPhraseMap);
}
