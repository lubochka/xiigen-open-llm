// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// WHAT IS CHECKED HERE, IN HUMAN TERMS
//
// The translator is able to assemble a translation from learned phrases. Formerly it went over the words
// of the source from left to right and at each position took the longest learned phrase
// that began there, and never reconsidered this choice. On the three lessons
// "close user → закрой пользователя" ("close the user"), "user session → сеанс пользователя" ("the user's session") and
// "close → закрой" ("close") the exam "close user session" lost the word "session": the long
// phrase "close user" took the first two words, there was no learned phrase for the tail "session",
// the coverage stayed two words out of three, the threshold of 0.85 was not
// passed, and the whole phrase branch refused to answer. After the refusal the answer
// was given by the associative memory: "закрой пользователя" ("close the user"), that is, a confidently
// wrong translation instead of a refusal, and no sign of the loss of a word.
//
// Now in the narrow permitted area the split is chosen as a whole: out of all
// the ways to go over the words of the source the one is chosen that covers more
// words, with an equal coverage the one assembled from fewer phrases, and with a full
// tie a fixed written order, so that the answer is always one and the
// same. On the same exam "close" + "user session" is chosen, the coverage
// becomes three words out of three, and the answer "закрой сеанс пользователя" ("close the user's session") comes
// precisely from the phrase branch.
//
// THE PERMITTED AREA, exactly three conditions: the direction from English to Russian;
// no more than eight normalized words of the source; not one word of the source
// has an accepted learned single-word translation. Outside this area the former
// assembler stays, and neither the threshold of 0.85, nor the condition of a repeated phrase of 0.50, nor the checks
// of the target language, nor the priority of the exact memory change.
//
// WHAT THESE TESTS DO NOT PROVE: that the largest word coverage means an understanding
// of the role of each word: two splits with an equal coverage are equally
// good for this choice; the quality of translation on live data; the time and memory of the product.
// The behaviour of the algorithm is checked separately by an executable oracle
// Tests/ExperimentFixes/oracle-phrase-coverage-planner-109-p54.py.

namespace LlmFromScratch.Tests;

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentInfrastructure.Logical;
using LlmFromScratch.Tests.ExperimentFixes;
using TranslationDomain;
// PhraseEntry is the same form of a learned phrase record that the product builds for both of its
// assemblers (TranslationTrainedUnits.cs:1025-1032): the address, the address by words, the learned translation.
using PhraseEntry = (string SourceKey, string[] SourceTokens, string Target);

// The class fixture below gives this test an early claim of the attempt: the harness creates it BEFORE
// the constructor of the test class and before any training lesson, and releases it ONCE after
// the last test of the class.
public sealed class TranslationPhraseCoverageLearningTests
    : IClassFixture<TranslationPhraseCoverageLearningTests.AttemptScopeFixture>
{
    // The three lessons of experiment 54: each has exactly one phrase mapping and not a single
    // single-word one, so the planner's permitted area is fulfilled.
    private const string LessonOneId = "R54-t01";
    private const string LessonOneSource = "close user";
    private const string LessonOneTarget = "закрой пользователя";

    private const string LessonTwoId = "R54-t02";
    private const string LessonTwoSource = "user session";
    private const string LessonTwoTarget = "сеанс пользователя";

    private const string LessonThreeId = "R54-t03";
    private const string LessonThreeSource = "close";
    private const string LessonThreeTarget = "закрой";

    // The exam row and its right translation.
    private const string ExamSource = "close user session";
    private const string ExamTarget = "закрой сеанс пользователя";

    // The edges: eight words inside the permitted area and nine words outside it.
    private const string EdgeEightSource = "close user session now please again today safely";
    private const string EdgeNineSource = "close user session now please again today safely tomorrow";

    private const string SourceId = "r54-native-acceptance-v1";

    [Fact]
    public async Task PhraseComposition_ExamRow_KeepsTheRequiredWordAfterTraining()
    {
        // This test fails on the former assembler: it answered "закрой пользователя" ("close the user").
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var actual = await TranslateEnRuAsync(machine, ExamSource);

        // The full translation came whole, the mandatory word is not lost.
        Assert.Equal(ExamTarget, actual);
        Assert.Contains("сеанс", actual);
        // The former incomplete answer is no longer given out.
        Assert.NotEqual(LessonOneTarget, actual);
        // There is no refusal either: this is not a fallback to a verbatim substitution.
        Assert.DoesNotContain("[EN_RU:BOOTSTRAP]", actual);
    }

    [Fact]
    public async Task PhraseComposition_ThreeTrainedRows_StayCorrect()
    {
        // The three training rows by themselves are answered by the exact memory; the transfer does not
        // concern them, and they must stay right.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        Assert.Equal(LessonOneTarget, await TranslateEnRuAsync(machine, LessonOneSource));
        Assert.Equal(LessonTwoTarget, await TranslateEnRuAsync(machine, LessonTwoSource));
        Assert.Equal(LessonThreeTarget, await TranslateEnRuAsync(machine, LessonThreeSource));
    }

    [Fact]
    public async Task PhraseComposition_EightWordEdge_StillRefusesAndFallsBack()
    {
        // Eight words fall into the area of the full choice, but not one admission path of the phrase assembly
        // fires with such a coverage, so the author of the answer must NOT be the phrase branch.
        //
        // What this check no longer requires and why. Formerly two expectations stood here: the final
        // answer MUST contain the mark of the fallback path, and the Russian word "сеанс" ("session") is FORBIDDEN in the answer.
        // This was fitting the expectation to a defect of the product. A refusal of the phrase branch and the fallback text
        // shown to a human are different events: between them there stand four more recipients
        // (TranslationTrainedUnits.cs:405, :420, :424, :464) and a separate gate of the adapter
        // (TranslationDirectionAdapters.cs:129). Today these recipients find nothing on this
        // input, so the answer really is a fallback one, but the former expectations fixed precisely
        // this powerlessness: as soon as any other recipient learned to translate this sentence
        // correctly, they would turn red on a RIGHT answer and would directly forbid a word that must
        // stand in the right translation. A correct outcome from another recipient is permissible here.
        // The tail of this test's name, "AndFallsBack", describes today's observation and not
        // the invariant under check: the invariant is the refusal of the phrase branch itself.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        // The words of the reading are normalized by the same address rule that the executor uses.
        var words = NormalizeReadingLikeTheProduct(EdgeEightSource);
        // The reading must lie INSIDE the area of the full choice, otherwise another branch would be checked;
        // the limit is taken from the number declared by the product and not from a number in the expectation.
        Assert.True(words.Length <= TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens,
            $"чтение из {words.Length} слов обязано быть внутри области полного выбора " +
            $"(объявленный предел {TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens})");

        // The reason of the refusal, computed by the product planner itself: the best possible split
        // covers three words out of eight with two phrases. With these numbers both admission paths are closed
        // (TranslationTrainedUnits.cs:1164-1170): 3 of 8 is 0.375, less than both 0.85 and 0.50.
        var bestPossible = TranslationPhraseCompositionPlanner.Plan(words, LessonEdges());
        Assert.Equal(3, bestPossible.CoveredSourceTokens);
        Assert.Equal(2, bestPossible.PhraseSpanCount);

        // An ordinary product reading together with the product's decision about which branch answered.
        var answer = await ReadEnRuAnswerAsync(machine, EdgeEightSource);

        // The evidence is written BEFORE the decisive assertion, so that the observed values stay on disk
        // with a red run too: the name of the assertion that failed does not distinguish the outcomes.
        WriteReceipt("edge-eight-words-branch-decision.json", new
        {
            Reading = EdgeEightSource,
            NormalizedWordCount = words.Length,
            PlannerScopeLimit = TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens,
            BestPossibleCoveredSourceTokens = bestPossible.CoveredSourceTokens,
            BestPossiblePhraseSpanCount = bestPossible.PhraseSpanCount,
            ObservedAdapterId = answer.AdapterId,
            ObservedText = answer.Text,
            PhraseBranchAdapterId,
            Proven = "the phrase-composition branch is not the author of the answer at this coverage; which other receiver answers, and what text it shows a human, is deliberately not asserted"
        });

        // The decisive assertion: the author of the answer is not the phrase assembly. The message carries both observed
        // values, so the run log distinguishes the outcomes without relying on the name of the test.
        Assert.False(
            answer.AnsweredByPhraseBranch,
            $"при покрытии {bestPossible.CoveredSourceTokens} из {words.Length} слов отвечать обязана " +
            $"не фразовая ветвь «{PhraseBranchAdapterId}»; фактически ответила ветвь " +
            $"«{answer.AdapterId}», текст ответа «{answer.Text}»");
    }

    [Fact]
    public async Task PhraseComposition_NineWordEdge_StaysOutsideTheAdmittedArea()
    {
        // Nine words are longer than the declared limit of the area, so the chosen limited
        // planner is outside its area and the former left-to-right assembler works
        // (TranslationTrainedUnits.cs:1088-1110). Its split takes "close user", two words out of
        // nine with one phrase, and this is neither a coverage from 0.85 nor two phrases with half of the coverage,
        // so the author of the answer must NOT be the phrase branch.
        //
        // Formerly a requirement stood here that the final answer MUST be a fallback one. It is removed
        // for the same reason as for the eight-word edge: a correct outcome from another recipient on
        // this input is a permissible result and not a breakage.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        // The boundary of the area is taken from the limit declared by the product: this way the check will turn red
        // on a silent widening of the area too and not only on a wrong decision about the branch.
        var words = NormalizeReadingLikeTheProduct(EdgeNineSource);
        Assert.True(words.Length > TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens,
            $"чтение из {words.Length} слов обязано быть ЗА пределом области полного выбора " +
            $"(объявленный предел {TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens})");

        // An ordinary product reading together with the product's decision about which branch answered.
        var answer = await ReadEnRuAnswerAsync(machine, EdgeNineSource);

        // The evidence before the decisive assertion, for the same reason as on the eight-word edge.
        WriteReceipt("edge-nine-words-branch-decision.json", new
        {
            Reading = EdgeNineSource,
            NormalizedWordCount = words.Length,
            PlannerScopeLimit = TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens,
            ObservedAdapterId = answer.AdapterId,
            ObservedText = answer.Text,
            PhraseBranchAdapterId,
            Proven = "this reading is outside the planner's declared area and the phrase-composition branch is not the author of the answer; the text shown to a human is deliberately not asserted"
        });

        // The decisive assertion, whose message has both observed values in it.
        Assert.False(
            answer.AnsweredByPhraseBranch,
            $"на чтении из {words.Length} слов отвечать обязана не фразовая ветвь " +
            $"«{PhraseBranchAdapterId}»; фактически ответила ветвь «{answer.AdapterId}», " +
            $"текст ответа «{answer.Text}»");
    }

    [Fact]
    public void Planner_EmptyLearnedMap_CoversNothing()
    {
        // A pure check of the algorithm without training: an empty learned memory covers
        // nothing and offers nothing.
        var plan = TranslationPhraseCompositionPlanner.Plan(
            ["close", "user", "session"],
            []);

        Assert.Equal(0, plan.CoveredSourceTokens);
        Assert.Equal(0, plan.PhraseSpanCount);
        Assert.Empty(plan.Parts);
        Assert.Empty(plan.ChosenSourceKeys);
    }

    [Fact]
    public void Planner_ExamRow_ChoosesTheFullCoverageSplit()
    {
        // The same exam row at the level of the pure algorithm: what is chosen is
        // "close" + "user session" and not the long "close user".
        var plan = TranslationPhraseCompositionPlanner.Plan(
            ["close", "user", "session"],
            LessonEdges());

        Assert.Equal(3, plan.CoveredSourceTokens);
        Assert.Equal(2, plan.PhraseSpanCount);
        Assert.Equal(new[] { LessonThreeTarget, LessonTwoTarget }, plan.Parts);
        Assert.Equal(new[] { "close", "user session" }, plan.ChosenSourceKeys);
    }

    [Fact]
    public void Planner_DenseLearnedMap_FindsFullCoverageWithFewestPhrases()
    {
        // A dense memory: eight words of the source, two long phrases and all the short ones
        // fit at the same time. A search that stored only the first variants
        // found might not reach the full coverage; here it is mandatory.
        var plan = TranslationPhraseCompositionPlanner.Plan(
            ["a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8"],
            DenseEdges());

        Assert.Equal(8, plan.CoveredSourceTokens);
        Assert.Equal(2, plan.PhraseSpanCount);
        Assert.Equal(new[] { "T1234", "T5678" }, plan.Parts);
    }

    [Fact]
    public void Planner_SameLearnedMapInReverseOrder_GivesTheSameAnswer()
    {
        // The same answer with the reverse order of the learned entries: the answer does not depend on
        // the order in which the memory is enumerated.
        var forward = DenseEdges();
        var reversed = Enumerable.Reverse(forward).ToArray();

        var forwardPlan = TranslationPhraseCompositionPlanner.Plan(
            ["a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8"], forward);
        var reversedPlan = TranslationPhraseCompositionPlanner.Plan(
            ["a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8"], reversed);

        Assert.Equal(forwardPlan.CoveredSourceTokens, reversedPlan.CoveredSourceTokens);
        Assert.Equal(forwardPlan.PhraseSpanCount, reversedPlan.PhraseSpanCount);
        Assert.Equal(forwardPlan.Parts, reversedPlan.Parts);
        Assert.Equal(forwardPlan.ChosenSourceKeys, reversedPlan.ChosenSourceKeys);
    }

    [Fact]
    public void Planner_AlgorithmIdentity_IsRecorded()
    {
        // The name of the choice rule is fixed, so that a report can say which rule
        // gave the answer instead of making the reader guess.
        Assert.Equal("phrase-coverage-canonical-v1", TranslationPhraseCompositionPlanner.AlgorithmIdentity);
        Assert.Equal(8, TranslationPhraseCompositionPlanner.MaxPlannedSourceTokens);
    }

    [Fact]
    public void Planner_LongerSentenceThanAdmitted_IsNotTheProductScope()
    {
        // The algorithm itself does not limit the length: the limit stands in the product. This
        // test fixes precisely this distribution of duties.
        var plan = TranslationPhraseCompositionPlanner.Plan(
            ["close", "user", "session", "now", "please", "again", "today", "safely", "tomorrow"],
            LessonEdges());

        Assert.Equal(3, plan.CoveredSourceTokens);
        Assert.Equal(2, plan.PhraseSpanCount);
    }

    [Fact]
    public async Task PhraseComposition_RowWithLearnedSingleWords_KeepsThePreviousAssembler()
    {
        // This row has accepted single-word translations, so the planner does not enter
        // it and the former assembler answers as before: learned phrases instead of
        // the rejected single-word variants.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(new TranslationLearningBatch(
            BatchId: "r54-word-and-phrase-row",
            DomainTag: TranslationMachine.DomainTag,
            Examples:
            [
                BuildExecutorExample(
                    "r54-word-and-phrase",
                    "phrase training seed",
                    "Том быстро потушил огонь",
                    [
                        new ExecutorWordMapping("tom", SemanticConcept.UNKNOWN, "Том"),
                        new ExecutorWordMapping("quickly", SemanticConcept.UNKNOWN, "быстро"),
                        new ExecutorWordMapping("put", SemanticConcept.UNKNOWN, "положил"),
                        new ExecutorWordMapping("out", SemanticConcept.UNKNOWN, "наружу"),
                        new ExecutorWordMapping("the", SemanticConcept.UNKNOWN, "моей"),
                        new ExecutorWordMapping("fire", SemanticConcept.UNKNOWN, "огонь")
                    ],
                    [
                        new ExecutorPhraseMapping("put out", "потушил"),
                        new ExecutorPhraseMapping("the fire", "огонь")
                    ])
            ],
            SourceIds: [SourceId]));
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var actual = await TranslateEnRuAsync(machine, "Tom quickly put out the fire");

        Assert.DoesNotContain("[EN_RU:BOOTSTRAP]", actual);
        Assert.Contains("потушил", actual);
        Assert.Contains("огонь", actual);
        Assert.DoesNotContain("моей", actual);
        Assert.DoesNotContain("положил", actual);
        Assert.DoesNotContain("наружу", actual);
    }

    [Fact]
    public async Task PhraseComposition_PhraseOnlyRow_KeepsItsPublishedAnswer()
    {
        // This row has no single-word translations, so it goes through the
        // planner and must give the same answer that was published before.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(new TranslationLearningBatch(
            BatchId: "r54-phrase-only-row",
            DomainTag: TranslationMachine.DomainTag,
            Examples:
            [
                BuildExecutorExample(
                    "r54-phrase-only",
                    "the blue house is empty",
                    "синий дом пустой",
                    [],
                    [
                        new ExecutorPhraseMapping("red house", "красный дом"),
                        new ExecutorPhraseMapping("is empty", "пустой")
                    ])
            ],
            SourceIds: [SourceId]));
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var actual = await TranslateEnRuAsync(machine, "red house is empty");

        Assert.Equal("красный дом пустой", actual);
        Assert.DoesNotContain("синий", actual);
    }

    [Fact]
    public async Task PhraseComposition_RemovedLearnedPhrase_ChangesTheAnswer()
    {
        // A sensitivity probe: if one lesson is removed from the learned memory, the answer
        // must change. So the answer really depends on the learned
        // content and is not restored from the expected text.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(BuildLessonBatchWithout(LessonThreeId));
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var actual = await TranslateEnRuAsync(machine, ExamSource);

        Assert.NotEqual(ExamTarget, actual);
    }

    [Fact]
    public async Task PhraseComposition_ReplacedLearnedTarget_ShowsInTheAnswer()
    {
        // The second sensitivity probe: a replaced learned translation must
        // appear in the answer verbatim.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(new TranslationLearningBatch(
            BatchId: "r54-replaced-target",
            DomainTag: TranslationMachine.DomainTag,
            Examples:
            [
                BuildPhraseLesson(LessonOneId, LessonOneSource, LessonOneTarget),
                BuildPhraseLesson(LessonTwoId, LessonTwoSource, "СЕАНСЗАМЕНА"),
                BuildPhraseLesson(LessonThreeId, LessonThreeSource, LessonThreeTarget)
            ],
            SourceIds: [SourceId]));
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var actual = await TranslateEnRuAsync(machine, ExamSource);

        Assert.Contains("СЕАНСЗАМЕНА", actual);
        Assert.DoesNotContain("сеанс пользователя", actual);
    }

    // ── Restoration: the saved state is loaded into a clean machine ──────
    //
    // The remainder of the transfer row "the choice of learned phrases covers the whole source text"
    // (FIX-P54-PHRASE-COVERAGE) requires the restoration to be qualified: the three lessons are learned in one
    // batch, the state is saved and loaded into a NEW machine without retraining, and after
    // the load the main row of the panel and the three training rows give 4 of 4. The sensitivity
    // is checked on copies of the LOADED state, the live loaded state is not corrupted.

    [Fact]
    public async Task Restore_ExportedStateImportedIntoFreshMachine_AnswersFourOfFourWithoutRetraining()
    {
        // The source machine learns the three lessons in one batch: this is the only training in this check.
        var trained = new TranslationMachine();
        // The training must pass, otherwise there is nothing to save.
        var train = await trained.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        // A clean machine into which the state will be loaded; before the load it knows nothing.
        var fresh = new TranslationMachine();
        // The panel of four rows is read on the clean machine in order to record the absence of knowledge.
        var before = await ReadRestorePanelAsync(fresh);
        // Not one row is answered correctly: 0 of 4.
        Assert.Equal(0, before.Count(answer => answer.Correct));
        // Each row received the agreed refusal and not an accidentally matching answer.
        Assert.All(before, answer => Assert.Contains("[EN_RU:BOOTSTRAP]", answer.Actual));

        // The state of the trained machine is exported into a checkpoint record (in memory, without a disk).
        var exported = trained.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        // The same record is loaded into the clean machine: there is no new training here.
        var imported = fresh.ImportCheckpoint(exported.Value!);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);

        // The same panel is read after the load.
        var after = await ReadRestorePanelAsync(fresh);
        // All four rows are right: the main one and the three training ones, 0 lost.
        Assert.Equal(4, after.Count(answer => answer.Correct));
        // The main row comes whole, with the mandatory word "сеанс" ("session").
        Assert.Equal(ExamTarget, after[0].Actual);

        // The readings of the run are written into the evidence directory of this attempt.
        WriteReceipt("restore-export-import-panel.json", new
        {
            Path = "ExportCheckpoint -> ImportCheckpoint into new TranslationMachine, no retraining",
            BeforeLoad = before,
            AfterLoad = after,
            CorrectBeforeLoad = before.Count(answer => answer.Correct),
            CorrectAfterLoad = after.Count(answer => answer.Correct)
        });
    }

    [Fact]
    public async Task Restore_SavedCheckpointFileLoadedFresh_AnswersFourOfFourWithoutRetraining()
    {
        // The disk path of the restoration is the one that the product uses after a restart.
        var trained = new TranslationMachine();
        // The only training of the check is the three lessons in one batch.
        var train = await trained.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        // A unique temporary checkpoint file; after the check it is deleted.
        var path = Path.Combine(Path.GetTempPath(), $"fix-p54-restore-{Guid.NewGuid():N}.json");
        try
        {
            // The state is saved to disk in the product way.
            var saved = await trained.SaveCheckpointAsync(path);
            Assert.True(saved.IsSuccess, saved.ErrorMessage);
            // The file is loaded into a completely new machine: not one lesson is played anew.
            var loaded = await TranslationMachine.LoadCheckpointAsync(path);
            Assert.True(loaded.IsSuccess, loaded.ErrorMessage);

            // The same panel of four rows is read on the loaded machine.
            var after = await ReadRestorePanelAsync(loaded.Value!.Machine);
            // All four are right, 0 lost.
            Assert.Equal(4, after.Count(answer => answer.Correct));
            // The main row is the gold answer whole.
            Assert.Equal(ExamTarget, after[0].Actual);

            // The readings: the path, the size of the file on disk and the answers of the panel.
            WriteReceipt("restore-save-load-file-panel.json", new
            {
                Path = "SaveCheckpointAsync -> LoadCheckpointAsync (file on disk), no retraining",
                CheckpointFileBytes = new FileInfo(path).Length,
                AfterLoad = after,
                CorrectAfterLoad = after.Count(answer => answer.Correct)
            });
        }
        finally
        {
            // The temporary file does not stay on disk regardless of the outcome.
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public async Task Restore_CopiesOfLoadedStateWithoutThePhrase_TurnThePanelRedWhileTheLiveStateHolds()
    {
        // The training and the load into a clean machine are exactly as in the restoration check above.
        var trained = new TranslationMachine();
        var train = await trained.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);
        // The export of the trained state.
        var exported = trained.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        // The load into a new machine without retraining.
        var loaded = new TranslationMachine();
        var imported = loaded.ImportCheckpoint(exported.Value!);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);

        // The copies are built from the state of the LOADED machine and not of the original trained one.
        var loadedState = loaded.ExportCheckpoint();
        Assert.True(loadedState.IsSuccess, loadedState.ErrorMessage);
        // The phrase memory of the loaded state must hold exactly three lessons, otherwise the copies are empty.
        var loadedPhraseMap = EnRuExecutor(loadedState.Value!).PhraseMap;
        Assert.Equal(3, loadedPhraseMap.Count);
        // The lesson "close" is in it: it is precisely the one that the first copy deletes.
        Assert.Contains(loadedPhraseMap, entry => string.Equals(entry.Key, LessonThreeSource, StringComparison.OrdinalIgnoreCase));

        // Copy 1: without the learned phrase "close". On it the assertion "4 of 4" must become false.
        var withoutClose = new TranslationMachine();
        // The copy is loaded into a separate machine; the live loaded machine is not touched.
        var withoutCloseImport = withoutClose.ImportCheckpoint(WithEnRuPhraseMap(loadedState.Value!,
            map => map.Where(entry => !string.Equals(entry.Key, LessonThreeSource, StringComparison.OrdinalIgnoreCase)).ToList()));
        Assert.True(withoutCloseImport.IsSuccess, withoutCloseImport.ErrorMessage);
        // The same panel is read on the copy without "close".
        var panelWithoutClose = await ReadRestorePanelAsync(withoutClose);
        // The main row is no longer the gold one: without "close" there is no full coverage.
        Assert.NotEqual(ExamTarget, panelWithoutClose[0].Actual);
        // The assertion of the restoration check is red on this copy: there are fewer than four right ones.
        Assert.True(panelWithoutClose.Count(answer => answer.Correct) < 4,
            "панель на копии без «close» обязана потерять хотя бы одну строку");

        // Copy 2: the replaced learned translation of "user session" must get into the answer verbatim.
        var replaced = new TranslationMachine();
        // The replacement is made only in the copy of the record: Value is replaced, Key stays.
        var replacedImport = replaced.ImportCheckpoint(WithEnRuPhraseMap(loadedState.Value!,
            map => map.Select(entry => string.Equals(entry.Key, LessonTwoSource, StringComparison.OrdinalIgnoreCase)
                ? entry with { Value = "СЕАНСЗАМЕНА" }
                : entry).ToList()));
        Assert.True(replacedImport.IsSuccess, replacedImport.ErrorMessage);
        // The main row on the copy with the replacement.
        var mainReplaced = await TranslateEnRuAsync(replaced, ExamSource);
        // The answer depends on the loaded learned value and is not restored from the expectation.
        Assert.Contains("СЕАНСЗАМЕНА", mainReplaced);
        Assert.DoesNotContain("сеанс пользователя", mainReplaced);

        // Copy 3: an empty phrase memory, the main row is not the gold one.
        var cleared = new TranslationMachine();
        var clearedImport = cleared.ImportCheckpoint(WithEnRuPhraseMap(loadedState.Value!, _ => []));
        Assert.True(clearedImport.IsSuccess, clearedImport.ErrorMessage);
        // The main row on the copy without phrases.
        var mainCleared = await TranslateEnRuAsync(cleared, ExamSource);
        Assert.NotEqual(ExamTarget, mainCleared);

        // The live loaded machine did not suffer from building the copies: still 4 of 4.
        var live = await ReadRestorePanelAsync(loaded);
        Assert.Equal(4, live.Count(answer => answer.Correct));

        // The readings: the answers of all three copies and of the live state.
        WriteReceipt("restore-sensitivity-on-loaded-copies.json", new
        {
            CopiesMadeFrom = "ExportCheckpoint of the LOADED machine (import of the trained export), not of the trained machine",
            CopyWithoutClose = new { Panel = panelWithoutClose, Correct = panelWithoutClose.Count(answer => answer.Correct) },
            CopyWithReplacedTarget = new { MainRow = mainReplaced },
            CopyWithClearedPhraseMap = new { MainRow = mainCleared },
            LiveLoadedState = new { Panel = live, Correct = live.Count(answer => answer.Correct) }
        });
    }

    // ── The memory expense of the installed planner in the assigned area ────────
    //
    // The number +75.18 % from the card is the expense of the REJECTED prototype (a direct depth-first walk that
    // kept all the ready variants in memory). Before these checks the expense of the installed planner
    // was not measured. Here, on one and the same set of readings and one and the same learned memory,
    // two arms are compared: a call of the installed planner and a copy of the phrase loop of the former
    // left-to-right assembler from the product branch outside the area (TranslationTrainedUnits.cs:
    // 1070-1091) without the single-word fallback path: in the planner's area there are no single-word
    // translations by the definition of the area itself, so omitting the fallback path only makes the arm without
    // the planner cheaper, and the bias of the comparison is directed against the planner. The preparation
    // of memory entries common to both branches and the common tail (joining the parts, normalisation, the check
    // of compatibility) are not part of the measurement.

    // The budgets of the allocated memory of the arm with the planner are a documented multiple of the observed.
    // The former common threshold of 262 144 bytes was a smoke check: it is above the observed by 28.3 and 56.3
    // times and would not turn red even with a tenfold growth. Now each case holds its own budget,
    // equal to the doubled observed number, and the comparison is strict: exactly a doubling is already a regression.
    // The exact observed numbers still go into the evidence and not into the assertion.
    // The same yardstick as for the former threshold, otherwise what is written above is asymmetric in favour of the product:
    // a strict yardstick is applied to the former threshold and is not applied to the new one. The class of this check is
    // a safety device against a catastrophe and not a guard at the owner's level of materiality of five percent.
    // Any growth of less than twofold passes green, including plus fifty percent: the largest
    // passing value is 18 495 bytes against the observed 9 248, and for the dense reading 9 311 against
    // 4 656. Five percent of materiality is 9 710 and 4 888 bytes, that is, the band is wider
    // than the materiality by about twenty times. The word "strict" above relates only to the fact that
    // exactly a doubling is already red and does not mean a guard at the level of materiality. The limitation in full:
    // artifacts/fbe/FIX-P54-PHRASE-COVERAGE/attempt-0001/allocation-measurement.md,
    // the section "The verdict on the threshold".

    // The six readings of the panel: 9 248 bytes are observed with zero spread over seven repetitions
    // (the run of 10.11.2026, independently reproduced); a doubling is considered a regression.
    private const long PlannerAllocationBudgetBytesSixReadings = 18_496;

    // The dense reading of eight words with fourteen phrases: 4 656 bytes are observed with zero
    // spread over seven repetitions (the same run, independently reproduced); a doubling is considered a regression.
    private const long PlannerAllocationBudgetBytesDenseReading = 9_312;

    [Fact]
    public async Task Allocation_InstalledPlannerVersusPreviousAssembler_SameSixReadings_IsMeasuredAndBounded()
    {
        // The learned memory is taken from a real trained state and not typed in by hand.
        var trained = new TranslationMachine();
        var train = await trained.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);
        // The export of the state gives the phrase memory of the executor of the EN_RU direction as it is.
        var exported = trained.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        // The three learned phrases in the form in which the executor stores them.
        var phraseMap = EnRuExecutor(exported.Value!).PhraseMap;
        Assert.Equal(3, phraseMap.Count);
        // The memory entries in the same form and order that the product builds for both assemblers.
        var phraseEntries = BuildPhraseEntriesLikeTheProduct(phraseMap);

        // The six readings of the card's panel: the main one, the three training ones, the edge of 8 words, the edge of 9 words.
        string[] readings = [ExamSource, LessonOneSource, LessonTwoSource, LessonThreeSource, EdgeEightSource, EdgeNineSource];
        // The words of the readings are normalized by the same address rule that the executor uses.
        var readingTokens = readings.Select(NormalizeReadingLikeTheProduct).ToArray();

        // The behavioural anchor on the main row: the planner gives a full coverage...
        var plannerExam = PlanWithInstalledPlanner(readingTokens[0], phraseEntries);
        Assert.Equal(new[] { LessonThreeTarget, LessonTwoTarget }, plannerExam.Parts);
        Assert.Equal(3, plannerExam.Covered);
        // ...while the copy of the former assembler loses "session", exactly the former counterexample.
        var previousExam = AssembleWithPreviousAssembler(readingTokens[0], phraseEntries);
        Assert.Equal(new[] { LessonOneTarget }, previousExam.Parts);
        Assert.Equal(2, previousExam.Covered);

        // The measurement: a warm-up once per arm, then seven alternating repetitions, the median.
        var measurement = MeasureArms(readingTokens, phraseEntries, repeats: 7);

        // Both arms really allocate something: the meter is live and not zeroed.
        Assert.True(measurement.PreviousMedianBytes > 0, "плечо прежнего сборщика выделило 0 байт — измеритель не живой");
        Assert.True(measurement.PlannerMedianBytes > 0, "плечо планировщика выделило 0 байт — измеритель не живой");
        // The planner's expense for the whole set of six readings is strictly below the doubled observed value:
        // exactly a doubling (18 496) is already red, because a doubling is considered a regression.
        Assert.True(measurement.PlannerMedianBytes < PlannerAllocationBudgetBytesSixReadings,
            $"планировщик выделил {measurement.PlannerMedianBytes} байт на шесть чтений, а это не ниже бюджета {PlannerAllocationBudgetBytesSixReadings} (удвоенное наблюдённое 9 248)");

        // The readings: the absolute bytes of both arms per repetition, the medians, the difference in percent.
        WriteReceipt("allocation-planner-vs-previous-assembler-six-readings.json", new
        {
            // The arm "without the planner" is a copy of the phrase loop of the former assembler without the single-word
            // fallback path; this biases the comparison against the planner, which is recorded in the reading.
            Compared = "installed TranslationPhraseCompositionPlanner.Plan (+edge building, +parts) versus a copy of the previous left-to-right assembler's phrase loop WITHOUT its single-word fallback (TranslationTrainedUnits.cs:1070-1091); the omission biases the comparison against the planner; the same six readings and the same three learned phrases",
            Readings = readings,
            LearnedPhrases = phraseMap,
            Measurement = measurement,
            BudgetBytes = PlannerAllocationBudgetBytesSixReadings,
            ForeignNumber = "+75.18 % belongs to the REJECTED prototype (direct depth-first enumeration keeping every finished variant); it is not the installed planner's number and is not reproduced here",
            NotIncluded = "shared phraseEntries preparation; shared tail (string.Join, NormalizeComposedTranslation, target compatibility); the previous assembler's single-word fallback lookups, which cannot apply inside the planner's admitted area"
        });
    }

    [Fact]
    public void Allocation_DensestAdmittedCase_EightWordsFourteenPhrases_IsMeasuredAndBounded()
    {
        // The densest case inside the area: eight words of the source and fourteen learned phrases.
        var phraseEntries = DenseEdges()
            .Select(edge => (SourceKey: edge.SourceKey, SourceTokens: edge.SourceTokens.ToArray(), Target: edge.Target))
            .OrderByDescending(entry => entry.SourceTokens.Length)
            .ToArray();
        // One reading of eight words is exactly the limit of the planner's area.
        string[][] readingTokens = [["a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8"]];

        // The behaviour of both arms on this reading is recorded next to the numbers.
        var plannerDense = PlanWithInstalledPlanner(readingTokens[0], phraseEntries);
        Assert.Equal(8, plannerDense.Covered);
        var previousDense = AssembleWithPreviousAssembler(readingTokens[0], phraseEntries);

        // The same measurement: a warm-up, seven alternating repetitions, the median.
        var measurement = MeasureArms(readingTokens, phraseEntries, repeats: 7);

        // The meter is live and the expense is strictly below the doubled observed value: exactly a doubling (9 312) is red.
        Assert.True(measurement.PreviousMedianBytes > 0, "плечо прежнего сборщика выделило 0 байт — измеритель не живой");
        Assert.True(measurement.PlannerMedianBytes > 0, "плечо планировщика выделило 0 байт — измеритель не живой");
        Assert.True(measurement.PlannerMedianBytes < PlannerAllocationBudgetBytesDenseReading,
            $"планировщик выделил {measurement.PlannerMedianBytes} байт на плотное чтение, а это не ниже бюджета {PlannerAllocationBudgetBytesDenseReading} (удвоенное наблюдённое 4 656)");

        // The readings of the dense case.
        WriteReceipt("allocation-planner-vs-previous-assembler-dense-eight-words.json", new
        {
            Compared = "same two arms as the six-readings receipt, on one eight-word reading with fourteen learned phrases (DenseEdges)",
            PlannerParts = plannerDense.Parts,
            PlannerCovered = plannerDense.Covered,
            PreviousAssemblerParts = previousDense.Parts,
            PreviousAssemblerCovered = previousDense.Covered,
            Measurement = measurement,
            // The budget of the dense reading is the doubled observed 4 656, see the constant above.
            BudgetBytes = PlannerAllocationBudgetBytesDenseReading
        });
    }

    [Fact]
    public async Task Allocation_WholeProductReadingPathOnLoadedState_SixReadings_IsRecorded()
    {
        // The context for the planner's numbers: how much a WHOLE product reading allocates on the loaded
        // state. This is not a comparison of arms: inside the area the planner is switched on in five readings out of six.
        var trained = new TranslationMachine();
        var train = await trained.TrainStructuredBatchAsync(BuildLessonBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);
        // The readings go on the loaded and not on the trained machine, as after a restoration.
        var exported = trained.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        var loaded = new TranslationMachine();
        var imported = loaded.ImportCheckpoint(exported.Value!);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);

        // The same six readings of the panel.
        string[] readings = [ExamSource, LessonOneSource, LessonTwoSource, LessonThreeSource, EdgeEightSource, EdgeNineSource];
        // The warm-up: each reading once before the measurement.
        foreach (var reading in readings)
            await TranslateEnRuAsync(loaded, reading);

        // Seven repetitions; the memory of the whole process is counted, because a product reading is
        // asynchronous and a per-thread counter could lose some of the allocations on a change of the thread.
        const int repeats = 7;
        var processBytes = new long[repeats];
        for (var repeat = 0; repeat < repeats; repeat++)
        {
            // The beginning of the measurement window.
            var start = GC.GetTotalAllocatedBytes(precise: true);
            // Six readings in a row through the whole product path.
            foreach (var reading in readings)
                await TranslateEnRuAsync(loaded, reading);
            // The end of the measurement window.
            processBytes[repeat] = GC.GetTotalAllocatedBytes(precise: true) - start;
        }

        // The median over the repetitions; the meter is live.
        var median = Median(processBytes);
        Assert.True(median > 0, "целое продуктовое чтение выделило 0 байт — измеритель не живой");

        // The readings: the absolute bytes of six product readings, including the harness of the check.
        WriteReceipt("allocation-whole-product-reading-path-six-readings.json", new
        {
            Scope = "whole product reading path (orchestrator request, routing, tokenizer, executor) on the LOADED state, six readings per repeat, process-wide allocation; includes the test harness per call (Guid run id, metadata dictionary, request record); only this test class runs in the filtered run, and tests inside one class run sequentially",
            Readings = readings,
            ProcessBytesPerRepeat = processBytes,
            MedianBytes = median,
            MinBytes = processBytes.Min(),
            MaxBytes = processBytes.Max()
        });
    }

    // ── auxiliary ────────────────────────────────────────────────────────

    // BuildLessonBatch assembles a batch of exactly the three lessons of experiment 54.
    private static TranslationLearningBatch BuildLessonBatch()
        => new(
            BatchId: "r54-phrase-coverage-batch",
            DomainTag: TranslationMachine.DomainTag,
            Examples:
            [
                BuildPhraseLesson(LessonOneId, LessonOneSource, LessonOneTarget),
                BuildPhraseLesson(LessonTwoId, LessonTwoSource, LessonTwoTarget),
                BuildPhraseLesson(LessonThreeId, LessonThreeSource, LessonThreeTarget)
            ],
            SourceIds: [SourceId]);

    // BuildLessonBatchWithout assembles the same batch without one named lesson.
    private static TranslationLearningBatch BuildLessonBatchWithout(string skippedId)
    {
        var lessons = new List<TranslationLearningExample>();
        if (skippedId != LessonOneId)
            lessons.Add(BuildPhraseLesson(LessonOneId, LessonOneSource, LessonOneTarget));
        if (skippedId != LessonTwoId)
            lessons.Add(BuildPhraseLesson(LessonTwoId, LessonTwoSource, LessonTwoTarget));
        if (skippedId != LessonThreeId)
            lessons.Add(BuildPhraseLesson(LessonThreeId, LessonThreeSource, LessonThreeTarget));

        return new TranslationLearningBatch(
            BatchId: "r54-phrase-coverage-batch-without-" + skippedId,
            DomainTag: TranslationMachine.DomainTag,
            Examples: lessons,
            SourceIds: [SourceId]);
    }

    // BuildPhraseLesson builds one lesson: exactly one phrase mapping, not
    // a single single-word one.
    private static TranslationLearningExample BuildPhraseLesson(string id, string source, string target)
        => BuildExecutorExample(id, source, target, [], [new ExecutorPhraseMapping(source, target)]);

    // BuildExecutorExample builds a training row of the executor with the real signature
    // of the product parser, so that the address of the lesson matches the address of the reading.
    private static TranslationLearningExample BuildExecutorExample(
        string id,
        string source,
        string target,
        IReadOnlyList<ExecutorWordMapping> wordMappings,
        IReadOnlyList<ExecutorPhraseMapping> phraseMappings)
    {
        var signature = new TranslationSemanticTokenizer().Tokenize(source, "en").Signature;
        var chosen = new ExecutorOutput(target, 0.95, wordMappings, phraseMappings);
        var rejected = JsonSerializer.Serialize(
            new ExecutorOutput("wrong target-script output", 0.31, null), JsonOptions);

        return new TranslationLearningExample(
            ExampleId: id,
            UnitId: TranslationUnitIds.ExecutorFor(TranslationDirection.EN_RU),
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(new ExecutorInput(source, "en", "general"), JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(chosen, JsonOptions),
            RejectedOutputJson: rejected.TrimEnd('}')
                + ",\"wrong\":\"[WRONG: phrase_coverage_lost - required source word dropped.]\"}",
            RejectedType: "phrase_coverage_lost",
            SemanticSignature: signature,
            SourceId: SourceId,
            HeldOut: false);
    }

    // LessonEdges returns the three learned phrases in the form of the planner's input.
    private static TranslationPhraseEdge[] LessonEdges()
        =>
        [
            new("close user", ["close", "user"], LessonOneTarget),
            new("user session", ["user", "session"], LessonTwoTarget),
            new("close", ["close"], LessonThreeTarget)
        ];

    // DenseEdges returns a dense memory: two long phrases, four paired ones and eight
    // single ones for one and the same eight words of the source.
    private static TranslationPhraseEdge[] DenseEdges()
        =>
        [
            new("a1 a2 a3 a4", ["a1", "a2", "a3", "a4"], "T1234"),
            new("a5 a6 a7 a8", ["a5", "a6", "a7", "a8"], "T5678"),
            new("a1 a2", ["a1", "a2"], "T12"),
            new("a3 a4", ["a3", "a4"], "T34"),
            new("a5 a6", ["a5", "a6"], "T56"),
            new("a7 a8", ["a7", "a8"], "T78"),
            new("a1", ["a1"], "T1"),
            new("a2", ["a2"], "T2"),
            new("a3", ["a3"], "T3"),
            new("a4", ["a4"], "T4"),
            new("a5", ["a5"], "T5"),
            new("a6", ["a6"], "T6"),
            new("a7", ["a7"], "T7"),
            new("a8", ["a8"], "T8")
        ];

    // TranslateEnRuAsync runs a row through the product path as a whole.
    private static async Task<string> TranslateEnRuAsync(TranslationMachine machine, string prompt)
    {
        var orchestratorResult = await machine.GetOrchestratorAsync();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);

        var result = await orchestratorResult.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"r54-phrase-coverage-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: prompt,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            }));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!.FinalHumanResult;
    }

    // ── observing the product's decision about the branch ────────────────────────────────────
    //
    // The boundary checks of the area ask not about the text shown to a human but about the product's decision on
    // which branch of the memory answered. The product reports this itself: the routing flow puts the address
    // of the branch that answered into its metric "adapter_id" (TranslationRoutingFlow.cs:108), the orchestrator's
    // result carries the metrics of the flow (00.Core/LogicalContracts.cs:652-658, :712-718), and this same
    // metric is already read by the product report builder (TranslationBatch029Runner.cs:352, its
    // explanation at :92 is "the product's own metric about which level of the memory gave this answer").
    // No new production contract is required for such an observation.

    // The address of the phrase branch of the executor of the EN_RU direction: the product makes it up of the unit name
    // (TranslationTrainedUnits.cs:357) and the suffix of this branch (in the same file, :403).
    private const string PhraseBranchAdapterId = "executor-en_ru-phrase-map";

    // ProductAnswer is one answer of the ordinary product path: the text shown to a human and the address
    // of the branch that answered.
    private sealed record ProductAnswer(string Text, string AdapterId)
    {
        // AnsweredByPhraseBranch tells whether precisely the phrase assembly answered, that is, the very branch
        // whose refusal the boundaries of its area check.
        public bool AnsweredByPhraseBranch
            => string.Equals(AdapterId, PhraseBranchAdapterId, StringComparison.Ordinal);
    }

    // ReadEnRuAnswerAsync runs a row through the same product path as TranslateEnRuAsync and
    // returns the address of the branch that answered together with the text. This is a separate method and not a layer over
    // TranslateEnRuAsync for one reason: TranslateEnRuAsync is called inside the windows of measuring
    // the memory expense below, and an extra allocation in it would shift the readings already recorded.
    private static async Task<ProductAnswer> ReadEnRuAnswerAsync(TranslationMachine machine, string prompt)
    {
        // The same product orchestrator as for an ordinary reading.
        var orchestratorResult = await machine.GetOrchestratorAsync();
        Assert.True(orchestratorResult.IsSuccess, orchestratorResult.ErrorMessage);

        // The same request as for an ordinary reading: the direction, the topic and the row itself.
        var result = await orchestratorResult.Value!.RunAsync(new LogicalOrchestratorRequest(
            RunId: $"r54-phrase-coverage-branch-{Guid.NewGuid():N}",
            ScenarioId: TranslationRoutingFlow.ScenarioId,
            UserRequest: prompt,
            Flags: new LogicalExecutionFlags(),
            Metadata: new Dictionary<string, object>
            {
                ["source_language"] = "en",
                ["target_language"] = "ru",
                ["topic_domain"] = "general"
            }));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        // Without the metric "adapter_id" the product's decision about the branch is not observable, and this is stated directly
        // and not replaced by parsing the text of the answer.
        var hasAdapterId = result.Value!.FlowResult.Metrics.TryGetValue("adapter_id", out var adapterId);
        Assert.True(hasAdapterId, "в показаниях потока нет adapter_id: решение продукта о ветви не наблюдаемо");

        // The text shown to a human and the address of the branch that answered, side by side, as one observation.
        return new ProductAnswer(result.Value!.FinalHumanResult, adapterId!);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ── auxiliary for the restoration ─────────────────────────────────────

    // RestoreAnswer is one reading of the restoration panel: the source, the expectation, the fact, whether it matched.
    private sealed record RestoreAnswer(string Source, string Expected, string Actual, bool Correct);

    // The restoration panel: the main row and the three training ones, exactly the four readings on which
    // the card requires 4 of 4 before and after the saved state is loaded.
    private static readonly (string Source, string Target)[] RestorePanel =
    [
        (ExamSource, ExamTarget),
        (LessonOneSource, LessonOneTarget),
        (LessonTwoSource, LessonTwoTarget),
        (LessonThreeSource, LessonThreeTarget)
    ];

    // ReadRestorePanelAsync reads the four rows of the panel through the product path and compares them
    // with the gold answers verbatim.
    private static async Task<IReadOnlyList<RestoreAnswer>> ReadRestorePanelAsync(TranslationMachine machine)
    {
        // The answers are accumulated in the order of the panel: the main row is always first.
        var answers = new List<RestoreAnswer>(RestorePanel.Length);
        foreach (var (source, target) in RestorePanel)
        {
            // One product reading.
            var actual = await TranslateEnRuAsync(machine, source);
            // The correctness is an exact match with the gold answer.
            answers.Add(new RestoreAnswer(source, target, actual, string.Equals(actual, target, StringComparison.Ordinal)));
        }

        return answers;
    }

    // EnRuExecutor returns the record of the executor of the EN_RU direction from a checkpoint record.
    private static ExecutorUnitCheckpoint EnRuExecutor(TranslationMachineCheckpoint checkpoint)
        => checkpoint.Executors.Single(executor => executor.Direction == TranslationDirection.EN_RU);

    // WithEnRuPhraseMap builds a COPY of a checkpoint record in which the phrase memory
    // of the EN_RU executor is rewritten by a given rule; the original record does not change.
    private static TranslationMachineCheckpoint WithEnRuPhraseMap(
        TranslationMachineCheckpoint checkpoint,
        Func<IReadOnlyList<ExecutorStringMapEntryCheckpoint>, IReadOnlyList<ExecutorStringMapEntryCheckpoint>> rewrite)
    {
        // Only the EN_RU executor receives a new phrase memory; the others are copied as they are.
        var executors = checkpoint.Executors
            .Select(executor => executor.Direction == TranslationDirection.EN_RU
                ? executor with { PhraseMap = rewrite(executor.PhraseMap) }
                : executor)
            .ToList();

        // A copy record with a substituted list of executors.
        return checkpoint with { Executors = executors };
    }

    // ── auxiliary for measuring memory ───────────────────────────────────

    // ArmMeasurement is the readings of one comparison of two arms: the bytes per repetition and the medians.
    private sealed record ArmMeasurement(
        long[] PlannerBytesPerRepeat,
        long[] PreviousAssemblerBytesPerRepeat,
        long PlannerMedianBytes,
        long PreviousMedianBytes,
        long PlannerMinBytes,
        long PlannerMaxBytes,
        long PreviousMinBytes,
        long PreviousMaxBytes,
        double PlannerMinusPreviousPercent);

    // ArmResult is the behaviour of one arm on one reading: the parts of the answer and the covered words.
    private sealed record ArmResult(IReadOnlyList<string> Parts, int Covered);

    // A sink for an arm's returned value: so that the work of the arm cannot be considered dead.
    private static volatile int ArmChecksumSink;

    // BuildPhraseEntriesLikeTheProduct repeats the preparation of memory entries from the product
    // (TranslationTrainedUnits.cs:1025-1032): a step common to both assemblers, outside the measurement.
    private static PhraseEntry[] BuildPhraseEntriesLikeTheProduct(IReadOnlyList<ExecutorStringMapEntryCheckpoint> phraseMap)
        => phraseMap
            .Select(entry => (
                SourceKey: entry.Key,
                SourceTokens: entry.Key.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                Target: entry.Value))
            .Where(entry => entry.SourceTokens.Length > 0 && !string.IsNullOrWhiteSpace(entry.Target))
            .OrderByDescending(entry => entry.SourceTokens.Length)
            .ToArray();

    // NormalizeReadingLikeTheProduct cuts a reading at the spaces and normalizes each word by the same
    // address rule as the executor (ExecutorUnit.NormalizeMapKey); for these readings without
    // punctuation marks these are the same words that the parser gives.
    private static string[] NormalizeReadingLikeTheProduct(string reading)
        => reading
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(ExecutorUnit.NormalizeMapKey)
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToArray();

    // PlanWithInstalledPlanner is the arm "with the planner" on one reading, exactly like the product
    // branch inside the area (TranslationTrainedUnits.cs:1050-1063): edges from the memory entries,
    // a call of the planner, a transfer of the parts of the answer.
    private static ArmResult PlanWithInstalledPlanner(string[] sourceTokens, PhraseEntry[] phraseEntries)
    {
        // The parts of the answer are the same list that the product creates before the branching.
        var parts = new List<string>();
        // A call of the installed planner on the edges built from the memory entries.
        var plan = TranslationPhraseCompositionPlanner.Plan(
            sourceTokens,
            phraseEntries
                .Select(entry => new TranslationPhraseEdge(entry.SourceKey, entry.SourceTokens, entry.Target))
                .ToArray());
        // The chosen translated parts become the answer in the planner's order.
        parts.AddRange(plan.Parts);
        // The coverage is taken from the planner's actual result.
        return new ArmResult(parts, plan.CoveredSourceTokens);
    }

    // AssembleWithPreviousAssembler is the arm "without the planner": a copy of the phrase loop of the former
    // left-to-right assembler (TranslationTrainedUnits.cs:1070-1091) without the single-word fallback
    // path; omitting the fallback path biases the comparison against the planner.
    private static ArmResult AssembleWithPreviousAssembler(string[] sourceTokens, PhraseEntry[] phraseEntries)
    {
        // The parts of the answer are the same list that the product creates before the branching.
        var parts = new List<string>();
        // The counter of the words covered by the former assembler.
        var matchedTokens = 0;
        // The former assembler goes over the words from left to right.
        var i = 0;
        while (i < sourceTokens.Length)
        {
            // At each position the first (the longest) learned phrase that begins here is taken.
            var phrase = phraseEntries.FirstOrDefault(entry => MatchesAt(sourceTokens, i, entry.SourceTokens));
            if (phrase.SourceTokens is { Length: > 0 })
            {
                // The phrase is found: its translation goes into the answer, its words count as covered.
                parts.Add(phrase.Target);
                matchedTokens += phrase.SourceTokens.Length;
                i += phrase.SourceTokens.Length;
                continue;
            }

            // In the planner's area not one word has an accepted single-word translation, so
            // the single-word fallback path of the former assembler (lines 1084-1089) would add nothing here:
            // the word is simply skipped.
            i++;
        }

        // The coverage of the former assembler on this reading.
        return new ArmResult(parts, matchedTokens);
    }

    // MatchesAt is a copy of the product check that a phrase matches at a position (TranslationTrainedUnits.cs:1188-1198).
    private static bool MatchesAt(IReadOnlyList<string> sourceTokens, int start, IReadOnlyList<string> phraseTokens)
    {
        // A phrase that goes beyond the end of the source cannot match.
        if (start + phraseTokens.Count > sourceTokens.Count)
            return false;

        // The words of the phrase are compared with the source one by one, case-insensitively.
        for (var j = 0; j < phraseTokens.Count; j++)
            if (!string.Equals(sourceTokens[start + j], phraseTokens[j], StringComparison.OrdinalIgnoreCase))
                return false;

        return true;
    }

    // RunPlannerArm runs the arm "with the planner" over the whole set of readings and returns a checksum.
    private static int RunPlannerArm(string[][] readings, PhraseEntry[] phraseEntries)
    {
        // The checksum is made up of the coverages and the number of parts, so that the work is observable.
        var checksum = 0;
        foreach (var sourceTokens in readings)
        {
            // One reading of the arm.
            var result = PlanWithInstalledPlanner(sourceTokens, phraseEntries);
            checksum += result.Covered * 31 + result.Parts.Count;
        }

        return checksum;
    }

    // RunPreviousAssemblerArm runs the arm "without the planner" over the same set of readings.
    private static int RunPreviousAssemblerArm(string[][] readings, PhraseEntry[] phraseEntries)
    {
        // The same checksum for the same set of readings.
        var checksum = 0;
        foreach (var sourceTokens in readings)
        {
            // One reading of the arm.
            var result = AssembleWithPreviousAssembler(sourceTokens, phraseEntries);
            checksum += result.Covered * 31 + result.Parts.Count;
        }

        return checksum;
    }

    // MeasureThreadAllocatedBytes measures the bytes allocated by the CURRENT thread inside an action.
    // The action is synchronous and does not change the thread, otherwise the reading could not be attributed to it.
    private static long MeasureThreadAllocatedBytes(Func<int> action)
    {
        // The initial reading of the thread counter; the delegate is already created by the calling code before this line.
        var start = GC.GetAllocatedBytesForCurrentThread();
        // The measured action itself.
        ArmChecksumSink = action();
        // The difference of the readings is the bytes of the action.
        return GC.GetAllocatedBytesForCurrentThread() - start;
    }

    // MeasureArms is a warm-up once per arm, then alternating repetitions, the medians and the difference.
    private static ArmMeasurement MeasureArms(string[][] readings, PhraseEntry[] phraseEntries, int repeats)
    {
        // There are no fewer than five repetitions and their number is odd, so that the median is one observed value.
        Assert.True(repeats >= 5 && repeats % 2 == 1, "повторов должно быть не меньше пяти и нечётное число");

        // The warm-up: the first call of each arm carries the cost of the first compilation and does not count.
        ArmChecksumSink = RunPlannerArm(readings, phraseEntries);
        ArmChecksumSink = RunPreviousAssemblerArm(readings, phraseEntries);

        // The bytes per repetition for each arm.
        var plannerBytes = new long[repeats];
        var previousBytes = new long[repeats];
        for (var repeat = 0; repeat < repeats; repeat++)
        {
            // The arms alternate, so that a drift of the process state does not fall on one arm.
            plannerBytes[repeat] = MeasureThreadAllocatedBytes(() => RunPlannerArm(readings, phraseEntries));
            previousBytes[repeat] = MeasureThreadAllocatedBytes(() => RunPreviousAssemblerArm(readings, phraseEntries));
        }

        // The medians of both arms.
        var plannerMedian = Median(plannerBytes);
        var previousMedian = Median(previousBytes);
        // The difference in percent relative to the arm without the planner.
        var percent = previousMedian == 0
            ? double.NaN
            : Math.Round((plannerMedian - previousMedian) * 100.0 / previousMedian, 2);

        return new ArmMeasurement(
            plannerBytes,
            previousBytes,
            plannerMedian,
            previousMedian,
            plannerBytes.Min(),
            plannerBytes.Max(),
            previousBytes.Min(),
            previousBytes.Max(),
            percent);
    }

    // Median returns the median: for an odd number of values, the middle one in order.
    private static long Median(long[] values)
    {
        // The values are sorted in ascending order.
        var sorted = values.OrderBy(value => value).ToArray();
        // The middle of the sorted row (for an even number, the upper of the two middle ones).
        return sorted[sorted.Length / 2];
    }

    // ── auxiliary for the evidence ───────────────────────────────────────────────

    // The evidence sink of this attempt: the directory assigned by the card (line 170)
    // artifacts/fbe/FIX-P54-PHRASE-COVERAGE/attempt-0001, the subdirectory receipts. While the directory is not
    // published, the run writes into it; after the publication the common sink moves the run to a fresh
    // test results directory and does not touch the published bytes.
    //
    // Why a lazy field is replaced with a class fixture. The lazy field gave birth to the sink on the FIRST write
    // of evidence, that is, already after the training lessons of this test. The class fixture is created before
    // the test constructor, so the claim of the address became the first action of the attempt, and the completion of the attempt
    // is set exactly once.

    /// <summary>The root of the working copy for the attempt of this test; its absence is a real refusal.</summary>
    private static string ReceiptRepositoryRoot()
        // The absence of the root means that there is nowhere to write the evidence, and this is stated directly.
        => RepositoryRootOrNull()
            ?? throw new InvalidOperationException("корень хранилища не найден подъёмом от " + AppContext.BaseDirectory);

    /// <summary>The assigned evidence directory of this work order: the address is not changed by this repair.</summary>
    private static string ReceiptDeclaredDirectory()
        // The same address that the lazy field had: artifacts/fbe/FIX-P54-PHRASE-COVERAGE/attempt-0001/receipts.
        => Path.Combine(
            ReceiptRepositoryRoot(), "artifacts", "fbe", "FIX-P54-PHRASE-COVERAGE", "attempt-0001", "receipts");

    /// <summary>The claimed attempt of this test: the harness creates it before the first test.</summary>
    public sealed class AttemptScopeFixture : ExperimentAttemptScope
    {
        /// <summary>Claims the attempt, puts it into the class field and creates the write directory.</summary>
        public AttemptScopeFixture()
            : base(
                ReceiptRepositoryRoot(),
                ReceiptDeclaredDirectory(),
                nameof(TranslationPhraseCoverageLearningTests))
        {
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            AttemptScope = this;

            // The write directory is created at once, as the former lazy field did it.
            Evidence.EnsureWriteRootDirectory();
        }
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of the claimed attempt of this class.</summary>
    private static ExperimentFixes.ExperimentEvidenceSink ReceiptSink =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(TranslationPhraseCoverageLearningTests) + " не была создана.")).Evidence;

    // RepositoryRootOrNull climbs from the build directory to the directory with the translation product and the evidence.
    private static string? RepositoryRootOrNull()
    {
        // The start is the directory from which the test assembly is loaded.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            // The root is identified by two directories at once: the translation product and the evidence directory.
            if (Directory.Exists(Path.Combine(directory.FullName, "27.TranslationDomain")) &&
                Directory.Exists(Path.Combine(directory.FullName, "artifacts")))
                return directory.FullName;

            directory = directory.Parent;
        }

        return null;
    }

    // Writing the evidence: readable JSON with Cyrillic as it is, without escaping.
    private static readonly JsonSerializerOptions ReceiptJsonOptions = new()
    {
        WriteIndented = true,
        // The line break between the indented lines is only "\n": without this setting the serializer on
        // Windows puts "\r\n", and the readings receive carriage returns, which are not in the accepted format
        // of the common evidence sink (the published readings carry zero carriage returns).
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    // WriteReceipt writes one piece of evidence into the sink of this attempt.
    private static void WriteReceipt(string fileName, object payload)
    {
        // The evidence is serialized whole before the write.
        var json = JsonSerializer.Serialize(payload, ReceiptJsonOptions);
        // A safeguard: if a carriage return did get inside a string value, the line ends
        // are brought to one line break before the write: the normalisation is done by the test and not by the sink.
        var normalized = json.Replace("\r\n", "\n");
        // The sink writes the bytes as they are: UTF-8 without a byte order mark and without carriage returns,
        // exactly the format in which the published readings of the common sink lie.
        ReceiptSink.WriteTextExactly(fileName, normalized + "\n");
    }
}
