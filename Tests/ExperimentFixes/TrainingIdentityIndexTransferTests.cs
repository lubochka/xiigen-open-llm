// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Text.Json;
using System.Text.Json.Serialization;
using TranslationDomain;
using Xunit;

// THE TRANSFER of row 42 of the transfer queue, work identifier FIX-IDX, the card
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments/
// 52-translation-training-identity-index.md.
//
// WHAT EXACTLY IS TRANSFERRED, IN HUMAN TERMS. Inside the real training of a batch the translation machine
// keeps a journal of training identities: "such an example has already been taught by such a unit". Formerly for each
// lesson of the batch it looked through this whole journal in order to understand whether the pair
// "example identity + unit identity" is recorded. Now next to the working copy of the journal there lives
// a local set of the same pairs, and the answer is taken from the set in one access.
//
// WHAT THESE CHECKS PROVE. Only BEHAVIOURAL EQUIVALENCE and the preservation of the
// invariants: the same journal, the same order of first appearance, the same metadata of the first
// record, the same case sensitivity, the same preservation of old duplicates on a restore and
// the same atomicity of the publication when a row of the batch is refused.
//
// WHAT THESE CHECKS DO NOT PROVE. The speed is NOT measured here by a single line. The numbers
// of the original experiment (training 22.2294 → 19.2621 ms) were obtained once in a fixed order
// on another test bench and have no relation to these checks. Next to that gain in time
// the experiment has worsenings in memory: +8 200 bytes on training, +38 952 bytes on a
// restore, +528 384 bytes of the peak. It is forbidden to call this change a saving of memory.
public sealed class TrainingIdentityIndexTransferTests
{
    // The topic of the lesson: technical, as in the panel of the card.
    private const string Topic = "technical";

    // The source language of the lessons: English.
    private const string SourceLanguage = "en";

    // The recipient unit of the lessons: the executor of the direction from English to Russian.
    private static readonly string ExecutorUnit = TranslationUnitIds.ExecutorEnRu;

    // The settings of writing the training texts: enumerations are written as words.
    private static readonly JsonSerializerOptions LessonJson = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // CHECK 1. A familiar pair is trained AGAIN, while the first identity record stays the
    // first one together with its original metadata.
    //
    // Why this check is needed. The most dangerous error of the transfer is to move the question "is the pair already
    // recorded?" ABOVE the training call and to skip a familiar lesson whole. Outwardly the journal would
    // look right then, while the training would silently stop happening. Here a familiar
    // lesson is presented a second time with ANOTHER translation, and the executor's memory must
    // show the new translation.
    [Fact]
    public async Task KnownPairIsStillTrainedWhileItsFirstIdentityRecordKeepsOriginalMetadata()
    {
        // A fresh translation machine without a trained state.
        var machine = new TranslationMachine();

        // The source text of the lesson that will be presented twice.
        const string source = "open file";

        // The first learned translation of this text.
        const string firstTarget = "открой файл";

        // A second, DIFFERENT translation of the same text: it is what shows whether the training took place.
        const string secondTarget = "открой документ";

        // The first presentation of the lesson by a separate batch with its own provenance.
        var firstBatch = BuildBatch(
            "FIX-IDX-first",
            "fix-idx-source-first",
            BuildLesson("lesson-open-file", source, firstTarget, "fix-idx-source-first"));

        // The batch must be applied: otherwise there is nothing further to check.
        var firstResult = await machine.TrainStructuredBatchAsync(firstBatch);
        Assert.True(firstResult.IsSuccess, firstResult.ErrorMessage);

        // The state of the neighbour memory right after the first lesson: this is the basis for the comparison.
        var knnAfterFirst = ExportCheckpoint(machine).KnnStore.Entries.Count;

        // The second presentation of THE SAME pair: the example identity and the unit are the same, while the translation,
        // the provenance and the batch are different.
        var secondBatch = BuildBatch(
            "FIX-IDX-second",
            "fix-idx-source-second",
            BuildLesson("lesson-open-file", source, secondTarget, "fix-idx-source-second"));

        // The repeated batch must be applied too: a familiar lesson is not a refusal.
        var secondResult = await machine.TrainStructuredBatchAsync(secondBatch);
        Assert.True(secondResult.IsSuccess, secondResult.ErrorMessage);

        // The state after the repeated lesson is read by one export.
        var checkpoint = ExportCheckpoint(machine);

        // THE FIRST proof that the training took place: the executor's exact memory carries the
        // NEW translation. If the check of the pair had been moved before the training, the old one would have stayed here.
        var executor = SingleExecutor(checkpoint);
        var targets = (executor.TopicSourceMap ?? []).Select(entry => entry.Target).ToArray();
        Assert.Contains(secondTarget, targets);
        Assert.DoesNotContain(firstTarget, targets);

        // THE SECOND proof: the memory of nearest neighbours has grown, because the training
        // of the unit adds the records as a list and does not remove a repeat.
        Assert.True(
            checkpoint.KnnStore.Entries.Count > knnAfterFirst,
            $"Повторный урок не добавил записей памяти соседей: было {knnAfterFirst}, " +
            $"стало {checkpoint.KnnStore.Entries.Count}.");

        // While the journal of identities does NOT receive a repeated record: there is exactly one pair in it.
        var journal = checkpoint.StructuredTrainingIdentities;
        Assert.Single(journal);

        // And this only record is THE FIRST ONE: its provenance and batch stayed the original ones.
        Assert.Equal("lesson-open-file", journal[0].ExampleId);
        Assert.Equal(ExecutorUnit, journal[0].UnitId);
        Assert.Equal("fix-idx-source-first", journal[0].SourceId);
        Assert.Equal("FIX-IDX-first", journal[0].BatchId);
    }

    // CHECK 2. For a sequence of lessons with repeats the journal matches what
    // the former full enumeration gave.
    //
    // The expectation here is not written out by hand but COMPUTED by a separate reference implementation
    // of the former rule "the first appearance of a pair wins". So the check compares two
    // independent implementations of one contract and does not fit the expectation to the product.
    [Fact]
    public async Task JournalOfRepeatedLessonsMatchesFirstAppearanceRuleOfTheOldFullScan()
    {
        // A fresh translation machine.
        var machine = new TranslationMachine();

        // Three batches with deliberate repeats: inside one batch, between batches and
        // a completely new lesson last.
        var batches = new[]
        {
            BuildBatch(
                "FIX-IDX-journal-1",
                "fix-idx-journal-source-1",
                BuildLesson("lesson-save", "save draft", "сохрани черновик", "fix-idx-journal-source-1"),
                BuildLesson("lesson-upload", "upload image", "загрузи картинку", "fix-idx-journal-source-1"),
                // A repeat INSIDE one batch: the pair is already taken by the first row of this same batch.
                BuildLesson("lesson-save", "save draft", "сохрани набросок", "fix-idx-journal-source-1")),
            BuildBatch(
                "FIX-IDX-journal-2",
                "fix-idx-journal-source-2",
                // A repeat BETWEEN batches: the pair is already recorded by a past batch.
                BuildLesson("lesson-upload", "upload image", "загрузи изображение", "fix-idx-journal-source-2"),
                BuildLesson("lesson-archive", "archive log", "заархивируй журнал", "fix-idx-journal-source-2")),
            BuildBatch(
                "FIX-IDX-journal-3",
                "fix-idx-journal-source-3",
                BuildLesson("lesson-download", "download package", "скачай пакет", "fix-idx-journal-source-3"))
        };

        // All three batches are applied in order: there must be no refusal here.
        foreach (var batch in batches)
        {
            var applied = await machine.TrainStructuredBatchAsync(batch);
            Assert.True(applied.IsSuccess, applied.ErrorMessage);
        }

        // The actual exported journal.
        var actual = ExportCheckpoint(machine).StructuredTrainingIdentities;

        // The reference journal of the former rule, computed independently of the product.
        var expected = FirstAppearanceJournal(batches);

        // The number of records matches: the repeats did not double and the new lessons did not disappear.
        Assert.Equal(expected.Count, actual.Count);

        // EVERY record matches whole, in the same export order: the example identity,
        // the provenance of the first row that recorded it, the unit and the batch of the first appearance.
        for (var position = 0; position < expected.Count; position++)
        {
            Assert.Equal(expected[position].ExampleId, actual[position].ExampleId);
            Assert.Equal(expected[position].SourceId, actual[position].SourceId);
            Assert.Equal(expected[position].UnitId, actual[position].UnitId);
            Assert.Equal(expected[position].BatchId, actual[position].BatchId);
        }
    }

    // CHECK 3. Pairs that differ ONLY in the case of the example identity or of the unit
    // identity are considered different pairs.
    //
    // The card forbids lower-casing, normalisation of aliases and a
    // comparison by the digest only. The case of the example identity is checked by training two
    // rows, while the case of the unit identity is checked through a journal restored from a
    // checkpoint: the machine has no unit with another case of the name, and it cannot be presented by training.
    [Fact]
    public async Task PairsDifferingOnlyByLetterCaseAreTreatedAsDifferentPairs()
    {
        // The first part: the case of the EXAMPLE identity.
        var machine = new TranslationMachine();

        // Two rows of one batch that differ only in the case of the example identity.
        var caseBatch = BuildBatch(
            "FIX-IDX-case",
            "fix-idx-case-source",
            BuildLesson("lesson-open", "open file", "открой файл", "fix-idx-case-source"),
            BuildLesson("LESSON-OPEN", "open file", "открой файл", "fix-idx-case-source"));

        // The batch is applied: a different case is legitimate, these are simply two different rows.
        var applied = await machine.TrainStructuredBatchAsync(caseBatch);
        Assert.True(applied.IsSuccess, applied.ErrorMessage);

        // There are TWO records in the journal: a case-sensitive comparison considers these pairs different.
        var journal = ExportCheckpoint(machine).StructuredTrainingIdentities;
        Assert.Equal(2, journal.Count);

        // Both example identities are present verbatim, without any case folding.
        Assert.Contains("lesson-open", journal.Select(identity => identity.ExampleId));
        Assert.Contains("LESSON-OPEN", journal.Select(identity => identity.ExampleId));

        // The second part: the case of the UNIT identity.
        //
        // The journal of the restored machine contains a record of the same pair but with the unit name in
        // another case. If the key were compared without regard to case, this record would suppress
        // the new lesson and the journal would stay with one record.
        var seeded = await MachineWithSeededJournal(
            new TranslationStructuredTrainingIdentityCheckpoint(
                ExampleId: "lesson-open",
                SourceId: "fix-idx-seeded-source",
                UnitId: ExecutorUnit.ToUpperInvariant(),
                BatchId: "FIX-IDX-seeded"));

        // The lesson is presented to the real unit, whose name is written in the ordinary case.
        var seededApplied = await seeded.TrainStructuredBatchAsync(BuildBatch(
            "FIX-IDX-case-unit",
            "fix-idx-case-unit-source",
            BuildLesson("lesson-open", "open file", "открой файл", "fix-idx-case-unit-source")));
        Assert.True(seededApplied.IsSuccess, seededApplied.ErrorMessage);

        // There are now two records: the restored one with the unit name in upper case and a new one with
        // the real unit name.
        var seededJournal = ExportCheckpoint(seeded).StructuredTrainingIdentities;
        Assert.Equal(2, seededJournal.Count);

        // Both unit names are present verbatim.
        Assert.Contains(ExecutorUnit, seededJournal.Select(identity => identity.UnitId));
        Assert.Contains(ExecutorUnit.ToUpperInvariant(), seededJournal.Select(identity => identity.UnitId));
    }

    // CHECK 4. Outdated duplicates of the journal are PRESERVED on a restore.
    //
    // The present scheme allows several records with one pair in a saved journal,
    // for example in states written before the rule of first appearance existed. The load has no
    // right to deduplicate them or to rewrite the metadata: this is someone else's saved
    // data. The restore was not changed by this edit, and the check fixes this.
    [Fact]
    public async Task RestoreKeepsLegacyDuplicateJournalRecordsInsteadOfDeduplicatingThem()
    {
        // Two records of ONE pair with different provenance and different batches.
        var firstDuplicate = new TranslationStructuredTrainingIdentityCheckpoint(
            ExampleId: "lesson-legacy",
            SourceId: "fix-idx-legacy-source-1",
            UnitId: ExecutorUnit,
            BatchId: "FIX-IDX-legacy-1");
        var secondDuplicate = new TranslationStructuredTrainingIdentityCheckpoint(
            ExampleId: "lesson-legacy",
            SourceId: "fix-idx-legacy-source-2",
            UnitId: ExecutorUnit,
            BatchId: "FIX-IDX-legacy-2");

        // A machine restored from a checkpoint with these two records.
        var machine = await MachineWithSeededJournal(firstDuplicate, secondDuplicate);

        // The exported journal of the restored machine.
        var journal = ExportCheckpoint(machine).StructuredTrainingIdentities;

        // Both records are in place: duplicates are not removed on a restore.
        Assert.Equal(2, journal.Count);

        // The metadata of both duplicates is preserved verbatim, not one record is rewritten by the other.
        Assert.Contains("fix-idx-legacy-source-1", journal.Select(identity => identity.SourceId));
        Assert.Contains("fix-idx-legacy-source-2", journal.Select(identity => identity.SourceId));
        Assert.Contains("FIX-IDX-legacy-1", journal.Select(identity => identity.BatchId));
        Assert.Contains("FIX-IDX-legacy-2", journal.Select(identity => identity.BatchId));
    }

    // CHECK 5. On a failure of training a row of the batch the journal of the live version does not change by a single
    // record.
    //
    // This is the main invariant of the atomicity of the publication, because of which the set is made LOCAL and
    // not a field of the machine. The batch carries two rows: the first is legitimate and would append an identity,
    // the second carries a number where the unit expects text, and the training of this row fails. The refusal
    // must leave the journal exactly as it was before the batch.
    [Fact]
    public async Task FailedBatchRowLeavesTheLiveJournalWithoutASingleNewRecord()
    {
        // A fresh translation machine.
        var machine = new TranslationMachine();

        // One legitimate lesson, so that the journal is non-empty before the corrupted batch.
        var prepared = await machine.TrainStructuredBatchAsync(BuildBatch(
            "FIX-IDX-atomic-prepare",
            "fix-idx-atomic-source",
            BuildLesson("lesson-prepared", "save draft", "сохрани черновик", "fix-idx-atomic-source")));
        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);

        // The journal BEFORE the corrupted batch: exactly one record of the prepared lesson.
        var journalBefore = ExportCheckpoint(machine).StructuredTrainingIdentities;
        Assert.Single(journalBefore);

        // A row with an unfit field TYPE: the text of the document is read, while the parsing into the typed contract
        // of the unit fails, because a number stands in the place of the source text.
        var brokenLesson = BuildLesson(
            "lesson-broken",
            "upload image",
            "загрузи картинку",
            "fix-idx-atomic-source") with
        {
            InputJson = "{\"SourceText\":123,\"SourceLang\":\"en\",\"TopicDomain\":\"technical\"}"
        };

        // A batch of two rows: the first is legitimate and goes first, the second fails.
        var failing = await machine.TrainStructuredBatchAsync(BuildBatch(
            "FIX-IDX-atomic-fail",
            "fix-idx-atomic-source",
            BuildLesson("lesson-new", "download package", "скачай пакет", "fix-idx-atomic-source"),
            brokenLesson));

        // The batch is rejected whole, and the refusal code is precisely a failure of training a row.
        Assert.False(failing.IsSuccess);
        Assert.Equal("BATCH_ROW_TRAINING_FAILED", failing.ErrorCode);

        // The journal of the live version did not change: it has neither a record of the legitimate row of the same batch nor
        // a record of the row that failed.
        var journalAfter = ExportCheckpoint(machine).StructuredTrainingIdentities;
        Assert.Single(journalAfter);
        Assert.Equal(journalBefore[0].ExampleId, journalAfter[0].ExampleId);
        Assert.Equal(journalBefore[0].SourceId, journalAfter[0].SourceId);
        Assert.Equal(journalBefore[0].BatchId, journalAfter[0].BatchId);
        Assert.DoesNotContain("lesson-new", journalAfter.Select(identity => identity.ExampleId));
        Assert.DoesNotContain("lesson-broken", journalAfter.Select(identity => identity.ExampleId));
    }

    // ── auxiliary constructions ────────────────────────────────────────────────

    // BuildLesson assembles one legitimate training lesson of the executor in the form of the subject domain.
    private static TranslationLearningExample BuildLesson(
        string exampleId,
        string source,
        string target,
        string sourceId)
    {
        // The semantic signature is taken from the real parser and not made up.
        var signature = new TranslationSemanticTokenizer().Tokenize(source, SourceLanguage).Signature;

        // The row is assembled exactly in the form of a training record of the translation domain.
        return new TranslationLearningExample(
            ExampleId: exampleId,
            UnitId: ExecutorUnit,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(source, SourceLanguage, Topic), LessonJson),
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(target, 0.95, null, null), LessonJson),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing translation]", 0.1, null), LessonJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: sourceId,
            HeldOut: false);
    }

    // BuildBatch assembles a training batch from ready lessons.
    private static TranslationLearningBatch BuildBatch(
        string batchId,
        string sourceId,
        params TranslationLearningExample[] examples)
        // The identity of the batch, the subject domain, the lessons themselves and the list of provenances.
        => new(batchId, TranslationMachine.DomainTag, examples, new[] { sourceId });

    // ExportCheckpoint reads the full state of the machine by one export.
    private static TranslationMachineCheckpoint ExportCheckpoint(TranslationMachine machine)
    {
        // The export must take place: otherwise there is nothing to check the state with.
        var exported = machine.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        return exported.Value!;
    }

    // SingleExecutor returns the checkpoint of the executor that the lessons taught.
    private static ExecutorUnitCheckpoint SingleExecutor(TranslationMachineCheckpoint checkpoint)
        // The direction from English to Russian: it is precisely its unit that receives the lessons.
        => checkpoint.Executors.Single(executor => executor.Direction == TranslationDirection.EN_RU);

    // MachineWithSeededJournal creates a machine whose JOURNAL is restored from a checkpoint
    // with the given records. The rest of the state is taken from a real trained machine,
    // so the checkpoint passes the full check of the structure like an ordinary one.
    private static async Task<TranslationMachine> MachineWithSeededJournal(
        params TranslationStructuredTrainingIdentityCheckpoint[] identities)
    {
        // A donor machine with one real lesson: its state is legitimate and complete.
        var donor = new TranslationMachine();
        var trained = await donor.TrainStructuredBatchAsync(BuildBatch(
            "FIX-IDX-seed-donor",
            "fix-idx-seed-donor-source",
            BuildLesson("lesson-seed", "archive log", "заархивируй журнал", "fix-idx-seed-donor-source")));
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The donor's checkpoint with a substituted journal of identities: only the journal is changed.
        var seededCheckpoint = ExportCheckpoint(donor) with { StructuredTrainingIdentities = identities };

        // The receiving machine restores this state by the ordinary load of a record.
        var receiver = new TranslationMachine();
        var imported = receiver.ImportCheckpoint(seededCheckpoint);
        Assert.True(imported.IsSuccess, imported.ErrorMessage);
        return receiver;
    }

    // FirstAppearanceJournal is the REFERENCE implementation of the former journal rule, written
    // independently of the product: a full look-through of the already recorded pairs and appending only
    // the first appearance, then the export order by the example identity and the unit.
    //
    // THE BOUNDARIES of this reference implementation are stated directly so that it is not reused
    // wrongly. It is a double of the product ONLY for the data of the check that calls it, and it
    // is NOT a general double of training a batch, for two reasons.
    // The first: it does not reproduce the skipping of a row with an unknown unit identity: the product
    // does not train such a row and does not write it into the journal, while here it would give a record. For a batch with
    // a foreign unit this reference must not be applied; such a case is checked by a separate
    // check about an unknown unit.
    // The second: it begins with an empty journal and knows nothing about the already existing records
    // of a restored machine. For a machine whose journal is restored from a checkpoint
    // this reference must not be applied either.
    private static IReadOnlyList<TranslationStructuredTrainingIdentityCheckpoint> FirstAppearanceJournal(
        IEnumerable<TranslationLearningBatch> batches)
    {
        // The journal being accumulated: the order of adding is the same here as in the product.
        var journal = new List<TranslationStructuredTrainingIdentityCheckpoint>();

        // The batches and the rows inside them are enumerated in the order of presentation.
        foreach (var batch in batches)
        {
            foreach (var example in batch.Examples)
            {
                // Held-out rows do not go into the training and do not take up the journal.
                if (example.HeldOut)
                    continue;

                // The former rule: a FULL look-through of the journal by a case-sensitive comparison.
                var alreadyRecorded = journal.Any(identity =>
                    string.Equals(identity.ExampleId, example.ExampleId, StringComparison.Ordinal) &&
                    string.Equals(identity.UnitId, example.UnitId, StringComparison.Ordinal));

                // A familiar pair does not change the journal: the first record stays the first one.
                if (alreadyRecorded)
                    continue;

                // A new pair is appended with the metadata of THIS row, the first one that recorded it.
                journal.Add(new TranslationStructuredTrainingIdentityCheckpoint(
                    example.ExampleId,
                    example.SourceId,
                    example.UnitId,
                    batch.BatchId));
            }
        }

        // The product's export order: by the example identity, then by the unit, ordinal.
        return journal
            .OrderBy(identity => identity.ExampleId, StringComparer.Ordinal)
            .ThenBy(identity => identity.UnitId, StringComparer.Ordinal)
            .ToList();
    }

    // CHECK 6. A row of a batch with an unknown unit identity is skipped and NEVER gets into the
    // journal of identities.
    //
    // Why this check is needed. The skipping of an unknown unit stands ABOVE the work with the set and
    // the journal: nobody trains such a row. If the adding to the set and the appending
    // to the journal are moved above this skip, the product will begin to record the identity of a lesson that not
    // one unit received, that is, the journal will assert a training that did not happen. The five
    // former checks do not catch this mutation, because all their lessons go to a real unit.
    [Fact]
    public async Task UnknownUnitRowIsSkippedAndNeverEntersTheIdentityJournal()
    {
        // A fresh translation machine without a trained state.
        var machine = new TranslationMachine();

        // A unit identity that is not among the machine's learners.
        const string unknownUnit = "executor-no-such-unit";

        // That the unit is unknown is proven by the product itself and not assumed: the public
        // reader of the machine answers whether it has a training recipient with such an identity.
        Assert.False(machine.HasStructuredTrainerFor(unknownUnit));

        // The real unit, on the contrary, is a training recipient.
        Assert.True(machine.HasStructuredTrainerFor(ExecutorUnit));

        // A batch of two rows: the first for a real unit, the second for an unknown one.
        var batch = BuildBatchWithSources(
            "FIX-IDX-unknown-unit",
            new[] { "fix-idx-unknown-unit-source" },
            BuildLessonForUnit(
                "lesson-real-unit", ExecutorUnit, "open file", "открой файл", "fix-idx-unknown-unit-source"),
            BuildLessonForUnit(
                "lesson-unknown-unit", unknownUnit, "save draft", "сохрани черновик", "fix-idx-unknown-unit-source"));

        // The present contract simply skips such a row, so the batch must be applied.
        var applied = await machine.TrainStructuredBatchAsync(batch);
        Assert.True(applied.IsSuccess, applied.ErrorMessage);

        // Only the real unit is considered advanced: the unknown one received nothing.
        Assert.Equal(new[] { ExecutorUnit }, applied.Value!.PromotedUnitIds);

        // The exported journal of identities after the batch.
        var journal = ExportCheckpoint(machine).StructuredTrainingIdentities;

        // There is exactly one record in the journal, the one that was really trained. These three
        // assertions clamp the journal completely, and a separate assertion "the unknown unit is not
        // in the journal" is not required: on the only record, with the example identity and the unit
        // already fixed, it would be identically true. If the product
        // records the skipped row, the number of records below will turn red; if it records it
        // INSTEAD of the real one, the equality of the example identity will turn red.
        Assert.Single(journal);
        Assert.Equal("lesson-real-unit", journal[0].ExampleId);
        Assert.Equal(ExecutorUnit, journal[0].UnitId);
    }

    // CHECK 7. Each record of the journal carries the provenance of ITS OWN lesson and not the first
    // provenance of the batch.
    //
    // Why this check is needed. The identity record takes the provenance from the lesson. If it is taken
    // from the batch's list of provenances, then with a batch of one provenance no difference is visible, and
    // the five former checks stay green: in their data the lesson's provenance and the only
    // provenance of the batch are one and the same string. Here the provenances are different, so a substitution
    // of the source of the field becomes visible.
    //
    // The third case is established BY THE CODE and not guessed: the path of training a batch does not read the batch's
    // list of provenances by a single line, so this contract allows a lesson with a provenance that is not
    // in the batch's list at all, and its record carries the lesson's provenance too.
    //
    // THE SECOND INVARIANT OF THIS SAME CHECK: the guard against duplicates works inside a multi-source
    // batch too. A repeat of the same key "example identity plus unit identity" gives
    // ONE record in the journal, and this record carries the provenance of THE FIRST appearance.
    //
    // Why this is here. The very sense of the transfer is a guard against duplicate training identities, and it rests
    // on exactly one line of the product: adding the pair to the working set itself answers whether the
    // pair was already recorded. Bypassing this guard in a separate branch, for example "append a record
    // also when the batch's list of provenances has more than one value", was not caught by a single one of the
    // six other checks: the batches of checks 1–5 are built by the former builder,
    // which puts exactly one value into the list of provenances, while check 6 passes an array
    // of one element. Only here is there a multi-source batch, so the repeat of the key
    // is put precisely into it: without a repeat the guard does not fire in this batch at all, and the journal
    // equals two records both with the bypass and without it.
    [Fact]
    public async Task EachJournalRecordCarriesItsOwnLessonOriginNotTheFirstBatchOrigin()
    {
        // A fresh translation machine without a trained state.
        var machine = new TranslationMachine();

        // The first legitimate provenance, listed in the batch's list.
        const string firstOrigin = "fix-idx-origin-first";

        // The second legitimate provenance, also listed in the batch's list.
        const string secondOrigin = "fix-idx-origin-second";

        // The provenance of a lesson that is not in the batch's list of provenances at all.
        const string unlistedOrigin = "fix-idx-origin-not-in-batch-list";

        // A batch with THREE lessons and two provenances in the batch's list: two different lessons
        // of different provenance and, third, a REPEAT of the first lesson's key with ANOTHER provenance
        // and another translation. The repeat stands last, so the first appearance of the key stays
        // the first lesson with its own provenance, and a substitution of "the last" for "the first appearance"
        // would become visible on the equality of the provenance below.
        var batch = BuildBatchWithSources(
            "FIX-IDX-origins",
            new[] { firstOrigin, secondOrigin },
            BuildLessonForUnit("lesson-origin-a", ExecutorUnit, "open file", "открой файл", firstOrigin),
            BuildLessonForUnit("lesson-origin-b", ExecutorUnit, "save draft", "сохрани черновик", secondOrigin),
            BuildLessonForUnit("lesson-origin-a", ExecutorUnit, "open file", "открой документ", secondOrigin));

        // The batch must be applied: all three lessons are legitimate and go to a real unit, and a repeat
        // of a familiar pair is not a refusal: it is trained again but does not append an identity.
        var applied = await machine.TrainStructuredBatchAsync(batch);
        Assert.True(applied.IsSuccess, applied.ErrorMessage);

        // The journal after the batch: a record for each DIFFERENT key and not for each lesson. The three
        // lessons have two keys here, so there are exactly two records. This is the guard against duplicates inside
        // a multi-source batch: a bypass of the guard would append a third record.
        var journal = ExportCheckpoint(machine).StructuredTrainingIdentities;
        Assert.Equal(2, journal.Count);

        // Each record carries the provenance of precisely its own lesson and not the first one in the batch's list.
        // For the repeated key this assertion works twice: the selection of the only record
        // fails if the repeat appended a second one, and the equality of the provenance fails if the record
        // took the provenance of the repeat instead of the first appearance.
        Assert.Equal(
            firstOrigin,
            journal.Single(identity => string.Equals(
                identity.ExampleId, "lesson-origin-a", StringComparison.Ordinal)).SourceId);
        Assert.Equal(
            secondOrigin,
            journal.Single(identity => string.Equals(
                identity.ExampleId, "lesson-origin-b", StringComparison.Ordinal)).SourceId);

        // The third case: a lesson with a provenance that is not in the batch's list.
        var unlistedBatch = BuildBatchWithSources(
            "FIX-IDX-origin-unlisted",
            new[] { firstOrigin },
            BuildLessonForUnit(
                "lesson-origin-unlisted", ExecutorUnit, "archive log", "заархивируй журнал", unlistedOrigin));

        // The contract of this path allows such a batch, so it is applied too.
        var unlistedApplied = await machine.TrainStructuredBatchAsync(unlistedBatch);
        Assert.True(unlistedApplied.IsSuccess, unlistedApplied.ErrorMessage);

        // The journal after the third record.
        var journalAfter = ExportCheckpoint(machine).StructuredTrainingIdentities;
        Assert.Equal(3, journalAfter.Count);

        // The record carries the lesson's provenance, although another value stood in the batch's list.
        Assert.Equal(
            unlistedOrigin,
            journalAfter.Single(identity => string.Equals(
                identity.ExampleId, "lesson-origin-unlisted", StringComparison.Ordinal)).SourceId);

        // And the first two records did not lose their provenances because of this batch.
        Assert.Equal(
            firstOrigin,
            journalAfter.Single(identity => string.Equals(
                identity.ExampleId, "lesson-origin-a", StringComparison.Ordinal)).SourceId);
        Assert.Equal(
            secondOrigin,
            journalAfter.Single(identity => string.Equals(
                identity.ExampleId, "lesson-origin-b", StringComparison.Ordinal)).SourceId);
    }

    // BuildLessonForUnit is the same legitimate construction of an executor lesson but with a NAMED
    // unit identity. A separate builder and not a new argument of the former one: the former builder
    // is used by five already accepted checks, and it must not be changed in this work order.
    private static TranslationLearningExample BuildLessonForUnit(
        string exampleId,
        string unitId,
        string source,
        string target,
        string sourceId)
    {
        // The semantic signature is taken from the real parser and not made up.
        var signature = new TranslationSemanticTokenizer().Tokenize(source, SourceLanguage).Signature;

        // The row is assembled exactly in the form of a training record of the translation domain.
        return new TranslationLearningExample(
            ExampleId: exampleId,
            UnitId: unitId,
            FlowId: TranslationRoutingFlow.FlowId,
            InputJson: JsonSerializer.Serialize(
                new ExecutorInput(source, SourceLanguage, Topic), LessonJson),
            ChosenOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput(target, 0.95, null, null), LessonJson),
            RejectedOutputJson: JsonSerializer.Serialize(
                new ExecutorOutput("[WRONG: missing translation]", 0.1, null), LessonJson),
            RejectedType: "synthetic_missing_translation",
            SemanticSignature: signature,
            SourceId: sourceId,
            HeldOut: false);
    }

    // BuildBatchWithSources is a batch whose list of provenances MAY hold more than
    // one value. The former batch builder puts exactly one argument there, so on it
    // a substitution of the batch's provenance for the lesson's provenance cannot be seen.
    private static TranslationLearningBatch BuildBatchWithSources(
        string batchId,
        IReadOnlyList<string> sourceIds,
        params TranslationLearningExample[] examples)
        // The identity of the batch, the subject domain, the lessons themselves and the named list of provenances.
        => new(batchId, TranslationMachine.DomainTag, examples, sourceIds);
}
