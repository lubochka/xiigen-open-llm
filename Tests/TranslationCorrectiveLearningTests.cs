// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// The acceptance of the assigned slice "deliver a verified correction to an existing
// translation unit". The basis is the transfer card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 106-feedback-and-transition-memory-plan-2026-10-30.md, section R34-FB.
//
// What was broken, in human terms. When an external answer is checked by the arbiters and recognised
// as fit, the product assembles a training pair from it: the fit side and the rejected side.
// This pair is RETURNED to the caller as data, and that is all
// (22.AgentAlgorithms/Pipeline/InternalFirstAiSupport.cs, line 232: "we return
// the adapted external answer as a signal ready for training"). The assigned trainable
// translation unit does not receive the pair, that is, the correcting answer does not become a lesson:
// the model does not change its answer no matter how many corrections are brought to it.
//
// What is checked here. The delivery of a verified pair to ONE assigned unit
// (the executing unit of the direction English→Russian) through its OWN already
// existing receiver of batch training on structured examples
// (27.TranslationDomain/TranslationMachine.cs, line 392), and a measurement of two different
// things: the answer of the assigned unit has changed, while the memory of others has not changed.
//
// The sensitivity control of the snapshot of others' memory (decisive test 7, added on 9 November 2026).
// The equality of the "before" and "after" snapshots by itself is not yet a measurement: the same equality would be given
// by a snapshot that never changes. Therefore the same delivery by the same adapter
// is directed to the NEIGHBOURING unit Russian→English, and the snapshot of others' memory must
// change, while the snapshot of the assigned unit must stay the same. Only after this
// is the equality of the snapshots in decisive test 5 read as a real invariance. Separately: the answer
// of the neighbouring direction before the delivery is the initial answer of an untrained unit with the tag
// of the initial mode, so the control proves the sensitivity of the snapshot and says nothing
// about the quality of the translation of the neighbouring direction.
//
// What these tests do NOT prove.
//   * The general feedback mechanism is not declared ready: what is delivered here is a pair
//     to one assigned unit, and no general feedback receiver is being built.
//   * An automatic link of the pair's producer (the agent algorithms project) with the domain
//     recipient is NOT created here: the card directly forbids a global router
//     and an automatic teacher, and this link belongs to another owner.
//   * The full acceptance of the card by arms through saving and loading a snapshot of the state
//     (items 1 and 4 of the section) is not closed by this slice.
//   * The idempotency of a repeated delivery of one lesson identifier stays an EXPLICITLY
//     open prerequisite: the recipient's contract for this is not named yet, while a silent
//     merge by the text instead of the identifier is forbidden by the card.
//   * The two corrected rows become TRAINING rows after the correction: this is a repeated
//     reading of a learned correction and not a generalisation on held-out data.
//
// A finding made while obtaining the red run, written here so as not to get lost. The card names the wrong answers
// observed in experiment P4201: "Анна закрыла окно" (Anna closed the window) and "Борис закрыл дверь" (Boris closed
// the door). Today's product answers DIFFERENTLY: to the row "Anna did not open the window"
// it gives "Анна не открыла дверь" (Anna did not open the door), that is, it keeps the negation but takes a foreign
// object. The observations of the card are thus HISTORICAL. Therefore the tests below
// rest not on the verbatim text of the former wrong answer but on the answer not
// being equal to the verified right one; the verbatim text of the former answer is not made an expectation.
// A direct consequence: a check of the negation marker alone would NOT reject today's wrong
// answer, so the named meaning markers of the row include the
// object too, and the threshold is set to "all the named ones are mandatory": otherwise a check by one
// marker would pass an unfit answer off as a fit one.

namespace LlmFromScratch.Tests;

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure;
using AgentInfrastructure.Logical;
using TranslationDomain;
using Xunit.Abstractions;

// The agent algorithms project is opened ONLY through an alias. The solution has thirteen
// separate declarations of the operation result envelope, one per assembly, and they are not
// interchangeable: a direct "using" of both assemblies would give an ambiguity of the envelope type
// and not a common type. Here the envelope is taken from the common infrastructure, and the types of the pair's
// producer by the alias.
using Aa = AgentAlgorithms;

// TranslationCorrectiveLearningTests is the acceptance of delivering a verified correction
// to the assigned translation unit and of measuring its answer before and after the delivery.
public sealed class TranslationCorrectiveLearningTests
{
    // _output prints the training panel: the request, the answer before the delivery, the answer after it.
    private readonly ITestOutputHelper _output;

    // The constructor receives the test's output receiver from the test runner.
    public TranslationCorrectiveLearningTests(ITestOutputHelper output)
    {
        // We keep the output receiver: the panel must get into the log of the run.
        _output = output;
    }

    // Topic is the topic of the request. The topic is a part of the address of the unit's exact memory, so it is one
    // and the same in training and in reading; this slice does not introduce new topics.
    private const string Topic = "general";

    // RequiredMarker is the Russian negation marker that the real answer
    // examiner requires for both rows being corrected.
    private const string RequiredMarker = "не";

    // DesignatedDirection is the direction of the assigned trainable unit.
    private const TranslationDirection DesignatedDirection = TranslationDirection.EN_RU;

    // AdapterTypeName is the full name of the adapter of a confirmed correction proposed by
    // the card. The type is looked up BY NAME and not bound at build time: otherwise this file would not
    // build on the unchanged published product, and the red would come at
    // compilation instead of at the values.
    private const string AdapterTypeName = "TranslationDomain.TranslationCorrectionLearningAdapter";

    // CorrectionTypeName is the full name of the record of a confirmed correction that the adapter
    // accepts. It is looked up by name for the same reason.
    private const string CorrectionTypeName = "TranslationDomain.TranslationVerifiedCorrection";

    // TrainRows is the training set of eight rows, verbatim the same as in experiment P4201.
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

    // ExamRows are the two rows of experiment P4201 being corrected. The right answer is kept here, in
    // the test harness, and not in the product function of choosing an answer. Required is the named
    // meaning markers of the right answer: the negation AND the object. The negation alone is
    // not enough, because today's wrong answer keeps the negation.
    private static readonly (string Id, string SourceEn, string GoldRu, string[] Required)[] ExamRows =
    [
        ("e5", "Anna did not open the window", "Анна не открыла окно", [RequiredMarker, "окно"]),
        ("e7", "Boris did not open the door", "Борис не открыл дверь", [RequiredMarker, "дверь"])
    ];

    // LessonJson is the settings of writing the training texts: enumerations are written as words, as the
    // training recipient reads them.
    private static readonly JsonSerializerOptions LessonJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ── The anchors of non-emptiness: they pass on BOTH states of the product ────────────

    // Anchor 1. The verified pair really exists and is really checked by
    // the real product examiner: the model's answer is rejected for the absence of a
    // named marker, and the pair's producer keeps both its sides separately.
    [Fact]
    public async Task Anchor01_VerifiedPairExistsAndKeepsBothSidesSeparately()
    {
        // We take the real answer of the product to the first row being corrected.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuedAnswer = await ReadThroughProductAsync(machine, row.SourceEn, "anchor01");

        // The real answer is not empty: there is nothing to check if there is no answer at all.
        Assert.False(string.IsNullOrWhiteSpace(issuedAnswer));
        // At least one named meaning marker is not in the given answer: this is precisely
        // why the answer is subject to correction. The verbatim text of the former wrong
        // answer is not made an expectation: it is historical.
        Assert.Contains(row.Required, marker => !issuedAnswer.Contains(marker, StringComparison.OrdinalIgnoreCase));

        // The real answer examiner from the agent algorithms project judges the actual
        // answer, without substituting the required markers from the request.
        var examiner = new Aa.InternalResultExaminer();
        var examination = examiner.Examine(
            originalRequest: row.SourceEn,
            internalResponse: issuedAnswer,
            requiredPredicates: row.Required,
            arbiterConstraints: [],
            // The threshold "ALL the named markers are mandatory". This is the product examiner's own
            // argument and not an edit of its construction: with the default
            // threshold an answer with half of the markers found would pass as fit.
            confidenceThreshold: 1.0);
        Assert.True(examination.IsSuccess);
        // A refusal of the examiner is precisely a need for external help with a named
        // absent marker.
        Assert.True(examination.Value!.NeedsExternalAi);
        Assert.NotEmpty(examination.Value.MissingPredicates);
        // The markers named absent are taken only from the required set of the row.
        Assert.All(examination.Value.MissingPredicates, missing => Assert.Contains(missing, row.Required));

        // The producer of the training pair from the same project: the external answer passes the arbiters
        // and is kept together with the actually given rejected answer.
        var package = new Aa.ExternalAiRequestPackage(
            row.SourceEn,
            "TRANSLATE_OP",
            issuedAnswer,
            examination.Value.Confidence,
            examination.Value.MissingCompetence,
            "Russian sentence that keeps the negation of the English source.",
            []);
        var producer = new Aa.ExternalAiResultAdapter();
        var produced = producer.Adapt(package, row.GoldRu, "TranslationDomain");

        // The pair is assembled, the arbiters did not reject it.
        Assert.True(produced.IsSuccess);
        Assert.Equal("external_answer_adapted_for_dpo", produced.Value!.SignalType);
        // The rejected side is the ACTUALLY given answer and not the untranslated source.
        Assert.Equal(issuedAnswer, produced.Value.InternalAttempt);
        Assert.NotEqual(row.SourceEn, produced.Value.InternalAttempt);
        // The fit side is the verified right answer.
        Assert.Equal(row.GoldRu, produced.Value.ExternalAnswer);
    }

    // Anchor 2. The assigned recipient of the training already exists in the product and is reachable:
    // its own receiver of batch training accepts an ordinary lesson and names
    // the unit among the advanced ones.
    [Fact]
    public async Task Anchor02_DesignatedReceiverAlreadyExistsAndIsReachable()
    {
        // A cold translation machine without training.
        var machine = new TranslationMachine();
        var tokenizer = new TranslationSemanticTokenizer();
        var unitId = TranslationUnitIds.ExecutorFor(DesignatedDirection);

        // One ordinary lesson through the already existing training entry.
        var batch = new TranslationLearningBatch(
            BatchId: "r34fb-anchor02",
            DomainTag: TranslationMachine.DomainTag,
            Examples: [BuildSeedLesson("r34fb-anchor02-t1", TrainRows[0].SourceEn, TrainRows[0].GoldRu, tokenizer)],
            SourceIds: ["T-ENRU"]);
        var result = await machine.TrainStructuredBatchAsync(batch);

        // The lesson is accepted, the row is counted, the recipient is named by name.
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(1, result.Value!.RowsTrained);
        Assert.Contains(unitId, result.Value.PromotedUnitIds);
    }

    // Anchor 3. The training path itself is ALIVE and there is enough data: a lesson with the verified
    // right answer, submitted by hand through the already existing product entry,
    // changes the answer of the assigned unit. Without this anchor the red could be blamed on
    // an absence of data or on a dead training path.
    [Fact]
    public async Task Anchor03_ExistingTrainingEntryAlreadyChangesTheAnswer()
    {
        // A machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var tokenizer = new TranslationSemanticTokenizer();

        // Before the lesson is submitted the answer does not equal the verified right one.
        var before = await ReadThroughProductAsync(machine, row.SourceEn, "anchor03-before");
        Assert.NotEqual(row.GoldRu, before);

        // The lesson is submitted by hand through the same existing training entry, without new code.
        var batch = new TranslationLearningBatch(
            BatchId: "r34fb-anchor03",
            DomainTag: TranslationMachine.DomainTag,
            Examples: [BuildSeedLesson("r34fb-anchor03-e5", row.SourceEn, row.GoldRu, tokenizer)],
            SourceIds: ["T-ENRU"]);
        var trained = await machine.TrainStructuredBatchAsync(batch);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // After the lesson is submitted the product reader gives the verified right answer.
        var after = await ReadThroughProductAsync(machine, row.SourceEn, "anchor03-after");
        Assert.Equal(row.GoldRu, after);
    }

    // Anchor 4. The probe is meaningful: on the eight common lessons both rows being corrected
    // answer NOT with what is required, while all eight training rows are read right.
    [Fact]
    public async Task Anchor04_ProbeIsMeaningfulAndRetentionIsFullBeforeDelivery()
    {
        // A machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();

        // Both rows being corrected answer non-emptily and wrongly.
        foreach (var row in ExamRows)
        {
            var answer = await ReadThroughProductAsync(machine, row.SourceEn, $"anchor04-{row.Id}");
            Assert.False(string.IsNullOrWhiteSpace(answer));
            Assert.NotEqual(row.GoldRu, answer);
        }

        // The retention of what was learned: all eight training rows are read right.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(machine, "anchor04"));
    }

    // Anchor 5. A silent doing of nothing exists today as well: a batch whose rows did not
    // find a single training recipient is declared SUCCESSFUL and names zero
    // advanced units. This is precisely the reason why the adapter needs a check of its own
    // that the recipient is known BEFORE the write and not after it. This slice does not change
    // the behaviour of the receiver itself: the anchor passes on both states of the product.
    [Fact]
    public async Task Anchor05_BatchThatReachedNoReceiverIsStillReportedSuccessfulToday()
    {
        // A machine of the flow injection path: it has no typed units and trainers.
        var machineWithoutUnits = new TranslationMachine(new TranslationRoutingFlow());
        var tokenizer = new TranslationSemanticTokenizer();
        var row = ExamRows[0];

        // A completely lawful lesson for the assigned unit.
        var batch = new TranslationLearningBatch(
            BatchId: "r34fb-anchor05",
            DomainTag: TranslationMachine.DomainTag,
            Examples: [BuildSeedLesson("r34fb-anchor05-e5", row.SourceEn, row.GoldRu, tokenizer)],
            SourceIds: ["T-ENRU"]);
        var result = await machineWithoutUnits.TrainStructuredBatchAsync(batch);

        // The batch is declared accepted and the row is counted as trained...
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(1, result.Value!.RowsTrained);
        // ...but not a single unit is advanced: the lesson did not reach anybody.
        Assert.Empty(result.Value.PromotedUnitIds);
    }

    // ── The decisive tests: red on the unchanged published product ────────────────

    // Decisive test 1. The adapter of a confirmed correction exists in the translation domain
    // project and carries both points named by the card: assembling a lesson without a write and
    // a delivery to the existing training receiver.
    [Fact]
    public void Decisive01_CorrectionDeliveryAdapterExistsInTranslationDomain()
    {
        // The type of the adapter is looked up by name in the assembly of the translation domain project.
        var adapterType = FindProductType(AdapterTypeName);
        Assert.NotNull(adapterType);

        // The record of a confirmed correction is the input of the adapter.
        var correctionType = FindProductType(CorrectionTypeName);
        Assert.NotNull(correctionType);

        // Assembling a lesson without a write: the admission before any write to memory stands on it.
        Assert.NotNull(adapterType!.GetMethod("BuildLesson", BindingFlags.Public | BindingFlags.Instance));
        // The delivery to the existing training receiver of the assigned unit.
        Assert.NotNull(adapterType.GetMethod("DeliverAsync", BindingFlags.Public | BindingFlags.Instance));
    }

    // Decisive test 2. A delivered verified pair CHANGES the answer of the assigned unit
    // read by the real product reader and does not break the retention of the eight
    // learned rows. This is precisely the training panel: the request, the answer before, the answer after.
    [Fact]
    public async Task Decisive02_DeliveredVerifiedCorrectionChangesTheAnswerOfTheDesignatedUnit()
    {
        // A machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();

        // The answers BEFORE the delivery are read by the real product reader.
        var before = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in ExamRows)
            before[row.Id] = await ReadThroughProductAsync(machine, row.SourceEn, $"decisive02-before-{row.Id}");

        // The delivery of two confirmed corrections to the assigned unit.
        foreach (var row in ExamRows)
        {
            var delivered = await DeliverAsync(
                machine,
                lessonId: $"r34fb-correction-{row.Id}",
                sourceText: row.SourceEn,
                actualRejectedAnswer: before[row.Id],
                verifiedCorrectAnswer: row.GoldRu,
                verificationProvenance: $"InternalResultExaminer: missing predicate '{RequiredMarker}'");
            Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
            // The lesson is accepted by PRECISELY the assigned unit and is not silently skipped.
            Assert.Contains(TranslationUnitIds.ExecutorFor(DesignatedDirection), delivered.Value!.PromotedUnitIds);
        }

        // The answers AFTER the delivery are read by the same real product reader.
        _output.WriteLine("Панель обучения назначенной единицы (направление английский→русский):");
        foreach (var row in ExamRows)
        {
            var after = await ReadThroughProductAsync(machine, row.SourceEn, $"decisive02-after-{row.Id}");
            _output.WriteLine($"  запрос:        {row.SourceEn}");
            _output.WriteLine($"  ответ до:      {before[row.Id]}");
            _output.WriteLine($"  ответ после:   {after}");
            _output.WriteLine($"  проверенный:   {row.GoldRu}");

            // The answer has changed and became the verified right one.
            Assert.NotEqual(before[row.Id], after);
            Assert.Equal(row.GoldRu, after);
        }

        // The retention of what was learned did not suffer: all eight training rows are still right.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(machine, "decisive02"));
    }

    // Decisive test 3. The lesson keeps the REALLY given rejected answer, is addressed
    // to the assigned unit and carries the semantic signature of the existing parser.
    [Fact]
    public async Task Decisive03_BuiltLessonKeepsTheActuallyIssuedRejectedAnswer()
    {
        // The real given answer is taken from the product and not invented.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuedAnswer = await ReadThroughProductAsync(machine, row.SourceEn, "decisive03");

        // Assembling a lesson without a write to memory.
        var built = BuildLesson(
            lessonId: $"r34fb-correction-{row.Id}",
            sourceText: row.SourceEn,
            actualRejectedAnswer: issuedAnswer,
            verifiedCorrectAnswer: row.GoldRu,
            verificationProvenance: $"InternalResultExaminer: missing predicate '{RequiredMarker}'");
        Assert.True(built.IsSuccess, built.ErrorMessage);

        var lesson = built.Value!;
        // The lesson is addressed to the assigned unit and to the assigned flow.
        Assert.Equal(TranslationUnitIds.ExecutorFor(DesignatedDirection), lesson.UnitId);
        Assert.Equal(TranslationRoutingFlow.FlowId, lesson.FlowId);
        Assert.False(lesson.HeldOut);

        // The fit side is the verified right answer.
        var chosen = JsonSerializer.Deserialize<ExecutorOutput>(lesson.ChosenOutputJson, LessonJson);
        Assert.NotNull(chosen);
        Assert.Equal(row.GoldRu, chosen!.Text);

        // The rejected side is the actually given answer and NOT the untranslated source.
        var rejected = JsonSerializer.Deserialize<ExecutorOutput>(lesson.RejectedOutputJson, LessonJson);
        Assert.NotNull(rejected);
        Assert.Equal(issuedAnswer, rejected!.Text);
        Assert.NotEqual(row.SourceEn, rejected.Text);

        // The signature of the lesson is the signature of the existing product parser of the same text.
        var expectedSignature = new TranslationSemanticTokenizer().Tokenize(row.SourceEn, "en").Signature;
        Assert.Equal(expectedSignature, lesson.SemanticSignature);
    }

    // Decisive test 4. A refusal of the examiner alone WITHOUT a verified right text does not create
    // a lesson, and the answer of the assigned unit does not change from such an attempt.
    [Fact]
    public async Task Decisive04_RejectionWithoutVerifiedTextCreatesNoLesson()
    {
        // A machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuedAnswer = await ReadThroughProductAsync(machine, row.SourceEn, "decisive04-before");
        var versionBefore = machine.CurrentStateVersion;

        // Assembling a lesson without a verified right text is rejected BEFORE the write.
        var built = BuildLesson(
            lessonId: $"r34fb-correction-{row.Id}",
            sourceText: row.SourceEn,
            actualRejectedAnswer: issuedAnswer,
            verifiedCorrectAnswer: "   ",
            verificationProvenance: "InternalResultExaminer: unresolved rejection");
        Assert.False(built.IsSuccess);
        Assert.Equal("CORRECTION_WITHOUT_VERIFIED_ANSWER", built.ErrorCode);

        // The delivery of such an unfinished correction is rejected too.
        var delivered = await DeliverAsync(
            machine,
            lessonId: $"r34fb-correction-{row.Id}",
            sourceText: row.SourceEn,
            actualRejectedAnswer: issuedAnswer,
            verifiedCorrectAnswer: "   ",
            verificationProvenance: "InternalResultExaminer: unresolved rejection");
        Assert.False(delivered.IsSuccess);
        Assert.Equal("CORRECTION_WITHOUT_VERIFIED_ANSWER", delivered.ErrorCode);

        // The state was not published and the answer has not changed.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);
        Assert.Equal(issuedAnswer, await ReadThroughProductAsync(machine, row.SourceEn, "decisive04-after"));
    }

    // Decisive test 5. The memory of others has not changed: the extraneous units are the same byte for byte, and
    // the neighbouring direction answers its own request exactly as before.
    [Fact]
    public async Task Decisive05_NeighbourMemoryAndNeighbourAnswerStayUnchanged()
    {
        // A machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuedAnswer = await ReadThroughProductAsync(machine, row.SourceEn, "decisive05-before");

        // The snapshot of the memory BEFORE the delivery: the neighbouring units and the common nearest-neighbour memory.
        var neighboursBefore = SnapshotNeighbourMemory(machine);
        var designatedBefore = SnapshotDesignatedMemory(machine);
        var sharedBefore = SnapshotSharedPairs(machine);
        // The answer of the neighbouring direction Russian→English to its own request.
        const string neighbourProbe = "Анна открыла дверь";
        var neighbourAnswerBefore = await ReadThroughProductAsync(
            machine, neighbourProbe, "decisive05-neighbour-before", "ru", "en");

        // The delivery of one confirmed correction to the assigned unit.
        var delivered = await DeliverAsync(
            machine,
            lessonId: $"r34fb-correction-{row.Id}",
            sourceText: row.SourceEn,
            actualRejectedAnswer: issuedAnswer,
            verifiedCorrectAnswer: row.GoldRu,
            verificationProvenance: $"InternalResultExaminer: missing predicate '{RequiredMarker}'");
        Assert.True(delivered.IsSuccess, delivered.ErrorMessage);

        // The snapshot of the memory AFTER the delivery.
        var neighboursAfter = SnapshotNeighbourMemory(machine);
        var designatedAfter = SnapshotDesignatedMemory(machine);
        var sharedAfter = SnapshotSharedPairs(machine);

        // The memory of the assigned unit has changed: otherwise there was no delivery.
        Assert.NotEqual(designatedBefore, designatedAfter);
        // The memory of ALL the other units (the parser, the verifier and the five other
        // executing units) has stayed exactly the same.
        Assert.Equal(neighboursBefore, neighboursAfter);

        // The common nearest-neighbour memory is the bridge between training and reading assigned by
        // the project, so it is added to. What is checked is that ONLY the
        // verified right answer entered it and nothing more.
        Assert.True(sharedAfter.Count > sharedBefore.Count);
        var addedTargets = Subtract(sharedAfter, sharedBefore);
        Assert.NotEmpty(addedTargets);
        foreach (var target in addedTargets)
            Assert.Equal(row.GoldRu, target);

        // The answer of the neighbouring direction has not changed by a single character.
        var neighbourAnswerAfter = await ReadThroughProductAsync(
            machine, neighbourProbe, "decisive05-neighbour-after", "ru", "en");
        Assert.Equal(neighbourAnswerBefore, neighbourAnswerAfter);

        // The panel of invariance is printed to the log of the run, so that the comparison is visible
        // to a human as numbers and not only counted by an assertion. It does not change the expectations.
        _output.WriteLine(
            "чужая память, длина слепка до и после: " +
            $"{neighboursBefore.Length} и {neighboursAfter.Length}; изменилась: " +
            $"{!string.Equals(neighboursBefore, neighboursAfter, StringComparison.Ordinal)}");
        _output.WriteLine(
            "память назначенной единицы, длина слепка до и после: " +
            $"{designatedBefore.Length} и {designatedAfter.Length}; изменилась: " +
            $"{!string.Equals(designatedBefore, designatedAfter, StringComparison.Ordinal)}");
        _output.WriteLine(
            $"общая память ближайших соседей: было {sharedBefore.Count}, стало {sharedAfter.Count}; " +
            $"добавлено только проверенных правильных ответов: {addedTargets.Count}");
        _output.WriteLine(
            $"ответ соседнего направления до и после: '{neighbourAnswerBefore}' и '{neighbourAnswerAfter}'");
    }

    // Decisive test 6. A substitution of the rejected text and an unknown recipient are detected BEFORE
    // any write to memory.
    [Fact]
    public async Task Decisive06_SubstitutedRejectedTextAndUnknownReceiverAreRefusedBeforeAnyWrite()
    {
        // A machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var versionBefore = machine.CurrentStateVersion;

        // A substitution of the first kind: the untranslated source is substituted for the given answer.
        var sourceAsRejected = BuildLesson(
            lessonId: $"r34fb-correction-{row.Id}",
            sourceText: row.SourceEn,
            actualRejectedAnswer: row.SourceEn,
            verifiedCorrectAnswer: row.GoldRu,
            verificationProvenance: "InternalResultExaminer: missing predicate");
        Assert.False(sourceAsRejected.IsSuccess);
        Assert.Equal("REJECTED_ANSWER_SUBSTITUTED_BY_SOURCE", sourceAsRejected.ErrorCode);

        // A substitution of the second kind: the rejected side equals the verified right one, that
        // is, there is nothing to correct and no lesson comes out of this.
        var sameAsVerified = BuildLesson(
            lessonId: $"r34fb-correction-{row.Id}",
            sourceText: row.SourceEn,
            actualRejectedAnswer: row.GoldRu,
            verifiedCorrectAnswer: row.GoldRu,
            verificationProvenance: "InternalResultExaminer: missing predicate");
        Assert.False(sameAsVerified.IsSuccess);
        Assert.Equal("REJECTED_EQUALS_VERIFIED_ANSWER", sameAsVerified.ErrorCode);

        // Not one of the rejected attempts touched the state.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);

        // An unknown recipient: a machine assembled on the flow injection path has
        // not a single unit trainer. Formerly such a delivery would have passed "successfully" and
        // trained nothing; now it is called a refusal BEFORE the write.
        var machineWithoutUnits = new TranslationMachine(new TranslationRoutingFlow());
        var unknownReceiver = await DeliverAsync(
            machineWithoutUnits,
            lessonId: $"r34fb-correction-{row.Id}",
            sourceText: row.SourceEn,
            actualRejectedAnswer: "Анна закрыла окно",
            verifiedCorrectAnswer: row.GoldRu,
            verificationProvenance: "InternalResultExaminer: missing predicate");
        Assert.False(unknownReceiver.IsSuccess);
        Assert.Equal("UNKNOWN_LEARNING_RECEIVER", unknownReceiver.ErrorCode);
    }

    // Decisive test 7. The sensitivity control of the snapshot of others' memory. The same delivery by the same
    // adapter, but the recipient is the NEIGHBOURING unit: the snapshot of others' memory must
    // change. Without this control the equality of the snapshots in decisive test 5 could also be given by
    // a snapshot that never changes, that is, "the memory of others has not changed"
    // would stay an assertion and not a measurement.
    [Fact]
    public async Task Decisive07_NeighbourMemorySnapshotChangesWhenTheNeighbourIsTheReceiver()
    {
        // The same cold machine with the eight common lessons of the assigned direction.
        var machine = await ColdMachineWithEightLessonsAsync();

        // The snapshots BEFORE the delivery: separately the memory of others, separately the memory of the assigned unit.
        var neighboursBefore = SnapshotNeighbourMemory(machine);
        var designatedBefore = SnapshotDesignatedMemory(machine);

        // The request of the neighbouring direction Russian→English and its verified right
        // answer. The right answer is kept here, in the test harness, and not in the product
        // function of choosing an answer.
        const string neighbourSource = "Анна открыла дверь";
        const string neighbourVerified = "Anna opened the door";

        // The answer actually given by the neighbouring unit is read by the real product
        // reader: the rejected side of the lesson must be what the product answered.
        var neighbourIssued = await ReadThroughProductAsync(
            machine, neighbourSource, "decisive07-neighbour-before", "ru", "en");

        // The prerequisite of the control: there really is something to correct. If the neighbouring
        // unit already answered right, the delivery would be lawfully rejected, and
        // the sensitivity control would measure nothing.
        Assert.NotEqual(neighbourVerified, neighbourIssued);

        // The delivery of one confirmed correction to the NEIGHBOURING unit by the same adapter.
        var delivered = await DeliverAsync(
            machine,
            direction: TranslationDirection.RU_EN,
            lessonId: "r34fb-sensitivity-ruen",
            sourceText: neighbourSource,
            actualRejectedAnswer: neighbourIssued,
            verifiedCorrectAnswer: neighbourVerified,
            verificationProvenance: "InternalResultExaminer: wrong target subject");
        Assert.True(delivered.IsSuccess, delivered.ErrorMessage);

        // The snapshots AFTER the delivery.
        var neighboursAfter = SnapshotNeighbourMemory(machine);
        var designatedAfter = SnapshotDesignatedMemory(machine);

        // The main measurement of the control: the snapshot of others' memory HAS CHANGED. So the equality
        // of the snapshots in decisive test 5 is a real measurement of invariance and not a blind check.
        Assert.NotEqual(neighboursBefore, neighboursAfter);

        // The reverse side of the same invariant: on a delivery to the neighbour the memory of the assigned
        // unit has stayed exactly the same.
        Assert.Equal(designatedBefore, designatedAfter);

        // The panel of the control is printed to the log of the run, so that the comparison is visible
        // to a human and not only counted by an assertion.
        _output.WriteLine($"сосед, ответ до доставки: {neighbourIssued}");
        _output.WriteLine($"сосед, проверенный правильный ответ: {neighbourVerified}");
        _output.WriteLine(
            "снимок чужой памяти изменился: " +
            $"{!string.Equals(neighboursBefore, neighboursAfter, StringComparison.Ordinal)}");
        _output.WriteLine(
            "снимок назначенной единицы изменился: " +
            $"{!string.Equals(designatedBefore, designatedAfter, StringComparison.Ordinal)}");
    }

    // ── The common harness ────────────────────────────────────────────────────────

    // ColdMachineWithEightLessonsAsync creates a cold translation machine and trains it
    // with the eight common lessons through the already existing product entry of training.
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
        var batch = new TranslationLearningBatch(
            BatchId: "r34fb-base-eight",
            DomainTag: TranslationMachine.DomainTag,
            Examples: examples,
            SourceIds: ["T-ENRU"]);
        // The batch is fed into the existing receiver of batch training.
        var result = await machine.TrainStructuredBatchAsync(batch);
        // Without an accepted batch any further measurement is meaningless.
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return machine;
    }

    // BuildSeedLesson assembles ONE initial lesson of the executing unit exactly in the
    // form that the training recipient reads. The rejected side here is
    // the untranslated source, because an initial lesson had no given answer
    // yet; in a product correction the actually given answer stands there.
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

    // ReadThroughProductAsync reads the answer by the REAL product reader: the orchestrator
    // of the translation machine, the routing flow, the trained adapter of the direction and the output
    // of the executing unit. The harness does not read the internal dictionary.
    // The topic of the request is a separate argument that stands AFTER the languages, so that the former calls with
    // positional languages keep their behaviour. The topic is needed by the cross-topic
    // test: one and the same lesson is read in its own and in a foreign topic.
    private static async Task<string> ReadThroughProductAsync(
        TranslationMachine machine,
        string sourceText,
        string probeId,
        string sourceLanguage = "en",
        string targetLanguage = "ru",
        string topicDomain = Topic)
    {
        // The output goes by the same product path; only the text of the answer is given outside.
        var issuance = await IssueThroughProductAsync(
            machine, sourceText, probeId, topicDomain, sourceLanguage, targetLanguage);

        // The answer is taken from the human field of the orchestrator's result.
        return issuance.FinalHumanResult;
    }

    // CountCorrectTrainRowsAsync counts how many of the eight training rows are read
    // right by the real product reader. This is a measure of the retention of what was learned.
    private static async Task<int> CountCorrectTrainRowsAsync(TranslationMachine machine, string probePrefix)
    {
        // The counter of right answers on the training rows.
        var correct = 0;
        foreach (var row in TrainRows)
        {
            var answer = await ReadThroughProductAsync(machine, row.SourceEn, $"{probePrefix}-{row.Id}");
            if (string.Equals(answer, row.GoldRu, StringComparison.Ordinal))
                correct++;
        }

        return correct;
    }

    // SnapshotNeighbourMemory captures the state of ALL the units except the assigned one:
    // the parser, the verifier and the five other executing units.
    private static string SnapshotNeighbourMemory(TranslationMachine machine)
    {
        // The snapshot of the state is taken by the product export and not by reading fields.
        var export = machine.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        var checkpoint = export.Value!;

        // Only the extraneous parts of the state are collected.
        var neighbours = new
        {
            tokenizer = checkpoint.SemanticTokenizer,
            verifier = checkpoint.QualityVerifier,
            executors = checkpoint.Executors
                .Where(executor => executor.Direction != DesignatedDirection)
                .OrderBy(executor => executor.Direction.ToString(), StringComparer.Ordinal)
                .ToList()
        };

        return JsonSerializer.Serialize(neighbours, TranslationCheckpointJsonOptions.Standard);
    }

    // SnapshotDesignatedMemory captures the state of ONLY the assigned unit.
    private static string SnapshotDesignatedMemory(TranslationMachine machine)
    {
        // The same product snapshot, another part of it.
        var export = machine.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        var designated = export.Value!.Executors.Single(executor => executor.Direction == DesignatedDirection);
        return JsonSerializer.Serialize(designated, TranslationCheckpointJsonOptions.Standard);
    }

    // SnapshotSharedPairs captures the translations of the common nearest-neighbour memory. By the construction
    // of the product this memory is ONE for all directions and is the assigned bridge
    // between training and reading, so its growth is an expected consequence of the delivery.
    private static List<string> SnapshotSharedPairs(TranslationMachine machine)
    {
        // The same product snapshot, the part of the common memory.
        var export = machine.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);
        return export.Value!.KnnStore.Entries.Select(entry => entry.Target).OrderBy(t => t, StringComparer.Ordinal).ToList();
    }

    // Subtract returns the translations that were not in the former snapshot of the common memory.
    private static IReadOnlyList<string> Subtract(List<string> after, List<string> before)
    {
        // A copy of the former list: the matches are struck out of it one by one.
        var remaining = new List<string>(before);
        var added = new List<string>();
        foreach (var target in after)
        {
            // A matched translation is struck out, an unmatched one is considered added.
            if (!remaining.Remove(target))
                added.Add(target);
        }

        return added;
    }

    // ── Access by name to the adapter proposed by the card ───────────────────────────

    // FindProductType looks for a product type by name in the assembly of the translation domain project.
    private static Type? FindProductType(string fullName)
        => typeof(TranslationMachine).Assembly.GetType(fullName, throwOnError: false);

    // CreateAdapterAndCorrection creates the adapter and the record of a confirmed correction.
    private static (object Adapter, object Correction, Type AdapterType) CreateAdapterAndCorrection(
        string lessonId,
        string sourceText,
        string actualRejectedAnswer,
        string verifiedCorrectAnswer,
        string verificationProvenance)
    {
        // The type of the adapter must exist in the product.
        var adapterType = FindProductType(AdapterTypeName);
        Assert.NotNull(adapterType);
        // The type of the record of a confirmed correction must exist in the product.
        var correctionType = FindProductType(CorrectionTypeName);
        Assert.NotNull(correctionType);

        // The adapter is created without arguments: it has no state of its own.
        var adapter = Activator.CreateInstance(adapterType!);
        Assert.NotNull(adapter);

        // The record of the correction is assembled by the declared order of the fields.
        var correction = Activator.CreateInstance(
            correctionType!,
            lessonId,
            DesignatedDirection,
            Topic,
            sourceText,
            actualRejectedAnswer,
            verifiedCorrectAnswer,
            0.0,
            verificationProvenance);
        Assert.NotNull(correction);

        return (adapter!, correction!, adapterType!);
    }

    // BuildLesson calls assembling a lesson without a write to memory.
    private static OperationResult<TranslationLearningExample> BuildLesson(
        string lessonId,
        string sourceText,
        string actualRejectedAnswer,
        string verifiedCorrectAnswer,
        string verificationProvenance)
    {
        // The adapter and the record of the correction are created by the common harness.
        var (adapter, correction, adapterType) = CreateAdapterAndCorrection(
            lessonId, sourceText, actualRejectedAnswer, verifiedCorrectAnswer, verificationProvenance);

        // Assembling a lesson must be a public member of the adapter.
        var method = adapterType.GetMethod("BuildLesson", BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        // The result of the assembling is an ordinary operation result envelope of the common infrastructure.
        var invoked = method!.Invoke(adapter, [correction]);
        return Assert.IsAssignableFrom<OperationResult<TranslationLearningExample>>(invoked);
    }

    // DeliverAsync calls the delivery of a confirmed correction to the existing training
    // receiver of the assigned unit.
    private static async Task<OperationResult<LearningBatchResult>> DeliverAsync(
        TranslationMachine machine,
        string lessonId,
        string sourceText,
        string actualRejectedAnswer,
        string verifiedCorrectAnswer,
        string verificationProvenance)
    {
        // The adapter and the record of the correction are created by the common harness.
        var (adapter, correction, adapterType) = CreateAdapterAndCorrection(
            lessonId, sourceText, actualRejectedAnswer, verifiedCorrectAnswer, verificationProvenance);

        // The delivery must be a public member of the adapter.
        var method = adapterType.GetMethod("DeliverAsync", BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        // The delivery returns a task with an ordinary result envelope of a training batch.
        var invoked = method!.Invoke(adapter, [machine, correction, CancellationToken.None]);
        var task = Assert.IsAssignableFrom<Task<OperationResult<LearningBatchResult>>>(invoked);
        return await task;
    }

    // CreateAdapterAndCorrection with an EXPLICITLY named direction of the recipient. The former call
    // without a direction keeps its behaviour and trains the assigned unit; this
    // overload is needed by the sensitivity control, where the recipient is the NEIGHBOURING unit.
    private static (object Adapter, object Correction, Type AdapterType) CreateAdapterAndCorrection(
        TranslationDirection direction,
        string lessonId,
        string sourceText,
        string actualRejectedAnswer,
        string verifiedCorrectAnswer,
        string verificationProvenance)
    {
        // The type of the adapter must exist in the product.
        var adapterType = FindProductType(AdapterTypeName);
        Assert.NotNull(adapterType);
        // The type of the record of a confirmed correction must exist in the product.
        var correctionType = FindProductType(CorrectionTypeName);
        Assert.NotNull(correctionType);

        // The adapter is created without arguments: it has no state of its own.
        var adapter = Activator.CreateInstance(adapterType!);
        Assert.NotNull(adapter);

        // The record of the correction is assembled by the declared order of the fields, with the named
        // direction of the recipient instead of the constant assigned one.
        var correction = Activator.CreateInstance(
            correctionType!,
            lessonId,
            direction,
            Topic,
            sourceText,
            actualRejectedAnswer,
            verifiedCorrectAnswer,
            0.0,
            verificationProvenance);
        Assert.NotNull(correction);

        return (adapter!, correction!, adapterType!);
    }

    // DeliverAsync with an EXPLICITLY named direction of the recipient: the same product
    // adapter and the same training receiver, another trainable unit.
    private static async Task<OperationResult<LearningBatchResult>> DeliverAsync(
        TranslationMachine machine,
        TranslationDirection direction,
        string lessonId,
        string sourceText,
        string actualRejectedAnswer,
        string verifiedCorrectAnswer,
        string verificationProvenance)
    {
        // The adapter and the record of the correction are created by the overload with a direction.
        var (adapter, correction, adapterType) = CreateAdapterAndCorrection(
            direction, lessonId, sourceText, actualRejectedAnswer, verifiedCorrectAnswer, verificationProvenance);

        // The delivery must be a public member of the adapter.
        var method = adapterType.GetMethod("DeliverAsync", BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        // The delivery returns a task with an ordinary result envelope of a training batch.
        var invoked = method!.Invoke(adapter, [machine, correction, CancellationToken.None]);
        var task = Assert.IsAssignableFrom<Task<OperationResult<LearningBatchResult>>>(invoked);
        return await task;
    }

    // ── The delivery of a training correction FROM AN ORDINARY FLOW (work item Q22/R34-FB) ──
    //
    // What is measured here and how it differs from the tests above. The tests above
    // delivered a correction assembled by the HARNESS directly in the form of a record of a confirmed
    // correction. The tests below begin with a record of an ORDINARY FLOW that is assembled by
    // the real pair producer from the agent algorithms project and carry it through
    // the NEW product intake (TranslationOrdinaryFlowCorrectionIntake). This way
    // it is precisely the joint of two ready halves that is checked, which did not exist in the product.
    //
    // What these three tests do NOT prove.
    //   * There is no call of the intake from a live request handler here: the decision
    //     "to deliver" is still taken by the calling side, and the card does not
    //     change this.
    //   * The path of an arbiter's refusal in the pair producer is not replayed here: its rules
    //     fire on texts about tokens and repeated calls of the provider, while this slice introduces
    //     no new topics. The kind of the signal is submitted verbatim by the same word with which
    //     the producer itself marks a refusal (22.AgentAlgorithms/Pipeline/
    //     InternalFirstAiSupport.cs, line 213).
    //   * The idempotency of a repeated delivery of one identifier stays an open
    //     prerequisite, as in the tests above.

    // Delivery 1. A record of an ordinary flow becomes a lesson: the answer of the assigned row
    // changes to the verified right one, while the neighbouring row being corrected and the eight
    // training rows stay exactly the same.
    [Fact]
    public async Task Delivery01_OrdinaryFlowRecordBecomesLessonAndChangesOnlyTheAddressedAnswer()
    {
        // A cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var neighbourRow = ExamRows[1];

        // The snapshot of the answers BEFORE the delivery on both rows being corrected, by the real reader.
        // The assigned row is output while keeping the WHOLE result of the orchestrator: from it
        // the product captures the receipt of the shown output.
        var before = new Dictionary<string, string>(StringComparer.Ordinal);
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-01-issued");
        before[row.Id] = issuance.FinalHumanResult;
        before[neighbourRow.Id] = await ReadThroughProductAsync(
            machine, neighbourRow.SourceEn, $"q22-01-before-{neighbourRow.Id}");

        // The answer of the assigned row before the delivery exists and is NOT the right one:
        // otherwise there would be nothing to correct and the measurement would turn out empty.
        Assert.True(before.ContainsKey(row.Id), $"в слепке ответов до доставки нет строки '{row.Id}'");
        var issuedAnswer = before[row.Id];
        Assert.False(string.IsNullOrWhiteSpace(issuedAnswer));
        Assert.NotEqual(row.GoldRu, issuedAnswer);

        // The retention of the training rows BEFORE the delivery: without this number the word "stayed" below
        // would be an assertion without a basis.
        var retainedBefore = await CountCorrectTrainRowsAsync(machine, "q22-01-before");
        Assert.Equal(TrainRows.Length, retainedBefore);

        // The record of an ordinary flow is assembled by the REAL pair producer from the agent
        // algorithms project: the internal attempt is the actually read answer, the external
        // answer is the verified right translation.
        var package = new Aa.ExternalAiRequestPackage(
            row.SourceEn,
            "TRANSLATE_OP",
            issuedAnswer,
            0.50,
            $"The internal model is missing coverage for {RequiredMarker}.",
            "Russian sentence that keeps the negation of the English source.",
            []);
        var produced = new Aa.ExternalAiResultAdapter().Adapt(package, row.GoldRu, TranslationMachine.DomainTag);
        Assert.True(produced.IsSuccess, produced.ErrorMessage);
        var record = produced.Value!;

        // The producer recognised the pair as fit and kept both its sides separately.
        Assert.Equal("external_answer_adapted_for_dpo", record.SignalType);
        Assert.Equal(issuedAnswer, record.InternalAttempt);
        Assert.Equal(row.GoldRu, record.ExternalAnswer);
        // The adapted text is NOT the given answer: it is precisely its substitution that is checked
        // by the sensitivity experiment, so their difference is recorded here explicitly.
        Assert.NotEqual(record.InternalAttempt, record.AdaptedAnswer);

        // The fields of the record of an ordinary flow are passed to the product intake together with
        // the RECEIPT of the shown output: the intake takes the topic, the direction and the request from
        // it and not from the arguments. The rejected side of the lesson becomes the ACTUALLY given
        // answer and not the adapted text and not the original request.
        var receipt = CaptureIssuedReceipt(row.SourceEn, issuance);
        var delivered = await new TranslationOrdinaryFlowCorrectionIntake().AcceptAsync(
            machine,
            issuedReceipt: receipt,
            learningDomain: record.Domain,
            recordOriginalRequest: record.OriginalRequest,
            issuedInternalAnswer: record.InternalAttempt,
            verifiedExternalAnswer: record.ExternalAnswer,
            signalType: record.SignalType,
            lessonId: $"q22-delivery-{row.Id}",
            verificationProvenance: $"Проверяющий ответа продукта: не найден предмет '{CorrectedSubject}'.");

        // The delivery is successful: the lesson reached the assigned recipient. This is a PREREQUISITE and not
        // a proof of rightness: the answer read below serves as the proof.
        Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
        Assert.Contains(
            TranslationUnitIds.ExecutorFor(DesignatedDirection), delivered.Value!.Batch.PromotedUnitIds);

        // A repeated reading of THE SAME row by the ordinary path: the answer became the verified right one,
        // and the object changed from the foreign one to the right one.
        var after = await ReadThroughProductAsync(machine, row.SourceEn, "q22-01-after");
        Assert.Equal(row.GoldRu, after);
        Assert.True(
            after.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"в ответе после доставки нет предмета '{CorrectedSubject}': '{after}'");
        Assert.True(
            !after.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"в ответе после доставки остался чужой предмет '{IssuedSubject}': '{after}'");

        // The neighbouring row being corrected is not touched: the answer is the same as it was before the delivery, and
        // it still did not become right.
        Assert.True(before.ContainsKey(neighbourRow.Id), $"в слепке ответов до доставки нет строки '{neighbourRow.Id}'");
        var neighbourAfter = await ReadThroughProductAsync(machine, neighbourRow.SourceEn, "q22-01-neighbour-after");
        Assert.Equal(before[neighbourRow.Id], neighbourAfter);
        Assert.NotEqual(neighbourRow.GoldRu, neighbourAfter);

        // The retention of the eight training rows stayed complete.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(machine, "q22-01-after"));

        // The training panel is printed to the log of the run, so that a human sees the change
        // as numbers and not only as a counted assertion. It does not change the expectations.
        _output.WriteLine($"запрос: '{row.SourceEn}'");
        _output.WriteLine($"ответ до доставки: '{issuedAnswer}'");
        _output.WriteLine($"ответ после доставки: '{after}'");
        _output.WriteLine($"соседняя строка '{neighbourRow.SourceEn}': до '{before[neighbourRow.Id]}', после '{neighbourAfter}'");
        _output.WriteLine($"удержание учебных строк: было {retainedBefore} из {TrainRows.Length}");
    }

    // Delivery 2. A record of an ordinary flow with the signal kind "arbiter's refusal" does not become
    // a lesson: the intake refuses with a named code, and the state is not touched.
    [Fact]
    public async Task Delivery02_ArbiterRejectionSignalNeverBecomesALesson()
    {
        // The same cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-02-issued");
        var issuedAnswer = issuance.FinalHumanResult;
        var versionBefore = machine.CurrentStateVersion;
        var retainedBefore = await CountCorrectTrainRowsAsync(machine, "q22-02-before");

        // The kind of the signal is submitted verbatim by the word with which the pair producer
        // of an ordinary flow itself marks an arbiter's refusal. All the OTHER fields are fit here, and
        // the receipt is captured from a real output: this way the refusal can come only from the check
        // of the signal kind and from nowhere else.
        var delivered = await new TranslationOrdinaryFlowCorrectionIntake().AcceptAsync(
            machine,
            issuedReceipt: CaptureIssuedReceipt(row.SourceEn, issuance),
            learningDomain: TranslationMachine.DomainTag,
            recordOriginalRequest: row.SourceEn,
            issuedInternalAnswer: issuedAnswer,
            verifiedExternalAnswer: row.GoldRu,
            signalType: "external_answer_rejected_by_arbiter",
            lessonId: $"q22-delivery-rejected-{row.Id}",
            verificationProvenance: "Арбитр: внешний ответ забракован.");

        // The refusal is named, and it is precisely the refusal about the signal kind.
        Assert.False(delivered.IsSuccess);
        Assert.Equal("FEEDBACK_SIGNAL_IS_ARBITER_REJECTION", delivered.ErrorCode);

        // The state was not published: the refusal happened BEFORE any write to memory.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);

        // The answer of the ordinary path to the same row did not change by a single character.
        Assert.Equal(issuedAnswer, await ReadThroughProductAsync(machine, row.SourceEn, "q22-02-after"));

        // The retention of the eight training rows did not change.
        Assert.Equal(retainedBefore, await CountCorrectTrainRowsAsync(machine, "q22-02-after"));
    }

    // Delivery 3. A substitution of the rejected side by the untranslated source is rejected BEFORE
    // the write.
    //
    // What has changed here together with the contract of the receipt. Formerly such a substitution reached
    // the adapter and received ITS refusal code. Now it is caught EARLIER: the rejected
    // side of the record must match the ACTUALLY shown answer from the receipt, while
    // the untranslated source was not a shown answer. This is stricter than before, and the expectation
    // is changed to an already approved contract and not to a defect. The adapter's own
    // admission did not become unreachable by this: it is still exercised by decisive
    // test 6, which assembles a lesson directly and receives its code
    // `REJECTED_ANSWER_SUBSTITUTED_BY_SOURCE`.
    [Fact]
    public async Task Delivery03_SourceAsRejectedSideIsRefusedBeforeAnyWrite()
    {
        // The same cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-03-issued");
        var issuedAnswer = issuance.FinalHumanResult;
        var versionBefore = machine.CurrentStateVersion;

        // The record of an ordinary flow is assembled by the same real producer, but in the place
        // of the internal attempt stands the UNTRANSLATED SOURCE instead of the given answer.
        var package = new Aa.ExternalAiRequestPackage(
            row.SourceEn,
            "TRANSLATE_OP",
            row.SourceEn,
            0.50,
            $"The internal model is missing coverage for {RequiredMarker}.",
            "Russian sentence that keeps the negation of the English source.",
            []);
        var produced = new Aa.ExternalAiResultAdapter().Adapt(package, row.GoldRu, TranslationMachine.DomainTag);
        Assert.True(produced.IsSuccess, produced.ErrorMessage);
        var record = produced.Value!;

        // The producer kept the substituted source verbatim: the substitution reached the entry
        // of the intake and did not disappear on the way.
        Assert.Equal(row.SourceEn, record.InternalAttempt);
        Assert.NotEqual(issuedAnswer, record.InternalAttempt);

        // The same handover of the fields to the intake as in a fit delivery.
        var delivered = await new TranslationOrdinaryFlowCorrectionIntake().AcceptAsync(
            machine,
            issuedReceipt: CaptureIssuedReceipt(row.SourceEn, issuance),
            learningDomain: record.Domain,
            recordOriginalRequest: record.OriginalRequest,
            issuedInternalAnswer: record.InternalAttempt,
            verifiedExternalAnswer: record.ExternalAnswer,
            signalType: record.SignalType,
            lessonId: $"q22-delivery-substituted-{row.Id}",
            verificationProvenance: $"Проверяющий ответа продукта: не найден предмет '{CorrectedSubject}'.");

        // The refusal is named: the substituted source does not equal the shown answer.
        Assert.False(delivered.IsSuccess);
        Assert.Equal("FEEDBACK_RECEIPT_ANSWER_IS_NOT_THE_ISSUED_ANSWER", delivered.ErrorCode);

        // The state was not published and the answer of the ordinary path has not changed.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);
        Assert.Equal(issuedAnswer, await ReadThroughProductAsync(machine, row.SourceEn, "q22-03-after"));
    }

    // Delivery 4. AN ORDINARY CALL: the record of an ordinary flow is given whole to the product
    // caller from the model orchestrator project, and after this an ordinary request answers
    // with the verified right translation.
    //
    // Why this is a separate test. Delivery tests 1-3 call the intake
    // of the translation assembly directly, that is, they check the intake itself. As long as not a single
    // product caller calls it, the correcting answer does not become a lesson
    // under any ordinary request. Here it is precisely the caller that is checked:
    // `OrchestratorModel.Logical.TranslationCorrectionDeliveryFromOrdinaryFlow`. It lives
    // in the model orchestrator project, because that one already references BOTH assemblies, and no new
    // dependency between the agent algorithms assembly and the translation assembly appears.
    [Fact]
    public async Task Delivery04_OrdinaryCallerFromOrchestratorDeliversTheWholeRecord()
    {
        // A cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];

        // An ordinary request gives a wrong answer: otherwise there would be nothing to correct. The result
        // of the orchestrator is kept whole: from it the product captures the receipt of the output.
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-04-issued");
        var issuedAnswer = issuance.FinalHumanResult;
        Assert.False(string.IsNullOrWhiteSpace(issuedAnswer));
        Assert.NotEqual(row.GoldRu, issuedAnswer);

        // The real pair producer assembles the record of an ordinary flow.
        var package = new Aa.ExternalAiRequestPackage(
            row.SourceEn,
            "TRANSLATE_OP",
            issuedAnswer,
            0.50,
            $"The internal model is missing coverage for {RequiredMarker}.",
            "Russian sentence that keeps the negation of the English source.",
            []);
        var produced = new Aa.ExternalAiResultAdapter().Adapt(package, row.GoldRu, TranslationMachine.DomainTag);
        Assert.True(produced.IsSuccess, produced.ErrorMessage);

        // The record is passed to the caller WHOLE, as it is: the caller itself parses it into simple
        // values. It takes the topic, the direction and the request from the RECEIPT, and the
        // reason of the correction is given by the real answer examiner in this same call:
        // the harness names only the lesson identifier and the meaning markers of the right
        // answer, that is, the negation AND the object.
        var caller = new OrchestratorModel.Logical.TranslationCorrectionDeliveryFromOrdinaryFlow();
        var delivered = await caller.DeliverAsync(
            machine,
            CaptureIssuedReceipt(row.SourceEn, issuance),
            produced.Value!,
            lessonId: $"q22-ordinary-call-{row.Id}",
            requiredMeaningMarkers: row.Required);

        // The delivery through an ordinary call did not refuse and reached the assigned unit. This is
        // a prerequisite; the answer read below serves as the proof.
        Assert.True(delivered.IsSuccess, delivered.ErrorMessage);
        Assert.Contains(
            TranslationUnitIds.ExecutorFor(DesignatedDirection), delivered.Value!.Batch.PromotedUnitIds);

        // The recorded reason of the correction is named by the real examiner and contains
        // the lost OBJECT and not only the negation, which is in both versions.
        Assert.True(
            delivered.Value.RecordedVerificationProvenance.Contains(
                CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"в записанной причине '{delivered.Value.RecordedVerificationProvenance}' не назван " +
            $"потерянный предмет '{CorrectedSubject}'");

        // An ordinary request now answers with the verified right translation.
        var after = await ReadThroughProductAsync(machine, row.SourceEn, "q22-04-after");
        Assert.Equal(row.GoldRu, after);

        // The retention of the eight training rows stayed complete.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(machine, "q22-04-after"));

        // The second half of the same test: the caller must give the intake
        // the ACTUALLY given answer and not the adapted text. The rejected
        // side cannot be seen directly in the state of the machine: the trained memory keeps only
        // the verified right translation (decisive test 5 measures this). Therefore the rejected
        // side is checked by the behaviour of the admission: a record in which the untranslated source stands in the place
        // of the given answer must receive a refusal of the ADAPTER. If
        // the caller substitutes the adapted text for the rejected side, this admission
        // will stop firing and the refusal will not come.
        var substitutedPackage = new Aa.ExternalAiRequestPackage(
            row.SourceEn,
            "TRANSLATE_OP",
            row.SourceEn,
            0.50,
            $"The internal model is missing coverage for {RequiredMarker}.",
            "Russian sentence that keeps the negation of the English source.",
            []);
        var substituted = new Aa.ExternalAiResultAdapter()
            .Adapt(substitutedPackage, row.GoldRu, TranslationMachine.DomainTag);
        Assert.True(substituted.IsSuccess, substituted.ErrorMessage);
        Assert.Equal(row.SourceEn, substituted.Value!.InternalAttempt);

        // The control of the substitution goes on a SEPARATE cold machine. On the machine above the lesson is already
        // accepted, the answer became right, and then the answer examiner would lawfully say
        // "there is nothing to correct": the refusal would come for another reason and would not measure the substitution.
        var freshMachine = await ColdMachineWithEightLessonsAsync();
        var freshIssuance = await IssueThroughProductAsync(
            freshMachine, row.SourceEn, "q22-04-fresh-issued");
        var refused = await caller.DeliverAsync(
            freshMachine,
            CaptureIssuedReceipt(row.SourceEn, freshIssuance),
            substituted.Value,
            lessonId: $"q22-ordinary-call-substituted-{row.Id}",
            requiredMeaningMarkers: row.Required);
        Assert.False(refused.IsSuccess);
        Assert.Equal("FEEDBACK_RECEIPT_ANSWER_IS_NOT_THE_ISSUED_ANSWER", refused.ErrorCode);

        // The panel of the ordinary call is printed to the log of the run.
        _output.WriteLine($"обычный вызов, запрос: '{row.SourceEn}'");
        _output.WriteLine($"ответ до обычного вызова: '{issuedAnswer}'");
        _output.WriteLine($"ответ после обычного вызова: '{after}'");
    }

    // Delivery 5. A record of a foreign domain does not become a lesson of the translation unit. This is
    // the only protection against writing a foreign lesson into the translation memory, so it
    // is exercised separately and is not merely listed as written.
    [Fact]
    public async Task Delivery05_ForeignDomainRecordNeverBecomesALesson()
    {
        // The same cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-05-issued");
        var issuedAnswer = issuance.FinalHumanResult;
        var versionBefore = machine.CurrentStateVersion;

        // All the fields are fit except the domain: this way the refusal can come only from this branch.
        var delivered = await new TranslationOrdinaryFlowCorrectionIntake().AcceptAsync(
            machine,
            issuedReceipt: CaptureIssuedReceipt(row.SourceEn, issuance),
            learningDomain: "ProjectWikiDomain",
            recordOriginalRequest: row.SourceEn,
            issuedInternalAnswer: issuedAnswer,
            verifiedExternalAnswer: row.GoldRu,
            signalType: "external_answer_adapted_for_dpo",
            lessonId: $"q22-foreign-domain-{row.Id}",
            verificationProvenance: $"Проверяющий ответа продукта: не найден предмет '{CorrectedSubject}'.");

        // The refusal is named, and it is precisely the refusal about a foreign domain.
        Assert.False(delivered.IsSuccess);
        Assert.Equal("FEEDBACK_DOMAIN_IS_NOT_TRANSLATION", delivered.ErrorCode);

        // The state was not published and the answer of the ordinary path has not changed.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);
        Assert.Equal(issuedAnswer, await ReadThroughProductAsync(machine, row.SourceEn, "q22-05-after"));
    }

    // Delivery 6. A record with an unknown signal kind does not become a lesson: the intake
    // has checked nothing about such content, and it must not be silently taught.
    [Fact]
    public async Task Delivery06_UnknownSignalKindNeverBecomesALesson()
    {
        // The same cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-06-issued");
        var issuedAnswer = issuance.FinalHumanResult;
        var versionBefore = machine.CurrentStateVersion;

        // All the fields are fit except the signal kind: it is named neither by a fit pair nor by
        // a known arbiter's refusal.
        var delivered = await new TranslationOrdinaryFlowCorrectionIntake().AcceptAsync(
            machine,
            issuedReceipt: CaptureIssuedReceipt(row.SourceEn, issuance),
            learningDomain: TranslationMachine.DomainTag,
            recordOriginalRequest: row.SourceEn,
            issuedInternalAnswer: issuedAnswer,
            verifiedExternalAnswer: row.GoldRu,
            signalType: "external_answer_queued_for_human_review",
            lessonId: $"q22-unknown-signal-{row.Id}",
            verificationProvenance: $"Проверяющий ответа продукта: не найден предмет '{CorrectedSubject}'.");

        // The refusal is named, and it is precisely the refusal about an unknown signal kind.
        Assert.False(delivered.IsSuccess);
        Assert.Equal("FEEDBACK_SIGNAL_IS_NOT_A_LEARNING_PAIR", delivered.ErrorCode);

        // The state was not published and the answer of the ordinary path has not changed.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);
        Assert.Equal(issuedAnswer, await ReadThroughProductAsync(machine, row.SourceEn, "q22-06-after"));
    }

    // ── The address of the shown output's receipt (row 2 of the owner's repair queue) ───
    //
    // What is measured here and why this is a separate test. Delivery 1 above proved
    // that a correction in ITS OWN topic changes the answer of the assigned row. The owner observed
    // something else: on the same harness with a SUBSTITUTED topic the delivery returned success, the lesson
    // went to a foreign address, and a repeated reading in the original topic again gave the former
    // wrong answer. The calling side saw a success along the way. The test below
    // requires a NAMED REFUSAL before the lesson is written in the same place.
    //
    // Why it is the OBJECT that is measured and not the negation. In the eighth row being corrected both
    // versions of the answer are negative: "не" (not) stands both in "Анна не открыла дверь" (the door) and in
    // "Анна не открыла окно" (the window). A check by one common marker would let through an answer
    // opposite in meaning: exactly the trap that the owner found in the evaluator
    // of translations, where the common marker `This` let through an answer with the reverse meaning. Therefore
    // the object is measured here: the door against the window.
    //
    // What this test does NOT prove. It does not prove the AUTHENTICITY of the receipt:
    // a calling side that consistently forges both halves of the address is not detected
    // here. The authenticity of the receipt and a simultaneous repetition are a separate
    // contract being designed, and this slice does not begin it.

    // SubstitutedTopic is a foreign topic from the owner's observation: it is not the one in which
    // the request was really put and the answer was really shown.
    private const string SubstitutedTopic = "other";

    // CorrectedSubject is the OBJECT of the verified right answer of the eighth row.
    // It is precisely it that is lost in the given answer, and it is precisely it that proves that the correction was learned.
    private const string CorrectedSubject = "окно";

    // IssuedSubject is the object of the WRONG given answer: it is taken from a foreign row.
    private const string IssuedSubject = "дверь";

    // Address 1. A substitution of ONLY the topic in the receipt of the shown output receives a named
    // refusal BEFORE the lesson is written, names both addresses, and not a single memory changes:
    // the original translation stays the former one, and the answer of the neighbouring row stays the former one.
    [Fact]
    public async Task ReceiptAddress01_SubstitutedTopicIsRefusedBeforeTrainingAndNamesBothAddresses()
    {
        // A cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];
        var neighbourRow = ExamRows[1];

        // An ordinary output in ITS OWN topic: it is precisely its address that will be substituted.
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-addr01-issued");
        var issuedAnswer = issuance.FinalHumanResult;

        // The prerequisite of the measurement: the answer is not empty, is not the right one, and what is lost is precisely
        // the OBJECT. The negation proves nothing here: it is in both versions.
        Assert.False(string.IsNullOrWhiteSpace(issuedAnswer));
        Assert.NotEqual(row.GoldRu, issuedAnswer);
        Assert.True(
            !issuedAnswer.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"предпосылка не выполнена: в выданном ответе '{issuedAnswer}' уже есть предмет " +
            $"'{CorrectedSubject}', значит исправлять нечего и контроль ничего не измерит");
        Assert.True(
            issuedAnswer.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"предпосылка не выполнена: в выданном ответе '{issuedAnswer}' нет чужого предмета " +
            $"'{IssuedSubject}', на котором и видна потеря предмета");

        // The snapshots BEFORE the attempt of the delivery: the version of the state, the retention of the training rows and
        // the answer of the neighbouring row being corrected. Without them the words "has not changed" below would be
        // an assertion without a basis.
        var versionBefore = machine.CurrentStateVersion;
        var retainedBefore = await CountCorrectTrainRowsAsync(machine, "q22-addr01-before");
        var neighbourBefore = await ReadThroughProductAsync(
            machine, neighbourRow.SourceEn, "q22-addr01-neighbour-before");

        // The answer to THE SAME request in a FOREIGN topic before the attempt of the delivery: it is needed so that
        // the cross-topic invariance is read by numbers and not supposed.
        var foreignTopicBefore = await ReadThroughProductAsync(
            machine, row.SourceEn, "q22-addr01-foreign-before", "en", "ru", SubstitutedTopic);

        // The receipt is captured from this output by the PRODUCT: it takes the topic, the direction, the address
        // of the recipient and the version from its own readings and not from the caller.
        var receipt = CaptureIssuedReceipt(row.SourceEn, issuance);

        // ONLY the topic is substituted. The request, the shown answer, the direction and the address of the recipient
        // captured at the output stay the same: "with the other fields right".
        var substituted = receipt with { TopicDomain = SubstitutedTopic };

        // The record of an ordinary flow is assembled by the REAL pair producer.
        var record = BuildOrdinaryFlowRecord(row.SourceEn, issuedAnswer, row.GoldRu);

        // The delivery through the ordinary confirmation point with a substituted topic.
        var delivered = await new OrchestratorModel.Logical.TranslationCorrectionDeliveryFromOrdinaryFlow()
            .DeliverAsync(
                machine,
                substituted,
                record,
                lessonId: $"q22-addr01-substituted-topic-{row.Id}",
                requiredMeaningMarkers: row.Required);

        // The main expectation: this is a NAMED refusal and not a success.
        Assert.True(
            !delivered.IsSuccess,
            "подмена только темы в квитанции показанной выдачи была ПРИНЯТА: " +
            "урок уходит по чужому адресу, а вызывающая сторона видит успех");
        Assert.Equal("FEEDBACK_RECEIPT_ADDRESS_IS_NOT_THE_ISSUED_ADDRESS", delivered.ErrorCode);

        // The refusal names BOTH addresses, so that a human sees the divergence himself.
        Assert.True(
            delivered.ErrorMessage.Contains($"@{Topic}", StringComparison.Ordinal),
            $"в тексте отказа нет адреса, снятого при выдаче ('@{Topic}'): '{delivered.ErrorMessage}'");
        Assert.True(
            delivered.ErrorMessage.Contains($"@{SubstitutedTopic}", StringComparison.Ordinal),
            $"в тексте отказа нет адреса подмены ('@{SubstitutedTopic}'): '{delivered.ErrorMessage}'");

        // Not a single memory is touched: no new version of the state was published.
        Assert.Equal(versionBefore, machine.CurrentStateVersion);

        // The original translation is the former one, and the object is still the foreign one.
        var afterRefusal = await ReadThroughProductAsync(machine, row.SourceEn, "q22-addr01-after");
        Assert.Equal(issuedAnswer, afterRefusal);
        Assert.True(
            !afterRefusal.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"после отказа в исходной теме появился предмет '{CorrectedSubject}': '{afterRefusal}'");

        // The answer to THE SAME request in a FOREIGN topic is also the former one: the lesson did not go there either.
        var foreignTopicAfter = await ReadThroughProductAsync(
            machine, row.SourceEn, "q22-addr01-foreign-after", "en", "ru", SubstitutedTopic);
        Assert.Equal(foreignTopicBefore, foreignTopicAfter);
        Assert.True(
            !foreignTopicAfter.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"после отказа в чужой теме появился предмет '{CorrectedSubject}': '{foreignTopicAfter}'");

        // The answer of the NEIGHBOURING ROW is the former one. This is a check of the isolation by the row and NOT by the topic:
        // the neighbouring row is set in the same topic, so it says nothing about topics.
        // The cross-topic isolation is measured by reading the same request in a foreign topic above and
        // by the separate test of a permitted correction below.
        var neighbourAfter = await ReadThroughProductAsync(
            machine, neighbourRow.SourceEn, "q22-addr01-neighbour-after");
        Assert.Equal(neighbourBefore, neighbourAfter);

        // The retention of the eight training rows did not change.
        Assert.Equal(retainedBefore, await CountCorrectTrainRowsAsync(machine, "q22-addr01-retained"));

        // The panel of the refusal is printed to the log of the run, so that the divergence is visible
        // to a human as text and not only as a counted assertion.
        _output.WriteLine($"запрос: '{row.SourceEn}'");
        _output.WriteLine($"тема, в которой ответ был показан: '{Topic}'");
        _output.WriteLine($"тема, подставленная в квитанцию: '{SubstitutedTopic}'");
        _output.WriteLine($"код отказа: {delivered.ErrorCode}");
        _output.WriteLine($"текст отказа: {delivered.ErrorMessage}");
        _output.WriteLine($"ответ в исходной теме после отказа: '{afterRefusal}'");
        _output.WriteLine($"ответ в чужой теме до и после: '{foreignTopicBefore}' и '{foreignTopicAfter}'");
        _output.WriteLine($"ответ соседней строки до и после: '{neighbourBefore}' и '{neighbourAfter}'");
    }

    // Address 2. A PERMITTED correction in its own topic changes the OBJECT of the answer of the assigned
    // row, read by the standard path in the ORIGINAL topic, and does not appear in a foreign topic.
    //
    // Why only the answer read serves as the proof. The owner separately
    // checked the same pair producer with empty constraints of the arbiter: both the right
    // answer "Анна не открыла окно" (the window) and the mistaken one "Анна не открыла шкаф" (the cupboard) alike became
    // records of one and the same kind of a fit training pair, and the model was not
    // called at all in this control. So "the record is created" and "the delivery is accepted" are
    // the FORMAT of an accepted candidate and not a proof of the answer's rightness. Therefore the success
    // of the delivery and the unit named as advanced stand here only as PREREQUISITES, while
    // the actual answer of the unit after the lesson serves as the measurement.
    //
    // Why the object is measured. In the eighth row both versions of the answer are negative: "не" (not)
    // is both in "Анна не открыла дверь" (the door) and in "Анна не открыла окно" (the window). Therefore only
    // the object proves: the door leaves, the window appears.
    [Fact]
    public async Task ReceiptAddress02_AllowedCorrectionChangesTheSubjectInItsOwnTopicOnly()
    {
        // A cold machine with the eight common lessons.
        var machine = await ColdMachineWithEightLessonsAsync();
        var row = ExamRows[0];

        // An ordinary output in ITS OWN topic and the answer to the same request in a FOREIGN topic before the lesson.
        var issuance = await IssueThroughProductAsync(machine, row.SourceEn, "q22-addr02-issued");
        var issuedAnswer = issuance.FinalHumanResult;
        var foreignTopicBefore = await ReadThroughProductAsync(
            machine, row.SourceEn, "q22-addr02-foreign-before", "en", "ru", SubstitutedTopic);

        // The prerequisite of the measurement: the object in the given answer is the foreign one, the right one is not there.
        Assert.True(
            issuedAnswer.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"предпосылка не выполнена: в выданном ответе '{issuedAnswer}' нет чужого предмета " +
            $"'{IssuedSubject}'");
        Assert.True(
            !issuedAnswer.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"предпосылка не выполнена: в выданном ответе '{issuedAnswer}' уже есть предмет " +
            $"'{CorrectedSubject}', значит исправлять нечего");

        // The receipt is captured by the product from this output; the topic is not substituted.
        var receipt = CaptureIssuedReceipt(row.SourceEn, issuance);

        // The record of an ordinary flow is assembled by the real pair producer.
        var record = BuildOrdinaryFlowRecord(row.SourceEn, issuedAnswer, row.GoldRu);

        // The delivery through the ordinary confirmation point with a topic that is NOT substituted.
        var delivered = await new OrchestratorModel.Logical.TranslationCorrectionDeliveryFromOrdinaryFlow()
            .DeliverAsync(
                machine,
                receipt,
                record,
                lessonId: $"q22-addr02-allowed-{row.Id}",
                requiredMeaningMarkers: row.Required);

        // A PREREQUISITE and not a proof: the delivery did not refuse.
        Assert.True(delivered.IsSuccess, delivered.ErrorMessage);

        // The lesson is written to the address of ITS OWN topic, and this address is named by the outcome of the delivery.
        Assert.Equal(
            $"{TranslationUnitIds.ExecutorFor(DesignatedDirection)}@{Topic}",
            delivered.Value!.IssuedLessonAddress);

        // The recorded reason of the correction is the decision of the REAL examiner and not a string
        // from the harness: it must name the lost OBJECT and not only the negation.
        var recordedReason = delivered.Value.RecordedVerificationProvenance;
        Assert.True(
            recordedReason.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"в записанной причине '{recordedReason}' не назван потерянный предмет " +
            $"'{CorrectedSubject}': причина не отражает фактическую ошибку ответа");

        // THE PROOF. The actual answer of the unit, read by the standard path in the ORIGINAL
        // topic: the object changed from the foreign one to the right one.
        var ownTopicAfter = await ReadThroughProductAsync(
            machine, row.SourceEn, "q22-addr02-own-after", "en", "ru", Topic);
        Assert.True(
            ownTopicAfter.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"в исходной теме после урока нет предмета '{CorrectedSubject}': '{ownTopicAfter}'");
        Assert.True(
            !ownTopicAfter.Contains(IssuedSubject, StringComparison.OrdinalIgnoreCase),
            $"в исходной теме после урока остался чужой предмет '{IssuedSubject}': '{ownTopicAfter}'");
        Assert.Equal(row.GoldRu, ownTopicAfter);

        // THE ISOLATION OF TOPICS on THE SAME lesson: the same request in a FOREIGN topic does not show
        // the corrected answer and stays exactly as it was before the lesson.
        var foreignTopicAfter = await ReadThroughProductAsync(
            machine, row.SourceEn, "q22-addr02-foreign-after", "en", "ru", SubstitutedTopic);
        Assert.True(
            !foreignTopicAfter.Contains(CorrectedSubject, StringComparison.OrdinalIgnoreCase),
            $"урок своей темы протёк в чужую тему: в теме '{SubstitutedTopic}' появился предмет " +
            $"'{CorrectedSubject}': '{foreignTopicAfter}'");
        Assert.Equal(foreignTopicBefore, foreignTopicAfter);

        // The retention of the eight training rows stayed complete.
        Assert.Equal(TrainRows.Length, await CountCorrectTrainRowsAsync(machine, "q22-addr02-retained"));

        // The panel of the lesson is printed to the log of the run: a human sees the object as numbers.
        _output.WriteLine($"запрос: '{row.SourceEn}'");
        _output.WriteLine($"адрес записанного урока: '{delivered.Value.IssuedLessonAddress}'");
        _output.WriteLine($"записанная причина: '{recordedReason}'");
        _output.WriteLine($"своя тема '{Topic}': до '{issuedAnswer}' -> после '{ownTopicAfter}'");
        _output.WriteLine(
            $"чужая тема '{SubstitutedTopic}': до '{foreignTopicBefore}' -> после '{foreignTopicAfter}'");
    }

    // ── The harness of the shown output's receipt ────────────────────────────────────

    // IssueThroughProductAsync gives ONE ordinary answer by the real product path and
    // returns the result of the orchestrator WHOLE. The former reader gives only the text, while
    // the receipt is captured by the product from the readings of this result, so the whole result
    // is needed here, and the topic of the request is a separate argument.
    private static async Task<LogicalOrchestratorResult> IssueThroughProductAsync(
        TranslationMachine machine,
        string sourceText,
        string probeId,
        string topicDomain = Topic,
        string sourceLanguage = "en",
        string targetLanguage = "ru")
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
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = sourceLanguage,
                ["target_language"] = targetLanguage,
                ["topic_domain"] = topicDomain
            });

        // The result of the ordinary path is returned whole together with its readings.
        var result = await orchestrator.Value!.RunAsync(request);
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!;
    }

    // BuildOrdinaryFlowRecord assembles the record of an ordinary flow by the REAL producer
    // of a training pair from the agent algorithms project: the rejected side is the actually
    // given answer, the fit one is the verified right translation.
    private static Aa.PreprocessedLearningData BuildOrdinaryFlowRecord(
        string sourceText,
        string issuedAnswer,
        string verifiedAnswer)
    {
        // The request to external help is assembled in the same form as in an ordinary flow.
        var package = new Aa.ExternalAiRequestPackage(
            sourceText,
            "TRANSLATE_OP",
            issuedAnswer,
            0.50,
            $"The internal model is missing coverage for {RequiredMarker}.",
            "Russian sentence that keeps the negation of the English source.",
            []);

        // The pair is assembled by the real producer and must be recognised as fit.
        var produced = new Aa.ExternalAiResultAdapter()
            .Adapt(package, verifiedAnswer, TranslationMachine.DomainTag);
        Assert.True(produced.IsSuccess, produced.ErrorMessage);
        return produced.Value!;
    }

    // CaptureIssuedReceipt captures the receipt of the shown output by a PRODUCT capture.
    // The harness does not assemble the receipt: the product takes all its fields from its own readings
    // of an ordinary answer, otherwise the address of the lesson would again be named by the calling side.
    private static TranslationIssuedAnswerReceipt CaptureIssuedReceipt(
        string userRequest,
        LogicalOrchestratorResult issuance)
    {
        // The capture returns an ordinary operation result envelope.
        var captured = TranslationIssuedAnswerReceipt.FromOrdinaryIssuance(userRequest, issuance);
        // Without an accepted receipt the further measurement is meaningless.
        Assert.True(
            captured.IsSuccess,
            $"продуктовый снимок квитанции отказал: {captured.ErrorCode} {captured.ErrorMessage}");
        return captured.Value!;
    }
}
