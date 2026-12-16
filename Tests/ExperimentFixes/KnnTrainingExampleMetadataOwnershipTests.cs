// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

// The transfer of section 3 of the addressed plan for correcting the transfers of 29 October (file 95):
// the memory of the nearest-neighbour module must own its labels, not the
// arrays that stayed in the hands of the calling side.
//
// Exactly one contract is checked: after training neither the original caller nor
// the recipient of an answer can change what the module answers from then on. This is
// a small contract check, not a new quality experiment: not a single score
// of the quality of answers is measured here.
public sealed class KnnTrainingExampleMetadataOwnershipTests
{
    // The original label values are written down as separate strings. The expectation is taken
    // from them and not from the arrays that the check is going to corrupt: otherwise the attack
    // would change the "expected" value too, together with the checked one.
    private const string OriginalPredicate = "PRED-ORIGINAL";
    private const string OriginalDomainTag = "RU";
    private const string OriginalExampleId = "S01";
    private const string OriginalOutput = "хожу";
    private const string OriginalText = "Задание: продолжи действие. Префикс: каждый день я";

    // One tokenizer trained on the words of this panel for the whole class:
    // the dose of section 3 allows exactly one training of the vocabulary.
    private static readonly Lazy<BpeTokenizer> SharedTokenizer = new(() =>
    {
        // The same vocabulary and the same size of 320 as in the existing check of the ranking rules.
        var tokenizer = new BpeTokenizer();
        tokenizer.Train(
            "Задание продолжи действие Префикс каждый день вчера завтра прошлой ночью я он хожу ходил пойду спал текст запрос",
            320);
        return tokenizer;
    });

    // One and the same tiny model for the whole class: training the module does not change it,
    // the module only computes vectors with it.
    private static readonly Lazy<LlmModel> SharedModel = new(() => new LlmModel(new ModelConfig
    {
        VocabSize = 512,
        ContextLen = 64,
        HiddenDim = 16,
        NumLayers = 1,
        NumHeads = 4,
        NumKvHeads = 2,
        FfnHiddenDim = 32
    }));

    // The main check: after one training of the memory on one row neither an edit of
    // the arrays by the original caller nor an edit of the first answer's arrays
    // changes what the module answers from then on, neither in the native order nor in
    // the order with a connected rule catalogue. There is no retraining or restoration
    // after the attack.
    [Fact]
    public async Task OwnedMetadata_SurvivesCallerMutationAndResultMutation_OnNativeAndRankedAnswers()
    {
        // The arrays that stay in the hands of the calling side. Both are non-empty.
        var callerPredicateIds = new[] { OriginalPredicate };
        var callerDomainTags = new[] { OriginalDomainTag };

        // Training on one row: one presentation, one entry in the index.
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            "knn-metadata-ownership",
            "generated-capability",
            OriginalDomainTag,
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<string>(
                OriginalExampleId,
                OriginalText,
                OriginalOutput,
                callerPredicateIds,
                callerDomainTags)]);
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        var unit = trained.Value!;

        // The same trained module with a connected rule catalogue: the memory is one and the same,
        // there is no retraining, only the order of examining the candidates changes.
        var catalog = KnnCandidatePrincipleCatalog.Create(
            OriginalDomainTag,
            [KnnDomainCandidatePrincipleProfiles.RussianTimeFrame()]);
        Assert.True(catalog.IsSuccess, catalog.ErrorMessage);
        var ranked = unit.WithCandidatePrinciples(catalog.Value!);
        Assert.True(ranked.IsSuccess, ranked.ErrorMessage);
        var rankedUnit = ranked.Value!;

        // Access 1 of 6: the native order before any attack.
        var first = await AnswerAsync(unit);
        AssertOriginalMetadata(first, "родной ответ до атаки");

        // Attack 1: the original caller changes both of its non-empty arrays.
        callerPredicateIds[0] = "PRED-ATTACKED-BY-CALLER";
        callerDomainTags[0] = "ATTACKED-BY-CALLER";

        // Access 2 of 6: the memory must not have shifted together with the caller's arrays.
        var second = await AnswerAsync(unit);
        AssertOriginalMetadata(second, "родной ответ после правки массивов вызывающего");
        // Each answer carries its own arrays: one shared object for two answers
        // would again open the same door that this transfer closes.
        Assert.NotSame(first.PredicateIds, second.PredicateIds);
        Assert.NotSame(first.DomainTags, second.DomainTags);

        // Attack 2: the recipient changes the arrays of the already given first answer.
        // This attack catches the case when a copy is made only on intake, while what goes out
        // is still the memory itself.
        first.PredicateIds[0] = "PRED-ATTACKED-BY-RESULT";
        first.DomainTags[0] = "ATTACKED-BY-RESULT";

        // Access 3 of 6: the memory must not have shifted together with the first answer.
        AssertOriginalMetadata(await AnswerAsync(unit), "родной ответ после правки массивов первого ответа");

        // Access 4 of 6: the order with the rule catalogue answers from the same unchanging memory.
        var rankedAnswer = await AnswerAsync(rankedUnit);
        AssertOriginalMetadata(rankedAnswer, "ответ с каталогом правил после обеих атак");

        // Attack 3: the recipient changes the arrays of the answer given by the order with the rule catalogue.
        rankedAnswer.PredicateIds[0] = "PRED-ATTACKED-BY-RANKED-RESULT";
        rankedAnswer.DomainTags[0] = "ATTACKED-BY-RANKED-RESULT";

        // Access 5 of 6: the order with the rule catalogue still answers with the original labels.
        AssertOriginalMetadata(await AnswerAsync(rankedUnit), "ответ с каталогом правил после правки его же ответа");

        // Access 6 of 6: the native order after all three attacks, without retraining and restoration.
        AssertOriginalMetadata(await AnswerAsync(unit), "родной ответ после всех атак");

        // It is exactly the copies that turned out corrupted, not the original values: this
        // proves that the attacks really changed the arrays and did not write past them.
        Assert.Equal("PRED-ATTACKED-BY-CALLER", callerPredicateIds[0]);
        Assert.Equal("PRED-ATTACKED-BY-RESULT", first.PredicateIds[0]);
        Assert.Equal("PRED-ATTACKED-BY-RANKED-RESULT", rankedAnswer.PredicateIds[0]);
    }

    // An absent label carrier is rejected through the common result envelope,
    // and a partially assembled module is not given out.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void MissingMetadataCarrier_IsRefusedThroughTheEnvelope(bool predicateIdsMissing, bool domainTagsMissing)
    {
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            "knn-metadata-ownership-null",
            "generated-capability",
            OriginalDomainTag,
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<string>(
                OriginalExampleId,
                OriginalText,
                OriginalOutput,
                predicateIdsMissing ? null! : [OriginalPredicate],
                domainTagsMissing ? null! : [OriginalDomainTag])]);

        // The refusal comes in the ordinary envelope, not as an exception.
        Assert.False(trained.IsSuccess);
        Assert.Equal("INVALID_TRAINING_EXAMPLE", trained.ErrorCode);
        // No partially assembled module is given out.
        Assert.Null(trained.Value);
    }

    // One ordinary question to the module through the ordinary request envelope.
    private static async Task<LogicalUnitResult<string>> AnswerAsync(TransformerEmbeddingKnnLogicalUnit<string> unit)
    {
        var answer = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-knn-metadata-ownership",
            "knn-metadata-ownership",
            "generated-capability",
            OriginalDomainTag,
            "Задание: продолжи действие. Префикс: каждый день он",
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        return answer.Value!;
    }

    // The answer must carry the original labels and the original number of the memory row.
    private static void AssertOriginalMetadata(LogicalUnitResult<string> answer, string moment)
    {
        Assert.Equal(OriginalPredicate, Assert.Single(answer.PredicateIds));
        Assert.Equal(OriginalDomainTag, Assert.Single(answer.DomainTags));
        // The very same memory row and the very same answer of it, otherwise comparing the labels means nothing.
        Assert.Equal(OriginalOutput, answer.Output);
        Assert.Contains(OriginalExampleId, answer.EvidenceIds);
        // The moment of the attack is named in the message so that a failure shows at once which door opened.
        Assert.True(answer.PredicateIds[0] == OriginalPredicate, $"Метки сдвинулись: {moment}.");
    }
}
