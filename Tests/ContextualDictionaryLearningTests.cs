// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Text.Json;
using SemanticCompiler;
using Xunit.Abstractions;

namespace LlmFromScratch.Tests;

// Coverage of TEST-TCTX: a contextual lesson of the translation dictionary must reach reading.
// The meaning of the answer is checked, not the non-emptiness of the string: the existing checks rest on
// Assert.NotEmpty and therefore pass even when the training missed completely, because
// when a dictionary entry is absent the read returns the original non-empty word.
// The owner of the mechanism is SemanticCompiler.ContextualDictionary of project 12.
// POS (Part Of Speech): 0=DET, 3=PRON, 4=AUX, 7=NOUN, 8=VERB, 9=ADJ.
public sealed class ContextualDictionaryLearningTests
{
    // xUnit output receiver: writes the answers before the lessons and after them to the run log.
    private readonly ITestOutputHelper _output;

    // The constructor gets the output receiver from the test runner.
    public ContextualDictionaryLearningTests(ITestOutputHelper output) => _output = output;

    // The positive arm of the panel: the parts of speech of the context are PRESERVED when a lesson is written.
    // This is the sense disambiguation arm. It reads the same four questions from the same shared
    // exam panel as the control arm below, in the same order and with the same
    // ordinary read method; the arms differ exactly in the parts of speech of the two training
    // entries. Each row has its own correct answer, which is read from a separate file
    // and is not written into the code as one constant for two rows.
    [Fact]
    public void ContextualDictionary_TwoContextLessons_DisambiguateBookByPosContext()
    {
        // The fixture directory: the lessons, the questions and the correct answers lie in separate files.
        string fixtureDirectory = Path.Combine([FindRepositoryRoot(), .. FixtureDirectorySegments]);

        // The lessons of the arm with PRESERVED parts of speech are read from the fixture, not written in the code.
        var lessons = ReadLessons(Path.Combine(fixtureDirectory, "train.json"), "arm_b_pos_preserved");
        // The same four questions of the panel as in the control arm; there are no correct answers in this file.
        var questions = ReadQuestions(Path.Combine(fixtureDirectory, "exam.json"));

        // The contents of the fixture panel must match the assigned ones: two lessons, four reads.
        Assert.Equal(2, lessons.Count);
        Assert.Equal(4, questions.Count);

        // Both lessons of this arm must have NON-empty contexts: this is the only
        // changed factor compared with the control arm, where the same contexts are erased.
        Assert.All(lessons, lesson => Assert.NotEmpty(lesson.ContextBefore));
        Assert.All(lessons, lesson => Assert.NotEmpty(lesson.ContextAfter));

        // A fresh empty memory: the lessons are not written yet, training starts from zero.
        // The ready-made BuildDefault dictionary is forbidden here by the card: it would skip the writing of the lessons.
        var dict = new ContextualDictionary();

        // Four answers before the lessons: there are no candidates, so the read must return the original word.
        string[] beforeAnswers = new string[questions.Count];
        for (int i = 0; i < questions.Count; i++)
            beforeAnswers[i] = dict.TranslateWithContext(
                questions[i].Word, questions[i].Before, questions[i].After);

        // All the answers before the lessons go into the run log before any assertions.
        for (int i = 0; i < questions.Count; i++)
            _output.WriteLine($"ДО уроков, {questions[i].Id} -> '{beforeAnswers[i]}'");

        // Both lessons are admitted by the real product lesson intake AddEntry of project 12,
        // in the order in which they lie in the fixture: the order matters when the
        // distance and the priority are equal.
        foreach (var lesson in lessons)
            dict.AddEntry(new ContextualDictionary.DictionaryEntry(
                lesson.SourceWord, lesson.ContextBefore, lesson.ContextAfter,
                lesson.Translation, lesson.Priority));

        // Four answers after the lessons: the same four questions in the same order; not a single input changed.
        string[] afterAnswers = new string[questions.Count];
        for (int i = 0; i < questions.Count; i++)
            afterAnswers[i] = dict.TranslateWithContext(
                questions[i].Word, questions[i].Before, questions[i].After);

        // All the answers after the lessons also go into the log before any assertions.
        for (int i = 0; i < questions.Count; i++)
            _output.WriteLine($"ПОСЛЕ уроков, {questions[i].Id} -> '{afterAnswers[i]}'");

        // The expected answers of this arm are written out BY HAND from the dictionary's distance measure, not
        // obtained by calling the dictionary itself. The full distance measure consists of three rules.
        // For each side of the context separately: when the lesson's side and the question's side are both
        // non-empty, zero if they share a part-of-speech tag and one and a half if there is no shared tag; when
        // the LESSON's side is empty and the question's side is non-empty, half a point; when the question's side
        // is empty, nothing is added for this side. On top of that a whole point is added
        // if BOTH contexts of the lesson are empty. In all four questions of this panel both sides
        // are non-empty, and in both lessons of this arm both sides are non-empty too, so here
        // only the first rule of each pair works, and the last rule does not fire.
        // Question [0,9]/[8]: to the lesson "книга" (book) 0+0=0, to the lesson "бронировать" (to reserve) 1.5+1.5=3.0 → "книга".
        // Question [3,4]/[7]: to "книга" 1.5+1.5=3.0, to "бронировать" 0+0=0 → "бронировать".
        // The third question repeats the first one by input, so its answer is the same too: "книга".
        // Question [3,4]/[9,7]: to "книга" 1.5+1.5=3.0, to "бронировать" 0+0=0 → "бронировать".
        // The priorities of both lessons equal one, so it is precisely the distance that decides the choice.

        // Before the lessons the dictionary must return exactly the original word of each question.
        for (int i = 0; i < questions.Count; i++)
            Assert.Equal(questions[i].Word, beforeAnswers[i]);

        // The correct answers are read ONLY here, after all eight answers of the dictionary have been received.
        var gold = ReadGold(Path.Combine(fixtureDirectory, "gold.json"));

        // Before the lessons not a single row of the panel knew its correct answer: otherwise
        // this answer would not have been acquired by the lesson. This keeps the former requirement
        // that the answer before the lesson is unlike the correct one, but now over all four rows.
        for (int i = 0; i < questions.Count; i++)
            Assert.NotEqual(gold[questions[i].Id], beforeAnswers[i]);

        // After the lessons each row of the panel is compared with ITS OWN independent correct
        // answer, not with one constant for two rows.
        for (int i = 0; i < questions.Count; i++)
            Assert.Equal(gold[questions[i].Id], afterAnswers[i]);

        // The fraction of correct answers over all four reads of the panel is computed by comparing with the correct ones.
        int correctReadings = 0;
        for (int i = 0; i < questions.Count; i++)
            if (afterAnswers[i] == gold[questions[i].Id]) correctReadings++;

        // Unique inputs are grouped by the exact triple of the word plus the context on the left plus
        // the context on the right, as the card requires, not by the correct or the actual answer.
        var uniqueKeys = new List<string>();
        int correctUniqueInputs = 0;
        for (int i = 0; i < questions.Count; i++)
        {
            // The key of a unique input is assembled from the input itself, without the answers taking part.
            string key = string.Concat(
                questions[i].Word, "|",
                string.Join(',', questions[i].Before), "|",
                string.Join(',', questions[i].After));
            // A repeat of an input does not count as a new unique input.
            if (uniqueKeys.Contains(key)) continue;
            // The first appearance of an input is remembered as unique.
            uniqueKeys.Add(key);
            // The correctness of a unique input is judged by its first appearance.
            if (afterAnswers[i] == gold[questions[i].Id]) correctUniqueInputs++;
        }

        // Both fractions go into the run log as evidence.
        _output.WriteLine($"Правильных чтений: {correctReadings} из {questions.Count}");
        _output.WriteLine($"Правильных уникальных входов: {correctUniqueInputs} из {uniqueKeys.Count}");

        // The assigned fraction over all the reads of the panel: four correct out of four.
        Assert.Equal(4, correctReadings);
        // There are exactly three unique inputs: the first and the third questions match by input.
        Assert.Equal(3, uniqueKeys.Count);
        // The assigned fraction over the unique inputs: three correct out of three.
        Assert.Equal(3, correctUniqueInputs);

        // Both senses of the very same letters are present among the answers: this is the disambiguation.
        Assert.Contains("книга", afterAnswers);
        Assert.Contains("бронировать", afterAnswers);
        // There are exactly two different answers: no degeneration into a constant answer happened.
        Assert.Equal(2, afterAnswers.Distinct().Count());
    }

    [Fact]
    public void ContextualDictionary_CallerMutatesContextArraysAfterAddEntry_KeepsBothLessonSenses()
    {
        // An empty memory: the dictionary starts from zero; both senses will appear only from the lessons.
        var dict = new ContextualDictionary();

        // The context of the lesson "книга" (book) lies in the caller's arrays: the caller created them and owns them.
        int[] nounBefore = { 0 };
        int[] nounAfter = { 8 };
        // The context of the lesson "бронировать" (to reserve) lies in the same caller's own arrays.
        int[] verbBefore = { 3 };
        int[] verbAfter = { 7 };

        // Lesson 1 is admitted by the dictionary: on the letters book with DET on the left and VERB on the right the sense is "книга" (book).
        dict.AddEntry(new ContextualDictionary.DictionaryEntry(
            "book", nounBefore, nounAfter, "книга", 1));
        // Lesson 2 is admitted by the dictionary: on the same letters with PRON on the left and NOUN on the right it is "бронировать" (to reserve).
        dict.AddEntry(new ContextualDictionary.DictionaryEntry(
            "book", verbBefore, verbAfter, "бронировать", 1));

        // The expected answers are written out by hand from the rules of the dictionary's distance measure, not obtained
        // by calling the dictionary itself. The distance is composed like this: if both sides are non-empty and have
        // a shared tag, 0; if there is no shared tag, 1.5; for an entry with both contexts empty
        // 1.0 is added. Question [0,9]/[8]: to the lesson "книга" (book) 0+0=0, to the lesson "бронировать" (to reserve)
        // 1.5+1.5=3.0, so "книга" is closer. Question [3,4]/[7]: to the lesson "книга" 1.5+1.5=3.0,
        // to the lesson "бронировать" 0+0=0, so "бронировать" is closer.

        // Corruption 1: the caller overwrites the context of the first lesson with the values of the second.
        nounBefore[0] = 3;
        nounAfter[0] = 7;

        // The question about the noun sense after the first corruption: the input is the same as in the lesson.
        string nounSenseAfterFirstMutation =
            dict.TranslateWithContext("book", new[] { 0, 9 }, new[] { 8 });
        // The question about the verb sense after the first corruption: the input is the same as in the lesson.
        string verbSenseAfterFirstMutation =
            dict.TranslateWithContext("book", new[] { 3, 4 }, new[] { 7 });

        // The actual answers go into the run log before the assertions.
        _output.WriteLine($"После порчи первого урока: вопрос [0,9]/[8] -> '{nounSenseAfterFirstMutation}'");
        _output.WriteLine($"После порчи первого урока: вопрос [3,4]/[7] -> '{verbSenseAfterFirstMutation}'");

        // The noun sense must be preserved: the dictionary keeps its own copy of the context.
        Assert.Equal("книга", nounSenseAfterFirstMutation);
        // The verb sense must be preserved: it is precisely the one that is lost when there is no copy and both
        // contexts become identical, while the stable order gives the answer of the first entry.
        Assert.Equal("бронировать", verbSenseAfterFirstMutation);

        // Corruption 2: the caller overwrites the context of the second lesson with the former values of the first.
        // The second corruption is needed because the first one alone is not enough: with it a half-done repair
        // that copies only one of the two contexts still passes, while here it already turns red.
        verbBefore[0] = 0;
        verbAfter[0] = 8;

        // The same question about the noun sense after both corruptions.
        string nounSenseAfterBothMutations =
            dict.TranslateWithContext("book", new[] { 0, 9 }, new[] { 8 });
        // The same question about the verb sense after both corruptions.
        string verbSenseAfterBothMutations =
            dict.TranslateWithContext("book", new[] { 3, 4 }, new[] { 7 });

        // The actual answers of the second stage also go into the log before the assertions.
        _output.WriteLine($"После порчи обоих уроков: вопрос [0,9]/[8] -> '{nounSenseAfterBothMutations}'");
        _output.WriteLine($"После порчи обоих уроков: вопрос [3,4]/[7] -> '{verbSenseAfterBothMutations}'");

        // Both former senses must be preserved after the corruption of both lessons as well.
        Assert.Equal("книга", nounSenseAfterBothMutations);
        Assert.Equal("бронировать", verbSenseAfterBothMutations);

        // Two different contexts must keep giving two different senses.
        Assert.NotEqual(nounSenseAfterBothMutations, verbSenseAfterBothMutations);
    }

    // Segments of the path to the fixture assigned by the card of this work.
    private static readonly string[] FixtureDirectorySegments =
        ["Tests", "Fixtures", "ExperimentFixes", "v1", "TTrainContext01"];

    // The control arm of the panel: the parts of speech of the context are ERASED when a lesson is written.
    // This is NOT a check of successful sense disambiguation, and it is not declared a successful
    // disambiguation either here or in the report. It shows degeneration: when the context
    // of a lesson is lost, the dictionary answers all the questions with one and the same word, and two
    // rows of the panel that matched by accident give an appearance of partial correctness.
    // Precisely because of this the requirement of a non-empty string passes even when the training is lost.
    [Fact]
    public void ErasedTrainingPos_ExposesConstantAnswerControl()
    {
        // The fixture directory: the lessons, the questions and the correct answers lie in separate files.
        string fixtureDirectory = Path.Combine([FindRepositoryRoot(), .. FixtureDirectorySegments]);

        // The lessons of the arm with erased parts of speech are read from the fixture, not written in the code.
        var lessons = ReadLessons(Path.Combine(fixtureDirectory, "train.json"), "arm_a_pos_erased");
        // The four questions of the panel are read from the fixture; there are no correct answers in this file.
        var questions = ReadQuestions(Path.Combine(fixtureDirectory, "exam.json"));

        // The contents of the fixture panel must match the assigned ones: two lessons, four reads.
        Assert.Equal(2, lessons.Count);
        Assert.Equal(4, questions.Count);

        // Both lessons of this arm must have empty contexts: this is the only changed factor.
        Assert.All(lessons, lesson => Assert.Empty(lesson.ContextBefore));
        Assert.All(lessons, lesson => Assert.Empty(lesson.ContextAfter));

        // A fresh empty memory: a separate instance, not connected with the first arm of the panel.
        // The ready-made BuildDefault dictionary is forbidden here by the card: it would skip the writing of the lessons.
        var dict = new ContextualDictionary();

        // The answers before the lessons: there are no candidates, so the read must return the original word.
        string[] beforeAnswers = new string[questions.Count];
        for (int i = 0; i < questions.Count; i++)
            beforeAnswers[i] = dict.TranslateWithContext(
                questions[i].Word, questions[i].Before, questions[i].After);

        // All the answers before the lessons go into the run log before any assertions.
        for (int i = 0; i < questions.Count; i++)
            _output.WriteLine($"ДО уроков, {questions[i].Id} -> '{beforeAnswers[i]}'");

        // Both lessons are admitted by the real product lesson intake AddEntry of project 12.
        foreach (var lesson in lessons)
            dict.AddEntry(new ContextualDictionary.DictionaryEntry(
                lesson.SourceWord, lesson.ContextBefore, lesson.ContextAfter,
                lesson.Translation, lesson.Priority));

        // The answers after the lessons: the same four questions; not a single input changed.
        string[] afterAnswers = new string[questions.Count];
        for (int i = 0; i < questions.Count; i++)
            afterAnswers[i] = dict.TranslateWithContext(
                questions[i].Word, questions[i].Before, questions[i].After);

        // All the answers after the lessons also go into the log before any assertions.
        for (int i = 0; i < questions.Count; i++)
            _output.WriteLine($"ПОСЛЕ уроков, {questions[i].Id} -> '{afterAnswers[i]}'");

        // The expected answer is written out BY HAND from the rule of the dictionary's distance measure, not obtained
        // by calling the dictionary itself. For an entry with two empty contexts the distance to any
        // question with non-empty contexts is composed like this: 0.5 for the empty left context
        // of the entry when the question's is non-empty, plus 0.5 for the same on the right, plus 1.0 because both
        // contexts of the entry are empty, 2.0 in total. For both lessons this is one and the same number, and
        // the priorities equal one, so the stable order gives the answer of the FIRST entry.
        // Hence all four answers after the lessons must be "книга" (book).

        // Before the lessons the dictionary must return exactly the original word of each question.
        for (int i = 0; i < questions.Count; i++)
            Assert.Equal(questions[i].Word, beforeAnswers[i]);

        // After the lessons each of the four answers must be the constant word "книга" (book).
        for (int i = 0; i < questions.Count; i++)
            Assert.Equal("книга", afterAnswers[i]);

        // The correct answers are read ONLY here, after all the answers of the dictionary have been received.
        var gold = ReadGold(Path.Combine(fixtureDirectory, "gold.json"));

        // The fraction of correct answers over all four reads of the panel is computed by comparing with the correct ones.
        int correctReadings = 0;
        for (int i = 0; i < questions.Count; i++)
            if (afterAnswers[i] == gold[questions[i].Id]) correctReadings++;

        // Unique inputs are grouped by the exact triple of the word plus the context on the left plus
        // the context on the right, as the card requires, not by the correct or the actual answer.
        var uniqueKeys = new List<string>();
        int correctUniqueInputs = 0;
        for (int i = 0; i < questions.Count; i++)
        {
            // The key of a unique input is assembled from the input itself, without the answers taking part.
            string key = string.Concat(
                questions[i].Word, "|",
                string.Join(',', questions[i].Before), "|",
                string.Join(',', questions[i].After));
            // A repeat of an input does not count as a new unique input.
            if (uniqueKeys.Contains(key)) continue;
            // The first appearance of an input is remembered as unique.
            uniqueKeys.Add(key);
            // The correctness of a unique input is judged by its first appearance.
            if (afterAnswers[i] == gold[questions[i].Id]) correctUniqueInputs++;
        }

        // Both fractions go into the run log together with a direct caveat about the meaning of the control.
        _output.WriteLine($"Правильных чтений: {correctReadings} из {questions.Count}");
        _output.WriteLine($"Правильных уникальных входов: {correctUniqueInputs} из {uniqueKeys.Count}");
        _output.WriteLine("Это контроль вырождения, а НЕ успешное различение смыслов: " +
                          "совпадения получены постоянным ответом, а не выученным контекстом.");

        // The assigned fraction over all the reads of the panel: two correct out of four.
        Assert.Equal(2, correctReadings);
        // There are exactly three unique inputs: the first and the third questions match by input.
        Assert.Equal(3, uniqueKeys.Count);
        // The assigned fraction over the unique inputs: one correct out of three.
        Assert.Equal(1, correctUniqueInputs);

        // The second sense is lost completely: the word "бронировать" (to reserve) must not be among the answers.
        Assert.DoesNotContain("бронировать", afterAnswers);
        // All four answers match each other: this is the visible degeneration into a constant answer.
        Assert.Single(afterAnswers.Distinct());
    }

    // One lesson of the fixture: the word, both part-of-speech contexts, the translation and the priority.
    private sealed record FixtureLesson(
        string SourceWord,
        int[] ContextBefore,
        int[] ContextAfter,
        string Translation,
        int Priority);

    // One question of the panel: the identifier, the word and both contexts; there is no correct answer here.
    private sealed record FixtureQuestion(string Id, string Word, int[] Before, int[] After);

    // Reading the lessons of the named arm from the lessons file of the fixture.
    private static List<FixtureLesson> ReadLessons(string path, string armPropertyName)
    {
        // The lessons file is parsed as a JSON document without binding to product types.
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        // The collected lessons are returned in the order in which they are written in the file.
        var lessons = new List<FixtureLesson>();
        // Each row of the named arm turns into one lesson.
        foreach (var row in document.RootElement.GetProperty(armPropertyName).EnumerateArray())
            lessons.Add(new FixtureLesson(
                row.GetProperty("source_word").GetString()!,
                ReadIntArray(row.GetProperty("context_before")),
                ReadIntArray(row.GetProperty("context_after")),
                row.GetProperty("translation").GetString()!,
                row.GetProperty("priority").GetInt32()));
        // The finished list of lessons is handed to the calling check.
        return lessons;
    }

    // Reading the four questions of the panel from the questions file of the fixture.
    private static List<FixtureQuestion> ReadQuestions(string path)
    {
        // The questions file is parsed as a JSON document.
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        // The questions keep the author's order, including the deliberate repeat of the first input.
        var questions = new List<FixtureQuestion>();
        // Each row of the questions array turns into one question of the panel.
        foreach (var row in document.RootElement.GetProperty("questions").EnumerateArray())
            questions.Add(new FixtureQuestion(
                row.GetProperty("id").GetString()!,
                row.GetProperty("word").GetString()!,
                ReadIntArray(row.GetProperty("before")),
                ReadIntArray(row.GetProperty("after"))));
        // The finished list of questions is handed to the calling check.
        return questions;
    }

    // Reading the correct answers of the panel: called only by the grader and only after the answers.
    private static Dictionary<string, string> ReadGold(string path)
    {
        // The correct answers file is parsed as a JSON document.
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        // The correct answers are put into a mapping question identifier → answer.
        var gold = new Dictionary<string, string>();
        // Each row of the array gives one pair of an identifier and a correct answer.
        foreach (var row in document.RootElement.GetProperty("expected").EnumerateArray())
            gold[row.GetProperty("id").GetString()!] = row.GetProperty("expected").GetString()!;
        // The finished mapping is handed to the grading part of the check.
        return gold;
    }

    // Parsing an array of numeric part-of-speech tags from a JSON document.
    private static int[] ReadIntArray(JsonElement element)
    {
        // The values are collected in order, without changes and without renumbering.
        var values = new List<int>();
        // Each element of the array is read as an integer.
        foreach (var item in element.EnumerateArray()) values.Add(item.GetInt32());
        // The finished array is handed to the calling parser.
        return values.ToArray();
    }

    // Finding the repository root by climbing from the build directory: the fixtures lie in the source
    // tree and are not copied to the build output, so the path to them is built from the root.
    private static string FindRepositoryRoot()
    {
        // The climb starts from the directory from which the built test assembly was launched.
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        // The climb goes up as long as there is a parent directory.
        while (current is not null)
        {
            // The root is recognised by two build files that exist only in the repository root.
            if (File.Exists(Path.Combine(current.FullName, "Tests", "LlmFromScratch.Tests.csproj")) &&
                File.Exists(Path.Combine(current.FullName, "22.AgentAlgorithms", "AgentAlgorithms.csproj")))
                return current.FullName;
            // Otherwise the next directory up is checked.
            current = current.Parent;
        }
        // If the root is not found, the input of the check is absent, and this is an honest refusal, not a green result.
        throw new InvalidOperationException(
            "Корень хранилища не найден подъёмом от каталога сборки: путь к приспособлению не построен.");
    }
}
