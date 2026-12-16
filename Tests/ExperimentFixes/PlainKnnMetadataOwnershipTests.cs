// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the metadata ownership of the ordinary nearest-neighbour block
// (work R9 of repair plan 98 from the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments, finding A29-09 of audit 97).
//
// What is checked here, in human terms. The nearest-neighbour block is trained on
// labelled examples and then answers by the nearest of them. Together with the answer
// it returns three lists of metadata: the conditions, the subject labels and the
// evidence references. The question is simple: do these lists belong to the block itself, or
// does it share them with the caller.
//
// What was broken. When an example was accepted, a copy of the record was made, but the nested
// arrays stayed shared with the calling code, and on output two of the lists
// were handed out directly. So the caller could change its own
// arrays after the training, or change the arrays of the first received
// answer, and get a different next answer, although the block was taught nothing.
// For a trained memory this is a silent corruption and not a convenience.
//
// How this is proven. One small training set of one row with
// literal labels. First an ordinary answer. Then an attack from the side of the
// input: the very arrays that the caller passed into the
// training are changed. Then an attack from the side of the output: the arrays of the first
// received answer are changed. Between the attack and the repeated reading there is NEITHER a repeated
// training, nor a restoration, nor a rebuilding of the neighbour index; otherwise
// the check would simply hide the corruption. The expected values are written out literally and not
// taken from the object itself.
//
// The budget of this check. One preparation of the tokenizer on the corpus of the current
// set, one successful training of one row, three readings of the answer and two
// training attempts rejected before the tokenizer and the neighbour index. Not a single
// supervised training, not a single preference pair.
//
// What this coverage does NOT prove. It does not check the fallback path for an empty
// list of subject labels: the main scenario deliberately goes with non-empty
// labels. It does not give universal ownership of any mutable answer:
// the value of the answer is returned as it is, and a mutable answer type needs
// a separate contract of the specific type and not a bypass through serialization. The result
// of this class does not extend to the neighbouring blocks of another design.

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;

public sealed class PlainKnnMetadataOwnershipTests
{
    // The trained answer is one and the same before the attack and after both attacks:
    // neither the input nor the output gives the caller someone else's memory any more.
    [Fact]
    public async Task TrainedRowKeepsItsOwnMetadata_AfterIngressAndEgressMutation()
    {
        // The caller's arrays: these are exactly what will be changed later.
        var callerPredicates = new[] { "SECURITY", "AUTHORIZATION" };
        var callerDomainTags = new[] { "security" };
        var callerEvidenceIds = new[] { "pair-security" };

        // One training example: an ordinary row with non-empty labels.
        var trained = KnnLogicalUnit<string, string>.Train(
            "unit-knn-metadata-ownership",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    "pair-security",
                    "jwt oauth authorization token",
                    "SECURITY",
                    callerPredicates,
                    callerDomainTags,
                    callerEvidenceIds)
            ],
            input => input,
            vectorDimensions: 32,
            k: 1);

        // The training must go through the common result envelope.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        // One and the same block answers all three readings: it must not be replaced.
        var unit = trained.Value!;

        // The first reading: an ordinary answer before any attack.
        var first = await Ask(unit);
        // The expectations are written out literally and not read from the answer itself.
        AssertExpectedAnswer(first);

        // An attack from the side of the input: the caller changes its own arrays
        // already after the training, right in the same cells.
        callerPredicates[0] = "СЛОМАНО-УСЛОВИЕ";
        callerDomainTags[0] = "сломано-метка";
        callerEvidenceIds[0] = "сломано-ссылка";

        // Reading two: between the attack and the reading there was neither a training, nor
        // a restoration, nor a rebuilding of the neighbour index.
        var second = await Ask(unit);
        AssertExpectedAnswer(second);

        // An attack from the side of the output: the arrays of the first answer are changed.
        first.PredicateIds[0] = "СЛОМАНО-ВЫХОД";
        first.DomainTags[0] = "сломано-выход";
        first.EvidenceIds[0] = "сломано-выход";

        // Reading three: the same block again answers with the former values.
        var third = await Ask(unit);
        AssertExpectedAnswer(third);

        // Two different answers do not share one and the same array between them.
        Assert.NotSame(first.PredicateIds, third.PredicateIds);
        Assert.NotSame(first.DomainTags, third.DomainTags);
        // The answer does not share an array with the caller of the training either.
        Assert.NotSame(callerPredicates, third.PredicateIds);
        Assert.NotSame(callerDomainTags, third.DomainTags);
        Assert.NotSame(callerEvidenceIds, third.EvidenceIds);
    }

    // An incomplete row is rejected before the preparation of the tokenizer and of the neighbour
    // index: the counter of calls to the text selector stays zero.
    [Fact]
    public void IncompleteRow_IsRejectedBeforeTokenizerAndIndexPreparation()
    {
        // A counter of the calls to the text selector: it is called only by the costly preparation.
        var textSelectorCalls = 0;
        // The same text selector but with a count of the calls.
        string CountingSelector(string input)
        {
            textSelectorCalls++;
            return input;
        }

        // The first rejected attempt: the list of conditions is absent.
        var missingMetadata = KnnLogicalUnit<string, string>.Train(
            "unit-knn-metadata-preflight",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    "pair-security", "jwt oauth authorization token", "SECURITY",
                    null!, ["security"], ["pair-security"])
            ],
            CountingSelector,
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the ordinary envelope with a named code.
        Assert.False(missingMetadata.IsSuccess);
        Assert.Equal("TRAINING_EXAMPLE_METADATA_REQUIRED", missingMetadata.ErrorCode);

        // The second rejected attempt: the stable name of the row is absent.
        var missingIdentity = KnnLogicalUnit<string, string>.Train(
            "unit-knn-identity-preflight",
            "test-classifier",
            "test-domain",
            [
                new LogicalKnnTrainingExample<string, string>(
                    "   ", "jwt oauth authorization token", "SECURITY",
                    ["SECURITY"], ["security"], ["pair-security"])
            ],
            CountingSelector,
            vectorDimensions: 32,
            k: 1);

        // The refusal comes in the ordinary envelope with the former named code.
        Assert.False(missingIdentity.IsSuccess);
        Assert.Equal("TRAINING_EXAMPLE_ID_REQUIRED", missingIdentity.ErrorCode);

        // The proof of an early refusal: the text selector is needed only by the corpus
        // of the tokenizer and by the vector of the example, and it was not asked even once.
        Assert.Equal(0, textSelectorCalls);
    }

    // One ordinary reading of the trained block on the same input as the training row.
    private static async Task<LogicalUnitResult<string>> Ask(KnnLogicalUnit<string, string> unit)
    {
        // The request repeats the training input and its conditions.
        var result = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-knn-metadata-ownership",
            "unit-knn-metadata-ownership",
            "test-classifier",
            "test-domain",
            "jwt oauth authorization token",
            new LogicalExecutionFlags(),
            new Dictionary<string, object>
            {
                ["predicate_ids"] = new[] { "SECURITY", "AUTHORIZATION" }
            }));

        // The reading must go through the common result envelope.
        Assert.True(result.IsSuccess, result.ErrorMessage);
        return result.Value!;
    }

    // The literal expected values of one answer of the trained block.
    private static void AssertExpectedAnswer(LogicalUnitResult<string> answer)
    {
        // The same neighbour and the same answer are chosen.
        Assert.Equal("SECURITY", answer.Output);
        // The list of conditions is the one that was passed into the training and not the one changed later.
        Assert.Equal(["SECURITY", "AUTHORIZATION"], answer.PredicateIds);
        // The subject label is the same: the fallback path for an empty list takes no part here.
        Assert.Equal(["security"], answer.DomainTags);
        // The evidence references: the name of the neighbour and the reference of the training row itself.
        Assert.Equal(["pair-security"], answer.EvidenceIds);
        // The confidence stayed in the former working range of values.
        Assert.True(answer.Confidence >= 0.70, $"confidence={answer.Confidence}");
    }
}
