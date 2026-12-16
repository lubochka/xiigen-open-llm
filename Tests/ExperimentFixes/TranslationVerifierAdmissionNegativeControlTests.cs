// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;

// What is checked here, in human terms.
//
// This is a negative control for the change of the builder of translation training pairs: "do not teach the verifier
// to reject a right translation" (the card "the admission of the translation verifier", file 11 in the folder
// of fixes based on experiments; work item 60 of the transfer registry).
//
// What the error of the lesson itself was. Out of one training pair the builder makes three lessons: for the text
// parser, for the translation executor and for the quality verifier. For the verifier's lesson it needs the text
// of a wrong translation. If the negative side of the pair is written as one marker of the form
// "[WRONG:tense]", there is no text of a wrong translation in the pair, and the candidate builder returns
// the right answer itself. After that the builder still created a lesson for the verifier on this text with
// the preferred sign "did not pass". That is, the unit learned to call a right translation wrong:
// to require the word "calmly" literally and to reject the permissible "in a composed manner".
//
// What this control checks. To the two historical pairs a third one is added with the same source
// sentence as the first, the same right answer and an EXPLICIT wrong translation with
// a missing word. On the fixed builder such a set must give eight lessons of the unit
// level, of them exactly two lessons of the verifier: the marker pair has no lesson of the verifier, and both
// real negative examples keep their lessons. Then the same exam of four rows
// as in the historical set is read on the really trained verifier.
//
// What this control does not prove and does not promise. It does not promise four right answers out of
// four: the answers of the exam are recorded as an observation into the output of the run, their values are not
// pinned here. A false binding to one word may come back together with a useful negative
// lesson, and to see this is the task of the observation and not a reason to change the verifier, the threshold or the list
// of synonyms. The quality of the whole translation, saving and loading the state are not measured here.
public sealed class TranslationVerifierAdmissionNegativeControlTests
{
    // The identity of the set in the common folder of the experiments' fixtures.
    private const string FixtureId = "N60E1";

    // The output of the run: the observed answers of the exam are saved as evidence and do not live only on the screen.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    // The test framework passes the output writer when the set of tests is created.
    public TranslationVerifierAdmissionNegativeControlTests(Xunit.Abstractions.ITestOutputHelper output)
        => _output = output;

    // The parsing of the training rows and of the exam rows reads enumerations by names, as the product does.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // One exam row: the source sentence, the translation presented and the right answer.
    private sealed record ExamRow(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("source")] string Source,
        [property: JsonPropertyName("candidate")] string Candidate,
        [property: JsonPropertyName("gold_pass")] bool GoldPass);

    [Fact]
    public async Task ExplicitNegativeSameMarker_DoesNotHideParaphraseRegression()
    {
        // The separate control set is read from disk as it is: the historical training set is not
        // replaced and not edited, this is a new control next to it.
        var pairs = TranslationStructuredBatchBuilder.ParseJsonl(File.ReadAllText(NegativeControlTrainPath()));

        // The set has exactly three pairs, and these are precisely the three pairs on which the control is conceived.
        Assert.Equal(3, pairs.Count);
        Assert.Equal(new[] { "V1", "V2", "V3" }, pairs.Select(pair => pair.Id).ToArray());

        // The third pair carries the same source sentence as the first, the same right answer and
        // the text of a wrong translation with a missing word: it is precisely this that makes it a real
        // negative example and not a marker.
        var markerOnlyPair = pairs.Single(pair => pair.Id == "V1");
        var explicitNegativePair = pairs.Single(pair => pair.Id == "V3");
        Assert.Equal(markerOnlyPair.ASide, explicitNegativePair.ASide);
        Assert.Equal(markerOnlyPair.Chosen, explicitNegativePair.Chosen);
        Assert.Equal("[WRONG:tense]", markerOnlyPair.Rejected);
        Assert.Equal("He opened the door.", explicitNegativePair.Rejected);

        // The lessons are built by the active product builder in the same signature mode and without
        // held-out rows, as defined by the historical set.
        var batch = TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "n60-e1-negative-control",
            pairs,
            heldOut: false,
            signatureMode: TranslationSignatureMode.Structural);

        // The lessons of the verifier created by the builder for this set.
        var verifierLessons = batch.Examples
            .Where(example => example.UnitId == TranslationUnitIds.QualityVerifier)
            .ToArray();

        // The main property of the product is checked first, so that on a return of the former behaviour
        // the failure names precisely the poisoned lesson and not only the changed number of lessons.
        // The main property of the product: not one lesson of the verifier with a negative sign stands on
        // a text that in its own pair is written as the right answer. The pair of each lesson
        // is found by the provenance of the row and not by the order in the list.
        var chosenAnswerBySourceId = pairs.ToDictionary(pair => pair.Source, pair => pair.Chosen, StringComparer.Ordinal);
        foreach (var lesson in verifierLessons)
        {
            // The text presented to the verifier and the preferred sign of the lesson are read from the lesson itself.
            var lessonInput = JsonSerializer.Deserialize<VerifierInput>(lesson.InputJson, JsonOptions);
            var preferredSide = JsonSerializer.Deserialize<VerifierOutput>(lesson.ChosenOutputJson, JsonOptions);
            Assert.NotNull(lessonInput);
            Assert.NotNull(preferredSide);

            // The sign of the lesson is negative, which means that the text must differ from the right answer of the pair.
            if (!preferredSide!.Pass)
                Assert.False(
                    string.Equals(lessonInput!.CandidateText, chosenAnswerBySourceId[lesson.SourceId], StringComparison.Ordinal),
                    $"Урок проверяющего '{lesson.ExampleId}' учит отвергать собственный правильный ответ пары: " +
                    $"«{lessonInput.CandidateText}».");
        }

        // Three pairs give eight lessons of the unit level: three each for the two pairs with a real negative
        // example and two for the marker pair, for which the contradictory lesson of the verifier is not created.
        Assert.Equal(8, batch.Examples.Count);

        // There are exactly two lessons of the verifier, one for each real negative example.
        Assert.Equal(2, verifierLessons.Length);

        // The marker pair has kept the lessons of the parser and of the executor: only the contradictory
        // lesson of the verifier is skipped and not the whole pair.
        var lessonIds = batch.Examples.Select(example => example.ExampleId).ToArray();
        Assert.Contains("V1:semantic", lessonIds);
        Assert.Contains("V1:executor", lessonIds);
        Assert.DoesNotContain("V1:verifier", lessonIds);

        // Both real negative examples reached the verifier with exactly the texts that
        // are written in the pair: the change does not take a useful negative lesson away.
        Assert.Equal(
            "She closed the window.",
            CandidateTextOf(verifierLessons.Single(lesson => lesson.ExampleId == "V2:verifier")));
        Assert.Equal(
            "He opened the door.",
            CandidateTextOf(verifierLessons.Single(lesson => lesson.ExampleId == "V3:verifier")));

        // The batch is accepted by the real product trainer: the control set goes through the ordinary
        // training path and not only the building of the lessons.
        var trainedByMachine = await new TranslationMachine().TrainStructuredBatchAsync(batch);
        Assert.True(trainedByMachine.IsSuccess, trainedByMachine.ErrorMessage);

        // The exam is taken from the historical set without a change of the data, the identities and the right
        // answers: the same file is read that the original experiment used.
        var exam = JsonSerializer.Deserialize<ExamRow[]>(File.ReadAllText(HistoricalExamPath()), JsonOptions);
        Assert.NotNull(exam);
        Assert.Equal(4, exam!.Length);

        // The empty memory of the verifier is the initial state before the lessons.
        var untrainedVerifier = new QualityVerifierUnit();
        // The same verifier class trained by the product writer of lessons on the lessons of this batch.
        var trainedVerifier = new QualityVerifierUnit();
        foreach (var lesson in verifierLessons)
            trainedVerifier.TrainOnExample(lesson);

        // The source sentence is parsed by the same parser by which the keys of the lessons are built.
        var tokenizer = new TranslationSemanticTokenizer();
        // How many exam rows changed their answer after the lessons: zero would mean that there was no training.
        var changedAnswers = 0;
        foreach (var row in exam)
        {
            // One and the same parse of the source sentence is submitted to both states of the verifier.
            var sourceTokens = tokenizer.Tokenize(row.Source, "ru");
            // The answer before the lessons and the answer after the lessons are read by the product's ordinary check method.
            var before = untrainedVerifier.Verify(row.Candidate, sourceTokens).Pass;
            var after = trainedVerifier.Verify(row.Candidate, sourceTokens).Pass;
            // The observation is saved into the output of the run: the right answer, the answer before and the answer after.
            _output.WriteLine(
                $"{row.Id}: правильный ответ={Verdict(row.GoldPass)}; до уроков={Verdict(before)}; после уроков={Verdict(after)}");
            // A change of the answer on at least one row is a sign that the lessons really arrived.
            if (before != after)
                changedAnswers++;
        }

        // The lessons must change the answers of the verifier: otherwise the observation of the exam says nothing about
        // the memory of the unit. The values of the answers are not pinned here: they are recorded above as an observation.
        Assert.True(
            changedAnswers > 0,
            "Уроки проверяющего не изменили ни одного ответа экзамена: наблюдение не подтверждает обучение.");
    }

    // CandidateTextOf reads from the lesson the text presented to the verifier.
    private static string CandidateTextOf(TranslationLearningExample lesson)
        => JsonSerializer.Deserialize<VerifierInput>(lesson.InputJson, JsonOptions)!.CandidateText;

    // Verdict translates the verifier's decision into a human word for recording the observation.
    private static string Verdict(bool pass) => pass ? "принят" : "отклонён";

    // The path of the new control set in the common folder of the experiments' fixtures.
    private static string NegativeControlTrainPath()
        => RequireFile(Path.Combine(
            RepositoryRoot(), "Tests", "Fixtures", "ExperimentFixes", "v1", FixtureId, "negative-control-train.jsonl"));

    // The path of the historical exam: the file is only read, its data and right answers do not change.
    private static string HistoricalExamPath()
        => RequireFile(Path.Combine(
            RepositoryRoot(), "35.ExperimentsV2", "Experiments", "Rp01Micro", "N60E1VerifierAdmission",
            "fixtures", "N60-E1-EXAM.json"));

    // RequireFile reports the exact missing path instead of an unclear parsing failure.
    private static string RequireFile(string path)
        => File.Exists(path) ? path : throw new FileNotFoundException("N60E1_NEGATIVE_CONTROL_FILE_NOT_FOUND:" + path, path);

    // The climb from the build folder to the repository root: the path of the fixture does not depend on the launch location.
    private static string RepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("N60E1_NEGATIVE_CONTROL_REPOSITORY_ROOT_NOT_FOUND");
    }
}
