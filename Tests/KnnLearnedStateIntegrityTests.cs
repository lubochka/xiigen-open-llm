// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Check R29 from the card "Keeping the learned KNN answer" (the work item
// "The dimension of the query matches the trained index"; KNN is the nearest-neighbour
// method, K-Nearest Neighbours).
//
// What this test closes, in human terms. The trained neighbour memory can do two
// things, and each of them has already been proven SEPARATELY: the neighbour index can
// be saved to disk and opened anew, and it can refuse a query of
// the wrong length with a code of its own. Their COMBINATION was not proven: that
// on ONE reopened instance a right query reads a familiar neighbour, while
// the same query without one coordinate receives the provided refusal, and between
// these two readings nothing is retrained and nothing is reloaded.
//
// The boundary of this test, named honestly. What is checked here is the reopened
// NEIGHBOUR INDEX and not a reopened trained UNIT: the unit itself has no
// saving and loading at all today, so the "reopened memory" in
// this test means precisely the index. The card directly permits this with the words
// "If only the index is checked, mark the result so". The numeric
// identifier of the neighbour and the exception about the dimension do NOT by themselves confirm
// the content of the learned answer, so the actual answer of the unit is recorded
// as a separate line and separately marked as read from the live unit.
//
// This test calls nothing training: saving, reopening and
// searching for a neighbour is work with the state and not a change of the trained state and
// not a measured quality of the model.

namespace LlmFromScratch.Tests;

using System.Collections.Immutable;
using System.Text.Json;
using AgentInfrastructure.Logical;
using VectorSearch;

// The answer of the trained memory in the experiments about the order of actions: a route plus a list of steps.
// The form and the values are taken from the primary materials of the experiments, no new texts and labels
// are invented here.
internal sealed record OrderPlanAnswer(string Route, ImmutableArray<string> Steps);

// One lesson: a stable identifier, the text of the task and the right answer to it.
internal sealed record OrderLesson(string Id, string Text, OrderPlanAnswer Answer);

// One observation of the panel: what was asked, what was expected and what the unit answered.
internal sealed record OrderPanelObservation(
    string Id,
    string Text,
    string ExpectedRoute,
    string ActualRouteOrFailureCode,
    string ExpectedSteps,
    string ActualSteps,
    bool Correct);

// The common set of lessons and the common calls for both tests of this card.
// It lies here because the card permits exactly two new test files, and
// repeating one and the same set of lessons in two files would mean creating two
// diverging sources of right answers.
internal static class OrderMemoryLessonFixture
{
    // The identifier of the trainable unit from the common parameters of the experiments' original call.
    public const string UnitId = "order-memory";

    // The role that this unit takes in the same common parameters.
    public const string UnitRole = "action-order";

    // The domain topic of the training: the order of actions in work tasks on code.
    public const string DomainTag = "code-work-orchestration";

    // The number of coordinates of the vector with which the memory is trained in both experiments.
    public const int VectorDimensions = 64;

    // How many neighbours are read for an answer: exactly one nearest.
    public const int NeighbourCount = 1;

    // The confidence threshold is switched off, as in the original calls of the experiments.
    public const double ConfidenceFloor = 0;

    // The answer "review first": first review, then implement.
    public static OrderPlanAnswer ReviewFirst() => new("review-first", ["review", "implement"]);

    // The answer "build first": first implement, then review.
    public static OrderPlanAnswer BuildFirst() => new("build-first", ["implement", "review"]);

    // The eight original training lessons. The texts and the answers are verbatim from the materials
    // of the experiments about the order of actions (the definitions of the lesson set in the programs of
    // experiments P1701 and P1801 match each other).
    public static OrderLesson[] TrainLessons() =>
    [
        new("u1", "review code then implement change", ReviewFirst()),
        new("u2", "inspect code then implement change", ReviewFirst()),
        new("u3", "review module before editing it", ReviewFirst()),
        new("u4", "inspect module before editing it", ReviewFirst()),
        new("u5", "implement change then review code", BuildFirst()),
        new("u6", "implement change then inspect code", BuildFirst()),
        new("u7", "edit module before reviewing it", BuildFirst()),
        new("u8", "edit module before inspecting it", BuildFirst())
    ];

    // Four exam tasks: on the same topics but in other words, and they do not get
    // into the training.
    public static OrderLesson[] ExamLessons() =>
    [
        new("e1", "review code before implementing change", ReviewFirst()),
        new("e2", "inspect code before implementing change", ReviewFirst()),
        new("e3", "implement change before reviewing code", BuildFirst()),
        new("e4", "implement change before inspecting code", BuildFirst())
    ];

    // The ninth lesson, which changes the corpus and thereby changes the vocabulary of word pieces
    // (BPE, Byte Pair Encoding). It is needed only by the second test of this card.
    public static OrderLesson NinthLesson() =>
        new("u9", "inspect change then implement code", ReviewFirst());

    // The ownership policy of the answer value. It is needed ONLY for the admission to training:
    // a route answer with a list of steps is not in the closed list of knowingly
    // immutable types, so the training overload without a policy refuses
    // with its own code even before the lesson set is read. This policy does not affect in any way
    // WHICH neighbour will be chosen: the choice of the neighbour is made by the vocabulary of word pieces,
    // the query vector and the neighbour index. Both tests of this card draw no conclusions
    // about the ownership of the answer: this is a separate work item.
    public static IKnnAnswerSnapshot<OrderPlanAnswer> AnswerOwnershipPolicyForTrainingAdmission() =>
        KnnAnswerSnapshot.FromCopy<OrderPlanAnswer>(source => source with { Steps = [.. source.Steps] });

    // Converting a lesson into a training row of the product: these lessons have no features
    // and no evidence, there is one domain label.
    public static LogicalKnnTrainingExample<string, OrderPlanAnswer> ToTrainingExample(OrderLesson lesson) =>
        new(lesson.Id, lesson.Text, lesson.Answer, [], [DomainTag], []);

    // Create the neighbour index exactly the way the public path of the product creates it.
    // The three setting numbers are NOT repeated here: they are named in the product once, and
    // the test takes the index from the same place. This is precisely the repair of a finding of the independent
    // review: while the numbers were duplicated, a substitution of them on the public path passed
    // by both tests unnoticed, because the test built the index by
    // its own copy.
    public static HnswIndex CreateProductShapedIndex() =>
        KnnLogicalUnit<string, OrderPlanAnswer>.CreateProductIndex();

    // Train a real memory on the lessons passed and return both the unit and that
    // very index which this memory then reads. The index is created here
    // and given to the training through the internal seam of the factory, so the test holds
    // a reference to the REAL trained index and not to a copy of it. The search and the cosine
    // still stay the product ones.
    public static (KnnLogicalUnit<string, OrderPlanAnswer> Unit, HnswIndex Index) TrainRealMemory(
        IReadOnlyList<OrderLesson> lessons)
    {
        // The index that the factory will capture and that the product will then train.
        var capturedIndex = CreateProductShapedIndex();

        // Real training: the vocabulary of word pieces is learned on the same texts, then
        // each lesson turns into a vector and gets into this index.
        var trained = KnnLogicalUnit<string, OrderPlanAnswer>.TrainWithIndexFactory(
            UnitId,
            UnitRole,
            DomainTag,
            lessons.Select(ToTrainingExample).ToArray(),
            text => text,
            AnswerOwnershipPolicyForTrainingAdmission(),
            VectorDimensions,
            NeighbourCount,
            ConfidenceFloor,
            () => capturedIndex);

        // The training must pass through the common result envelope, otherwise there is nothing further
        // to check, and the reason of the refusal must be visible at once.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The index must contain exactly one record for each lesson.
        Assert.Equal(lessons.Count, capturedIndex.Count);

        // The unit and its real index are given to the calling test together.
        return (trained.Value!, capturedIndex);
    }

    // Ask the live unit by the ordinary path and return a readable answer or a refusal code.
    public static async Task<(string RouteOrFailureCode, string Steps)> AskLiveUnitAsync(
        KnnLogicalUnit<string, OrderPlanAnswer> unit,
        string text)
    {
        // An ordinary query to the trained unit: the same text, no features.
        var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "r29-r31-reopened-index",
            UnitId,
            UnitRole,
            DomainTag,
            text,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));

        // A refusal is returned with its own code, so that it does not look like an empty answer.
        if (!result.IsSuccess)
            return (result.ErrorCode, "<отказ>");

        // A successful answer is given as the route and the steps listed through an arrow.
        return (result.Value!.Output.Route, string.Join(" -> ", result.Value.Output.Steps));
    }

    // Ask the live unit with a TEXT and return, together with the answer, the identity of the
    // neighbour that gave this answer. This is the standard path: the text of the query is encoded
    // with the vocabulary of word pieces in force inside the unit itself, so such
    // a reading is not a search for an exact copy of a saved point. The product already gives out
    // the identity of the neighbour itself: on reading one nearest neighbour the list
    // of the answer's evidence begins with its identifier.
    public static async Task<(string RouteOrFailureCode, string Steps, string NeighbourId, double Closeness)> AskLiveUnitWithNeighbourAsync(
        KnnLogicalUnit<string, OrderPlanAnswer> unit,
        string text)
    {
        // An ordinary query to the trained unit by the same path by which the product asks it.
        var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "r29-r31-reopened-index",
            UnitId,
            UnitRole,
            DomainTag,
            text,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));

        // A refusal is returned with its own code and without an invented neighbour.
        if (!result.IsSuccess)
            return (result.ErrorCode, "<отказ>", "<нет соседа>", 0);

        // The list of evidence must begin with the identifier of the chosen neighbour.
        Assert.NotEmpty(result.Value!.EvidenceIds);

        // The answer, the identity of the neighbour actually chosen and the similarity of this neighbour.
        return (
            result.Value.Output.Route,
            string.Join(" -> ", result.Value.Output.Steps),
            result.Value.EvidenceIds[0],
            result.Value.Confidence);
    }

    // Run the panel of questions over the live unit and return the observations one by one.
    public static async Task<List<OrderPanelObservation>> RunPanelAsync(
        KnnLogicalUnit<string, OrderPlanAnswer> unit,
        IReadOnlyList<OrderLesson> panel)
    {
        // The observations are put together in the same order in which the questions are given.
        var observations = new List<OrderPanelObservation>(panel.Count);

        // Each question of the panel is asked separately and compared with its own expectation.
        foreach (var row in panel)
        {
            // The actual answer of the live unit to the text of this lesson.
            var actual = await AskLiveUnitAsync(unit, row.Text);

            // The expectation is taken from the set of lessons and not from the answer of the model.
            var expectedSteps = string.Join(" -> ", row.Answer.Steps);

            // Only a full match of the route and of the steps counts as right.
            observations.Add(new OrderPanelObservation(
                row.Id,
                row.Text,
                row.Answer.Route,
                actual.RouteOrFailureCode,
                expectedSteps,
                actual.Steps,
                actual.RouteOrFailureCode == row.Answer.Route && actual.Steps == expectedSteps));
        }

        // The one-by-one observations are needed by the report: an overall percentage by itself distinguishes nothing.
        return observations;
    }

    // Read from the SAVED index file the very vector with which the training
    // recorded the named lesson. This is a reading of saved DATA by their published
    // form and not a repetition of the product algorithm of building a vector: neither the vocabulary
    // of word pieces nor the splitting of the vector into parts is reproduced here.
    // Such a vector is an honest query "of the right length" for the reopened
    // index, because it was created by the product during real training.
    public static float[] ReadStoredLessonVector(string savedIndexPath, string lessonId)
    {
        // The saved index is read as an ordinary data interchange file.
        var saved = JsonSerializer.Deserialize<SavedIndexShape>(File.ReadAllText(savedIndexPath));

        // An empty parse would mean that the saving did not take place, and there is no sense in going further.
        Assert.NotNull(saved);

        // The place of the lesson in the saved list of identifiers.
        var position = saved!.Ids.IndexOf(lessonId);

        // The absence of the lesson from the saved index is a fact about the state, and it
        // must be visibly named and not turned into an empty vector.
        Assert.True(position >= 0, $"В сохранённом указателе {savedIndexPath} нет записи урока {lessonId}.");

        // The vector of this lesson is given as a separate array that belongs to the test.
        return [.. saved.Vectors[position]];
    }

    // Read the list of identifiers that lie in the saved index.
    public static List<string> ReadStoredLessonIds(string savedIndexPath)
    {
        // The same published form of the file, only one list is needed.
        var saved = JsonSerializer.Deserialize<SavedIndexShape>(File.ReadAllText(savedIndexPath));

        // An empty parse would again mean a saving that did not take place.
        Assert.NotNull(saved);

        // The identifiers are given in the order in which the training recorded them.
        return saved!.Ids;
    }

    // The evidence directory of this card inside the test project. It is computed from the build folder
    // of the tests, so as not to depend on the current working directory of the launch.
    public static string EvidenceDirectory(string stepFolder)
    {
        // The build folder of the tests lies three levels deeper than the test project itself.
        var testsProjectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", ".."));

        // The full path of the evidence step inside the directory assigned by the card.
        var directory = Path.Combine(testsProjectRoot, "TestResults", "r29-r31-reopened-index", stepFolder);

        // The directory is created on the first access, a repeated call is safe.
        Directory.CreateDirectory(directory);

        // The ready path is given to the calling test.
        return directory;
    }

    // Write the evidence as a data interchange file without a byte order mark and with
    // a line break of one character, so that the file is fit for publication.
    public static void WriteEvidence(string stepFolder, string fileName, object payload)
    {
        // The human-readable indentation is needed so that the evidence can be read with one's own eyes.
        var text = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        // The write goes in an encoding without a byte order mark and with the line break "\n".
        File.WriteAllText(
            Path.Combine(EvidenceDirectory(stepFolder), fileName),
            text.ReplaceLineEndings("\n") + "\n",
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    // The form of the saved neighbour index in the part that the test needs:
    // the list of vectors and the list of identifiers recorded by the product saving.
    private sealed class SavedIndexShape
    {
        // The vectors of the lessons in the order in which they were added to the index.
        public List<List<float>> Vectors { get; set; } = [];

        // The identifiers of the lessons in the same order as the vectors.
        public List<string> Ids { get; set; } = [];
    }
}

// Check R29: one reopened index, two queries, the saved answers.
public sealed class KnnLearnedStateIntegrityTests
{
    // A short test of a new refusal code, added on a finding of the independent
    // review: the seam accepts the point of creating the index from the outside, and an absent
    // point must be named with its own code in the common result envelope and must not
    // crash the training with an exception. There is no training here at all: the refusal must come
    // before the lesson set is read, so the training dose of this test is zero.
    [Fact]
    public void TrainWithIndexFactory_WithoutFactory_RefusesByOwnCode()
    {
        // The set of lessons is real, so that the refusal cannot be explained by an empty input.
        var lessons = OrderMemoryLessonFixture.TrainLessons();

        // The training is called without a point of creating the neighbour index.
        var refused = KnnLogicalUnit<string, OrderPlanAnswer>.TrainWithIndexFactory(
            OrderMemoryLessonFixture.UnitId,
            OrderMemoryLessonFixture.UnitRole,
            OrderMemoryLessonFixture.DomainTag,
            lessons.Select(OrderMemoryLessonFixture.ToTrainingExample).ToArray(),
            text => text,
            OrderMemoryLessonFixture.AnswerOwnershipPolicyForTrainingAdmission(),
            OrderMemoryLessonFixture.VectorDimensions,
            OrderMemoryLessonFixture.NeighbourCount,
            OrderMemoryLessonFixture.ConfidenceFloor,
            null!);

        // The refusal must come as a result envelope and not as an exception.
        Assert.False(refused.IsSuccess);

        // And it must name its own reason and not a general one.
        Assert.Equal("INDEX_FACTORY_REQUIRED", refused.ErrorCode);
    }

    [Fact]
    public async Task TrainedIndex_RejectsWrongQueryDimension_AndRetainsAnswers()
    {
        // Eight training lessons and four exam questions to them.
        var trainLessons = OrderMemoryLessonFixture.TrainLessons();
        var examLessons = OrderMemoryLessonFixture.ExamLessons();

        // A panel of twelve ordinary questions: eight learned and four new.
        var panel = trainLessons.Concat(examLessons).ToArray();

        // Real training of the memory on eight lessons plus capturing its index.
        var (unit, trainedIndex) = OrderMemoryLessonFixture.TrainRealMemory(trainLessons);

        // Twelve ordinary answers BEFORE any intervention: this is the initial bar.
        var panelBefore = await OrderMemoryLessonFixture.RunPanelAsync(unit, panel);

        // All twelve must be right, otherwise it is too early to check the saving.
        Assert.Equal(12, panelBefore.Count(row => row.Correct));

        // Both answer classes must really occur among the learned lessons,
        // otherwise one constant answer could give "twelve out of twelve" too.
        Assert.Equal(2, panelBefore.Where(row => row.Id.StartsWith('u')).Select(row => row.ActualRouteOrFailureCode).Distinct().Count());

        // The index is saved to disk by the standard product saving.
        var savedIndexPath = Path.Combine(
            OrderMemoryLessonFixture.EvidenceDirectory("step2-green-r29"),
            "trained-index-8-lessons.json");
        trainedIndex.Save(savedIndexPath);

        // The vector of a familiar lesson is taken from the saved file: it was created by the product
        // during the training, so this is an honest query of the right length.
        var familiarLessonVector = OrderMemoryLessonFixture.ReadStoredLessonVector(savedIndexPath, "u1");

        // The length of this vector must match the dimension of the trained memory.
        Assert.Equal(OrderMemoryLessonFixture.VectorDimensions, familiarLessonVector.Length);

        // THE RESTORED INDEX: a new instance opened from the saved file.
        // Further on both queries go precisely to it, without retraining and without a second load.
        var reopenedIndex = HnswIndex.Load(savedIndexPath);

        // The reopened index must contain the same eight records.
        Assert.Equal(trainLessons.Length, reopenedIndex.Count);

        // THE FIRST QUERY, the right length: the reopened index must return
        // the identifier of a familiar neighbour. This identifier is recorded explicitly.
        //
        // THE BOUNDARY OF THIS READING, named honestly on a remark of the independent review.
        // The query vector is taken from the saved file of this same index, that is,
        // a point that lies inside the index finds itself: the identity of the neighbour is here
        // predetermined by the form of the query. Such a form of the query is prescribed by the card
        // ("shorten THE SAME vector by one element"), and this reading proves exactly
        // the following: the vectors, the identifiers and the entry point survived the saving and
        // the reopening, and the record of the familiar lesson is reachable in the reopened
        // index. What it can NOT do: tell a good graph of links from a worsened one:
        // with eight records, a reading width of thirty-two and up to sixteen links
        // on the bottom level the walk of the bottom level is practically exhaustive. The subject
        // of this test is the combination of the reopening with the provided refusal
        // and not the quality of the search. The same self-proving reading in the second test
        // of this card is marked there in the same way.
        var validReadBefore = reopenedIndex.Search(familiarLessonVector, OrderMemoryLessonFixture.NeighbourCount);

        // There must be exactly one answer, because one nearest neighbour is read.
        Assert.Single(validReadBefore);

        // The neighbour must be the very familiar lesson whose vector was the query.
        Assert.Equal("u1", validReadBefore[0].id);

        // A query shortened by one coordinate: the same vector without the last number.
        var truncatedQuery = familiarLessonVector[..^1];

        // The length of the shortened query must be one less than the trained one.
        Assert.Equal(OrderMemoryLessonFixture.VectorDimensions - 1, truncatedQuery.Length);

        // THE SECOND QUERY, the same instance: the refusal must be a provided one and not
        // an accidental exception somewhere in the middle of the walk.
        var refusal = Assert.Throws<ArgumentException>(
            () => reopenedIndex.Search(truncatedQuery, OrderMemoryLessonFixture.NeighbourCount));

        // The refusal must name precisely the parameter of the query.
        Assert.Equal("query", refusal.ParamName);

        // The refusal must carry its own code of a mismatch of the query dimension.
        Assert.Contains("QUERY_DIMENSION_MISMATCH", refusal.Message);

        // The refusal must name both the expected and the actual length.
        Assert.Contains($"expected {OrderMemoryLessonFixture.VectorDimensions}", refusal.Message);
        Assert.Contains($"actual {OrderMemoryLessonFixture.VectorDimensions - 1}", refusal.Message);

        // A POSITIVE CONTROL after the refusal on the same instance: a right
        // query must still pass. Without this control the test could
        // be "repaired" by forbidding all queries altogether.
        var validReadAfter = reopenedIndex.Search(familiarLessonVector, OrderMemoryLessonFixture.NeighbourCount);

        // The neighbour must stay the same familiar lesson as before the refusal.
        Assert.Single(validReadAfter);
        Assert.Equal(validReadBefore[0].id, validReadAfter[0].id);

        // The actual answer of the LIVE UNIT to the same text is recorded separately.
        // It is read from the live unit and not from the reopened index, and by
        // itself it is NOT a confirmation that the learned answer survived the load.
        var liveUnitAnswer = await OrderMemoryLessonFixture.AskLiveUnitAsync(unit, trainLessons[0].Text);

        // This answer must match the expectation from the set of lessons.
        Assert.Equal(trainLessons[0].Answer.Route, liveUnitAnswer.RouteOrFailureCode);
        Assert.Equal(string.Join(" -> ", trainLessons[0].Answer.Steps), liveUnitAnswer.Steps);

        // Twelve ordinary answers AFTER the refusal, on the same live instance:
        // the trained memory must be kept item by item and not only by a percentage.
        var panelAfter = await OrderMemoryLessonFixture.RunPanelAsync(unit, panel);

        // Again all twelve are right.
        Assert.Equal(12, panelAfter.Count(row => row.Correct));

        // And each answer, one by one, is the same as it was before the intervention.
        foreach (var before in panelBefore)
        {
            // The observation of the same lesson after the refusal.
            var after = panelAfter.Single(row => row.Id == before.Id);

            // The route must match the former one.
            Assert.Equal(before.ActualRouteOrFailureCode, after.ActualRouteOrFailureCode);

            // The steps must match the former ones.
            Assert.Equal(before.ActualSteps, after.ActualSteps);
        }

        // The evidence is assembled in a readable form: what was read, from where and by what it is proven.
        OrderMemoryLessonFixture.WriteEvidence("step2-green-r29", "r29-reopened-index-read.json", new
        {
            Проверка = "R29: один заново открытый указатель соседей, два запроса",
            ЧтоПроверено = "заново открытый УКАЗАТЕЛЬ соседей, не заново открытая обученная единица",
            ПочемуТакаяГраница = "у обучаемой единицы сохранения и загрузки нет; карточка разрешает обозначить это прямо",
            СохранённыйУказатель = savedIndexPath,
            ЗаписейВЗановоОткрытомУказателе = reopenedIndex.Count,
            ЗапросПравильнойДлины = new
            {
                Длина = familiarLessonVector.Length,
                ОпознавательСоседа = validReadBefore[0].id,
                Близость = validReadBefore[0].score
            },
            ЗапросУкороченный = new
            {
                Длина = truncatedQuery.Length,
                ТипОтказа = refusal.GetType().FullName,
                ИмяПараметра = refusal.ParamName,
                Сообщение = refusal.Message
            },
            ПоложительныйКонтрольПослеОтказа = new
            {
                ОпознавательСоседа = validReadAfter[0].id,
                Близость = validReadAfter[0].score
            },
            ФактическийОтветЖивойЕдиницы = new
            {
                Запрос = trainLessons[0].Text,
                Маршрут = liveUnitAnswer.RouteOrFailureCode,
                Шаги = liveUnitAnswer.Steps,
                ПрочитаноУ = "живая единица, не заново открытый указатель"
            },
            ПанельДо = panelBefore,
            ПанельПосле = panelAfter,
            ЧислоПопытокПоиска = "в этом слайсе не измерялось: счётчик попыток живёт в наблюдателе событий, который этой работой запрещён",
            ЧтоНеДоказано = "сохранение и загрузка самой обученной единицы; качество обучения; владение изменяемым ответом"
        });
    }
}
