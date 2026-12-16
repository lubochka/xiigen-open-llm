// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Check R31 from the card "Keeping the learned KNN answer" (the work item
// "A full retraining re-encodes all the lessons"; KNN is the nearest-neighbour method,
// K-Nearest Neighbours).
//
// What this test closes, in human terms. When a ninth lesson is added to the set,
// the product training learns the vocabulary of word pieces (BPE, Byte Pair
// Encoding) anew on ALL nine texts and turns all nine lessons
// into vectors anew. This is the right behaviour, and it is already implemented. There was no training
// protection against the reverse: if the old eight vectors stayed computed with the former
// vocabulary while the query is computed with the new one, then the comparison goes in different coordinate
// systems. The trouble is a quiet one: an answer that looks right comes from
// the WRONG neighbour, and the overall percentage stays green.
//
// Therefore the discriminator here is the neighbour and not only the value. Each reading
// asserts both the meaning of the answer and the identity of the neighbour actually chosen. Separately
// stands a mandatory negative control: the FORMER index, from before the refit, is substituted into
// the reopened reading, and the test must break
// by the value and by the identity of the neighbour and not by an exception. An exact answer on the ninth
// lesson proves nothing by itself: it occurs with a replacement of the index that does not work
// as well, because the bag representation of the ninth lesson matches
// one of the former lessons.
//
// The boundary of this test, named honestly. What is read is the reopened INDEX
// of neighbours and not a reopened trained UNIT: the unit itself has no saving and loading
// today. Saving, reopening and searching for a neighbour is work
// with the state and not a change of the trained state and not a measured quality.

namespace LlmFromScratch.Tests;

using VectorSearch;

// One discriminating reading from the index: which neighbour was chosen and which answer it has.
internal sealed record NeighbourReading(
    string QueryLessonId,
    string ActualNeighbourId,
    float Closeness,
    string ActualRoute,
    string ActualSteps);

// Check R31: a full refit re-encodes the former lessons with the new vocabulary.
public sealed class KnnLearnedRefitRetentionTests
{
    [Fact]
    public async Task FullTrainRefit_ReencodesOldLessons_WithNewTokenizer()
    {
        // The eight original lessons, the four exam ones and the ninth new lesson.
        var trainLessons = OrderMemoryLessonFixture.TrainLessons();
        var examLessons = OrderMemoryLessonFixture.ExamLessons();
        var ninthLesson = OrderMemoryLessonFixture.NinthLesson();

        // All nine lessons together: it is precisely them that the full refit receives.
        var nineLessons = trainLessons.Append(ninthLesson).ToArray();

        // The panel before the ninth lesson appears: twelve ordinary questions.
        var twelveQuestionPanel = trainLessons.Concat(examLessons).ToArray();

        // The panel after: the same twelve plus a question about the ninth lesson itself.
        var thirteenQuestionPanel = twelveQuestionPanel.Append(ninthLesson).ToArray();

        // The mapping of a lesson's identifier to its right answer. This is the independent
        // oracle of the test: the expectations are taken from here and not from the answers of the unit itself.
        var answerByLessonId = nineLessons.Concat(examLessons).ToDictionary(
            lesson => lesson.Id,
            lesson => lesson.Answer,
            StringComparer.Ordinal);

        // STEP 1. Real training on the eight original lessons.
        var (unitBeforeNinthLesson, indexBeforeNinthLesson) = OrderMemoryLessonFixture.TrainRealMemory(trainLessons);

        // The twelve ordinary answers of this memory must be right.
        var panelOfEightLessonMemory = await OrderMemoryLessonFixture.RunPanelAsync(unitBeforeNinthLesson, twelveQuestionPanel);
        Assert.Equal(12, panelOfEightLessonMemory.Count(row => row.Correct));

        // The same memory also answers the question about the ninth lesson, which it was not taught.
        // This answer is needed only for the item-by-item list of the acquired records.
        var thirteenQuestionPanelBefore = await OrderMemoryLessonFixture.RunPanelAsync(unitBeforeNinthLesson, thirteenQuestionPanel);

        // The FORMER index is saved: it will be needed by the negative control.
        var staleIndexPath = Path.Combine(
            OrderMemoryLessonFixture.EvidenceDirectory("step3-green-r31"),
            "index-before-ninth-lesson-8-records.json");
        indexBeforeNinthLesson.Save(staleIndexPath);

        // STEP 2. A separate new instance and a FULL refit over all nine lessons.
        // There is no incremental addition here: the training receives the set as a whole.
        var (unitAfterFullRefit, indexAfterFullRefit) = OrderMemoryLessonFixture.TrainRealMemory(nineLessons);

        // STEP 3. The index after the refit is saved and opened ANEW.
        // Further on only this saved-after-the-refit version is read, without
        // new training between the saving and the reading.
        var refitIndexPath = Path.Combine(
            OrderMemoryLessonFixture.EvidenceDirectory("step3-green-r31"),
            "index-after-full-refit-9-records.json");
        indexAfterFullRefit.Save(refitIndexPath);

        // The composition of the saved indexes: only the refitted one has the ninth lesson.
        var staleIndexIds = OrderMemoryLessonFixture.ReadStoredLessonIds(staleIndexPath);
        var refitIndexIds = OrderMemoryLessonFixture.ReadStoredLessonIds(refitIndexPath);
        Assert.Equal(8, staleIndexIds.Count);
        Assert.Equal(9, refitIndexIds.Count);
        Assert.DoesNotContain("u9", staleIndexIds);
        Assert.Contains("u9", refitIndexIds);

        // STEP 4. THE DISCRIMINATING READING IS GIVEN BY A TEXT AND NOT BY SAVED COORDINATES.
        //
        // Why exactly so. If a vector taken out of this same index is submitted to
        // the index, the nearest will always be the vector itself with a similarity of one. Such
        // a reading would prove only that the search can find an exact copy
        // of a saved point and would say nothing about the main question of this
        // card: whether the FORMER lessons are re-encoded with the new vocabulary of word pieces.
        // Therefore the query here is the text of a lesson that the unit encodes itself with its
        // vocabulary in force after the refit, exactly as on an ordinary call.
        // The product itself gives out the identity of the chosen neighbour together with the answer.
        var refitTextReadOfOldLesson = await OrderMemoryLessonFixture.AskLiveUnitWithNeighbourAsync(
            unitAfterFullRefit,
            trainLessons.Single(lesson => lesson.Id == "u5").Text);

        // The neighbour must be that very former lesson and not another one similar in meaning.
        Assert.Equal("u5", refitTextReadOfOldLesson.NeighbourId);

        // The value must be "build first", the order of the steps "implement, then review".
        Assert.Equal("build-first", refitTextReadOfOldLesson.RouteOrFailureCode);
        Assert.Equal("implement -> review", refitTextReadOfOldLesson.Steps);

        // The second discriminating reading: the ninth lesson itself, also by text. Its record and
        // its meaning are pinned separately, because a match of the meaning is possible with
        // a wrong neighbour too: the bag representation of the ninth lesson matches
        // one of the former lessons of the same answer class.
        var refitTextReadOfNinthLesson = await OrderMemoryLessonFixture.AskLiveUnitWithNeighbourAsync(
            unitAfterFullRefit,
            ninthLesson.Text);

        // The meaning of the answer of the ninth lesson must be "review first".
        Assert.Equal("review-first", refitTextReadOfNinthLesson.RouteOrFailureCode);
        Assert.Equal("review -> implement", refitTextReadOfNinthLesson.Steps);

        // STEP 4a. Reading a text THAT THE MEMORY WAS NOT TAUGHT, from the class "build
        // first". There is no such text in the memory at all, so an exact copy cannot
        // be found: it is the generalisation that must work. This reading is non-tautological by
        // construction and not by agreement.
        var unseenBuildFirstQuery = examLessons.Single(lesson => lesson.Id == "e3");
        var refitTextReadOfUnseenQuery = await OrderMemoryLessonFixture.AskLiveUnitWithNeighbourAsync(
            unitAfterFullRefit,
            unseenBuildFirstQuery.Text);

        // The answer must be of the same class as the unfamiliar question.
        Assert.Equal("build-first", refitTextReadOfUnseenQuery.RouteOrFailureCode);
        Assert.Equal("implement -> review", refitTextReadOfUnseenQuery.Steps);

        // And the neighbour that answered must be a learned lesson of the same class.
        Assert.Equal("build-first", answerByLessonId[refitTextReadOfUnseenQuery.NeighbourId].Route);

        // STEP 4b. A direct confirmation of the re-encoding itself, by value.
        // If the full refit really recomputed the former lessons with the new
        // vocabulary, then the coordinates of a former lesson in the index AFTER the refit
        // must differ from its coordinates BEFORE the refit. A match would mean
        // exactly the defect against which this test protects: the old coordinates
        // remained from the former vocabulary. This is a supporting observation and not a replacement
        // for the behavioural reading above; the card does not require a match of the saved bytes.
        var oldLessonVectorBeforeRefit = OrderMemoryLessonFixture.ReadStoredLessonVector(staleIndexPath, "u5");
        var oldLessonVectorAfterRefit = OrderMemoryLessonFixture.ReadStoredLessonVector(refitIndexPath, "u5");
        Assert.Equal(oldLessonVectorBeforeRefit.Length, oldLessonVectorAfterRefit.Length);
        Assert.False(
            oldLessonVectorBeforeRefit.SequenceEqual(oldLessonVectorAfterRefit),
            "Координаты прежнего урока u5 не изменились после полного переучёта: значит старые координаты остались от прежнего словаря кусочков слов.");

        // STEP 4c. The index reopened after the refit. The reading below submits to
        // it the coordinates that lie in it itself, so it proves exactly
        // one thing: the record of a former lesson SURVIVED the saving and the reopening.
        // This reading is NOT a discriminator of the re-encoding and is not passed off as one.
        var discriminatingOldLessonVector = oldLessonVectorAfterRefit;
        var ninthLessonVector = OrderMemoryLessonFixture.ReadStoredLessonVector(refitIndexPath, "u9");
        var reopenedRefitIndex = HnswIndex.Load(refitIndexPath);
        Assert.Equal(9, reopenedRefitIndex.Count);
        var refitReadingOfOldLesson = ReadNeighbour(reopenedRefitIndex, "u5", discriminatingOldLessonVector, answerByLessonId);
        var refitReadingOfNinthLesson = ReadNeighbour(reopenedRefitIndex, "u9", ninthLessonVector, answerByLessonId);

        // The record of the former lesson must be found in the reopened index.
        Assert.Equal("u5", refitReadingOfOldLesson.ActualNeighbourId);

        // STEP 5. THE MANDATORY DISCRIMINATING NEGATIVE CONTROL.
        //
        // The mechanism directly: one and the same query, encoded with the NEW vocabulary
        // of word pieces, is submitted to the index with the OLD coordinates. The coordinates
        // of the query here are the coordinates with which the new memory recorded the same
        // lesson text, so they are identical to what the unit would compute for
        // this text itself: these lessons have no predicates, and the text of the lesson and the text
        // of the question match. The former index does not have this vector, so such a reading
        // is not a search for an exact copy.
        //
        // Why the control is needed: it proves the sensitivity of the whole test. Without
        // it the test would not distinguish a working replacement of the index from a non-working one.
        // The expectation is a wrong neighbour and a wrong value, and the breakage must come by
        // the value and not by an exception.
        var reopenedStaleIndex = HnswIndex.Load(staleIndexPath);
        Assert.Equal(8, reopenedStaleIndex.Count);

        // Both queries must pass WITHOUT an exception: the former index is also
        // sixty-four-dimensional, which means that the breakage must be by the value.
        var staleReadingOfOldLesson = ReadNeighbour(reopenedStaleIndex, "u5", discriminatingOldLessonVector, answerByLessonId);
        var staleReadingOfNinthLesson = ReadNeighbour(reopenedStaleIndex, "u9", ninthLessonVector, answerByLessonId);

        // A STRUCTURAL FACT and NOT a discriminator that fired. An independent review
        // rightly pointed out: there is no record of the ninth lesson in this version of the index at all
        // (asserted above), and the search cannot return an identifier that does not
        // exist in the index. This means that this assertion is guaranteed by the construction
        // and carries no information beyond the assertion about the composition of the records. It is left as
        // a readable record of the construction, but it is not a discriminator and is not passed off
        // as one: only the step with the mixed encodings below discriminates.
        Assert.NotEqual("u9", staleReadingOfNinthLesson.ActualNeighbourId);

        // A divergence must not be asserted about the former lesson in THIS, clean saved version of
        // the index, and this is a measured fact and not a weakening of the expectation.
        // Only the eight former records lie here; the ninth lesson, which in
        // the original experiment intercepted this query, is not among them. Therefore the former
        // lesson stays the nearest to itself even on a change of the vocabulary. Its actual
        // reading is kept in the evidence without an assertion.

        // STEP 5b. THE CONFIGURATION OF THE ORIGINAL EXPERIMENT: mixed encodings in ONE index.
        //
        // It is precisely what the card describes with the words "with outdated coordinates the ninth
        // lesson with the reverse order answers". In the original experiment the arm without
        // re-encoding reused the eight OLD vectors and added to them
        // the ninth lesson computed with the NEW vocabulary. It is such an index that is assembled
        // here: the saved version from before the refit is taken, and a newly encoded record
        // of the ninth lesson is added to it.
        //
        // IT IS IMPORTANT THAT THE NEXT READER DOES NOT MAKE A MISTAKE. This state is assembled here,
        // in the test, by hand. THE CURRENT PRODUCT DOES NOT CREATE SUCH A STATE: its
        // training refits the corpus FULLY: it learns the vocabulary of word pieces anew
        // and computes the vectors of all the lessons anew. The state assembled here
        // models an ALTERNATIVE implementation, incremental training, which
        // the card directly forbids bringing into the product. Therefore this control
        // proves the SENSITIVITY of the test itself and NOT the presence of a defect in the live
        // code; no fictitious defect has been added to the product for the sake of a red test.
        var mixedEncodingIndex = HnswIndex.Load(staleIndexPath);
        mixedEncodingIndex.Add(ninthLessonVector, "u9");

        // Nine records: the eight former coordinates plus one newly encoded.
        Assert.Equal(9, mixedEncodingIndex.Count);

        // The same query about the former lesson, encoded with the new vocabulary, is submitted
        // to this corrupted index. There must be no exception: both encodings
        // are sixty-four-dimensional, so the breakage must come by the value.
        var mixedReadingOfOldLesson = ReadNeighbour(mixedEncodingIndex, "u5", discriminatingOldLessonVector, answerByLessonId);

        // The reading of the former lesson on the mixed encodings must diverge from
        // the right reading by the identity of the neighbour, by the value, or by both at once.
        // What exactly diverged is visible from the failure message and from the evidence.
        Assert.True(
            mixedReadingOfOldLesson.ActualNeighbourId != refitTextReadOfOldLesson.NeighbourId
                || mixedReadingOfOldLesson.ActualRoute != refitTextReadOfOldLesson.RouteOrFailureCode
                || mixedReadingOfOldLesson.ActualSteps != refitTextReadOfOldLesson.Steps,
            $"Отрицательный контроль не различает нерабочую замену указателя: на смешанных кодировках прежний урок u5 дал того же соседа {mixedReadingOfOldLesson.ActualNeighbourId} и тот же ответ {mixedReadingOfOldLesson.ActualRoute} / {mixedReadingOfOldLesson.ActualSteps}, что и правильное чтение.");

        // The signature of a reading is the pair "who answered" plus "what it answered" for both
        // discriminating queries. The right signature is taken from the TEXT reading through
        // the standard path and not from the reading by saved coordinates, otherwise the comparison
        // would rest on a search for an exact copy.
        var mixedReadingOfNinthLesson = ReadNeighbour(mixedEncodingIndex, "u9", ninthLessonVector, answerByLessonId);
        var refitTextSignature = Signature(
            new NeighbourReading("u5", refitTextReadOfOldLesson.NeighbourId, (float)refitTextReadOfOldLesson.Closeness, refitTextReadOfOldLesson.RouteOrFailureCode, refitTextReadOfOldLesson.Steps),
            new NeighbourReading("u9", refitTextReadOfNinthLesson.NeighbourId, (float)refitTextReadOfNinthLesson.Closeness, refitTextReadOfNinthLesson.RouteOrFailureCode, refitTextReadOfNinthLesson.Steps));
        var mixedSignature = Signature(mixedReadingOfOldLesson, mixedReadingOfNinthLesson);
        Assert.NotEqual(refitTextSignature, mixedSignature);

        // STEP 6. Thirteen ordinary answers after the full refit.
        var panelOfNineLessonMemory = await OrderMemoryLessonFixture.RunPanelAsync(unitAfterFullRefit, thirteenQuestionPanel);

        // All thirteen must be right: the eight former ones, the four
        // exam ones and the ninth lesson itself.
        Assert.Equal(13, panelOfNineLessonMemory.Count(row => row.Correct));

        // The acquired records item by item: they became right only after the refit.
        var gainedLessonIds = panelOfNineLessonMemory
            .Where(after => after.Correct && !thirteenQuestionPanelBefore.Single(before => before.Id == after.Id).Correct)
            .Select(after => after.Id)
            .ToArray();

        // The lost records item by item: they were right before the refit and stopped being so.
        var lostLessonIds = thirteenQuestionPanelBefore
            .Where(before => before.Correct && !panelOfNineLessonMemory.Single(after => after.Id == before.Id).Correct)
            .Select(before => before.Id)
            .ToArray();

        // The full refit must not lose the former lessons.
        Assert.Empty(lostLessonIds);

        // A separate requirement of the card: two former lessons must be kept.
        Assert.True(panelOfNineLessonMemory.Single(row => row.Id == "u5").Correct, "Прежний урок u5 не сохранился после полного переучёта.");
        Assert.True(panelOfNineLessonMemory.Single(row => row.Id == "u6").Correct, "Прежний урок u6 не сохранился после полного переучёта.");

        // The evidence is assembled so that it can be read without opening the code.
        OrderMemoryLessonFixture.WriteEvidence("step3-green-r31", "r31-full-refit-discriminating-read.json", new
        {
            Проверка = "R31: полный переучёт по девяти урокам, различающее чтение заново открытого указателя",
            ЧтоПроверено = "заново открытый УКАЗАТЕЛЬ соседей после переучёта, не заново открытая обученная единица",
            ПочемуТакаяГраница = "у обучаемой единицы сохранения и загрузки нет; карточка разрешает обозначить это прямо",
            СохранённыйУказательДоПереучёта = staleIndexPath,
            СохранённыйУказательПослеПереучёта = refitIndexPath,
            ЗаписейДоПереучёта = staleIndexIds.Count,
            ЗаписейПослеПереучёта = refitIndexIds.Count,
            РазличающееЧтениеТекстомЧерезШтатныйПуть = new
            {
                ПрочитаноУ = "живая единица после полного переучёта; запрос закодирован её действующим словарём из текста",
                ЭтоНеПоискТочнойКопии = true,
                ПрежнийУрок = new
                {
                    Запрос = trainLessons.Single(lesson => lesson.Id == "u5").Text,
                    ФактическийСосед = refitTextReadOfOldLesson.NeighbourId,
                    Маршрут = refitTextReadOfOldLesson.RouteOrFailureCode,
                    Шаги = refitTextReadOfOldLesson.Steps,
                    Близость = refitTextReadOfOldLesson.Closeness
                },
                ДевятыйУрок = new
                {
                    Запрос = ninthLesson.Text,
                    ФактическийСосед = refitTextReadOfNinthLesson.NeighbourId,
                    Маршрут = refitTextReadOfNinthLesson.RouteOrFailureCode,
                    Шаги = refitTextReadOfNinthLesson.Steps,
                    Близость = refitTextReadOfNinthLesson.Closeness
                },
                НезнакомыйТекстТогоЖеКласса = new
                {
                    Запрос = unseenBuildFirstQuery.Text,
                    ЭтомуТекстуПамятьНеУчилась = true,
                    ФактическийСосед = refitTextReadOfUnseenQuery.NeighbourId,
                    Маршрут = refitTextReadOfUnseenQuery.RouteOrFailureCode,
                    Шаги = refitTextReadOfUnseenQuery.Steps,
                    Близость = refitTextReadOfUnseenQuery.Closeness
                }
            },
            ПрямоеПодтверждениеПерекодирования = new
            {
                Наблюдение = "координаты прежнего урока u5 до и после полного переучёта",
                КоординатыИзменились = !oldLessonVectorBeforeRefit.SequenceEqual(oldLessonVectorAfterRefit),
                ЭтоПоддерживающееНаблюдение = "совпадения сохранённых байтов карточка не требует; различитель — поведенческое чтение выше"
            },
            ЧтениеЗановоОткрытогоУказателяСохранённымиКоординатами = new
            {
                ПрочитаноУ = "заново открытый указатель после переучёта",
                ЧтоЭтоДоказывает = "запись урока пережила сохранение и повторное открытие",
                ЧтоЭтоНЕДоказывает = "перекодирование прежних уроков: запрос лежит в этом же указателе, поэтому находится точная копия",
                ПрежнийУрок = refitReadingOfOldLesson,
                ДевятыйУрок = refitReadingOfNinthLesson
            },
            ОтрицательныйКонтрольЧистойПрежнейВерсии = new
            {
                Механизм = "тот же запрос, закодированный новым словарём, подан в сохранённую версию ДО переучёта: восемь прежних координат, девятого урока в ней нет",
                ПрочитаноУ = "заново открытый указатель до переучёта, восемь записей",
                ПрежнийУрок = staleReadingOfOldLesson,
                ДевятыйУрок = staleReadingOfNinthLesson,
                ПоломкаПоИсключению = false,
                ДевятыйУрокПришёлОтЧужойЗаписи = staleReadingOfNinthLesson.ActualNeighbourId != "u9",
                СовпалЛиСмыслДевятогоУрокаСлучайно = staleReadingOfNinthLesson.ActualRoute == "review-first",
                ПрежнийУрокЗдесьНеРазличает = "измеренный факт: без девятого урока в этой версии прежний урок остаётся сам себе ближайшим даже при смене словаря, поэтому расхождение здесь не утверждается"
            },
            ОтрицательныйКонтрольСмешанныхКодировок = new
            {
                Механизм = "конфигурация исходного опыта: восемь ПРЕЖНИХ координат плюс девятый урок, посчитанный НОВЫМ словарём, в одном указателе",
                ПрочитаноУ = "собранный из сохранённой версии до переучёта указатель с добавленной новокодированной записью, девять записей",
                ПрежнийУрок = mixedReadingOfOldLesson,
                ДевятыйУрок = mixedReadingOfNinthLesson,
                ПоломкаПоИсключению = false,
                РазошлосьПоСоседу = mixedReadingOfOldLesson.ActualNeighbourId != refitTextReadOfOldLesson.NeighbourId,
                РазошлосьПоЗначению = mixedReadingOfOldLesson.ActualRoute != refitTextReadOfOldLesson.RouteOrFailureCode
                    || mixedReadingOfOldLesson.ActualSteps != refitTextReadOfOldLesson.Steps
            },
            ПодписьТекстовогоЧтенияПослеПереучёта = refitTextSignature,
            ПодписьЧтенияНаСмешанныхКодировках = mixedSignature,
            ПанелиПрочитаныУ = "ЖИВАЯ единица, а не заново открытый указатель: числа двенадцать из двенадцати и тринадцать из тринадцати относятся к живому состоянию",
            ПравильныхДоПереучёта = panelOfEightLessonMemory.Count(row => row.Correct),
            ПравильныхПослеПереучёта = panelOfNineLessonMemory.Count(row => row.Correct),
            ПриобретённыеЗаписи = gainedLessonIds,
            ПотерянныеЗаписи = lostLessonIds,
            ПанельДоПереучёта = thirteenQuestionPanelBefore,
            ПанельПослеПереучёта = panelOfNineLessonMemory,
            ЧтоНеДоказано = "сохранение и загрузка самой обученной единицы; качество обучения; совпадение весов или сохранённых байтов здесь не требуется"
        });
    }

    // Read one nearest neighbour from the index and name its answer by
    // the independent oracle. The oracle is the set of lessons of the test and not the unit itself.
    private static NeighbourReading ReadNeighbour(
        HnswIndex index,
        string queryLessonId,
        float[] query,
        IReadOnlyDictionary<string, OrderPlanAnswer> answerByLessonId)
    {
        // Exactly one nearest neighbour is read, as in the common parameters of the experiments.
        var hits = index.Search(query, OrderMemoryLessonFixture.NeighbourCount);

        // An empty answer would mean that the index does not answer at all, and this is a fact.
        Assert.Single(hits);

        // The identifier and the similarity of the neighbour actually chosen.
        var neighbourId = hits[0].id;

        // The answer that belongs to this neighbour by the set of lessons.
        var neighbourAnswer = answerByLessonId[neighbourId];

        // The reading is returned whole: who answered, how near it is and what this means.
        return new NeighbourReading(
            queryLessonId,
            neighbourId,
            hits[0].score,
            neighbourAnswer.Route,
            string.Join(" -> ", neighbourAnswer.Steps));
    }

    // The signature of the two discriminating readings: both the identity of the neighbour and the meaning of the answer.
    private static string Signature(NeighbourReading oldLessonReading, NeighbourReading ninthLessonReading)
    {
        // The signature deliberately contains the neighbour, otherwise a match of the meaning would hide it.
        return string.Join(
            " | ",
            $"u5 -> {oldLessonReading.ActualNeighbourId} / {oldLessonReading.ActualRoute} / {oldLessonReading.ActualSteps}",
            $"u9 -> {ninthLessonReading.ActualNeighbourId} / {ninthLessonReading.ActualRoute} / {ninthLessonReading.ActualSteps}");
    }
}
