// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// Cross-check of the REAL state of the nearest-neighbour memory against an INDEPENDENTLY declared
// journal of expected writes.
//
// Purpose: plan one hundred thirty-nine, section R117-06; audit one hundred thirty-eight, findings
// F09/F10 (the expected journal was substituted for observing the actual state).
//
// THE DEFECT THIS REPAIRS. The previous acceptance was content with two things: the number of writes
// ("nine") and a digest of the expected journal. Neither indicator proves anything about the memory.
// The number nine matches for a multitude of completely different states: it is enough to corrupt one
// translation, swap two writes inside one cell, rename a key or move a write from
// one cell to another — the number stays nine. And a digest of the expected journal, compared
// with itself, equals itself ALWAYS: such a check cannot fail, and it is not an honest
// check. If the journal of expected writes is built by the same code as the state under test, their
// agreement is the code agreeing with itself.
//
// WHAT IT IS NOW. The journal of expected writes arrives here as DATA: triples of "key, source,
// translation" declared by whoever did the teaching. The cross-check calls neither the memory store, nor the
// text tokenizer, nor the key builder — otherwise it would check code with its own code. Everything named
// by the plan section is compared: the set of keys, the source and translation of every write, the
// multiplicities and the order inside a cell. Every divergence has its own named failure code.
//
// THE NAMED BOUNDARIES that this cross-check does NOT prove, and I do not present them as proven.
//
// First. The actual state of the memory is observed through the PRODUCT state export, not by
// reading live structures in the process memory. So the cross-check sees the picture the export
// hands out. If the export itself lost or rewrote writes, this cross-check would not
// notice it: it compares the export with the journal, not the export with the memory. This is an unobserved
// boundary, not a closed question.
//
// Second. The cross-check proves that training WROTE what was expected; it does not prove that reading
// uses it. Which reader answered the request — the early exact map or the nearest-neighbour
// memory — is checked separately, by its own execution trace.
//
// Third. Keys arrive in the journal as declared data. The rule by which the text tokenizer builds a key is
// not re-verified by this cross-check: were it to change silently, a journal with the old keys would show
// a key-set divergence, but the cause — the rule change — is named by a human, not by this cross-check.
//
// Fourth. The memory checkpoint has no translation-direction namespace. This is a
// known separate plan item, and it is deliberately NOT extended here: the cross-check works with the
// write layout that exists today and does not invent fields that the state does not have.
namespace TranslationDomain;

using AgentInfrastructure;          // The operation-result envelope of this assembly.

// One expected memory write: the cell key, the source and the translation.
//
// This is DECLARED DATA from whoever did the teaching, not a computed state. A separate type exists so
// that the journal cannot accidentally be built from the checkpoint under test: that one has its own write
// type, and substituting one for the other will not compile.
public sealed record TranslationKnnExpectedWrite(
    string Signature,   // The memory cell key under which the write is expected.
    string Source,      // The source text of this write.
    string Target);     // The expected translation of this write.

// Cross-check of the memory state against the journal of expected writes.
public static class TranslationKnnStateAudit
{
    // The number of writes diverged: this is the first but NOT the only and not a sufficient indicator.
    public const string EntryCountMismatchCode = "KNN_AUDIT_ENTRY_COUNT_MISMATCH";

    // The memory has no cell that the journal declared.
    public const string MissingSignatureCode = "KNN_AUDIT_MISSING_SIGNATURE";

    // The memory has a cell that the journal never declared.
    public const string UnexpectedSignatureCode = "KNN_AUDIT_UNEXPECTED_SIGNATURE";

    // The multiplicity of writes inside a cell is not the one declared by the journal.
    public const string MultiplicityMismatchCode = "KNN_AUDIT_MULTIPLICITY_MISMATCH";

    // The source of a write is not the one the journal declared at that position in the cell.
    public const string SourceMismatchCode = "KNN_AUDIT_SOURCE_MISMATCH";

    // The translation of a write is not the one the journal declared at that position in the cell.
    public const string TargetMismatchCode = "KNN_AUDIT_TARGET_MISMATCH";

    // The cell contents are the same but the order of writes differs. Memory order matters: a write laid down
    // later carries a stronger training signal, so a reordering changes the meaning of the state.
    public const string OrderMismatchCode = "KNN_AUDIT_ORDER_MISMATCH";

    // The journal is empty: there is nothing to cross-check, and this must not be silently called a match.
    public const string EmptyJournalCode = "KNN_AUDIT_EMPTY_JOURNAL";

    // RequireMemoryMatchesJournal cross-checks the actual memory export against the expected journal.
    //
    // The order of checks is chosen so that a failure names the MOST PRECISE cause, not the first one
    // that comes along: first the set of cells, then the multiplicities inside a cell, then the writes
    // by position. The number of writes is checked too, but as a separate indicator and not as acceptance:
    // an equal count proves nothing, and the previous defect rested on exactly that.
    public static OperationResult<bool> RequireMemoryMatchesJournal(
        TranslationKnnStoreCheckpoint actual,
        IReadOnlyList<TranslationKnnExpectedWrite> expectedJournal)
    {
        if (actual is null)
            // A missing export is a failure result, not an exception.
            return OperationResult<bool>.Fail(
                "Выгрузка памяти обязательна для сверки.", EntryCountMismatchCode);

        if (expectedJournal is null || expectedJournal.Count == 0)
            // An empty journal cannot be proof of a match.
            return OperationResult<bool>.Fail(
                "Журнал ожидаемых записей пуст: сверять нечего.", EmptyJournalCode);

        var actualEntries = actual.Entries ?? [];        // The actual writes from the export.

        // The actual writes are grouped by key, PRESERVING the order inside a cell.
        var actualByKey = actualEntries
            .GroupBy(entry => entry.Signature, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(entry => (entry.Source, entry.Target)).ToList(),
                StringComparer.Ordinal);

        // The expected writes are grouped the same way — by the declared key and in the declared
        // order. There is no call to the memory store or to the key builder here.
        var expectedByKey = expectedJournal
            .GroupBy(write => write.Signature, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(write => (write.Source, write.Target)).ToList(),
                StringComparer.Ordinal);

        // A cell declared by the journal but missing from the memory: the lesson never arrived.
        foreach (var expectedKey in expectedByKey.Keys.OrderBy(key => key, StringComparer.Ordinal))
        {
            if (!actualByKey.ContainsKey(expectedKey))
                return OperationResult<bool>.Fail(
                    "В памяти нет объявленной журналом ячейки: " + expectedKey,
                    MissingSignatureCode);
        }

        // A cell the journal never declared: the memory holds a foreign or invented write.
        foreach (var actualKey in actualByKey.Keys.OrderBy(key => key, StringComparer.Ordinal))
        {
            if (!expectedByKey.ContainsKey(actualKey))
                return OperationResult<bool>.Fail(
                    "В памяти есть ячейка, которой журнал не объявлял: " + actualKey,
                    UnexpectedSignatureCode);
        }

        // The set of cells matched: next the multiplicities and the writes themselves are checked by position.
        foreach (var expectedKey in expectedByKey.Keys.OrderBy(key => key, StringComparer.Ordinal))
        {
            var expectedCell = expectedByKey[expectedKey]; // The declared writes of this cell.
            var actualCell = actualByKey[expectedKey];     // The actual writes of this cell.

            if (expectedCell.Count != actualCell.Count)
                // Moving a write between cells leaves the total count unchanged, but not the multiplicity.
                return OperationResult<bool>.Fail(
                    "Кратность записей ячейки " + expectedKey + " не та: ожидалось " +
                    expectedCell.Count + ", в памяти " + actualCell.Count,
                    MultiplicityMismatchCode);

            for (var position = 0; position < expectedCell.Count; position++)
            {
                var expectedWrite = expectedCell[position]; // The expected write at this position.
                var actualWrite = actualCell[position];     // The actual write at this position.

                if (!string.Equals(expectedWrite.Source, actualWrite.Source, StringComparison.Ordinal))
                {
                    // The source is wrong: either the write came from the wrong lesson or the positions are mixed up.
                    // A reordering inside a cell is named by its own code, not by the generic one.
                    var code = actualCell.Any(candidate =>
                        string.Equals(candidate.Source, expectedWrite.Source, StringComparison.Ordinal) &&
                        string.Equals(candidate.Target, expectedWrite.Target, StringComparison.Ordinal))
                        ? OrderMismatchCode   // The same write exists but at another position — that is order.
                        : SourceMismatchCode; // There is no such write in the cell at all — that is the source.

                    return OperationResult<bool>.Fail(
                        "Запись " + position + " ячейки " + expectedKey +
                        " имеет источник «" + actualWrite.Source + "» вместо «" +
                        expectedWrite.Source + "»",
                        code);
                }

                if (!string.Equals(expectedWrite.Target, actualWrite.Target, StringComparison.Ordinal))
                {
                    // The translation is wrong: exactly the case that an equal write count lets through.
                    var code = actualCell.Any(candidate =>
                        string.Equals(candidate.Source, expectedWrite.Source, StringComparison.Ordinal) &&
                        string.Equals(candidate.Target, expectedWrite.Target, StringComparison.Ordinal))
                        ? OrderMismatchCode   // The same pair exists but at another position — that is order.
                        : TargetMismatchCode; // There is no such pair in the cell — the translation is corrupted.

                    return OperationResult<bool>.Fail(
                        "Запись " + position + " ячейки " + expectedKey +
                        " имеет перевод «" + actualWrite.Target + "» вместо «" +
                        expectedWrite.Target + "»",
                        code);
                }
            }
        }

        // The number of writes is cross-checked last and only as an additional indicator: by this point
        // the match of contents, multiplicities and the writes themselves by position is already proven, so
        // a divergence here would mean an error in the cross-check itself, not in the state.
        if (actualEntries.Count != expectedJournal.Count)
            return OperationResult<bool>.Fail(
                "Число записей памяти " + actualEntries.Count +
                " не совпало с числом записей журнала " + expectedJournal.Count,
                EntryCountMismatchCode);

        // The memory contains exactly the declared writes, in the declared cells, multiplicities and order.
        return OperationResult<bool>.Ok(true);
    }
}
