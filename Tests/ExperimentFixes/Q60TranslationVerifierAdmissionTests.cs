// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

// What is checked here, in human terms.
//
// These are two separate named cases for the card "The verifier does not learn to reject a right
// answer" (file 11 in the folder of fixes from the experiments; work item 60 of the transfer registry).
//
// A short history of the defect. From one training pair of translation the builder makes up to three lessons:
// for the text parser, for the translation executor and for the quality verifier. The verifier's lesson needs the text
// of a WRONG translation. If the negative side of the pair is written as a single marker of the form
// "[WRONG:tense]", the pair has no text of a wrong translation, and the candidate builder returns
// the right answer itself. Formerly the builder still created on this text a lesson with the
// preferred sign "did not pass": the unit learned to call a correct translation a wrong one.
//
// The published guard stopped this. But the guard turned out to have a measured price: together with
// the contradictory lesson the only requirement "спокойно → calmly" (the Russian word is the adverb "calmly") disappeared too, so the omission
// of the word of manner began to pass the check. By the measurement of the experiment: false refusals 1 → 0,
// false acceptances 0 → 1.
//
// Case one (a narrow one, about the creation of the lesson). One minimal pair with the negative side
// "[WRONG:tense]". There must be no verifier lesson, while the parser and executor lessons of the same
// pair must stay: one lesson is skipped and not the whole pair.
//
// Case two (about closing the price). The requirement for the marker must come from a REAL
// rejection lesson, that is, a pair whose text of the wrong translation differs from the right answer. In the
// set there stand side by side the same poisoned pair, two real rejection lessons for the same source
// marker "спокойно" ("calmly") and not a single training row more. The training goes by the ordinary product path:
// assembling the batch → training the translation machine → reading the decisions from its own trained verifier.
// Two decisions are fixed by value: the omission of the word of manner is REJECTED (this is exactly
// the closing of the false acceptance), while an admissible rendering of the same meaning by another learned word
// is ACCEPTED (the false refusal stays zero).
//
// A limit of the mechanism that is deliberately taken into account here. For a marker the verifier keeps a LIST
// of admissible words and requires the presence of any one of them. If the list has exactly one word, a good
// translation that rendered the same meaning by another word will be rejected: this is a property of the mechanism and not
// an error of the check. So the set has two real rejection lessons for one marker: they give the
// list two admissible words, and both decisions become right. The presented good translation
// deliberately does NOT contain the first learned word: otherwise the check would not distinguish a list from one
// literal word.
//
// What these checks do not promise. They do not promise four right decisions on the historical exam
// of the experiment: there a good translation renders the meaning by words that nobody presented in the set, and its
// rejection is still the same limit of the mechanism. The quality of a whole translation, the saving and loading
// of the state and generalisation to other markers are not measured here.
public sealed class Q60TranslationVerifierAdmissionTests
{
    // The output of the run: the observed decisions are saved as evidence and do not live only on the screen.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // The test framework passes the output writer when the set of tests is created.
    public Q60TranslationVerifierAdmissionTests(Xunit.Abstractions.ITestOutputHelper output)
        => _output = output;

    // The parsing of the training rows reads enumerations by name, exactly as the product does it.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // Case one: the negative side is given by a single marker without the text of a wrong
    // translation, so the verifier lesson is not created, while the two other lessons of the pair stay.
    [Fact]
    public void MarkerOnlyNegativeSide_CreatesNoVerifierLesson_AndKeepsTokenizerAndExecutorLessons()
    {
        // One minimal training pair: there is a right answer, there is no text of a wrong translation.
        var markerOnlyPair = MarkerOnlyPair("Q60-A1");

        // The lessons are built by the current product builder in the same signature mode as in the experiment.
        var batch = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "q60-a1-marker-only",
            [markerOnlyPair],
            heldOut: false,
            signatureMode: TranslationSignatureMode.Structural);

        // The identities of the built lessons in the order in which the builder created them.
        var builtLessonIds = batch.Examples.Select(example => example.ExampleId).ToArray();

        // THE MAIN ASSERTION, BY VALUE. Exactly two lessons of this pair are expected, one for the parser and one for
        // the executor. There is no verifier lesson among them. The comparison goes by a list, so on a
        // return of the former behaviour the failure will name both the expected list and the actual one, in which
        // precisely "Q60-A1:verifier" will appear.
        Assert.Equal(
            new[] { "Q60-A1:semantic", "Q60-A1:executor" },
            builtLessonIds);

        // The same property is named separately and in human terms: there is no contradictory lesson.
        Assert.DoesNotContain("Q60-A1:verifier", builtLessonIds);
        // The parser and executor lessons of THE SAME pair are in place: one lesson is skipped and not the pair.
        Assert.Contains("Q60-A1:semantic", builtLessonIds);
        Assert.Contains("Q60-A1:executor", builtLessonIds);

        // Why this pair is precisely of the poisoned form: its candidate for the role of the wrong translation
        // coincided with its own right answer. The text of the candidate is visible in the negative side of the
        // executor lesson, so the mechanism is confirmed by a value and not by reasoning.
        var executorLesson = batch.Examples.Single(example => example.ExampleId == "Q60-A1:executor");
        var executorRejected = JsonSerializer.Deserialize<ExecutorOutput>(executorLesson.RejectedOutputJson, JsonOptions);
        Assert.NotNull(executorRejected);
        Assert.Equal(markerOnlyPair.Chosen, executorRejected!.Text);

        // The contract assertions go AFTER the main one: the number of lessons, their recipients and signatures.
        Assert.Equal(2, batch.Examples.Count);
        Assert.Equal(TranslationUnitIds.SemanticTokenizer, batch.Examples[0].UnitId);
        Assert.Equal(TranslationUnitIds.ExecutorFor(TranslationDirection.RU_EN), batch.Examples[1].UnitId);
        Assert.Empty(batch.Examples.Where(example => example.UnitId == TranslationUnitIds.QualityVerifier));

        // An observation into the output of the run: what is built and what is not built.
        _output.WriteLine("Случай первый: построены уроки " + string.Join(", ", builtLessonIds));
        _output.WriteLine("Урок проверяющего не создан, потому что текст неправильного перевода равен правильному ответу: «"
            + executorRejected.Text + "»");
    }

    // Case two: the requirement for the same source marker comes from real rejection lessons,
    // so the omission of the word of manner is rejected, while a good rendering of the meaning by another
    // learned word is accepted.
    [Fact]
    public async Task RealRejectionLessonsForSameMarker_RejectOmission_AndAcceptLearnedAlternative()
    {
        // The minimal training set. Each row is added by a separate action, so
        // a separate row can be removed during a sensitivity check without breaking the parsing of the file.
        var trainingSet = new List<TranslationTrainReadyPair>();
        // The poisoned pair from the first case: its verifier lesson is not created.
        trainingSet.Add(MarkerOnlyPair("Q60-B-MARKER-ONLY"));
        // Real rejection lesson number one: it names the word "calmly" as admissible.
        trainingSet.Add(RealRejectionPairTeachingCalmly());
        // Real rejection lesson number two: it names the second word, "serenely", as admissible.
        trainingSet.Add(RealRejectionPairTeachingSerenely());

        // The lessons are built by the current product builder.
        var batch = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "q60-b-real-negative",
            trainingSet,
            heldOut: false,
            signatureMode: TranslationSignatureMode.Structural);

        // The batch is accepted by a real translation machine: the verifier's state is assembled by the ordinary
        // product path of training and not by hand in the check.
        var machine = new TranslationMachine();
        var trained = await machine.TrainStructuredBatchAsync(batch);
        // A refusal of the training must stop the check right here: without training there is nothing to read.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The decisions are read from THE VERY verifier that the machine trained.
        var trainedVerifier = PublishedVerifierOf(machine);
        // A snapshot of the trainable state before reading the decisions: it shows that the reading does not change the memory.
        var stateBeforeReading = ExportedVerifierStateOf(machine);

        // The source sentence is parsed by the same parser by which the keys of the lessons are built.
        var tokenizer = new TranslationSemanticTokenizer();
        // The source sentence of the exam does not repeat any training row, but it carries the same marker.
        var examSourceTokens = tokenizer.Tokenize(ExamSource, "ru");

        // The decision on a translation in which the word of manner is OMITTED.
        var omissionVerdict = trainedVerifier.Verify(OmissionCandidate, examSourceTokens);
        // The decision on a good translation that rendered the same meaning by the SECOND learned word.
        var learnedAlternativeVerdict = trainedVerifier.Verify(LearnedAlternativeCandidate, examSourceTokens);

        // The observations are saved into the output of the run before the assertions: the evidence stays on a failure too.
        _output.WriteLine("Исходное предложение экзамена: «" + ExamSource + "»");
        _output.WriteLine("Пропуск слова способа действия: «" + OmissionCandidate + "» → "
            + Verdict(omissionVerdict.Pass) + "; замечания: " + Issues(omissionVerdict.Issues));
        _output.WriteLine("Годная передача смысла вторым выученным словом: «" + LearnedAlternativeCandidate + "» → "
            + Verdict(learnedAlternativeVerdict.Pass) + "; замечания: " + Issues(learnedAlternativeVerdict.Issues));

        // MAIN ASSERTION ONE, BY VALUE: the omission of the word of manner is REJECTED.
        // This is exactly the closing of the guard's measured price, the false acceptance.
        Assert.False(
            omissionVerdict.Pass,
            "Пропуск слова способа действия принят как годный перевод: требование для исходного маркера "
            + "не дошло до проверяющего. Замечания проверяющего: " + Issues(omissionVerdict.Issues));

        // MAIN ASSERTION TWO, BY VALUE: a good rendering of the meaning by the second learned word
        // is ACCEPTED. The false refusal stays zero, and the list of admissible words was not reduced to one.
        Assert.True(
            learnedAlternativeVerdict.Pass,
            "Годный перевод, передавший тот же смысл вторым выученным словом, отклонён: "
            + "проверяющий требует одно буквальное слово вместо списка допустимых. Замечания: "
            + Issues(learnedAlternativeVerdict.Issues));

        // What exactly provides these two decisions: the learned list of admissible words for the marker.
        var requiredTermsByMarker = ExportedRequiredTermsBySourceMarker(machine);
        // Exactly one marker of the source sentence is learned, and it is "спокойно" ("calmly").
        var learnedMarker = Assert.Single(requiredTermsByMarker);
        Assert.Equal("спокойно", learnedMarker.Key);
        // The list has exactly two words, one from each real rejection lesson. There is no third
        // word: the poisoned pair did not add a requirement.
        Assert.Equal(new[] { "calmly", "serenely" }, learnedMarker.Values.ToArray());

        // Reading the decisions does not change the trainable state: the snapshot after the reading equals the snapshot before it.
        Assert.Equal(stateBeforeReading, ExportedVerifierStateOf(machine));

        // The contract assertions go AFTER the main ones: three pairs give eight lessons at the unit level.
        Assert.Equal(8, batch.Examples.Count);
        // There are exactly two verifier lessons, one for each real rejection lesson.
        var verifierLessonIds = batch.Examples
            .Where(example => example.UnitId == TranslationUnitIds.QualityVerifier)
            .Select(example => example.ExampleId)
            .ToArray();
        Assert.Equal(
            new[] { "Q60-B-REAL-CALMLY:verifier", "Q60-B-REAL-SERENELY:verifier" },
            verifierLessonIds);
        // The poisoned pair has no verifier lesson, while its two other lessons are in place.
        var allLessonIds = batch.Examples.Select(example => example.ExampleId).ToArray();
        Assert.DoesNotContain("Q60-B-MARKER-ONLY:verifier", allLessonIds);
        Assert.Contains("Q60-B-MARKER-ONLY:semantic", allLessonIds);
        Assert.Contains("Q60-B-MARKER-ONLY:executor", allLessonIds);

        // The final observation: the learned list and both decisions in one line.
        _output.WriteLine("Выученный список допустимых слов для маркера «" + learnedMarker.Key + "»: "
            + string.Join(", ", learnedMarker.Values));
    }

    // Case three: a learned admissible word hidden INSIDE another word no longer
    // counts as proof of that word, so such a translation is rejected.
    //
    // This is the discriminating observation of the change in the comparison by the source marker. The training set is the same as
    // in the second case, and the training goes by the same ordinary product path: no new lessons are
    // added, exactly one presented translation is added: "She uncalmly closed the window.".
    // It does not have a single learned admissible word as a WHOLE word: the letters of the word "calmly"
    // are only hidden inside the word "uncalmly", which means the direct opposite. While
    // the verifier compared an admissible word as a substring, it accepted such a translation as a good one;
    // after the change it must reject it and name the source marker in the remark.
    //
    // Why this is a separate named case and not one more reading inside the second one. A separate name
    // is visible in the list of discovered tests and in the results file of the run, so the execution of precisely
    // the new observation is proven by its name and not by the output of a foreign check. The former two readings
    // stay untouched meanwhile, and their green result itself proves that the comparison by
    // whole words did not create a false refusal.
    [Fact]
    public async Task WordHidingLearnedTermInsideItself_IsRejectedForSameMarker()
    {
        // The same minimal training set of three rows, assembled by the same ready pair
        // builders. Only the identity of the poisoned pair differs, so that the observation of this case cannot
        // be confused with the observation of the second one.
        var trainingSet = new List<TranslationTrainReadyPair>();
        // The poisoned pair: its verifier lesson is not created and adds no requirements.
        trainingSet.Add(MarkerOnlyPair("Q60-C-MARKER-ONLY"));
        // Real rejection lesson number one: it names the word "calmly" as admissible.
        trainingSet.Add(RealRejectionPairTeachingCalmly());
        // Real rejection lesson number two: it names the second word, "serenely", as admissible.
        trainingSet.Add(RealRejectionPairTeachingSerenely());

        // The lessons are built by the same current product builder in the same signature mode.
        var batch = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "q60-c-whole-word-marker",
            trainingSet,
            heldOut: false,
            signatureMode: TranslationSignatureMode.Structural);

        // The batch is accepted by a real translation machine: the verifier's state is assembled by training
        // and not by hand in the check.
        var machine = new TranslationMachine();
        var trained = await machine.TrainStructuredBatchAsync(batch);
        // A refusal of the training must stop the check right here: without training there is nothing to read.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The decision is read from THE VERY verifier that the machine trained.
        var trainedVerifier = PublishedVerifierOf(machine);
        // The source sentence is parsed by the same parser by which the keys of the lessons are built.
        var examSourceTokens = new TranslationSemanticTokenizer().Tokenize(ExamSource, "ru");

        // The presented decision on a translation where the learned word is not there as a whole word.
        var hiddenWordVerdict = trainedVerifier.Verify(WordHidingLearnedTermCandidate, examSourceTokens);

        // The observation is saved into the output of the run before the assertions: the evidence stays on a failure too.
        _output.WriteLine("Исходное предложение экзамена: «" + ExamSource + "»");
        _output.WriteLine("Выученное слово спрятано внутри другого слова: «" + WordHidingLearnedTermCandidate
            + "» → " + Verdict(hiddenWordVerdict.Pass) + "; замечания: " + Issues(hiddenWordVerdict.Issues));

        // THE MAIN ASSERTION, BY VALUE: such a translation is REJECTED.
        Assert.False(
            hiddenWordVerdict.Pass,
            "Перевод, в котором выученное допустимое слово лишь спрятано внутри другого слова, принят "
            + "как годный: сравнение по исходному маркеру всё ещё идёт подстрокой. Замечания "
            + "проверяющего: " + Issues(hiddenWordVerdict.Issues));

        // The rejection is named PRECISELY by the source marker and not for an outside reason: otherwise
        // the check would be green from a foreign remark, while the defect would stay unnoticed.
        Assert.Contains(
            hiddenWordVerdict.Issues,
            issue => issue.Contains("source marker", StringComparison.Ordinal) &&
                     issue.Contains("спокойно", StringComparison.Ordinal));

        // The trained state was not changed by this fix: the list of admissible words for the marker is the same
        // as in the second case. Only the way of comparing the presented translation changes.
        var learnedMarker = Assert.Single(ExportedRequiredTermsBySourceMarker(machine));
        Assert.Equal("спокойно", learnedMarker.Key);
        Assert.Equal(new[] { "calmly", "serenely" }, learnedMarker.Values.ToArray());

        // The final observation: the learned list and the reason of the refusal in one line.
        _output.WriteLine("Выученный список допустимых слов для маркера «" + learnedMarker.Key + "»: "
            + string.Join(", ", learnedMarker.Values)
            + "; ни одно из них не стоит в предъявленном переводе целым словом");
    }

    // The source sentence of the exam: it carries the same marker of manner "спокойно" ("calmly") but does not
    // equal any training row.
    private const string ExamSource = "Она спокойно закрыла окно.";

    // The presented translation in which the word of manner is omitted.
    private const string OmissionCandidate = "She closed the window.";

    // The presented good translation: the same semantic content is rendered by the SECOND learned word.
    // The first learned word is deliberately not in it.
    private const string LearnedAlternativeCandidate = "She serenely closed the window.";

    // The presented translation in which not a single learned admissible word is there as a WHOLE
    // word: the letters of the word "calmly" are hidden inside the word "uncalmly" with the opposite meaning.
    private const string WordHidingLearnedTermCandidate = "She uncalmly closed the window.";

    // MarkerOnlyPair assembles the poisoned pair: there is a right answer, there is no text of a wrong
    // translation; instead of it there is a single marker of the form "[WRONG:tense]".
    private static TranslationTrainReadyPair MarkerOnlyPair(string id)
        => new(
            Id: id,
            Source: "simulation:q60:" + id,
            Direction: "RU_EN",
            PairFamily: "manner-admission",
            Prompt: "Он спокойно открыл дверь.",
            ASide: "Он спокойно открыл дверь.",
            Chosen: "He calmly opened the door.",
            Rejected: "[WRONG:tense]",
            ValidationOutcome: "train_ready",
            ValidationErrors: []);

    // RealRejectionPairTeachingCalmly assembles a real rejection lesson: the text of the wrong translation
    // is given explicitly and differs from the right answer by the omission of the word of manner. The requirement
    // that is learned from it is the word "calmly".
    private static TranslationTrainReadyPair RealRejectionPairTeachingCalmly()
        => new(
            Id: "Q60-B-REAL-CALMLY",
            Source: "simulation:q60:real-calmly",
            Direction: "RU_EN",
            PairFamily: "manner-admission",
            Prompt: "Он спокойно закрыл окно.",
            ASide: "Он спокойно закрыл окно.",
            Chosen: "He calmly closed the window.",
            Rejected: "He closed the window.",
            ValidationOutcome: "train_ready",
            ValidationErrors: []);

    // RealRejectionPairTeachingSerenely assembles the second real rejection lesson for the same source
    // marker. It names the second word, "serenely", as admissible, and thanks to it the list
    // of admissible words stops being one literal word.
    private static TranslationTrainReadyPair RealRejectionPairTeachingSerenely()
        => new(
            Id: "Q60-B-REAL-SERENELY",
            Source: "simulation:q60:real-serenely",
            Direction: "RU_EN",
            PairFamily: "manner-admission",
            Prompt: "Она спокойно открыла дверь.",
            ASide: "Она спокойно открыла дверь.",
            Chosen: "She serenely opened the door.",
            Rejected: "She opened the door.",
            ValidationOutcome: "train_ready",
            ValidationErrors: []);

    // PublishedVerifierOf gets from the translation machine THE VERY verifier that it trained.
    // The machine has no public access to the unit, and new public access is not added for the sake of the
    // check: the reflection lives only in this test file.
    private static QualityVerifierUnit PublishedVerifierOf(TranslationMachine machine)
    {
        // The only mutable reference of the machine: the published version of the state.
        var publishedVersionField = typeof(TranslationMachine)
            .GetField("_publishedVersion", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Q60_PUBLISHED_VERSION_FIELD_NOT_FOUND");
        // The published version itself.
        var publishedVersion = publishedVersionField.GetValue(machine)
            ?? throw new InvalidOperationException("Q60_PUBLISHED_VERSION_NULL");
        // The execution of this version: the typed trained units live in it.
        var runtimeProperty = publishedVersion.GetType()
            .GetProperty("Runtime", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Q60_RUNTIME_PROPERTY_NOT_FOUND");
        var runtime = runtimeProperty.GetValue(publishedVersion)
            ?? throw new InvalidOperationException("Q60_RUNTIME_NULL");
        // The quality verifier of this published version.
        var verifierProperty = runtime.GetType()
            .GetProperty("Verifier", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Q60_VERIFIER_PROPERTY_NOT_FOUND");
        return verifierProperty.GetValue(runtime) as QualityVerifierUnit
            ?? throw new InvalidOperationException("Q60_VERIFIER_NULL");
    }

    // ExportedRequiredTermsBySourceMarker reads the learned lists of admissible words by source
    // markers through the PUBLIC path of exporting the machine's state.
    private static IReadOnlyList<QualityVerifierStringListCheckpoint> ExportedRequiredTermsBySourceMarker(
        TranslationMachine machine)
    {
        // Exporting the state is an ordinary product path available from outside.
        var exported = machine.ExportCheckpoint();
        // A refusal of the export means that there is nothing to read the learned state with.
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        return exported.Value!.QualityVerifier.RequiredTermsBySourceMarker;
    }

    // ExportedVerifierStateOf turns the exported state of the verifier into text, so that two
    // snapshots can be compared by value.
    private static string ExportedVerifierStateOf(TranslationMachine machine)
    {
        // The same public export of the state.
        var exported = machine.ExportCheckpoint();
        // A refusal of the export means that there is nothing to compare.
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        return JsonSerializer.Serialize(exported.Value!.QualityVerifier, JsonOptions);
    }

    // Verdict translates the verifier's decision into a human word for recording the observation.
    private static string Verdict(bool pass) => pass ? "принят" : "отклонён";

    // Issues assembles the verifier's remarks into one human-readable line.
    private static string Issues(IReadOnlyList<string>? issues)
        => issues is null || issues.Count == 0 ? "нет" : string.Join("; ", issues);
}

// ── The branch of the concept rule: one rejection lesson and three readings on one trained state ───────────
//
// What is checked here, in human terms.
//
// The quality verifier is able to learn a PAIR of concepts: "if the source sentence has the source
// concept AND the context concept, then the translation must have such-and-such a word". The pair comes from the
// text of the lesson's claim: "expected 'method' for concept METHOD_REF in context NULL_LITERAL",
// that is, the source is named after the word "concept" and the context after the word "context".
//
// The two defects that are closed here.
//
// The first. The parsing of the claim assigned the roles not by the text but by iterating over the names of the concept enumeration, that
// is, by the order of their DECLARATION: the first name met became the source, the second one the
// context. In the declaration the concept "nothing" (null) stands EARLIER than the concept "method", so precisely
// for this claim the roles were remembered reversed. A swap of the roles cannot be seen by a reading:
// the condition "both concepts are present" is symmetric and does not distinguish the order. So the roles are compared directly in
// the trained state, by the named fields of the export.
//
// The second. The reading of the rule asked only about the source concept and did not check the context concept
// at all, and it looked for the required word as a substring. Hence three readings on ONE trained state:
// only the source without the context: the rule must stay silent; the source together with the context:
// the rule must fire; both concepts, but the required letters are hidden inside a longer word:
// the refusal must be by the concept rule.
//
// Why the expectations are written as literals. The expected role must not be computed by the same iteration
// over the enumeration that is repaired here, and the expectation by a whole word must not be obtained by a
// substring search: then the check would agree with itself. So the expected concepts, the required
// word, the key of the lesson and the beginning of the claim line are written as literals taken from the text of the lesson.
//
// What these observations do not promise. They do not check the saving and loading of the state and do not check
// the path of the ordinary adapter: that is a separate assigned slice. The quality of translation is not measured here.

// Q60ConceptRoleLessonFixture trains ONE real rejection lesson for the whole set of readings below.
// The lesson goes through the existing public training entry of the verifier: a ready rule is not
// imported, because an import does not check the parsing of the claim at all.
public sealed class Q60ConceptRoleLessonFixture
{
    // The text of the lesson's claim is a LITERAL. The order of the concepts in it is the reverse of the declaration
    // order of the enumeration, so a swap of the roles is observable in the trained state.
    public const string LessonIssueText =
        "expected 'method' for concept METHOD_REF in context NULL_LITERAL";

    // The key of the lesson is a literal. It has no provenance segment, so canonicalisation does not change it,
    // and the keys of the readings are compared with exactly this string.
    public const string LessonKey = "VERIFY|N60-CONCEPT-ROLE-LESSON";

    // The expected role of the source is a literal from the text of the claim, the word after "concept".
    public const SemanticConcept ExpectedSourceConcept = SemanticConcept.METHOD_REF;

    // The expected role of the context is a literal from the text of the claim, the word after "context".
    public const SemanticConcept ExpectedContextConcept = SemanticConcept.NULL_LITERAL;

    // The expected required word is a literal from the text of the claim, the word in single quotes.
    public const string ExpectedRequiredTerm = "method";

    // The source sentence of the lesson. The main branch of the training does not read it: the text is needed only by
    // the fallback branch of the parsing, which this claim does not get into.
    private const string LessonSourceText = "метод возвращает null";

    // The text of the lesson presented as a translation: it is what was found unfit, hence the sign "did not pass".
    private const string LessonCandidateText = "the routine returns nothing";

    // The parsing of the training rows reads enumerations by name, exactly as the product does it.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // A counter of the actual creations of the trainable unit: zero additional training
    // is asserted by a number and not in words.
    public int VerifierFactoryCalls { get; private set; }

    // A counter of the actual training calls: for the whole set of readings it must stay equal to one.
    public int TrainOnExampleCalls { get; private set; }

    // The very trained unit from which all the observations below read the decisions.
    public QualityVerifierUnit Verifier { get; }

    // A snapshot of the trained state right after the lesson: it shows that reading does not change the memory.
    public string StateAfterLessonJson { get; }

    // xUnit creates the fixture of the set once, so the lesson takes place exactly once for all the readings.
    public Q60ConceptRoleLessonFixture()
    {
        // The unit is created by a counting factory: otherwise "zero additional training" is uncheckable.
        Verifier = CreateVerifier();
        // The only rejection lesson of this set.
        TrainOnce();
        // The snapshot is taken right after the lesson, before any reading.
        StateAfterLessonJson = ExportedStateJson();
    }

    // CreateVerifier is a counting factory of the trainable unit.
    private QualityVerifierUnit CreateVerifier()
    {
        // Each actual creation of the unit gets into the counter.
        VerifierFactoryCalls++;
        // An ordinary creation of the product unit, without substitutions.
        return new QualityVerifierUnit();
    }

    // TrainOnce gives exactly one lesson through the existing public training entry.
    private void TrainOnce()
    {
        // Each actual training call gets into the counter.
        TrainOnExampleCalls++;
        // A rejection lesson with the sign "did not pass" and one claim about a pair of concepts.
        Verifier.TrainOnExample(LessonRow());
    }

    // LessonRow assembles a training row of the verifier: the sign "did not pass" and one claim about concepts.
    private static TranslationLearningExample LessonRow()
        => new(
            ExampleId: "Q60-CONCEPT-ROLE:verifier",
            UnitId: TranslationUnitIds.QualityVerifier,
            FlowId: "ru-en-general",
            InputJson: JsonSerializer.Serialize(
                new VerifierInput(LessonSourceText, LessonCandidateText), JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(0.42, [LessonIssueText], false, "the method returns null"),
                JsonOptions),
            RejectedOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(0.91, [], true, null), JsonOptions),
            RejectedType: "verifier_misses_concept_rule",
            SemanticSignature: LessonKey,
            SourceId: "simulation:q60:concept-role",
            HeldOut: false);

    // ExportedState reads the trained state by the unit's regular export: it is there that the
    // named fields of the source and of the context stand, which the card requires to be compared.
    public QualityVerifierUnitCheckpoint ExportedState() => Verifier.ExportCheckpoint();

    // ExportedStateJson turns the export into text, so that two snapshots are compared by value.
    public string ExportedStateJson() => JsonSerializer.Serialize(ExportedState(), JsonOptions);

    // Tokenize parses the source sentence by the same parser with which the product works.
    public SemanticTokenSequence Tokenize(string sourceText)
        => new TranslationSemanticTokenizer().Tokenize(sourceText, "ru");
}

// Q60TranslationVerifierConceptRoleTests is four separate names on one trained state:
// a comparison of the named roles and three readings. Separate names are visible in the list of discovered tests and in
// the results file of the run, so the execution of each observation is proven by its name.
public sealed class Q60TranslationVerifierConceptRoleTests
    : IClassFixture<Q60ConceptRoleLessonFixture>
{
    // The common trained state of the set: one lesson for all four observations.
    private readonly Q60ConceptRoleLessonFixture _lesson;

    // The output of the run: the observed decisions are saved as evidence and do not live only on the screen.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // xUnit passes one and the same fixture to all the observations of this set.
    public Q60TranslationVerifierConceptRoleTests(
        Q60ConceptRoleLessonFixture lesson,
        Xunit.Abstractions.ITestOutputHelper output)
    {
        // The trained state is taken ready: there is no training inside the observations.
        _lesson = lesson;
        // The output writer of the run.
        _output = output;
    }

    // The source sentence of reading 1: it has the source concept "method", it does not have the context concept "nothing".
    private const string SourceWithSourceConceptOnly = "метод данные";

    // The source sentence of readings 2 and 3: it has BOTH concepts of the pair.
    private const string SourceWithBothConcepts = "метод null";

    // The presented translation without the required word in any form.
    private const string CandidateWithoutRequiredTerm = "the record";

    // The presented translation where the letters of the required word stand only INSIDE a longer word.
    private const string CandidateHidingRequiredTermInsideLongerWord = "the methodology";

    // The expected beginning of the claim line is a literal. The roles are deliberately not part of it: they are checked by
    // a separate observation on the trained state, while the reading is symmetric with respect to the order of the roles.
    private const string ExpectedConceptClaimPrefix = "expected 'method' for concept ";

    // The comparison of the roles: the trained rule holds the source and the context exactly as they are named in
    // the text of the claim and not as they stand in the declaration of the enumeration.
    [Fact]
    public void OneRejectionLesson_StoresNamedRolesFromTheIssueText_NotFromTheEnumOrder()
    {
        // The trained state is read by the unit's regular export.
        var state = _lesson.ExportedState();

        // There is exactly one rule in the state: there was one lesson, and it has one claim.
        var rule = Assert.Single(state.ConceptRules);

        // An observation into the output of the run before the assertions: the evidence stays on a failure too.
        _output.WriteLine("Текст претензии урока: «" + Q60ConceptRoleLessonFixture.LessonIssueText + "»");
        _output.WriteLine("Выученное правило: источник " + rule.SourceConcept
            + ", контекст " + rule.ContextConcept + ", требуемое слово «" + rule.Required + "»");

        // THE MAIN ASSERTION, BY VALUE: the role of the source is the one named after the word "concept".
        Assert.Equal(Q60ConceptRoleLessonFixture.ExpectedSourceConcept, rule.SourceConcept);

        // And the role of the context is the one named after the word "context". If the roles are assigned by the order
        // of the enumeration's declaration, the concepts stand here swapped.
        Assert.Equal(Q60ConceptRoleLessonFixture.ExpectedContextConcept, rule.ContextConcept);

        // The required word is taken from the single quotes of the claim and does not depend on the roles.
        Assert.Equal(Q60ConceptRoleLessonFixture.ExpectedRequiredTerm, rule.Required);

        // The requirement by key is recorded under the literal key of the lesson: this is the second, independent
        // address of the memory, and the keys of the readings below are compared precisely with it.
        var requirementByKey = Assert.Single(state.RequiredTermsBySignature);
        Assert.Equal(Q60ConceptRoleLessonFixture.LessonKey, requirementByKey.Key);
        Assert.Equal(
            new[] { Q60ConceptRoleLessonFixture.ExpectedRequiredTerm },
            requirementByKey.Values.ToArray());

        // The memory of source markers stayed EMPTY: the claim is parsed by the main branch, and the fallback
        // branch, which alone fills this memory, was not executed.
        Assert.Empty(state.RequiredTermsBySourceMarker);

        // There was exactly one training: not one observation of this set trains the unit further.
        AssertSingleLessonAndNoExtraTraining();
    }

    // Reading 1: only the source concept is present, the required word is not in the translation, so the rule stays silent.
    [Fact]
    public void Reading1_SourceConceptWithoutContextConcept_KeepsTheConceptRuleSilent()
    {
        // The source sentence is parsed by the product parser.
        var sourceTokens = _lesson.Tokenize(SourceWithSourceConceptOnly);

        // The key of the reading does not equal the key of the lesson, so the branch of the requirement by key must stay silent.
        AssertRuntimeKeyIsNotTheLessonKey(sourceTokens);
        // The source concept is in the source tokens.
        AssertSourceCarriesConcept(sourceTokens, Q60ConceptRoleLessonFixture.ExpectedSourceConcept);
        // And the context concept is not: this is exactly what makes the reading a discriminating one.
        AssertSourceDoesNotCarryConcept(sourceTokens, Q60ConceptRoleLessonFixture.ExpectedContextConcept);

        // The decision is read from the very trained unit.
        var verdict = _lesson.Verifier.Verify(CandidateWithoutRequiredTerm, sourceTokens);

        // An observation into the output of the run before the assertions.
        _output.WriteLine("Чтение 1. Источник: «" + SourceWithSourceConceptOnly + "», перевод: «"
            + CandidateWithoutRequiredTerm + "» → " + Verdict(verdict.Pass)
            + "; замечания: " + Issues(verdict.Issues));

        // THE MAIN ASSERTION, BY VALUE: the translation is ACCEPTED, because the condition of the rule is not fulfilled.
        Assert.True(
            verdict.Pass,
            "Правило понятий сработало при одном лишь понятии-источнике: второе понятие пары не "
            + "проверяется. Замечания проверяющего: " + Issues(verdict.Issues));

        // There is not a single remark: all three branches of the check stay silent.
        Assert.Empty(verdict.Issues);

        // No training was added, and the reading did not change the trained state.
        AssertSingleLessonAndNoExtraTraining();
        AssertReadingDidNotChangeTrainedState();
    }

    // Reading 2: both concepts are present, the required word is not, so the rule fires.
    [Fact]
    public void Reading2_BothConceptsAndNoRequiredTerm_FiresTheConceptRule()
    {
        // The same parser, another source sentence: it has both concepts of the pair.
        var sourceTokens = _lesson.Tokenize(SourceWithBothConcepts);

        // The key of the reading again does not equal the key of the lesson.
        AssertRuntimeKeyIsNotTheLessonKey(sourceTokens);
        // Both concepts of the pair are in the source tokens.
        AssertSourceCarriesConcept(sourceTokens, Q60ConceptRoleLessonFixture.ExpectedSourceConcept);
        AssertSourceCarriesConcept(sourceTokens, Q60ConceptRoleLessonFixture.ExpectedContextConcept);

        // The decision is read from the very trained unit, without new training.
        var verdict = _lesson.Verifier.Verify(CandidateWithoutRequiredTerm, sourceTokens);

        // An observation into the output of the run before the assertions.
        _output.WriteLine("Чтение 2. Источник: «" + SourceWithBothConcepts + "», перевод: «"
            + CandidateWithoutRequiredTerm + "» → " + Verdict(verdict.Pass)
            + "; замечания: " + Issues(verdict.Issues));

        // THE MAIN ASSERTION, BY VALUE: the translation is REJECTED, the rule is applied to the text of the answer.
        Assert.False(
            verdict.Pass,
            "Перевод без требуемого слова принят, хотя оба понятия пары в исходном предложении "
            + "есть: выученное правило до ответа не доходит. Замечания: " + Issues(verdict.Issues));

        // There is exactly one refusal, and it came precisely from the branch of the concept rule.
        var issue = Assert.Single(verdict.Issues);
        AssertIssueOriginIsTheConceptBranch(issue);

        // No training was added, and the reading did not change the trained state.
        AssertSingleLessonAndNoExtraTraining();
        AssertReadingDidNotChangeTrainedState();
    }

    // Reading 3: the same trained state, both concepts are present, but the required letters stand only inside
    // a longer word: the refusal must be by the concept rule.
    [Fact]
    public void Reading3_RequiredTermOnlyInsideLongerWord_IsRejectedByTheConceptRule()
    {
        // The source sentence is the same as in reading 2: there is no new training and no new selection.
        var sourceTokens = _lesson.Tokenize(SourceWithBothConcepts);

        // The key of the reading does not equal the key of the lesson.
        AssertRuntimeKeyIsNotTheLessonKey(sourceTokens);
        // Both concepts of the pair are in place.
        AssertSourceCarriesConcept(sourceTokens, Q60ConceptRoleLessonFixture.ExpectedSourceConcept);
        AssertSourceCarriesConcept(sourceTokens, Q60ConceptRoleLessonFixture.ExpectedContextConcept);

        // The presented translation consists of exactly two whole words: this is a LITERAL expectation and not
        // a conclusion by a substring search.
        Assert.Equal(
            new[] { "the", "methodology" },
            CandidateHidingRequiredTermInsideLongerWord.Split(' '));

        // Not one of its whole words equals the required word: the comparison goes by equality of words,
        // so the expectation is not obtained by the same substring search that is repaired here.
        Assert.DoesNotContain(
            CandidateHidingRequiredTermInsideLongerWord.Split(' '),
            word => string.Equals(
                word,
                Q60ConceptRoleLessonFixture.ExpectedRequiredTerm,
                StringComparison.OrdinalIgnoreCase));

        // The decision is read from the very trained unit.
        var verdict = _lesson.Verifier.Verify(
            CandidateHidingRequiredTermInsideLongerWord, sourceTokens);

        // An observation into the output of the run before the assertions.
        _output.WriteLine("Чтение 3. Источник: «" + SourceWithBothConcepts + "», перевод: «"
            + CandidateHidingRequiredTermInsideLongerWord + "» → " + Verdict(verdict.Pass)
            + "; замечания: " + Issues(verdict.Issues));

        // THE MAIN ASSERTION, BY VALUE: the translation is REJECTED. The letters of the required word inside
        // a longer word no longer count as proof of that word.
        Assert.False(
            verdict.Pass,
            "Перевод, где требуемое слово лишь спрятано внутри большего слова, принят как годный: "
            + "ветвь правила понятий всё ещё сравнивает подстрокой. Замечания: "
            + Issues(verdict.Issues));

        // There is exactly one refusal, and it came precisely from the branch of the concept rule, not from the signature and not from
        // the source marker: otherwise the reading would be green from a foreign remark.
        var issue = Assert.Single(verdict.Issues);
        AssertIssueOriginIsTheConceptBranch(issue);

        // No training was added, and the reading did not change the trained state.
        AssertSingleLessonAndNoExtraTraining();
        AssertReadingDidNotChangeTrainedState();
    }

    // AssertRuntimeKeyIsNotTheLessonKey compares the keys of the reading with the key of the lesson LITERALLY: this
    // proves that the branch of the requirement by the canonical key cannot fire on this reading.
    private static void AssertRuntimeKeyIsNotTheLessonKey(SemanticTokenSequence sourceTokens)
    {
        // The decisive comparison is with the CANONICALISED form of the full key: it is precisely what the product looks up, and
        // it is computed here by the same single calculator by which the product computes it. The comparisons of the
        // raw forms below do not prove this: canonicalisation removes the provenance segments, so
        // two different raw forms can converge into one lookup address.
        Assert.NotEqual(
            Q60ConceptRoleLessonFixture.LessonKey,
            TranslationSemanticKey.Canonicalize(sourceTokens.Signature));

        // The full key of the parse is the very one by which the lookup of the requirement goes.
        Assert.NotEqual(Q60ConceptRoleLessonFixture.LessonKey, sourceTokens.Signature);
        // The shortened key does not equal the key of the lesson either.
        Assert.NotEqual(Q60ConceptRoleLessonFixture.LessonKey, sourceTokens.PrefixSignature);
        // And the part-of-speech key does not equal it either.
        Assert.NotEqual(Q60ConceptRoleLessonFixture.LessonKey, sourceTokens.StructureSignature);
    }

    // AssertIssueOriginIsTheConceptBranch proves the ORIGIN of the requirement that fired by
    // the text of the claim: a result of the signature branch or of the source marker branch does not count as an execution of
    // the concept rule.
    private static void AssertIssueOriginIsTheConceptBranch(string issue)
    {
        // The beginning of the line is a literal: the required word is named, and the claim is precisely about concepts.
        Assert.StartsWith(ExpectedConceptClaimPrefix, issue, StringComparison.Ordinal);
        // The second concept is named by its own pointer: the format of the claim line is preserved.
        Assert.Contains(" in context ", issue, StringComparison.Ordinal);
        // This is not a requirement by the canonical signature of the parse.
        Assert.DoesNotContain("for signature", issue, StringComparison.Ordinal);
        // And not a requirement by the source marker of quality.
        Assert.DoesNotContain("for source marker", issue, StringComparison.Ordinal);
    }

    // AssertSourceCarriesConcept: the source tokens have a token with the named concept.
    private static void AssertSourceCarriesConcept(
        SemanticTokenSequence sourceTokens,
        SemanticConcept concept)
        => Assert.Contains(sourceTokens.Tokens, token => token.Concept == concept);

    // AssertSourceDoesNotCarryConcept: the source tokens do not have such a concept.
    private static void AssertSourceDoesNotCarryConcept(
        SemanticTokenSequence sourceTokens,
        SemanticConcept concept)
        => Assert.DoesNotContain(sourceTokens.Tokens, token => token.Concept == concept);

    // AssertSingleLessonAndNoExtraTraining: zero additional training is asserted
    // by the counters of the actual calls and not in words.
    private void AssertSingleLessonAndNoExtraTraining()
    {
        // The trainable unit was created exactly once.
        Assert.Equal(1, _lesson.VerifierFactoryCalls);
        // And training was called exactly once for the whole set of readings.
        Assert.Equal(1, _lesson.TrainOnExampleCalls);
    }

    // AssertReadingDidNotChangeTrainedState: reading a decision does not change the memory.
    private void AssertReadingDidNotChangeTrainedState()
        => Assert.Equal(_lesson.StateAfterLessonJson, _lesson.ExportedStateJson());

    // Verdict translates the verifier's decision into a human word for recording the observation.
    private static string Verdict(bool pass) => pass ? "принят" : "отклонён";

    // Issues assembles the verifier's remarks into one human-readable line.
    private static string Issues(IReadOnlyList<string>? issues)
        => issues is null || issues.Count == 0 ? "нет" : string.Join("; ", issues);
}
