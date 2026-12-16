// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests;

using AgentInfrastructure.Logical;
using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;
using Xunit.Abstractions;

// Q02 / R09: the PairId provenance is separated from the working key of all the readers.
// The new builder writes the verified RULE:TENSE=PAST; Canonicalize of an old key
// preserves the presented RULE:TENSE_PAST and removes only the PAIR segments.
// The checks below distinguish the form of the memory, the reaching of a candidate before the source floor
// and the ordinary answer of the loaded machine itself without repeated training.
// The old source-only maps without a topic are still rejected: the legacy control
// relates only to the form of the semantic keys, while TopicSourceMap keeps version 2.
// The raw parser guess does not become a verified annotation by this change.
public sealed class TranslationPairTailSignatureLearningTests
{
    private readonly ITestOutputHelper _output;

    // Only a journal of observations; the constructor trains nothing and loads nothing.
    public TranslationPairTailSignatureLearningTests(ITestOutputHelper output) => _output = output;

    // A training row in the past tense: the same form on which experiment one hundred and six was measured.
    private const string TrainedSourceText = "Он проверил файл";

    // The number of the training pair: it is precisely what no longer has a right to get into the working key.
    private const string TrainedPairId = "P106-TAIL-t01";

    // Enumerations in the training examples are written as words, as the product batch constructor writes them.
    private static readonly JsonSerializerOptions JsonOptions =
        new() { Converters = { new JsonStringEnumConverter() } };

    // A pair ready for training for the real batch constructor of the translation domain.
    private static TranslationTrainReadyPair TrainedPair() => new(
        Id: TrainedPairId,
        Source: "simulation",
        Direction: "RU_EN",
        PairFamily: "tense",
        Prompt: "Переведи",
        ASide: TrainedSourceText,
        Chosen: "He checked the file",
        Rejected: "He checks the file [WRONG: tense]",
        ValidationOutcome: "train_ready",
        ValidationErrors: [],
        VerifiedRuleTags: ["TENSE_PAST"]);

    // A batch assembled by the product constructor precisely in the signature mode "pair".
    private static TranslationLearningBatch BuildPairModeBatch()
        => TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            "P106-TAIL-main-v1",
            [TrainedPair()],
            signatureMode: TranslationSignatureMode.ExactPair);

    // The semantic parser lesson of that batch: its key is the subject of all this work.
    private static TranslationLearningExample TokenizerLessonOf(TranslationLearningBatch batch)
        => batch.Examples.Single(
            example => example.UnitId == TranslationUnitIds.SemanticTokenizer);

    // ── Group 1: one canonical key for all the readers ──────────────────────

    // The owner's requirement 1: the single key of a training pair is used consistently by all five
    // readers. The very core is checked here: the key under which a lesson is RECORDED matches
    // the key by which it will be LOOKED UP on an ordinary reading.
    [Fact]
    public async Task OneCanonicalKey_IsUsedByTheWriterTheMemoryAndTheReaderAlike()
    {
        // The runtime parse of the same row: the addresses by which the reading
        // really looks for the lesson are taken from it.
        var runtime = new TranslationSemanticTokenizer().Tokenize(TrainedSourceText, "ru");

        // The key that the writer, the constructor of training batches, assembled.
        var batch = BuildPairModeBatch();
        var lessonKey = TokenizerLessonOf(batch).SemanticSignature;

        // The writer assembled the key as a CANONICAL one: canonicalisation of this key changes nothing in it,
        // that is, there is no provenance segment in it in any form.
        Assert.Equal(TranslationSemanticKey.Canonicalize(lessonKey), lessonKey);
        Assert.DoesNotContain("PAIR:", lessonKey);

        // Training a real product machine with a real batch.
        var machine = new TranslationMachine();
        var train = await machine.TrainStructuredBatchAsync(batch);
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var export = machine.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);

        // The memory of the semantic parser stores EXACTLY the key that the writer assembled, and not a single
        // key with a provenance: the address of the record and the address of the writer are one and the same quantity.
        var patternKeys = export.Value!.SemanticTokenizer.PatternCorrections
            .Select(entry => entry.Signature)
            .ToArray();
        Assert.Contains(lessonKey, patternKeys);
        Assert.DoesNotContain(patternKeys, key => key.Contains("PAIR:", StringComparison.Ordinal));

        // The memory of nearest neighbours stores the same writer's key and, besides it, the runtime
        // addresses, the prefix and the structural ones. It is precisely by these two addresses that the reading reaches
        // the lesson through the steps of the cascade, so their presence is the proof of reachability.
        var knnKeys = export.Value!.KnnStore.Entries
            .Select(entry => entry.Signature)
            .ToArray();
        Assert.Contains(lessonKey, knnKeys);
        Assert.Contains(runtime.PrefixSignature, knnKeys);
        Assert.Contains(runtime.StructureSignature, knnKeys);
        Assert.DoesNotContain(knnKeys, key => key.Contains("PAIR:", StringComparison.Ordinal));
    }

    // The new builder and an old key have different admissible records of RULE.
    // The removal of PAIR must neither lose nor rename the presented rule.
    [Fact]
    public void VerifiedRuleTags_SurviveWhileTheProvenanceSegmentIsGone()
    {
        // The key of a lesson assembled by the real batch constructor.
        var lessonKey = TokenizerLessonOf(BuildPairModeBatch()).SemanticSignature;

        // The verified grammatical tag is in place, in the form in which the product writes it.
        Assert.Contains("RULE:TENSE=PAST", lessonKey);
        // The number of the training pair is not in the working key.
        Assert.DoesNotContain("PAIR:", lessonKey);

        // It is fixed separately that the order of the segments does not matter: a key of the former form, where
        // the tag stands AFTER the number, is brought to the canonical form without losing the tag.
        Assert.Equal(
            "SVO|VALIDATE_CHECK|RULE:TENSE_PAST",
            TranslationSemanticKey.Canonicalize("SVO|VALIDATE_CHECK|PAIR:P-X|RULE:TENSE_PAST"));
        // And a key of the former form where the tag stands BEFORE the number does not lose it either.
        Assert.Equal(
            "SVO|VALIDATE_CHECK|RULE:TENSE_PAST",
            TranslationSemanticKey.Canonicalize("SVO|VALIDATE_CHECK|RULE:TENSE_PAST|PAIR:P-X"));
    }

    // The owner's requirement 3: the provenance of a pair is stored separately and not inside the key.
    [Fact]
    public void LessonProvenance_LivesInItsOwnFieldNotInsideTheWorkingKey()
    {
        var lesson = TokenizerLessonOf(BuildPairModeBatch());

        // The provenance is named directly and fully.
        Assert.Equal(TrainedPairId, lesson.PairId);
        // The form of the key is named by a version number, so that the loader tells the old memory from the new one.
        Assert.Equal(TranslationSemanticKey.SchemaVersion, lesson.KeySchemaVersion);
        // In the key itself there is no pair number in any form.
        Assert.DoesNotContain(TrainedPairId, lesson.SemanticSignature);
        Assert.DoesNotContain("PAIR:", lesson.SemanticSignature);
    }

    // ── Group 2: the collision of keys and the confidence threshold ──────────────────────

    // The owner's requirement 4: on a collision of keys with incompatible content there is a refusal BEFORE
    // the publication, with a human-readable reason and a refusal code, and with the proven fact that there was no
    // publication.
    //
    // The two rows differ ONLY in the pair number. On the former logic these are two different keys, and
    // the batch passed: the second lesson simply settled next to the first. After the migration both keys become
    // one, while their content is incompatible: different sentence patterns. Such a thing must not be silently
    // overwritten by the last lesson.
    [Fact]
    public async Task TwoRowsCollapsingToOneKeyWithIncompatiblePayload_AreRefusedBeforeAnyPublication()
    {
        var machine = new TranslationMachine();
        var versionBefore = machine.CurrentStateVersion;

        // The fingerprint of the state BEFORE the attempt: the state after the refusal is compared with it.
        var before = machine.ExportCheckpoint();
        Assert.True(before.IsSuccess, before.ErrorMessage);
        var fingerprintBefore = CheckpointFingerprint(before.Value!);

        var collidingBatch = new TranslationLearningBatch(
            BatchId: "P106-TAIL-collision-v1",
            DomainTag: TranslationMachine.DomainTag,
            Examples:
            [
                TokenizerRow("P106-TAIL-c01", "SVO|VALIDATE_CHECK|PAIR:P106-TAIL-c01", SentencePattern.SVO),
                TokenizerRow("P106-TAIL-c02", "SVO|VALIDATE_CHECK|PAIR:P106-TAIL-c02", SentencePattern.SOV)
            ],
            SourceIds: ["simulation"]);

        var train = await machine.TrainStructuredBatchAsync(collidingBatch);

        // A refusal and not an exception: this is an ordinary operation result.
        Assert.False(train.IsSuccess);
        // The refusal code is named exactly, so that it can be told from any other refusal of a batch.
        Assert.Equal("TRANSLATION_SEMANTIC_KEY_COLLISION", train.ErrorCode);
        // The reason is a human-readable one: it shows which key collided and which rows gave it.
        Assert.Contains("SVO|VALIDATE_CHECK", train.ErrorMessage);
        Assert.Contains("P106-TAIL-c01", train.ErrorMessage);
        Assert.Contains("P106-TAIL-c02", train.ErrorMessage);

        // There was NO publication: the whole state of the machine is the same as before the attempt.
        var after = machine.ExportCheckpoint();
        Assert.True(after.IsSuccess, after.ErrorMessage);
        Assert.Equal(fingerprintBefore, CheckpointFingerprint(after.Value!));
        Assert.Equal(versionBefore, machine.CurrentStateVersion);
    }

    // The owner's requirement 5: the confidence threshold of 0.60 stays bound to the ordinary language pair and
    // does NOT turn into a general ban.
    //
    // Why precisely 0.60. This is the threshold of the share of common significant words between the request and the saved
    // source for the ORDINARY direction English→Russian, when the parse has not a single
    // known semantic concept. In this branch the search has no other support except
    // the match of the words: the structure "subject-predicate-object" does not by itself say that
    // two phrases are about one and the same thing. Below 0.60 a learned answer about one object began to answer
    // a question about another object. Where the parse DOES have known semantic concepts,
    // there is support, and the already permitted floor of 0.0 is preserved: this threshold is not a global one.
    //
    // What is checked here. A foreign provenance in a key has no right to open the branch without a
    // threshold. On the former logic the executor looked for the substring "|PAIR:" in the working key and led
    // such a row into the branch with the floor of 0.0, that is, a foreign pair number in fact cancelled the threshold.
    // THE ORDER OF THE CHECK IS FIXED (a finding of the audit on my own work). Formerly this check at once
    // asserted "there is no answer from the memory" on an input below the threshold. Such an assertion passes also when
    // there was NO candidate in the memory AT ALL: there is nothing to compare with, and a green result proves
    // nothing. Now the check first PROVES that the candidate exists and is reachable by an ordinary
    // reading, and only then shows that below the threshold it is rejected.
    [Fact]
    public void ForeignProvenanceInTheKey_DoesNotLiftTheOrdinaryEnRuSourceFloor()
    {
        // The common memory of nearest neighbours: exactly one learned lesson.
        const string learnedAnswer = "другой выученный ответ";
        var store = new TranslationKnnStore();
        store.AddPair("SVO|UNKNOWN", "alpha beta omega", learnedAnswer);

        // The executor of the ordinary direction English→Russian.
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);
        var observations = new List<(IReadOnlyList<(string Source, string Target)> Candidates, double Floor)>();
        executor.BeforeKnnSourceFloor = (candidates, floor) => observations.Add((candidates, floor));

        // STEP 1: EXISTENCE AND REACHABILITY. A request with a full match of the significant words:
        // the share of common words equals one, the threshold is passed. If there is no answer here, then the candidate
        // was not in the memory or is unreachable by this path, and then step 2 checks nothing.
        var reachable = executor.Execute(
            SequenceWithoutKnownConcepts("alpha beta", "SVO|UNKNOWN|PAIR:P-FOREIGN"),
            "general");
        Assert.Equal(learnedAnswer, reachable.Text);
        Assert.Equal("executor-en_ru-ordinary-source-knn", reachable.AdapterId);
        Assert.Single(observations);
        Assert.Equal(("alpha beta omega", learnedAnswer), Assert.Single(observations[0].Candidates));
        Assert.Equal(0.60, observations[0].Floor);

        // STEP 2: THE THRESHOLD. The same lesson, the same kind of parse, but the share of common significant words is 0.40:
        // this is above the admission threshold of the cascade itself (0.35) and below the threshold of the ordinary direction
        // (0.60). So what rejects is precisely the threshold of the direction and neither the emptiness of the set nor the cascade.
        //
        // WHERE EXACTLY IT REJECTS HAS CHANGED TOGETHER WITH THE ORDER OF THE ADMISSION. Formerly the threshold
        // of the direction stood AFTER the cascade, and the observation below saw an entry that the threshold
        // had not yet looked at. The assigned remainder moved the full admission, including this threshold,
        // INSIDE the level, before the limit on the number of neighbours. So the entry is rejected earlier, and
        // the observation sees an empty set. The VALUE of the threshold itself did not change: it is still
        // 0.60 and still belongs to the ordinary direction, which is what is checked by the line
        // about the floor below. The check is kept from being empty by STEP 1: it has already proven that the entry is
        // in the memory and reachable by an ordinary reading, so an empty set here means
        // "the threshold rejected the only candidate" and not "there was no candidate".
        var belowFloor = executor.Execute(
            SequenceWithoutKnownConcepts("alpha beta gamma delta epsilon", "SVO|UNKNOWN|PAIR:P-FOREIGN"),
            "general");
        Assert.NotEqual(learnedAnswer, belowFloor.Text);
        Assert.Equal("executor-en_ru-fallback", belowFloor.AdapterId);
        Assert.Equal(2, observations.Count);
        Assert.Empty(observations[1].Candidates);
        Assert.Equal(0.60, observations[1].Floor);
        _output.WriteLine(JsonSerializer.Serialize(new
        {
            stage = "candidate_refused_at_admission_by_direction_floor",
            candidate_count = observations[1].Candidates.Count,
            floor = observations[1].Floor, positive = reachable.Text, negative = belowFloor.Text
        }));

        // A foreign number of a training pair stood in the working key on BOTH steps and on neither of them
        // cancelled the threshold: the branch is chosen by the semantic concepts of the parse and not by the provenance.
        // There is deliberately no assertion about this here: it is carried by the two steps above themselves, while a comparison
        // of a literal with a literal would prove nothing.
    }

    // The requirement of the audit: the declared form of a key must correspond to the data.
    //
    // Formerly the key form field had the default value "canonical", and a row with an OLD
    // key carrying a provenance segment was silently marked canonical. This is a lie about the data:
    // the loader would consider such a row already migrated. Neither an auxiliary calculator nor the new
    // field of the record by itself is a migration.
    [Fact]
    public async Task RowClaimingCanonicalFormWhileCarryingProvenance_IsRefusedWithBothValuesNamed()
    {
        var machine = new TranslationMachine();

        // The fingerprint of the state BEFORE the attempt: the state after the refusal is compared with it.
        var before = machine.ExportCheckpoint();
        Assert.True(before.IsSuccess, before.ErrorMessage);
        var fingerprintBefore = CheckpointFingerprint(before.Value!);

        // The row lies about itself: the key carries a provenance segment, while the form is declared canonical.
        var lyingRow = TokenizerRow("P106-TAIL-lie", "SVO|VALIDATE_CHECK|PAIR:P106-TAIL-lie", SentencePattern.SVO)
            with { KeySchemaVersion = TranslationSemanticKey.SchemaVersion };

        var train = await machine.TrainStructuredBatchAsync(new TranslationLearningBatch(
            BatchId: "P106-TAIL-schema-lie-v1",
            DomainTag: TranslationMachine.DomainTag,
            Examples: [lyingRow],
            SourceIds: ["simulation"]));

        // A refusal and neither an exception nor a silent acceptance.
        Assert.False(train.IsSuccess);
        Assert.Equal("BATCH_ROW_KEY_SCHEMA_VERSION_MISMATCH", train.ErrorCode);
        // The reason names BOTH quantities: the declared form and the one derived from the key itself.
        Assert.Contains(TranslationSemanticKey.SchemaVersion.ToString(), train.ErrorMessage);
        Assert.Contains(TranslationSemanticKey.LegacySchemaVersion.ToString(), train.ErrorMessage);

        // There was no publication: the translator's whole state is the same as before the attempt.
        var after = machine.ExportCheckpoint();
        Assert.True(after.IsSuccess, after.ErrorMessage);
        Assert.Equal(fingerprintBefore, CheckpointFingerprint(after.Value!));
    }

    // The former contract of the writers does not break: a row that does NOT name the key form passes,
    // and its form is derived from the content of the key.
    [Fact]
    public void RowThatDoesNotStateItsKeyForm_HasTheFormDerivedFromTheKeyItself()
    {
        // A key of the former form: a provenance segment is inside it.
        Assert.Equal(
            TranslationSemanticKey.LegacySchemaVersion,
            TranslationSemanticKey.DeriveSchemaVersion("SVO|VALIDATE_CHECK|PAIR:P-X"));

        // A canonical key: there is no provenance segment.
        Assert.Equal(
            TranslationSemanticKey.SchemaVersion,
            TranslationSemanticKey.DeriveSchemaVersion("SVO|VALIDATE_CHECK|RULE:TENSE_PAST"));

        // A row of the real batch constructor names the form itself, and it matches the derived one.
        var lesson = TokenizerLessonOf(BuildPairModeBatch());
        Assert.Equal(
            TranslationSemanticKey.DeriveSchemaVersion(lesson.SemanticSignature),
            lesson.KeySchemaVersion);
    }

    // The owner's requirement 6: after the migration a negative translation without the mandatory term
    // is still rejected.
    //
    // The quality verifier writes its requirements by the training key and reads by the runtime
    // key. On the former logic the key of the record carries a pair number, the key of the reading does not carry it,
    // so the requirement was NEVER found and a bad translation passed the check.
    [Fact]
    public void RequiredTermOfTheVerifier_IsFoundByTheRuntimeKeyAndRejectsTheBadTranslation()
    {
        // The canonical key: it is the key of the reading.
        const string canonicalKey = "SVO|VALIDATE_CHECK|DATA_ENTITY";

        var verifier = new QualityVerifierUnit();
        // A lesson of the former form: the requirement is recorded by a key WITH a pair number.
        verifier.TrainOnExample(VerifierRow(
            "P106-TAIL-v01",
            canonicalKey + "|PAIR:P106-TAIL-v01",
            requiredTerm: "thread"));

        // The runtime parse: without a list of words, so that exactly one branch of the
        // verifier fires, the requirement by key and not the one by the source marker word.
        var runtimeTokens = EmptyTokenSequenceWithKey(canonicalKey);

        // A bad translation: it does not have the mandatory term.
        var bad = verifier.Verify("some unrelated answer", runtimeTokens);
        Assert.False(bad.Pass);
        Assert.Contains(bad.Issues, issue => issue.Contains("thread", StringComparison.Ordinal));

        // A good translation: the mandatory term is in place, there are no issues.
        var good = verifier.Verify("start the thread now", runtimeTokens);
        Assert.True(good.Pass, string.Join("; ", good.Issues));

        // In this separate lesson the map of rules is really non-empty. We carry its
        // artificial old form over into a new verifier without a second training.
        var savedVerifier = verifier.ExportCheckpoint();
        var savedRule = Assert.Single(savedVerifier.RequiredTermsBySignature);
        Assert.Equal(canonicalKey, savedRule.Key);
        Assert.Contains("thread", savedRule.Values);
        var restoredVerifier = new QualityVerifierUnit();
        restoredVerifier.ImportCheckpoint(savedVerifier with
        {
            RequiredTermsBySignature = [savedRule with { Key = canonicalKey + "|PAIR:Q02-legacy-verifier" }]
        });
        var restoredRule = Assert.Single(restoredVerifier.ExportCheckpoint().RequiredTermsBySignature);
        Assert.Equal(canonicalKey, restoredRule.Key);
        Assert.Contains("thread", restoredRule.Values);

        var restoredBad = restoredVerifier.Verify("some unrelated answer", runtimeTokens);
        Assert.False(restoredBad.Pass);
        Assert.Contains(restoredBad.Issues, issue => issue.Contains("thread", StringComparison.Ordinal));
        var restoredGood = restoredVerifier.Verify("start the thread now", runtimeTokens);
        Assert.True(restoredGood.Pass, string.Join("; ", restoredGood.Issues));
        _output.WriteLine(JsonSerializer.Serialize(new
        {
            stage = "nonempty_legacy_verifier_import", restored_key = restoredRule.Key,
            required = restoredRule.Values, writer_bad_pass = bad.Pass, writer_good_pass = good.Pass,
            restored_bad_pass = restoredBad.Pass, restored_good_pass = restoredGood.Pass
        }));
    }

    // ── Common builders of training rows and parses ────────────────────────────────

    // TokenizerRow assembles one training row of the semantic parser with a given key of the former
    // form: the pair number stands inside the key, so the key form is named by the former version.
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

    // VerifierRow assembles one training row of the quality verifier that really
    // writes a requirement by key: the reason does not have the words "translated quality marker", while the key carries
    // a known semantic concept, so both conditions of the product trainer are fulfilled.
    private static TranslationLearningExample VerifierRow(
        string pairId,
        string legacyKey,
        string requiredTerm)
        => new(
            ExampleId: pairId + ":verifier",
            UnitId: TranslationUnitIds.QualityVerifier,
            FlowId: "ru-en-general",
            InputJson: JsonSerializer.Serialize(
                new VerifierInput("Он проверил файл", "some unrelated answer"), JsonOptions),
            ChosenOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(
                    0.42,
                    [$"expected '{requiredTerm}' for signature {legacyKey}"],
                    false,
                    "start the thread now"),
                JsonOptions),
            RejectedOutputJson: JsonSerializer.Serialize(
                new VerifierOutput(0.91, [], true, null), JsonOptions),
            RejectedType: "missing_required_term",
            SemanticSignature: legacyKey,
            SourceId: "simulation",
            HeldOut: false,
            PairId: pairId,
            KeySchemaVersion: TranslationSemanticKey.LegacySchemaVersion);

    // SequenceWithoutKnownConcepts builds a parse in which there is NOT a single known semantic
    // concept: it is precisely such a parse that must fall under the threshold of the ordinary direction.
    private static SemanticTokenSequence SequenceWithoutKnownConcepts(
        string sourceText,
        string signature)
    {
        // The words of the source become tokens without a known concept and without a special role.
        var tokens = sourceText
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => new SemanticToken(
                Word: word,
                Lemma: word,
                Pos: TranslationPos.NOUN,
                Role: "DIRECT_OBJ",
                Concept: SemanticConcept.UNKNOWN))
            .ToArray();

        return new SemanticTokenSequence(
            Pattern: SentencePattern.SVO,
            Tokens: tokens,
            PosBigrams: [],
            Signature: signature,
            // The prefix and the structural addresses are deliberately unique: the answer must come or not
            // come by the FULL address and not through a wider step of the cascade.
            PrefixSignature: "SVO|PREFIX-NOT-STORED",
            StructureSignature: "SVO|STRUCTURE-NOT-STORED",
            RuleTags: []);
    }

    // EmptyTokenSequenceWithKey builds a parse with a given key and WITHOUT words: this way the quality
    // verifier's branch of the source marker word stays silent and exactly the branch of the key works.
    private static SemanticTokenSequence EmptyTokenSequenceWithKey(string signature)
        => new(
            Pattern: SentencePattern.SVO,
            Tokens: [],
            PosBigrams: [],
            Signature: signature,
            PrefixSignature: signature,
            StructureSignature: signature,
            RuleTags: []);

    // ── Group 3: the restored consumer answers itself ─────────────────────
    //
    // WHAT IS FIXED IN THE CONTRACT OF ACCEPTANCE on 2 November 2026 (the repair "the restoration test reads
    // a third, newly trained object"; the human name of the item is "fix the proof of the
    // restoration", item M03c of the targeted plan).
    //
    // What made the former contract unfit. The former check imported the state into the target
    // machine, read its repeated export back, and then created a THIRD parser,
    // trained it anew with the same lesson and checked the answer of THIS NEW object. In this
    // way it is impossible to prove that the loaded machine applies the restored
    // state: a newly trained object would answer exactly the same with a completely
    // broken load too. The third object proved the training and not the restoration.
    //
    // What became the contract. A real chain: train the source, save, create a NEW
    // target machine, load the state into it, take the orchestrator PRECISELY FROM IT and ask
    // the request by the ordinary product road. In this reading arm there are zero trainings and zero
    // updates: the identity of the state before and after the reading is compared whole. What answers
    // is the loaded machine and not a freshly trained double.
    //
    // The discriminating example. The text of the example by itself proves nothing, so
    // a fresh untrained machine stands next to it on the same request: it must answer
    // differently. Without this comparison the check would pass on rules too, without any load.
    //
    // The fresh negative control CorruptingRestoredAnswerMap_BreaksLearnedAnswer
    // changes one used cell of the map and repeats the ordinary request to the same machine.
    // The historical separate broken-reader does not count as a new execution here.
    //
    // WHAT CHANGED on 2 November 2026 in this group. A single requirement is removed:
    // "the saved signature must carry the number of the training pair". It fixed the very
    // defect that the migration repairs. The rest of the group did not change: both checks
    // must stay green after the migration too, because the answer here comes by the early
    // exact path by the address "topic plus source", and the migration does not affect this address.

    // The answer that the source is trained for: it is what must come from the loaded machine.
    private const string TrainedTargetText = "He checked the file";

    // The name of the cascade branch that must answer this example in the loaded machine.
    // The value is not guessed: it is taken from an actual run and fixed, so that
    // switching off precisely this restored map brings down the behavioural check.
    private const string ExpectedAnsweringAdapterId = "executor-ru_en-exact-source";

    // A request by the ordinary product road: the same fields that the domain itself uses.
    private static LogicalOrchestratorRequest TranslationRequest(string userRequest) => new(
        RunId: "P106-TAIL-restore-" + Guid.NewGuid().ToString("N"),
        ScenarioId: TranslationRoutingFlow.ScenarioId,
        UserRequest: userRequest,
        Flags: new LogicalExecutionFlags(),
        Metadata: new Dictionary<string, object>
        {
            ["source_language"] = "ru",
            ["target_language"] = "en",
            ["topic_domain"] = "general"
        });

    // The fingerprint of the whole saved state: it is needed to prove zero trainings and
    // updates in the reading arm. The state is compared whole and not one record.
    //
    // The time of writing the file is EXCLUDED from the fingerprint deliberately. The field `ExportedAtUtc` is,
    // by its own description, "the wall clock at the moment of writing the file", that is, not a
    // trained state: two exports of one and the same state always differ in
    // it. This is measured on a mistake of our own: the first variant of the fingerprint compared the
    // clock and failed on a difference in milliseconds, saying nothing about the state. The instrument
    // is corrected, the expectation is not weakened: all the rest of the state is compared exactly.
    private static string CheckpointFingerprint(TranslationMachineCheckpoint checkpoint)
        => JsonSerializer.Serialize(
            checkpoint with { ExportedAtUtc = DateTimeOffset.UnixEpoch },
            JsonOptions);

    // Asks the machine a request through its own orchestrator and returns the result.
    private static async Task<LogicalOrchestratorResult> AskThroughOrdinaryPath(
        TranslationMachine machine,
        string userRequest)
    {
        // The orchestrator is taken PRECISELY FROM THIS machine: this is the link under check.
        var orchestrator = await machine.GetOrchestratorAsync();
        Assert.True(orchestrator.IsSuccess, orchestrator.ErrorMessage);

        // An ordinary request by the domain's ordinary road.
        var answer = await orchestrator.Value!.RunAsync(TranslationRequest(userRequest));
        Assert.True(answer.IsSuccess, answer.ErrorMessage);

        return answer.Value!;
    }

    // THE CHECK OF THE SCHEMA, deliberately separated from the check of the behaviour (a finding of the audit on my own
    // work). Formerly this assertion stood inside the behavioural check and stopped it
    // before it came to the restored reader. Now a failure of the schema does not hide
    // the behaviour, and a failure of the behaviour does not hide the schema: these are two independent checks.
    [Fact]
    public async Task ImportedCheckpoint_StoresTheLessonUnderACanonicalKeyWithoutProvenance()
    {
        var source = new TranslationMachine();
        var train = await source.TrainStructuredBatchAsync(BuildPairModeBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var export = source.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);

        var target = new TranslationMachine();
        var import = target.ImportCheckpoint(export.Value!);
        Assert.True(import.IsSuccess, import.ErrorMessage);

        var reloaded = target.ExportCheckpoint();
        Assert.True(reloaded.IsSuccess, reloaded.ErrorMessage);

        // The record of the lesson is looked for at the former address, the training text with the spaces collapsed.
        var storedAfterImport = reloaded.Value!.SemanticTokenizer.SignatureCorrections
            .Single(entry => string.Equals(
                entry.NormalizedRawText, TrainedSourceText, StringComparison.OrdinalIgnoreCase));

        // The key of the record is the former one: the migration does not change the address of the lesson.
        Assert.Equal(TrainedSourceText, storedAfterImport.NormalizedRawText);
        // The saved signature of the lesson does not carry a provenance: that lives in a separate field.
        Assert.DoesNotContain("PAIR:", storedAfterImport.TokenizerSignature);
        // The writer's legitimate grammatical tag is preserved meanwhile: it is not a provenance.
        Assert.Contains("RULE:TENSE=PAST", storedAfterImport.TokenizerSignature);
    }

    [Fact]
    public async Task ImportedCheckpointReExportsExactlyWhatWasSaved()
    {
        // The side of the STORAGE, deliberately separated from the side of the BEHAVIOUR. This check
        // says only one thing: the load neither loses nor changes the saved bytes
        // of the state. It must stay green also when the application of the
        // loaded map is switched off: it is precisely by this that it proves that the neighbouring
        // behavioural check looks at the behaviour and not at the storage.
        var source = new TranslationMachine();
        var train = await source.TrainStructuredBatchAsync(BuildPairModeBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var export = source.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);

        var target = new TranslationMachine();
        var import = target.ImportCheckpoint(export.Value!);
        Assert.True(import.IsSuccess, import.ErrorMessage);

        var reloaded = target.ExportCheckpoint();
        Assert.True(reloaded.IsSuccess, reloaded.ErrorMessage);

        // The fingerprint of the repeated export matches the fingerprint of the saved state.
        Assert.Equal(
            CheckpointFingerprint(export.Value!),
            CheckpointFingerprint(reloaded.Value!));
    }

    [Fact]
    public async Task SavedLesson_SurvivesCheckpointRoundTrip_AndIsAnsweredByTheLoadedMachineItself()
    {
        // The source is trained by the product machine and saved.
        var source = new TranslationMachine();
        var train = await source.TrainStructuredBatchAsync(BuildPairModeBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);

        var export = source.ExportCheckpoint();
        Assert.True(export.IsSuccess, export.ErrorMessage);

        // A NEW target machine: it was not trained on anything and knows everything only from the load.
        var target = new TranslationMachine();
        var import = target.ImportCheckpoint(export.Value!);
        Assert.True(import.IsSuccess, import.ErrorMessage);

        // The side of the storage is NOT asserted here. The check of the schema lives in a separate method
        // below, and this is why: an assertion about the form of the saved signature placed here
        // would stop this method BEFORE the restored reader is accessed, and the behaviour
        // of the loaded object would stay unchecked. The audit found this mistake in my own work.
        // The former indivisible check does not prove the new one: the schema and the behaviour are two independent
        // checks, and a failure of one has no right to hide the other.
        var reloaded = target.ExportCheckpoint();
        Assert.True(reloaded.IsSuccess, reloaded.ErrorMessage);

        // The fingerprint of the state BEFORE the reading: the state after the answer is compared with it.
        var fingerprintBeforeRead = CheckpointFingerprint(reloaded.Value!);

        // THE MAIN THING: the loaded machine itself answers, through its own orchestrator, without training.
        var answer = await AskThroughOrdinaryPath(target, TrainedSourceText);

        // The answer came from the restored lesson and not from rules.
        Assert.Equal(TrainedTargetText, answer.FinalHumanResult);
        // The outcome of the ordinary path is "translated" and not a low confidence.
        Assert.Equal("TRANSLATED", answer.OverallVerdict);
        // The answer was given PRECISELY by the restored map for which this example is
        // meant and not by some other branch of the cascade with the same text. The exact name
        // of the branch is mandatory here: without it the negative control does not bite;
        // this is measured on a mistake of our own, when a check with a common beginning of the name
        // passed with the map switched off too, because the answer came from another branch.
        Assert.Equal(ExpectedAnsweringAdapterId, answer.FlowResult.Metrics["adapter_id"]);
        // The confidence is a real finite number and not an omission of the field.
        Assert.True(
            double.TryParse(
                answer.FlowResult.Metrics["confidence"],
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var confidence) && double.IsFinite(confidence),
            "уверенность обычного пути не является конечным числом");

        // THE DISCRIMINATING EXAMPLE: on the same request a fresh untrained machine must
        // answer differently. Otherwise the check would pass on rules too, without any load.
        var fresh = await AskThroughOrdinaryPath(new TranslationMachine(), TrainedSourceText);
        Assert.NotEqual(TrainedTargetText, fresh.FinalHumanResult);

        // ZERO trainings and updates in the reading arm: the whole state is the very same.
        var afterRead = target.ExportCheckpoint();
        Assert.True(afterRead.IsSuccess, afterRead.ErrorMessage);
        Assert.Equal(fingerprintBeforeRead, CheckpointFingerprint(afterRead.Value!));
    }

    [Fact]
    public async Task UnknownKeySchema_IsRejectedBeforeAnyPublication()
    {
        var machine = new TranslationMachine();
        var before = machine.ExportCheckpoint();
        Assert.True(before.IsSuccess, before.ErrorMessage);
        var versionBefore = machine.CurrentStateVersion;
        var row = TokenizerRow("Q02-unknown", "SVO|VALIDATE_CHECK", SentencePattern.SVO)
            with { KeySchemaVersion = 999 };

        var result = await machine.TrainStructuredBatchAsync(new TranslationLearningBatch(
            "Q02-unknown-schema", TranslationMachine.DomainTag, [row], ["simulation"]));

        Assert.False(result.IsSuccess);
        Assert.Equal("BATCH_ROW_KEY_SCHEMA_VERSION_MISMATCH", result.ErrorCode);
        Assert.Contains("999", result.ErrorMessage);
        Assert.Contains("2", result.ErrorMessage);
        var after = machine.ExportCheckpoint();
        Assert.True(after.IsSuccess, after.ErrorMessage);
        Assert.Equal(CheckpointFingerprint(before.Value!), CheckpointFingerprint(after.Value!));
        Assert.Equal(versionBefore, machine.CurrentStateVersion);
    }

    [Fact]
    public async Task LegacyCheckpoint_WithPairSegments_LoadsAndAnswersThroughTarget()
    {
        var source = new TranslationMachine();
        var train = await source.TrainStructuredBatchAsync(BuildPairModeBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);
        var exported = source.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        var saved = exported.Value!;

        // The artificial old form of ONLY the semantic keys, not a historical artifact.
        // The topic of the exact memory is not lost: TopicSourceMap and its version 2 stay the former ones.
        static string OldKey(string key) => key + "|PAIR:Q02-legacy";
        var legacy = saved with
        {
            KnnStore = saved.KnnStore with
            {
                Entries = saved.KnnStore.Entries.Select(entry => entry with
                    { Signature = OldKey(entry.Signature) }).ToArray()
            },
            SemanticTokenizer = saved.SemanticTokenizer with
            {
                PatternCorrections = saved.SemanticTokenizer.PatternCorrections.Select(entry => entry with
                    { Signature = OldKey(entry.Signature) }).ToArray(),
                SignatureCorrections = saved.SemanticTokenizer.SignatureCorrections.Select(entry => entry with
                    { TokenizerSignature = OldKey(entry.TokenizerSignature) }).ToArray()
            }
        };
        Assert.NotEmpty(legacy.KnnStore.Entries);
        Assert.NotEmpty(legacy.SemanticTokenizer.PatternCorrections);
        Assert.NotEmpty(legacy.SemanticTokenizer.SignatureCorrections);
        // The general-builder marker does not create a signature rule: its legacy import
        // is checked by the non-empty separate RequiredTermOfTheVerifier above.
        Assert.Empty(legacy.QualityVerifier.RequiredTermsBySignature);
        Assert.All(legacy.KnnStore.Entries, entry => Assert.Contains("PAIR:Q02-legacy", entry.Signature));
        Assert.All(legacy.SemanticTokenizer.PatternCorrections,
            entry => Assert.Contains("PAIR:Q02-legacy", entry.Signature));
        Assert.All(legacy.SemanticTokenizer.SignatureCorrections,
            entry => Assert.Contains("PAIR:Q02-legacy", entry.TokenizerSignature));
        var target = new TranslationMachine();
        var imported = target.ImportCheckpoint(legacy);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        var restored = target.ExportCheckpoint();
        Assert.True(restored.IsSuccess, restored.ErrorMessage);
        Assert.Equal(CheckpointFingerprint(saved), CheckpointFingerprint(restored.Value!));

        var versionBeforeRead = target.CurrentStateVersion;
        var answer = await AskThroughOrdinaryPath(target, TrainedSourceText);
        Assert.Equal(TrainedTargetText, answer.FinalHumanResult);
        Assert.Equal("TRANSLATED", answer.OverallVerdict);
        Assert.Equal(ExpectedAnsweringAdapterId, answer.FlowResult.Metrics["adapter_id"]);
        Assert.Equal(versionBeforeRead, target.CurrentStateVersion);
        Assert.Equal(CheckpointFingerprint(restored.Value!), CheckpointFingerprint(target.ExportCheckpoint().Value!));
        _output.WriteLine(JsonSerializer.Serialize(new
        {
            stage = "synthetic_legacy_semantic_keys_import", target_answer = answer.FinalHumanResult,
            adapter = answer.FlowResult.Metrics["adapter_id"], target_training_calls = "absent_in_test_source",
            knn_entries = legacy.KnnStore.Entries.Count
        }));
    }

    [Fact]
    public void KnownSemanticCandidate_RetainsLawfulZeroSourceFloor()
    {
        const string learnedAnswer = "другой выученный ответ";
        var store = new TranslationKnnStore();
        store.AddPair("SVO|UNKNOWN", "alpha beta omega", learnedAnswer);
        var executor = new ExecutorUnit(TranslationDirection.EN_RU, store);
        var observations = new List<(IReadOnlyList<(string Source, string Target)> Candidates, double Floor)>();
        executor.BeforeKnnSourceFloor = (candidates, floor) => observations.Add((candidates, floor));
        var tokens = SequenceWithoutKnownConcepts(
            "alpha beta gamma delta epsilon", "SVO|UNKNOWN|PAIR:Q02-semantic");
        // The share of common words 2/5=0.40 passes the cascade's 0.35 but not the ordinary floor of 0.60.
        // One known concept chooses the legitimate semantic branch with the floor of 0.
        tokens = tokens with { Tokens = tokens.Tokens.Select((token, index) => index == 0
            ? token with { Concept = SemanticConcept.DATA_ENTITY } : token).ToArray() };

        var answer = executor.Execute(tokens, "general");

        var observation = Assert.Single(observations);
        Assert.Equal(("alpha beta omega", learnedAnswer), Assert.Single(observation.Candidates));
        Assert.Equal(0.0, observation.Floor);
        Assert.Equal(learnedAnswer, answer.Text);
        Assert.Equal("executor-en_ru-knn", answer.AdapterId);
        _output.WriteLine(JsonSerializer.Serialize(new
        {
            stage = "known_semantic_candidate_before_floor", candidate_count = observation.Candidates.Count,
            source = observation.Candidates[0].Source, target = observation.Candidates[0].Target,
            floor = observation.Floor, answer = answer.Text
        }));
    }

    [Fact]
    public async Task CorruptingRestoredAnswerMap_BreaksLearnedAnswer()
    {
        var source = new TranslationMachine();
        var train = await source.TrainStructuredBatchAsync(BuildPairModeBatch());
        Assert.True(train.IsSuccess, train.ErrorMessage);
        var exported = source.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        var saved = exported.Value!;
        var target = new TranslationMachine();
        var imported = target.ImportCheckpoint(saved);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);

        var before = await AskThroughOrdinaryPath(target, TrainedSourceText);
        Assert.Equal(TrainedTargetText, before.FinalHumanResult);
        Assert.Equal("TRANSLATED", before.OverallVerdict);
        Assert.Equal(ExpectedAnsweringAdapterId, before.FlowResult.Metrics["adapter_id"]);

        // Exactly the Target of the used cell is changed and not the gold, the schema, the topic or the source.
        // A repeated Import publishes this map in THE SAME target machine without Train.
        const string corruptAnswer = "She checked the file";
        var executor = saved.Executors.Single(entry => entry.Direction == TranslationDirection.RU_EN);
        var cell = Assert.Single(executor.TopicSourceMap!);
        Assert.Equal(TrainedTargetText, cell.Target);
        var corruptExecutor = executor with { TopicSourceMap = [cell with { Target = corruptAnswer }] };
        var corrupt = saved with { Executors = saved.Executors.Select(entry =>
            entry.Direction == TranslationDirection.RU_EN ? corruptExecutor : entry).ToArray() };
        Assert.Equal(CheckpointFingerprint(saved), CheckpointFingerprint(corrupt with
            { Executors = corrupt.Executors.Select(entry => entry.Direction == TranslationDirection.RU_EN
                ? executor : entry).ToArray() }));
        var corruptedImport = target.ImportCheckpoint(corrupt);
        Assert.True(corruptedImport.IsSuccess, corruptedImport.ErrorMessage);
        var versionBeforeRead = target.CurrentStateVersion;

        var after = await AskThroughOrdinaryPath(target, TrainedSourceText);
        Assert.Equal("TRANSLATED", after.OverallVerdict);
        Assert.Equal(ExpectedAnsweringAdapterId, after.FlowResult.Metrics["adapter_id"]);
        Assert.Equal(corruptAnswer, after.FinalHumanResult);
        Assert.NotEqual(TrainedTargetText, after.FinalHumanResult);
        Assert.Equal(versionBeforeRead, target.CurrentStateVersion);
        Assert.Equal(CheckpointFingerprint(corrupt), CheckpointFingerprint(target.ExportCheckpoint().Value!));
        Assert.Equal(CheckpointFingerprint(saved), CheckpointFingerprint(source.ExportCheckpoint().Value!));
        _output.WriteLine(JsonSerializer.Serialize(new
        {
            stage = "restored_topic_source_map_consumer", before = before.FinalHumanResult,
            after = after.FinalHumanResult, gold = TrainedTargetText,
            before_adapter = before.FlowResult.Metrics["adapter_id"],
            after_adapter = after.FlowResult.Metrics["adapter_id"], changed_field = "RU_EN.TopicSourceMap[0].Target"
        }));
    }
}
