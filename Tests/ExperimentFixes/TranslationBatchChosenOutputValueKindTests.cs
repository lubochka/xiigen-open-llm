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
// The check for a collision of working keys reads the sentence pattern from the text of the right answer
// of a training row. In order to read it one has to access a property inside the value.
//
// What was wrong. The pass read the property of the root element of the parsed document at once.
// For a CORRECT value that is not an object, such as an empty array, a number or a string, reading a property
// throws, by the contract of the parsing library, an invalid operation exception, while what was caught was
// only the text parsing exception. So on such an input the whole pass crashed, and its own
// refusal on a key collision simply was not reached: instead of a controlled refusal of the batch
// an exception went out.
//
// What it became. The kind of the root value is checked BEFORE any reading of a property. A null value stays
// the former quiet skip of the trainer with the ordinary accounting of an accepted batch. Any other non-object
// kind is a controlled refusal with a code and with the actual kind of the value named.
//
// Why a check of the kind and not a wider catching of exceptions. Catching masks: it does not
// show which kind came and why it is unfit. A check of the kind explains and allows the
// actual kind to be named in the reason of the refusal.
//
// Sensitivity to a mutation. The checks "an empty array" and "a null value" are red on the former
// logic: there an exception flew out on these inputs and neither a refusal nor a skip. The check "an ordinary
// object" must be green both before and after: it proves that the repair did not switch off the search
// for collisions itself.
//
// What these checks do NOT prove. They were not run: direct commands for building and running the tests
// are forbidden by the project's permission policy, and I did not bypass the ban with an intermediary shell.
public sealed class TranslationBatchChosenOutputValueKindTests
{
    // Enumerations in the training examples are written as words, as the product constructor writes them.
    private static readonly JsonSerializerOptions JsonOptions =
        new() { Converters = { new JsonStringEnumConverter() } };

    // ── Input 1: an empty array is a controlled refusal and not an exception ────────────

    [Fact]
    public async Task EmptyArrayAsChosenOutput_IsARefusalWithNamedValueKindAndNoPublication()
    {
        var machine = new TranslationMachine();

        // The fingerprint of the state BEFORE the attempt: the state after the refusal is compared with it.
        var before = machine.ExportCheckpoint();
        Assert.True(before.IsSuccess, before.ErrorMessage);
        var fingerprintBefore = Fingerprint(before.Value!);

        // The text of the right answer is a correct document, but its root is not an object.
        var batch = BatchWithChosenOutput("[]");

        var train = await machine.TrainStructuredBatchAsync(batch);

        // A refusal and not an exception: this is an ordinary operation result.
        Assert.False(train.IsSuccess);
        // The refusal code is named exactly.
        Assert.Equal("BATCH_ROW_CHOSEN_OUTPUT_NOT_OBJECT", train.ErrorCode);
        // The reason names the ACTUAL kind of the value and the guilty row.
        Assert.Contains("Array", train.ErrorMessage);
        Assert.Contains("row-not-object", train.ErrorMessage);

        // There was no publication: the translator's whole state is the same as before the attempt.
        var after = machine.ExportCheckpoint();
        Assert.True(after.IsSuccess, after.ErrorMessage);
        Assert.Equal(fingerprintBefore, Fingerprint(after.Value!));
    }

    // ── Input 2: a null value is the former skip of the trainer ───────────────────

    [Fact]
    public async Task NullAsChosenOutput_KeepsTheExistingTrainerSkipAndCountsTheAcceptedBatch()
    {
        var machine = new TranslationMachine();

        // A null value is a permitted document. The trainer of the semantic parser will read nothing from it
        // and will skip the row; the batch stays accepted meanwhile.
        var batch = BatchWithChosenOutput("null");

        var train = await machine.TrainStructuredBatchAsync(batch);

        // The batch is accepted: there is no exception and no refusal.
        Assert.True(train.IsSuccess, train.ErrorMessage);
        // The accounting of the batch is the former one: the row is counted as submitted for training.
        Assert.Equal(1, train.Value!.RowsTrained);
        // The name of the batch in the result is the same that was submitted: the accounting is not substituted.
        Assert.Equal(batch.BatchId, train.Value.BatchId);
    }

    // ── Input 3: an ordinary object, the search for collisions still works ──────

    [Fact]
    public async Task OrdinaryObjectChosenOutput_StillDetectsTheKeyCollision()
    {
        var machine = new TranslationMachine();

        // The two rows differ only in the number of the training pair, while their sentence patterns are different.
        // After the number of the pair is moved out of the key both keys become one, and silently overwriting
        // the first lesson with the last one is not allowed.
        var collidingBatch = new TranslationLearningBatch(
            BatchId: "value-kind-collision-v1",
            DomainTag: TranslationMachine.DomainTag,
            Examples:
            [
                TokenizerRow("c01", "SVO|VALIDATE_CHECK|PAIR:c01", SentencePattern.SVO),
                TokenizerRow("c02", "SVO|VALIDATE_CHECK|PAIR:c02", SentencePattern.SOV)
            ],
            SourceIds: ["simulation"]);

        var train = await machine.TrainStructuredBatchAsync(collidingBatch);

        // The refusal came precisely from the key collision and not from the kind of the value: so an ordinary
        // object input still reaches the check itself.
        Assert.False(train.IsSuccess);
        Assert.Equal("TRANSLATION_SEMANTIC_KEY_COLLISION", train.ErrorCode);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    // BatchWithChosenOutput assembles a batch from one training row of the semantic parser in which
    // the text of the right answer is given verbatim: it is precisely its kind that is checked.
    private static TranslationLearningBatch BatchWithChosenOutput(string chosenOutputJson)
        => new(
            BatchId: "value-kind-v1",
            DomainTag: TranslationMachine.DomainTag,
            Examples:
            [
                new TranslationLearningExample(
                    ExampleId: "row-not-object:semantic",
                    UnitId: TranslationUnitIds.SemanticTokenizer,
                    FlowId: "ru-en-general",
                    InputJson: JsonSerializer.Serialize(
                        new TokenizerInput("Он проверил файл", "ru"), JsonOptions),
                    ChosenOutputJson: chosenOutputJson,
                    RejectedOutputJson: JsonSerializer.Serialize(
                        new TokenizerOutput(SentencePattern.UNKNOWN, "WRONG|SVO"), JsonOptions),
                    RejectedType: "wrong_sentence_pattern",
                    SemanticSignature: "SVO|VALIDATE_CHECK",
                    SourceId: "simulation",
                    HeldOut: false,
                    PairId: "row-not-object",
                    KeySchemaVersion: TranslationSemanticKey.SchemaVersion)
            ],
            SourceIds: ["simulation"]);

    // TokenizerRow assembles an ordinary training row of the parser with a key of the former form.
    private static TranslationLearningExample TokenizerRow(
        string pairId,
        string legacyKey,
        SentencePattern chosenPattern)
        => new(
            ExampleId: pairId + ":semantic",
            UnitId: TranslationUnitIds.SemanticTokenizer,
            FlowId: "ru-en-general",
            InputJson: JsonSerializer.Serialize(
                new TokenizerInput("Он проверил " + pairId, "ru"), JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(
                new TokenizerOutput(chosenPattern, legacyKey), JsonOptions),
            RejectedOutputJson: JsonSerializer.Serialize(
                new TokenizerOutput(SentencePattern.UNKNOWN, "WRONG|" + legacyKey), JsonOptions),
            RejectedType: "wrong_sentence_pattern",
            SemanticSignature: legacyKey,
            SourceId: "simulation",
            HeldOut: false,
            PairId: pairId,
            KeySchemaVersion: TranslationSemanticKey.LegacySchemaVersion);

    // Fingerprint takes the fingerprint of the whole saved state. The time of writing the file is excluded
    // deliberately: this is a wall clock and not a trained state, and two exports of one and the same
    // state always differ in it.
    private static string Fingerprint(TranslationMachineCheckpoint checkpoint)
        => JsonSerializer.Serialize(
            checkpoint with { ExportedAtUtc = DateTimeOffset.UnixEpoch },
            JsonOptions);
}
