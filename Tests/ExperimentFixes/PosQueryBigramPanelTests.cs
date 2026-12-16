// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

// Repair R4 of the 27.10 transfer audit, row "reuse of the query's tag pairs"
// (plan 51-pos-query-bigram-reuse.md, experiment PQ01).
//
// The transfer's own tests prove the arithmetic and prove that the comparison
// can no longer be handed the raw query. What the audit found missing is the
// panel the experiment actually measured: the fixed 128/32 split, the answer
// for every single exam row, and the order of the learned memory.
//
// A repair of the expectation under the row "Fix the expectation in the existing test of parts
// of speech" (the plan of correcting the transfers of 15 November, section Q45; the card
// "Secure the learning of word order by neighbouring parts of speech").
//
// THE BAD EXAMPLE from which the former edition of this file grew: making
// the once observed answers of the model a condition of acceptance, that is, all 32 answers by
// the archive sheet, the final score of 28 right ones and the verbatim list of the four
// rows on which the classifier must be wrong. Such an acceptance fixes in place
// the former ERRORS of the model: as soon as the trained memory begins to answer
// row 11 correctly, the check will fail on a completely correct transfer. The answer
// of the model is an observation and not a contract that it is obliged to reproduce.
//
// What remained as a condition of acceptance. First: the properties of the saved sheet itself:
// its 32 rows are really the exam part of the fixed panel, and
// it has 11 right answers before the lessons. This score is taken from the field of the former
// answer in the sheet and does not ask the live model, so an improvement of the model does
// not break it. Second: distinguishing the order of bigrams on the known memory of the six
// lessons of the card: the queries Q1 and Q3 are assembled from the same parts of speech and
// differ only in their order, so a loss of the order in the computed
// voting must be noticed. The answers of the product over the panel themselves
// are printed row by row into the run log: the original sheet PQ01 stays
// available for analysis, but it is no longer a condition of passing.
public sealed class PosQueryBigramPanelTests
{
    // The run log: the actual answers of the product and the divergences from the archive
    // get into the output of the check and do not become a condition of its passing.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public PosQueryBigramPanelTests(Xunit.Abstractions.ITestOutputHelper output) => _output = output;
    // The two artefacts of attempt 0001, pinned by their bytes. A replaced
    // file is a different panel, and the test stops rather than quietly
    // learning from other rows.
    private const string FixtureSha256 =
        "a62864516bc053f1d5a99f46dc9f913b3c13b776d9fe1fec02e70538b2a4027c";
    private const string AnswerSheetSha256 =
        "44290c173e4861b2fcfa58d4926c08bc3850542fef0c253e0156fe7d029338ed";

    private sealed record Row(int[] PosSeq, int Pattern);
    private sealed record Fixture(int Seed, int PerPattern, int Split, Row[] Rows);

    // The known memory of card Q45: six lessons T1–T6 exactly in its order.
    // The numbers of the parts of speech here are the same as in the product: pronoun 3,
    // noun 7, verb 8, adjective 9, determiner 0.
    // The first three lessons are the order "subject, verb, object", the last
    // three are "verb, subject, object".
    private static readonly (int[] PosSeq, int Pattern)[] KnownSixLessons =
    [
        ([3, 8, 7], SemanticCompiler.PatternClassifier.SVO),
        ([3, 8, 9, 7], SemanticCompiler.PatternClassifier.SVO),
        ([3, 8, 0, 7], SemanticCompiler.PatternClassifier.SVO),
        ([8, 3, 7], SemanticCompiler.PatternClassifier.VSO),
        ([8, 3, 9, 7], SemanticCompiler.PatternClassifier.VSO),
        ([8, 3, 0, 7], SemanticCompiler.PatternClassifier.VSO),
    ];

    // The two queries of the card. Their set of parts of speech is one and the same, only the order
    // differs: in the first one the pronoun stands before the verb, in the second one
    // after it. Neither of them coincides with any lesson.
    private static readonly int[] SubjectFirstQuery = [3, 8, 7, 10];
    private static readonly int[] VerbFirstQuery = [8, 3, 7, 10];

    // One line of the recorded answer sheet. "before" is the untrained
    // reading, "after" is the reading once the 128 lessons are learned; A and
    // B are the two arms the experiment compared.
    private sealed class RecordedRow
    {
        [JsonPropertyName("index")] public int Index { get; init; }
        [JsonPropertyName("pos_sequence")] public int[] PosSequence { get; init; } = [];
        [JsonPropertyName("gold")] public int Gold { get; init; }
        [JsonPropertyName("a_before")] public int ABefore { get; init; }
        [JsonPropertyName("a_after")] public int AAfter { get; init; }
        [JsonPropertyName("b_before")] public int BBefore { get; init; }
        [JsonPropertyName("b_after")] public int BAfter { get; init; }
        [JsonPropertyName("answers_match")] public bool AnswersMatch { get; init; }
    }

    private static string AttemptDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return Path.Combine(directory!.FullName,
            "experiments-v2", "RP01-MICRO", "PQ01", "results", "attempt-0001");
    }

    private static byte[] Pinned(string fileName, string expectedSha256)
    {
        var path = Path.Combine(AttemptDirectory(), fileName);
        Assert.True(File.Exists(path), $"Закреплённый планом файл не найден: {path}");

        var bytes = File.ReadAllBytes(path);
        Assert.Equal(expectedSha256, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
        return bytes;
    }

    private static Fixture LoadFixture()
    {
        var fixture = JsonSerializer.Deserialize<Fixture>(Pinned("fixture.json", FixtureSha256),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(fixture);
        Assert.Equal(160, fixture!.Rows.Length);
        Assert.Equal(128, fixture.Split);
        return fixture;
    }

    private static RecordedRow[] LoadAnswerSheet()
    {
        var sheet = JsonSerializer.Deserialize<RecordedRow[]>(
            Pinned("per-row.json", AnswerSheetSha256), new JsonSerializerOptions());
        Assert.NotNull(sheet);
        Assert.Equal(32, sheet!.Length);
        return sheet;
    }

    [Fact]
    public void TheRecordedSheetDescribesTheExamHalfOfThePinnedPanel()
    {
        // Before the sheet can judge anything, it must be the sheet for this
        // panel: its 32 lines must be the 32 rows after the split, in order,
        // with the same tags and the same right answer.
        var fixture = LoadFixture();
        var sheet = LoadAnswerSheet();
        var exam = fixture.Rows.Skip(fixture.Split).ToArray();
        Assert.Equal(32, exam.Length);

        for (var line = 0; line < sheet.Length; line++)
        {
            Assert.Equal(line, sheet[line].Index);
            Assert.Equal(exam[line].PosSeq, sheet[line].PosSequence);
            Assert.Equal(exam[line].Pattern, sheet[line].Gold);
        }
    }

    [Fact]
    public void TheArchivedSheetHoldsElevenRightAnswersBeforeTheLessons()
    {
        var fixture = LoadFixture();
        var sheet = LoadAnswerSheet();
        var train = fixture.Rows.Take(fixture.Split).ToArray();
        var exam = fixture.Rows.Skip(fixture.Split).ToArray();

        // The condition of acceptance is a property of the saved sheet and not an answer of the live
        // model: in the archive 11 of the 32 rows have the right answer already before the
        // lessons. The score is taken from the field of the former answer of the sheet, the product is not
        // queried here, so an improvement of the model does not change it.
        var rightBeforeInSheet = sheet.Count(line => line.ABefore == line.Gold);
        Assert.Equal(11, rightBeforeInSheet);

        // The second property of the archive: it recorded itself that both arms of the experiment answered
        // the same way. This is the sheet's statement about itself, not a requirement for today's
        // product to repeat the same answers.
        Assert.All(sheet, line => Assert.True(line.AnswersMatch,
            $"строка {line.Index}: в архиве ответы двух плеч разошлись"));

        // Further on there is only observation. The product is read before and after the lessons exactly
        // once per row, and none of these numbers is a condition
        // of passing: the sheet stays available for the analysis of the divergences.
        var classifier = new SemanticCompiler.PatternClassifier(k: 3);
        var observedBefore = exam.Select(row => classifier.Predict(row.PosSeq)).ToArray();
        classifier.Train([.. train.Select(row => (row.PosSeq, row.Pattern))]);
        var observedAfter = exam.Select(row => classifier.Predict(row.PosSeq)).ToArray();

        for (var line = 0; line < exam.Length; line++)
            _output.WriteLine(
                $"НАБЛЮДЕНИЕ, строка {line}: правильный ответ {exam[line].Pattern}; "
                + $"в архиве до уроков {sheet[line].ABefore}, после {sheet[line].AAfter}; "
                + $"сейчас до уроков {observedBefore[line]}, после {observedAfter[line]}; "
                + $"сейчас совпал с правильным {(observedAfter[line] == exam[line].Pattern ? "да" : "нет")}");

        var rightAfter = Enumerable.Range(0, exam.Length)
            .Count(line => observedAfter[line] == exam[line].Pattern);
        var stillWrong = Enumerable.Range(0, exam.Length)
            .Where(line => observedAfter[line] != exam[line].Pattern)
            .ToArray();
        _output.WriteLine(
            $"НАБЛЮДЕНИЕ, итог панели: правильных после уроков {rightAfter} из {exam.Length}; "
            + $"остались неверными строки [{string.Join(", ", stillWrong)}]. "
            + "В архиве опыта записаны 28 из 32 и строки [11, 21, 24, 30] — это "
            + "сохранённое наблюдение прошлого прогона, а не требование к продукту.");
    }

    [Fact]
    public void TheKnownSixLessonsTellTheTwoWordOrdersApartThroughThePublicReading()
    {
        // The only new condition of acceptance under section Q45: on the known
        // memory of the six lessons of the card the public reading must distinguish
        // the order of neighbouring parts of speech. Both queries are assembled from the same
        // four parts of speech, which is the first thing checked here, so
        // they can be answered differently only by the order. A memory
        // reduced to a set of parts of speech without order will give both queries one
        // and the same answer, and this check will notice it.
        Assert.Equal(
            SubjectFirstQuery.OrderBy(tag => tag).ToArray(),
            VerbFirstQuery.OrderBy(tag => tag).ToArray());

        var classifier = new SemanticCompiler.PatternClassifier(k: 3);
        classifier.Train(KnownSixLessons);

        var subjectFirstAnswer = classifier.Predict(SubjectFirstQuery);
        var verbFirstAnswer = classifier.Predict(VerbFirstQuery);

        _output.WriteLine(
            $"НАБЛЮДЕНИЕ, шесть известных уроков: запрос [{string.Join(", ", SubjectFirstQuery)}] "
            + $"прочитан как {SemanticCompiler.PatternClassifier.PatternNames[subjectFirstAnswer]}, "
            + $"запрос [{string.Join(", ", VerbFirstQuery)}] — как "
            + $"{SemanticCompiler.PatternClassifier.PatternNames[verbFirstAnswer]}.");

        // The order is distinguished: the answers are different, and each of them is its own word order.
        Assert.NotEqual(subjectFirstAnswer, verbFirstAnswer);
        Assert.Equal(SemanticCompiler.PatternClassifier.SVO, subjectFirstAnswer);
        Assert.Equal(SemanticCompiler.PatternClassifier.VSO, verbFirstAnswer);
    }

    [Fact]
    public void TheLearnedMemoryHoldsTheTrainingHalfInTheFixtureOrder()
    {
        // The order of the remembered rows is part of the state: the nearest-k
        // vote settles ties by it. So the memory must be the first 128 rows of
        // the panel, in the panel's own order, and nothing else.
        var fixture = LoadFixture();
        var train = fixture.Rows.Take(fixture.Split).ToArray();

        var classifier = new SemanticCompiler.PatternClassifier(k: 3);
        classifier.Train([.. train.Select(row => (row.PosSeq, row.Pattern))]);

        var field = typeof(SemanticCompiler.PatternClassifier).GetField("_train",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.True(field is not null, "не найдено поле памяти _train");
        var remembered = (List<(int[] PosSeq, int Pattern)>)field!.GetValue(classifier)!;

        Assert.Equal(128, remembered.Count);
        for (var index = 0; index < remembered.Count; index++)
        {
            Assert.Equal(train[index].Pattern, remembered[index].Pattern);
            Assert.Equal(train[index].PosSeq, remembered[index].PosSeq);
        }

        // Learning the panel a second time must not stack a second copy on top
        // of the first: a memory that grew would change every later vote.
        classifier.Train([.. train.Select(row => (row.PosSeq, row.Pattern))]);
        Assert.Equal(128, ((List<(int[] PosSeq, int Pattern)>)field.GetValue(classifier)!).Count);
    }
}
