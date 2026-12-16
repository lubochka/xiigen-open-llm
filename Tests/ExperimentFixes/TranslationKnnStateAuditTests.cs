// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using TranslationDomain;

// What is checked here, in human terms.
//
// This is the section of the repair about the real translation memory and the honest meaning of the result (the sixth
// in the order of the sections in the file codex-139-post117-addressed-repair-plan-2026-11-03.md).
//
// What was wrong. The acceptance of the memory state was content with two metrics: the number of
// entries ("nine") and the hash of the expected journal. Neither of them says anything about the memory.
// The number nine matches in a multitude of quite different states: corrupt one translation,
// swap two entries inside a cell, rename a key, move an entry from one cell to
// another, and the number will stay nine. And the hash of the expected journal, compared with itself,
// equals itself ALWAYS: such a check cannot fail on any state, that is, it is not
// a check at all. This is self-confirmation: if the expected is built by the same code as
// the checked, their agreement is an agreement of the code with itself.
//
// What it became. The journal of the expected entries comes into the comparison as DATA declared by the one who taught.
// In the cases below these data are literals of the check itself: they are computed neither by the memory store,
// nor by the text parser, nor by the key builder. The comparison compares the composition of the cells, the source and
// the translation of each entry, the multiplicities and the order inside a cell, and names each divergence with its own
// code.
//
// The former rule is reproduced by functions OF THE INPUT: PriorCountAndJournalHashAccepts accepts
// the actual number of entries and the journal, PriorJournalHashComparedWithItself accepts the journal.
// Each red assertion is double: the former rule answers WRONGLY on the same input
// (accepts a corrupted memory), the current comparison answers rightly. The dependence on the input is shown
// by a second input.
//
// What these checks do NOT prove, and I do not claim it. First: the actual state
// is observed through the product state export and not by reading live structures in the memory
// of the process, so the comparison sees the picture of the export; if the export itself lost entries, these
// checks would not notice it: this is an unobserved boundary. Second: the comparison proves that
// the training RECORDED the expected and does not prove that the reading uses it. Third: the rule
// of building a key by the parser is deliberately not rechecked here, the keys come as literals.
// Fourth: in the live case below the journal is taken from a CLEAN export, and it is fit ONLY as a probe of
// sensitivity to corruption: it cannot be a proof of a match, because it is taken from
// the very state being checked, and I state this directly.
//
// There was no run: direct build and test run commands are forbidden by the permission policy of this
// environment; I did not launch them and do not call them green.
public sealed class TranslationKnnStateAuditTests
{
    /// <summary>The key of the first memory cell in the journal of the checks.</summary>
    private const string CellOne = "IMPERATIVE_V|ADD_OP";

    /// <summary>The key of the second memory cell in the journal of the checks.</summary>
    private const string CellTwo = "IMPERATIVE_V|VALIDATE_CHECK";

    /// <summary>The source of the first lesson.</summary>
    private const string SourceOne = "Он проверил файл";

    /// <summary>The translation of the first lesson.</summary>
    private const string TargetOne = "He checked the file";

    /// <summary>The source of the second lesson.</summary>
    private const string SourceTwo = "Он удалил файл";

    /// <summary>The translation of the second lesson.</summary>
    private const string TargetTwo = "He deleted the file";

    // ── The former rules, reproduced to prove the redness ───────────

    /// <summary>
    /// The FORMER rule of accepting a state: the number of entries and the hash of the expected journal were compared.
    /// A real function of the input: the answer is computed from the actual number of entries and the journal.
    /// The hash of the journal is deliberately not part of the answer: it is shown separately below why it
    /// adds nothing. It is reproduced here only for comparison.
    /// </summary>
    private static bool PriorCountAndJournalHashAccepts(
        int actualEntryCount,
        IReadOnlyList<TranslationKnnExpectedWrite> journal)
        => actualEntryCount == journal.Count; // The number matched, and that was enough for the former acceptance.

    /// <summary>
    /// The FORMER second half of the acceptance: the hash of the expected journal was compared with itself.
    /// A function of the input, and its answer is always true on any input: this is precisely
    /// self-confirmation. It is reproduced here only for comparison.
    /// </summary>
    private static bool PriorJournalHashComparedWithItself(
        IReadOnlyList<TranslationKnnExpectedWrite> journal)
        => JournalFingerprint(journal) == JournalFingerprint(journal); // Always equal to itself.

    /// <summary>The hash of the journal: the order, the keys, the sources and the translations in one string.</summary>
    private static string JournalFingerprint(IReadOnlyList<TranslationKnnExpectedWrite> journal)
        => string.Join("\u0001", journal.Select(write =>
            write.Signature + "\u0002" + write.Source + "\u0002" + write.Target));

    // ── Case 1: one translation is corrupted with the same number of entries ────────────────

    [Fact]
    public void OneCorruptedTarget_PassedThePriorCountCheck_AndIsRefusedByTheAudit()
    {
        var journal = HonestJournal();                 // The declared expected: three entries.
        var honest = MemoryOf(journal);                // An honest memory that matches the journal.
        var corrupted = MemoryOf(                      // The same memory with ONE corrupted translation.
            (CellOne, SourceOne, TargetOne),
            (CellOne, SourceTwo, "He removed the file"), // It was "deleted", it became "removed".
            (CellTwo, SourceOne, TargetOne));

        // The number of entries in the honest and in the corrupted memory is one and the same.
        Assert.Equal(honest.Entries.Count, corrupted.Entries.Count);

        // The former rule answers WRONGLY on the same input: it accepts the corrupted memory,
        // because the number of entries matched.
        Assert.True(PriorCountAndJournalHashAccepts(corrupted.Entries.Count, journal));

        // And it gives THE SAME answer on the honest and on the corrupted memory, that is, it is not able
        // to distinguish them in principle.
        Assert.Equal(
            PriorCountAndJournalHashAccepts(honest.Entries.Count, journal),
            PriorCountAndJournalHashAccepts(corrupted.Entries.Count, journal));

        // The current comparison answers rightly: the corrupted translation is named with its own code.
        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(corrupted, journal);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.TargetMismatchCode, refused.ErrorCode);

        // While it accepts the honest memory: the refusal is not an indiscriminate one.
        var accepted = TranslationKnnStateAudit.RequireMemoryMatchesJournal(honest, journal);
        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);

        // The former rule really depends on the input: with another number of entries its answer
        // changes. The trouble is not that it always answers the same but that it looks only
        // at the number.
        Assert.False(PriorCountAndJournalHashAccepts(corrupted.Entries.Count - 1, journal));
    }

    // ── Case 2: the hash of the expected journal cannot fail at all ──────────────

    [Fact]
    public void JournalHashComparedWithItself_IsTrueEvenForMemoryThatSharesNothing()
    {
        var journal = HonestJournal();   // The declared expected.
        var foreign = MemoryOf(          // A memory that has nothing in common with the journal.
            ("OTHER|CELL", "Совсем другой источник", "Totally different target"),
            ("OTHER|CELL", "И ещё один", "And one more"),
            ("OTHER|CELL", "И третий", "And a third"));

        // The hash of the journal compared with itself is true with any state of the memory.
        Assert.True(PriorJournalHashComparedWithItself(journal));
        // And the number of entries matches here too, so the former acceptance accepts this as well.
        Assert.True(PriorCountAndJournalHashAccepts(foreign.Entries.Count, journal));

        // The current comparison rejects: the memory does not have the cell declared by the journal.
        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(foreign, journal);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.MissingSignatureCode, refused.ErrorCode);

        // The dependence of the reproduced hash on the input: on another journal the value of the hash
        // is different, that is, the hash itself depends on the input; what does not depend on the input is only its
        // comparison with itself, and it is precisely this that made the former acceptance empty.
        Assert.NotEqual(JournalFingerprint(journal), JournalFingerprint(ShuffledJournal()));
    }

    // ── Case 3: the key of a cell is renamed with the same number of entries ─────────────

    [Fact]
    public void MutatedSignature_PassedThePriorCountCheck_AndIsRefusedByTheAudit()
    {
        var journal = HonestJournal();
        var mutated = MemoryOf(
            (CellOne, SourceOne, TargetOne),
            (CellOne, SourceTwo, TargetTwo),
            ("IMPERATIVE_V|VALIDATE_CHECK_MUTATED", SourceOne, TargetOne)); // The key is substituted.

        Assert.True(PriorCountAndJournalHashAccepts(mutated.Entries.Count, journal));

        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(mutated, journal);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.MissingSignatureCode, refused.ErrorCode);
    }

    // ── Case 4: the entries inside one cell are swapped ───────────────────────

    [Fact]
    public void SwappedOrderInsideOneCell_PassedThePriorCountCheck_AndIsRefusedByTheAudit()
    {
        var journal = HonestJournal();
        var swapped = MemoryOf(
            (CellOne, SourceTwo, TargetTwo),   // The entries of the cell stand in the reverse order.
            (CellOne, SourceOne, TargetOne),
            (CellTwo, SourceOne, TargetOne));

        // The composition is the same, the number is the same: the former acceptance accepts.
        Assert.True(PriorCountAndJournalHashAccepts(swapped.Entries.Count, journal));

        // The order of the memory is significant: an entry that settled later carries a stronger training signal.
        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(swapped, journal);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.OrderMismatchCode, refused.ErrorCode);
    }

    // ── Case 5: an entry is moved from one cell to another ───────────────────

    [Fact]
    public void MovedEntryBetweenCells_KeepsTheTotalCount_AndIsRefusedByMultiplicity()
    {
        var journal = HonestJournal();
        var moved = MemoryOf(
            (CellOne, SourceOne, TargetOne),
            (CellTwo, SourceTwo, TargetTwo),   // The second entry of the first cell went into the second one.
            (CellTwo, SourceOne, TargetOne));

        // The total number of entries did not change: the former acceptance does not notice the move.
        Assert.True(PriorCountAndJournalHashAccepts(moved.Entries.Count, journal));

        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(moved, journal);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.MultiplicityMismatchCode, refused.ErrorCode);
    }

    // ── Case 6: the source is substituted with the same translation and number ────────────────

    [Fact]
    public void ReplacedSource_WithSameTargetAndCount_IsRefusedBySource()
    {
        var journal = HonestJournal();
        var replaced = MemoryOf(
            (CellOne, "Он открыл файл", TargetOne), // The source is substituted, the translation is the former one.
            (CellOne, SourceTwo, TargetTwo),
            (CellTwo, SourceOne, TargetOne));

        Assert.True(PriorCountAndJournalHashAccepts(replaced.Entries.Count, journal));

        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(replaced, journal);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.SourceMismatchCode, refused.ErrorCode);
    }

    // ── Case 7: an empty journal is not a proof of a match ─────────

    [Fact]
    public void EmptyJournalIsRefused_InsteadOfSilentlyCountingAsAMatch()
    {
        var honest = MemoryOf(HonestJournal());

        // An empty journal: the former acceptance would accept an empty memory by the equality of zeros.
        Assert.True(PriorCountAndJournalHashAccepts(0, []));

        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(honest, []);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.EmptyJournalCode, refused.ErrorCode);
    }

    // ── Case 8: live training, the product export and a sensitivity probe ─

    [Fact]
    public async Task LiveLessonWritesItsSourceAndTargetIntoMemory_AndTheAuditNoticesCorruption()
    {
        var machine = new TranslationMachine();

        // The training goes by the ordinary product path of a structured batch.
        var trained = await machine.TrainStructuredBatchAsync(LessonBatch("knn-audit-live"));
        Assert.True(trained.IsSuccess, trained.ErrorMessage);

        // The state is observed by the product export. This is the named boundary: the live
        // structures in the memory of the process are not read directly here.
        var exported = machine.ExportCheckpoint();
        Assert.True(exported.IsSuccess, exported.ErrorMessage);
        var memory = exported.Value!.KnnStore;

        // AN INDEPENDENT invariant computed neither by the parser nor by the key builder: the lesson
        // recorded into the memory only its own source and translation, and recorded them at least once.
        Assert.NotEmpty(memory.Entries);
        Assert.All(memory.Entries, entry => Assert.Equal(SourceOne, entry.Source));
        Assert.All(memory.Entries, entry => Assert.Equal(TargetOne, entry.Target));

        // This check deliberately does NOT fix the number of entries per lesson: by the executor's code there are three of them
        // per training row (the lesson key, the prefix and the structure), but how many training rows are given by
        // the batch builder is its own business, and rewriting the builder here would mean checking the code by its own
        // code.

        // From here on there is A SENSITIVITY PROBE and only it. The journal below is taken from a CLEAN export,
        // so it cannot be a proof of a match: it is taken from the very state being
        // checked. It is fit for exactly one thing: to show that the comparison notices a corruption of real
        // exported bytes.
        var journalFromCleanExport = memory.Entries
            .Select(entry => new TranslationKnnExpectedWrite(entry.Signature, entry.Source, entry.Target))
            .ToList();

        var corrupted = new TranslationKnnStoreCheckpoint(
            memory.Entries
                .Select((entry, index) => index == 0
                    ? new TranslationKnnStoreEntryCheckpoint(entry.Signature, entry.Source, "He removed the file")
                    : entry)
                .ToList());

        // The corruption did not change the number of entries: the former acceptance would not have noticed it.
        Assert.Equal(memory.Entries.Count, corrupted.Entries.Count);
        Assert.True(PriorCountAndJournalHashAccepts(corrupted.Entries.Count, journalFromCleanExport));

        // While the comparison notices and names the reason.
        var refused = TranslationKnnStateAudit.RequireMemoryMatchesJournal(corrupted, journalFromCleanExport);
        Assert.False(refused.IsSuccess);
        Assert.Equal(TranslationKnnStateAudit.TargetMismatchCode, refused.ErrorCode);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    /// <summary>An honest journal of the expected: literals of the check and not a computed state.</summary>
    private static List<TranslationKnnExpectedWrite> HonestJournal()
        =>
        [
            new TranslationKnnExpectedWrite(CellOne, SourceOne, TargetOne),
            new TranslationKnnExpectedWrite(CellOne, SourceTwo, TargetTwo),
            new TranslationKnnExpectedWrite(CellTwo, SourceOne, TargetOne)
        ];

    /// <summary>A journal with another composition: needed to prove that the hash depends on the input.</summary>
    private static List<TranslationKnnExpectedWrite> ShuffledJournal()
        =>
        [
            new TranslationKnnExpectedWrite(CellTwo, SourceOne, TargetOne),
            new TranslationKnnExpectedWrite(CellOne, SourceTwo, TargetTwo),
            new TranslationKnnExpectedWrite(CellOne, SourceOne, TargetOne)
        ];

    /// <summary>A memory export assembled exactly from the declared journal.</summary>
    private static TranslationKnnStoreCheckpoint MemoryOf(
        IReadOnlyList<TranslationKnnExpectedWrite> journal)
        => new([.. journal.Select(write =>
            new TranslationKnnStoreEntryCheckpoint(write.Signature, write.Source, write.Target))]);

    /// <summary>A memory export assembled from the listed triples.</summary>
    private static TranslationKnnStoreCheckpoint MemoryOf(
        params (string Signature, string Source, string Target)[] entries)
        => new([.. entries.Select(entry =>
            new TranslationKnnStoreEntryCheckpoint(entry.Signature, entry.Source, entry.Target))]);

    /// <summary>A training batch of one lesson assembled by the real product builder.</summary>
    private static TranslationLearningBatch LessonBatch(string batchId)
        => TranslationStructuredBatchBuilder.BuildRuEnGeneralBatch(
            batchId,
            [
                new TranslationTrainReadyPair(
                    Id: batchId + "-p01",
                    Source: "simulation",
                    Direction: "RU_EN",
                    PairFamily: "tense",
                    Prompt: "Переведи",
                    ASide: SourceOne,
                    Chosen: TargetOne,
                    Rejected: "He checks the file [WRONG: tense]",
                    ValidationOutcome: "train_ready",
                    ValidationErrors: [],
                    VerifiedRuleTags: ["TENSE_PAST"])
            ],
            signatureMode: TranslationSignatureMode.ExactPair);
}
