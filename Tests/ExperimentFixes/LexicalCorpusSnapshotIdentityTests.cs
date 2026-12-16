// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using AgentInfrastructure.Logical;
using Tokenizer;
using TransformerModel;
using TransformerModel.Config;

// The identity of the lexical memory snapshot of a trained unit: an absent lesson output and
// an explicitly set empty output must be DIFFERENT corpus content.
//
// The coverage here is deliberately MINIMAL: one check of the invariant on two corpora of
// one lesson each. This is a direct instruction of the owner: the logic is transferred from already proven
// experiments, we do not prove them anew and do not go into bit-for-bit comparisons.
//
// What was wrong. The description of a lesson output for the content fingerprint
// (18.CapabilityTraining/CorpusStatisticsSnapshot.cs, the method DescribeOutput) reduced
// an absent output and an explicitly set empty output to one and the same empty string.
// The fingerprint stream declares the length of each field before its bytes, so a separator
// inside a value does not shift the field boundaries, but the length cannot distinguish
// a zero length from a zero length. So two different trained corpora gave one fingerprint, and
// the check of the snapshot's provenance (CorpusStatisticsSnapshot.RequireBelongsTo)
// recognised a foreign snapshot as its own.
//
// Why this is dangerous for the product. The content fingerprint is the only live check
// of the snapshot's provenance, and its product call stands at the connection of a ranking rule
// catalogue to an already trained unit
// (18.CapabilityTraining/LlmIngredientLogicalUnits.cs, the call
// RequireBelongsTo(DescribeCorpus()) inside WithCandidatePrinciples). Having recognised a foreign
// snapshot as its own, the unit would go on computing the lexical score by the average document
// length and the word frequency of ANOTHER corpus.
//
// Why the text of this check is the same before and after the repair. The material is assembled by the same
// single describer of the output with which the product assembles it
// (LexicalCorpusStatistics.DescribeOutput), not by hand. So the source text
// compiles both in the former state of the product and in the corrected one: only
// the product changes, not the wording of the expectation. This is the condition of an honest red-to-green transition.
//
// What this check does NOT prove. It does not measure the benefit of experiment one hundred and fifteen
// (text stemming calls, bytes, right answers): that is a measurement of the experiment, and
// it is not re-checked here. It does not prove that the lexical score, the word
// frequencies, the average length or the probe of the stemming rule changed: they are
// not supposed to change. The case "there is an output, but its textual form returned nothing" is not
// covered by this check: it is separated in the code itself by a separate field of the output's presence,
// and by the instruction on minimal coverage there is no separate check for it here.
public sealed class LexicalCorpusSnapshotIdentityTests
{
    // One fact of the Cedar project: the identity of the memory row and its text are the same in both versions
    // of the corpus, so that the only difference left is the lesson output.
    private const string LessonId = "DOC-01";

    // The text of the lesson on which the ordinary reader will answer.
    private const string LessonText = "Cedar owner";

    // One trained vocabulary of word pieces for the whole class: training the unit's memory does
    // not change it, so building the vocabulary again would be a pure waste of time.
    private static readonly Lazy<BpeTokenizer> SharedTokenizer = new(() =>
    {
        // The vocabulary is built on the words that occur in the lesson of this class.
        var tokenizer = new BpeTokenizer();
        // A small vocabulary: it is needed only to compute the vector of a text.
        tokenizer.Train("Cedar owner status release language approved cancelled project fact question", 320);
        // The finished vocabulary of word pieces.
        return tokenizer;
    });

    // One tiny model for the whole class: training the unit does not change it, it is
    // only used to compute the vectors of texts.
    private static readonly Lazy<LlmModel> SharedModel = new(() => new LlmModel(new ModelConfig
    {
        VocabSize = 512,   // The limit of the model's vocabulary.
        ContextLen = 64,   // The limit of the model's input length.
        HiddenDim = 16,    // The size of a text vector.
        NumLayers = 1,     // One layer: the model here only computes vectors.
        NumHeads = 4,      // The number of attention heads.
        NumKvHeads = 2,    // The number of key and value heads.
        FfnHiddenDim = 32  // The size of the inner layer.
    }));

    // The only check of the invariant, through ordinary training by real classes:
    // the vocabulary of word pieces, the model, the text vector, the index of close vectors and
    // the ordinary request envelope are all real, there are no stubs on the corrected path.
    //
    // A named boundary: a foreign snapshot cannot be slipped to the unit at the product call,
    // because both the memory and its snapshot are closed inside the unit, and the description of the memory
    // is assembled by the unit itself. So the acceptance of its own snapshot is proved at the product call
    // of reuse, while the refusal of a foreign one is proved on the provenance check itself, with
    // material assembled by the same single describer of the output with which
    // the product assembles it.
    [Fact]
    public async Task AbsentOutputAndExplicitlyEmptyOutput_AreDifferentCorpusVersions()
    {
        // A unit trained on a lesson WITHOUT an output and a unit trained on the same text with
        // an explicitly set EMPTY output. The ordinary reader answers differently for them:
        // this is exactly what proves that the two trained memories really are different.
        Assert.Null(await AnswerAsync(TrainedUnit("snapshot-identity-absent-output", null), LessonText));
        var emptyOutputUnit = TrainedUnit("snapshot-identity-empty-output", string.Empty);
        Assert.Equal(string.Empty, await AnswerAsync(emptyOutputUnit, LessonText));

        // Two snapshots of the same two corpus versions, assembled by the same single
        // describer of the output with which training assembles them.
        var absentOutput = BuiltStatistics(CorpusWithAbsentOutput());
        var emptyOutput = BuiltStatistics(CorpusWithExplicitlyEmptyOutput());

        // The identities of the memory rows and the texts are the same, so neither the number of documents nor
        // the average length can distinguish the versions: the difference must come from the output.
        Assert.Equal(absentOutput.DocumentCount, emptyOutput.DocumentCount);
        Assert.Equal(absentOutput.AverageLength, emptyOutput.AverageLength);

        // The invariant itself: the content fingerprint and the identity of the corpus version differ.
        Assert.NotEqual(absentOutput.CorpusContentHash, emptyOutput.CorpusContentHash);
        Assert.NotEqual(absentOutput.CorpusVersionKey, emptyOutput.CorpusVersionKey);

        // A foreign snapshot is rejected with its own named code, and no unfit snapshot
        // is given out.
        var refused = absentOutput.RequireBelongsTo(CorpusWithExplicitlyEmptyOutput());
        Assert.False(refused.IsSuccess);
        Assert.Equal(LexicalCorpusStatistics.ContentMismatchErrorCode, refused.ErrorCode);
        Assert.Null(refused.Value);

        // A positive control, green both before the repair and after: its own snapshot
        // is accepted. Without it one cannot tell "the check caught the defect" from
        // "the check rejects everything".
        var accepted = absentOutput.RequireBelongsTo(CorpusWithAbsentOutput());
        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
        Assert.Same(absentOutput, accepted.Value);

        // The same positive control at the product call of reusing
        // the snapshot: connecting a ranking rule catalogue proves anew
        // the provenance of the snapshot by the content fingerprint.
        var catalog = KnnCandidatePrincipleCatalog.CreateEmpty("documentation");
        Assert.True(catalog.IsSuccess, catalog.ErrorMessage);
        var reused = emptyOutputUnit.WithCandidatePrinciples(catalog.Value!);
        Assert.True(reused.IsSuccess, reused.ErrorMessage);
    }

    // A corpus of one lesson that has NO output at all.
    private static LexicalCorpusDocument[] CorpusWithAbsentOutput()
        =>
        [
            new LexicalCorpusDocument(
                LessonId,
                LessonText,
                // An absent output is described by the same single describer.
                LexicalCorpusStatistics.DescribeOutput<string?>(null))
        ];

    // A corpus of one lesson that DOES have an output, and it is an explicitly set empty string.
    private static LexicalCorpusDocument[] CorpusWithExplicitlyEmptyOutput()
        =>
        [
            new LexicalCorpusDocument(
                LessonId,
                LessonText,
                // An explicitly set empty output is described by the same single describer.
                LexicalCorpusStatistics.DescribeOutput<string?>(string.Empty))
        ];

    // The assembled snapshot or a failure with a human-readable refusal message.
    private static LexicalCorpusStatistics BuiltStatistics(LexicalCorpusDocument[] documents)
    {
        // The assembly of a snapshot is returned in the common result envelope.
        var built = LexicalCorpusStatistics.Build(documents);
        // A refusal of the assembly is reported with its own message, not with a crash without an explanation.
        Assert.True(built.IsSuccess, built.ErrorMessage);
        // The finished snapshot of one corpus version.
        return built.Value!;
    }

    // A unit trained on ONE lesson with the given output: ordinary training, without
    // retraining, restoration or stubs.
    private static TransformerEmbeddingKnnLogicalUnit<string> TrainedUnit(string unitId, string? output)
    {
        // Training goes by the real training path of this unit.
        var trained = TransformerEmbeddingKnnLogicalUnit<string>.Train(
            unitId,
            "generated-capability",
            "documentation",
            SharedModel.Value,
            SharedTokenizer.Value,
            [new TransformerKnnTrainingExample<string>(
                LessonId,
                LessonText,
                output!,
                ["PRED-DOC-FACT"],
                ["documentation"])]);
        // A training refusal is reported with its own message.
        Assert.True(trained.IsSuccess, trained.ErrorMessage);
        // The trained unit.
        return trained.Value!;
    }

    // One ordinary question to the unit through the ordinary request envelope.
    private static async Task<string> AnswerAsync(TransformerEmbeddingKnnLogicalUnit<string> unit, string question)
    {
        // The request is assembled exactly as the product assembles it.
        var answer = await unit.ExecuteAsync(new LogicalUnitRequest<string>(
            "run-lexical-corpus-snapshot-identity",
            "lexical-corpus-snapshot-identity",
            "generated-capability",
            "documentation",
            question,
            new LogicalExecutionFlags(),
            new Dictionary<string, object>()));
        // A refusal to give an answer is reported with its own message.
        Assert.True(answer.IsSuccess, answer.ErrorMessage);
        // The lesson output itself in the form in which the unit gives it out.
        return answer.Value!.Output;
    }
}
