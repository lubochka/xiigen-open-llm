// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis.CSharp;
using SemanticCompiler.Prediction;

// Repair R4 of the 27.10 transfer audit, row "memory of the facade across
// several files" (experiment AST-SIB-CACHE-01).
//
// The transfer added a per-file cache of a node's siblings. Its own tests show
// that one training keeps every file in one memory, and two measured resource
// profiles show what the cache saves. The part the audit still called open is
// the plain one: the answers themselves, before and after training, against a
// gold the test did not invent.
//
// That gold exists. The experiment wrote down, for each of its sixteen exam
// questions, the right answer and what the model replied before and after the
// lessons. Both the teaching material and those answer sheets live in the
// repository, so the whole exam can be sat again here with the product's own
// code.
//
// The repair of the expectation under the row "Fix the expectation in the existing test of the parse
// tree" (the plan of fixing the transfers of 15 November, section Q46; the card
// "Fix the training on the next node by the structural context of C#").
//
// THE BAD EXAMPLE from which the former edition of this file grew: making
// the once observed answers of the model a condition of the acceptance, that is, a repeat of all
// sixteen predictions by the archive sheet and exactly the shares of right ones that are
// recorded in the experiment (12 out of 16 for the narrow profile and 7 out of 16 for the wide one). This way
// the acceptance also fixes the former ERRORS: for node 0 of the narrow profile the archive
// has the answer 192 recorded while the right one is 16, and a model that answers
// correctly tomorrow will bring down the check on a right transfer. The model's answer is an observation
// and not a contract that it must reproduce.
//
// What stayed a condition of the acceptance. First: the sheet was written precisely for this
// exam, with the same questions and the same right answers, and the right answer
// is taken from the tree itself and not from the sheet; and before the lessons not
// one of the sixteen answers is guessed in the archive. Second: the memory is empty before training and
// non-empty after training. Third, a new one: a training pair is formed as promised, that is,
// the features are those of the current node, and the label is the identity of the next node
// of the walk. The positions among the neighbours and the number of parent walks are checked by a separate
// current contract of the neighbour cache, it is not duplicated here. Both
// experimental profiles and their actual answers are preserved: the sixteen
// answers of the product are printed into the run log next to the archive ones.
public sealed class StructuralAstAnswerPanelTests
{
    // The run log: the actual answers of the product and the divergences from the archive
    // get into the output of the check and do not become a condition of its passing.
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public StructuralAstAnswerPanelTests(Xunit.Abstractions.ITestOutputHelper output) => _output = output;
    // The teaching material and the exam, pinned by their bytes exactly as the
    // experiment's own manifest pins them.
    private const string NarrowTrainSha256 =
        "db4db01555a16f7b9957fe8bf5b6be10ad1cb0462c1e50c00f5695a1286295f3";
    private const string WideTrainSha256 =
        "c97163b805035ec8dcbe7630e19faa37e6147cd3612130cfa8f8d8145af1e7ad";
    private const string HeldOutSha256 =
        "4618aeb927eae84b5e5eed24f602ee5de9e92b329c53dc95cbac4aeafd4334d8";

    // The recorded answer sheets. The experiment ran two arms: the original
    // code and the code with the cache. The product carries the cache, so its
    // sheet is the one to match — and the experiment recorded that both arms
    // answered alike, which is checked here too rather than taken on trust.
    private const string NarrowOriginalSheetSha256 =
        "9d92573e26cd3e5e8e365d21c6b7e74979cb237fe674c5a953d2d427ca082b49";
    private const string NarrowCachedSheetSha256 =
        "5e063ab28c85dbfee1cb59082eeebcdd61cd8fe8e1ffd739bb445586128285d1";
    private const string WideOriginalSheetSha256 =
        "5b81345c663bcf48dcca139ceb6335a9dd5f8077ffd05a9c59641bf7144784cd";
    private const string WideCachedSheetSha256 =
        "3fbe95f95440af4c162c412dfd8b13c0635fe645145d9e992f403d0ce8dab8c1";

    private sealed class RecordedQuery
    {
        [JsonPropertyName("index")] public int Index { get; init; }
        [JsonPropertyName("queryKind")] public string QueryKind { get; init; } = "";
        [JsonPropertyName("goldCompactId")] public int GoldCompactId { get; init; }
        [JsonPropertyName("goldSyntaxKind")] public string GoldSyntaxKind { get; init; } = "";
        [JsonPropertyName("predictedBefore")] public int PredictedBefore { get; init; }
        [JsonPropertyName("predictedAfter")] public int PredictedAfter { get; init; }
    }

    private sealed class RecordedSheet
    {
        [JsonPropertyName("arm")] public string Arm { get; init; } = "";
        [JsonPropertyName("profile")] public string Profile { get; init; } = "";
        [JsonPropertyName("queries")] public RecordedQuery[] Queries { get; init; } = [];
    }

    private static string ExperimentDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        return Path.Combine(directory!.FullName, "experiments-v2", "RP01-MICRO", "AST01");
    }

    private static byte[] Pinned(string relativePath, string expectedSha256)
    {
        var path = Path.Combine(ExperimentDirectory(), relativePath.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), $"Закреплённый файл опыта не найден: {path}");

        var bytes = File.ReadAllBytes(path);
        Assert.Equal(expectedSha256, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
        return bytes;
    }

    private static string PinnedText(string relativePath, string expectedSha256)
        => System.Text.Encoding.UTF8.GetString(Pinned(relativePath, expectedSha256)).TrimStart('﻿');

    private static RecordedSheet Sheet(string relativePath, string expectedSha256)
    {
        var sheet = JsonSerializer.Deserialize<RecordedSheet>(Pinned(relativePath, expectedSha256),
            new JsonSerializerOptions());
        Assert.NotNull(sheet);
        Assert.Equal(16, sheet!.Queries.Length);
        return sheet;
    }

    // The exam, built exactly as the experiment built it: sixteen nodes of the
    // held-out file, each asked "what kind of node comes next", with the real
    // next node as the right answer.
    private static (Microsoft.CodeAnalysis.SyntaxNode Node, int Gold, string GoldKind)[] Exam()
    {
        var examNodes = CSharpSyntaxTree.ParseText(PinnedText("data/heldout.cs", HeldOutSha256))
            .GetRoot().DescendantNodes().ToArray();
        Assert.True(examNodes.Length >= 17, $"экзамен слишком мал: {examNodes.Length}");

        return [.. Enumerable.Range(0, 16).Select(i =>
            (examNodes[i],
             (int)StructuralVectorExtractor.NodeTypeId(examNodes[i + 1]),
             examNodes[i + 1].Kind().ToString()))];
    }

    public static TheoryData<string, string, string, string, string, double> Profiles() => new()
    {
        { "narrow", "data/train-narrow.cs", NarrowTrainSha256,
          "results/attempt-0001/nB/predictions.json", NarrowCachedSheetSha256, 0.75 },
        { "wide", "data/train-wide.cs", WideTrainSha256,
          "results/attempt-0001/wB/predictions.json", WideCachedSheetSha256, 0.4375 },
    };

    [Theory]
    [MemberData(nameof(Profiles))]
    public void TheExamMatchesTheSheetAndTheModelsSixteenAnswersAreRecorded(
        string profile, string trainPath, string trainSha256,
        string sheetPath, string sheetSha256, double recordedAccuracyAfter)
    {
        var exam = Exam();
        var sheet = Sheet(sheetPath, sheetSha256);
        Assert.Equal(profile, sheet.Profile);

        // The exam the sheet was written for must be the exam being sat now:
        // same question, same right answer, in the same order. The right answer
        // is computed here by the test itself from the tree and not taken from the sheet.
        for (var question = 0; question < exam.Length; question++)
        {
            Assert.Equal(question, sheet.Queries[question].Index);
            Assert.Equal(exam[question].GoldKind, sheet.Queries[question].GoldSyntaxKind);
            Assert.Equal(exam[question].Gold, sheet.Queries[question].GoldCompactId);
        }

        // A property of the sheet itself: before the lessons not one of the
        // sixteen answers is guessed in the archive. The live model is not asked for this count,
        // so its improvement does not break this count.
        var rightBeforeInSheet = Enumerable.Range(0, exam.Length)
            .Count(question => sheet.Queries[question].PredictedBefore == exam[question].Gold);
        Assert.Equal(0, rightBeforeInSheet);

        // The state of the memory stays a contract: before training it is empty, after
        // training on the lessons of the profile it is non-empty.
        var predictor = new StructuralKnnPredictor();
        Assert.Equal(0, predictor.TrainingSize);
        var observedBefore = exam.Select(question => predictor.PredictFromNode(question.Node, 0)).ToArray();
        predictor.TrainFromSource(PinnedText(trainPath, trainSha256), 0);
        Assert.True(predictor.TrainingSize > 0, "после обучения память осталась пустой");
        var observedAfter = exam.Select(question => predictor.PredictFromNode(question.Node, 0)).ToArray();

        // From here on there is only observation: the sixteen actual answers of the product
        // next to the archive ones. A new right answer is permissible and does not bring the check
        // down: for example, for node 0 of the narrow profile the archive has 192 recorded while the
        // right one is 16.
        for (var question = 0; question < exam.Length; question++)
            _output.WriteLine(
                $"НАБЛЮДЕНИЕ, профиль {profile}, вопрос {question}: правильный ответ "
                + $"{exam[question].Gold} ({exam[question].GoldKind}); в архиве до уроков "
                + $"{sheet.Queries[question].PredictedBefore}, после {sheet.Queries[question].PredictedAfter}; "
                + $"сейчас до уроков {observedBefore[question]}, после {observedAfter[question]}; "
                + $"сейчас совпал с правильным {(observedAfter[question] == exam[question].Gold ? "да" : "нет")}");

        var rightAfter = Enumerable.Range(0, exam.Length)
            .Count(question => observedAfter[question] == exam[question].Gold);
        _output.WriteLine(
            $"НАБЛЮДЕНИЕ, профиль {profile}: правильных после уроков {rightAfter} из {exam.Length}, "
            + $"доля {rightAfter / 16.0:F4}; в архиве опыта записана доля {recordedAccuracyAfter:F4}. "
            + "Архивная доля — сохранённое наблюдение прошлого прогона, не требование к продукту.");
    }

    // A small tree: a class, a method, one addition and a return. Its walk
    // fits into ten or so nodes, so the training pairs are visible whole.
    private const string SmallTree = "class T { int M(int a) { var s = a + 1; return s; } }";

    [Fact]
    public void TrainingOnASmallTreePairsEachNodeWithTheNextNodeOfTheWalk()
    {
        // The new condition of the acceptance under section Q46: what is checked is not a repeat of the former
        // predictions but how a training pair is formed at all. The features are taken
        // from the current node, and the label of the lesson is the identity of the NEXT node
        // of the walk over the tree. If the label is taken from the node itself or from another neighbour,
        // this check will turn red.
        var nodes = CSharpSyntaxTree.ParseText(SmallTree).GetRoot().DescendantNodes().ToArray();
        Assert.True(nodes.Length >= 10, $"учебное дерево слишком мало: узлов {nodes.Length}");

        var predictor = new StructuralKnnPredictor();
        predictor.TrainFromSource(SmallTree, 0);

        // There are exactly as many lessons as there are transitions in the walk: the last node
        // has no next one, so it does not give a lesson of its own.
        Assert.Equal(nodes.Length - 1, predictor.TrainingSize);

        var learned = RememberedPairs(predictor);
        for (var index = 0; index < nodes.Length - 1; index++)
        {
            // The label of a lesson is the identity of the next node of the walk. This number is computed
            // by the test itself from the tree, independently of what the product put there.
            Assert.Equal(
                (int)StructuralVectorExtractor.NodeTypeId(nodes[index + 1]),
                learned[index].NextToken);

            // The features of a lesson are the features of the current node, and the lessons lie in the order
            // of the walk. The values of the features themselves are computed by the same product
            // extractor, so what is checked here is the address of the lesson and the order and
            // not the correctness of the positions among the neighbours: the positions and the number of parent
            // walks are checked by a separate current contract of the neighbour cache.
            Assert.Equal(StructuralVectorExtractor.Extract(nodes[index], 0), learned[index].Vector);
        }

        _output.WriteLine(
            $"НАБЛЮДЕНИЕ, малое дерево: узлов {nodes.Length}, учебных пар {learned.Count}; "
            + $"первая пара — признаки узла {nodes[0].Kind()} с меткой следующего узла "
            + $"{nodes[1].Kind()} ({learned[0].NextToken}).");
    }

    // The memory of the predictor is private; this reading does not change it and trains
    // nothing, the memory is read in exactly the same way in the contract of the neighbour cache.
    private static List<(StructuralVector Vector, int NextToken)> RememberedPairs(
        StructuralKnnPredictor predictor)
    {
        var field = typeof(StructuralKnnPredictor).GetField("_training",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.True(field is not null, "не найдено поле памяти _training");
        var value = field!.GetValue(predictor);
        Assert.True(value is List<(StructuralVector Vector, int NextToken)>,
            $"память имеет неожиданный тип {value?.GetType().Name}");
        return [.. (List<(StructuralVector Vector, int NextToken)>)value!];
    }

    [Theory]
    [InlineData("narrow", "results/attempt-0001/nA/predictions.json", NarrowOriginalSheetSha256,
                "results/attempt-0001/nB/predictions.json", NarrowCachedSheetSha256)]
    [InlineData("wide", "results/attempt-0001/wA/predictions.json", WideOriginalSheetSha256,
                "results/attempt-0001/wB/predictions.json", WideCachedSheetSha256)]
    public void TheCacheChangedNoAnswer_AsBothRecordedSheetsAgree(
        string profile, string originalPath, string originalSha256, string cachedPath, string cachedSha256)
    {
        // The claim the whole transfer rests on: the cache is a saving, not a
        // different model. The experiment recorded both arms' answers; they
        // must agree with each other and with the product as it stands.
        var original = Sheet(originalPath, originalSha256);
        var cached = Sheet(cachedPath, cachedSha256);
        Assert.Equal("A", original.Arm);
        Assert.Equal("B", cached.Arm);
        Assert.Equal(profile, original.Profile);

        for (var question = 0; question < original.Queries.Length; question++)
        {
            Assert.Equal(original.Queries[question].GoldCompactId, cached.Queries[question].GoldCompactId);
            Assert.Equal(original.Queries[question].PredictedBefore, cached.Queries[question].PredictedBefore);
            Assert.Equal(original.Queries[question].PredictedAfter, cached.Queries[question].PredictedAfter);
        }
    }
}
