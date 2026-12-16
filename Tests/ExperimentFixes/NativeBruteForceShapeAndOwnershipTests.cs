// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the vector shape and the memory ownership in the simple vector
// index `BruteForceIndex`: the sibling audit after two repairs of its neighbour
// (work R11 of repair plan 98 from the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments and its continuation on memory ownership).
//
// What is checked here, in human terms. The contract of searching by vectors
// (`06.VectorSearch/IVectorIndex.cs`) has two implementations. The nearest-neighbour
// index walks over a graph, the simple index compares the query with all
// the stored rows one after another. Both accept one and the same input: a ready array
// of numbers, an identifier and an optional dictionary of annotations. The questions are the same:
// whose are this array and dictionary after the intake, and what happens with a vector or
// a query of a foreign length.
//
// What was broken. The neighbouring implementation received both protections on 29 and 30 October, while
// this one did not receive a single one: its intake was one line, which put into the record
// exactly the array and exactly the dictionary that the calling side gave, and did not
// look at the length at all. Three troubles followed from this.
// The first: the calling side could change its own cells after the intake, and
// the content of the index changed together with them: the answer to the former query
// became different without an addition, without retraining and without a reload, and
// no event by which this could be noticed happened.
// The second: rows of different length silently went into one index.
// The third, and the quietest: the shared cosine measure (`06.VectorSearch/Distances.cs`,
// line 13) goes by the length of the FIRST argument, and the first argument here is
// the query. So a query SHORTER than the stored rows was computed over the beginning of the vector and
// answered wrongly without any error, while a LONGER query failed by going beyond the bounds
// of an array already inside the comparison.
//
// Why this was precisely a missed relative and not a new decision. The project's
// sibling audit rule requires, after a protection is added to one service,
// going around all the services of the same type that accept the same input (the skill on the integrity of checks,
// section "Rule: branch-reachability", subsection "Sibling audit"). Both
// previous repairs did not do this, and the ownership check of the neighbour itself
// named the missed relative in its limits. Now one contract gives
// one promise through both implementations.
//
// How this is proved. Small indexes assembled right here with
// literally written numbers. First an ordinary answer. Then an attack from
// the input side: the very cells and the very dictionary entries that
// the calling side passed into the intake are changed. Between the attack and the repeated reading
// there is NEITHER an addition NOR a rebuilding, otherwise the check would simply hide the corruption.
// The expected values are written out literally, and next to them the scores are compared by
// bits so that a shift in the last digit does not pass silently.
//
// About the annotations separately, and this is the main difference from the neighbour. The neighbour's annotations
// are visible through the standard saving, and the attack on the dictionary was proved
// by comparing the saved bytes. Here there is no such door at all: `Save` and `Load`
// of the simple index throw `NotImplementedException` by design, and the answer to
// a query returns only the identifier and the score. So the annotations are read
// directly from the private storage through reflection. The choice is named honestly: this is not
// a product door but a reading of the internal state, and it proves exactly what
// is observable in this class at all, because the annotations have no other surface
// here. The sensitivity of this way is confirmed by a substitution control:
// with the copy of the dictionary removed the check must fail.
//
// The budget of this check. Zero trainings, zero preference pairs, zero accesses to
// the model, zero disk accesses. Fifteen additions in total and twenty
// queries for all seven cases.
//
// What this coverage does NOT prove. It does not close non-numbers and infinities:
// a vector of the needed length made of such values is still accepted. It does not
// prove a rollback in the middle of an addition: it is only proven that the refusal comes
// BEFORE the only changing line. It says nothing about working from
// several threads: the class has no such contract. It does not check
// the consistency of a saved index: this class has no saving.
// And it does not measure the cost of copying.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Reflection;
using VectorSearch;

public sealed class NativeBruteForceShapeAndOwnershipTests
{
    // ── A wrong vector length: a refusal before any change of the state ──────

    [Fact]
    public void InvalidVectorLengthIsRejectedBeforeAnyStateChange()
    {
        // An index with an accepted dimension of two: the first vector is what set it.
        var index = new BruteForceIndex();
        index.Add([1f, 0f], "первая");
        index.Add([0f, 1f], "вторая");
        Assert.Equal(2, index.Count);

        // The reference of the answer is taken BEFORE the intervention, in two forms at once:
        // human-readable and bit for bit.
        var readableBefore = Answer(index, [1f, 0f]);
        Assert.Equal("первая:1;вторая:0", readableBefore);
        var exactBefore = ExactAnswer(index, [1f, 0f]);

        // A vector longer than the accepted dimension is rejected with a named reason.
        var longer = Assert.Throws<ArgumentException>(() => index.Add([1f, 0f, 0f], "лишняя"));
        Assert.Contains("VECTOR_DIMENSION_MISMATCH: expected 2, actual 3", longer.Message);

        // A vector shorter than the accepted dimension is rejected in the same place.
        var shorter = Assert.Throws<ArgumentException>(() => index.Add([1f], "короткая"));
        Assert.Contains("VECTOR_DIMENSION_MISMATCH: expected 2, actual 1", shorter.Message);

        // The counter did not move: this is exactly the proof of "before the state
        // changes" by a number, not by reasoning.
        Assert.Equal(2, index.Count);

        // Not a single rejected identifier got inside: we ask with a margin
        // in the number of answers in order to see the whole index.
        var everything = index.Search([1f, 0f], topK: 100).Select(hit => hit.id).ToArray();
        Assert.Equal(["первая", "вторая"], everything);

        // The same two readings after the refusal: between the refusal and them there was neither
        // an addition nor a rebuilding of the index.
        Assert.Equal(readableBefore, Answer(index, [1f, 0f]));
        Assert.Equal(exactBefore, ExactAnswer(index, [1f, 0f]));
    }

    // ── An empty and an absent vector: a refusal even for the very first one ─

    [Fact]
    public void EmptyOrMissingVectorIsRejectedEvenAsTheVeryFirstOne()
    {
        // An empty index: there is no accepted dimension yet.
        var index = new BruteForceIndex();

        // An absent array is a violation of the call contract, not an answer.
        Assert.Throws<ArgumentNullException>(() => index.Add(null!, "отсутствует"));
        Assert.Equal(0, index.Count);

        // An empty vector as the first one would fix a dimension of zero and lock
        // the index forever, so it is rejected here too.
        var rejection = Assert.Throws<ArgumentException>(() => index.Add([], "пустая"));
        Assert.Contains("VECTOR_EMPTY", rejection.Message);
        Assert.Equal(0, index.Count);

        // The refusal did not spoil the index: an ordinary first vector is still accepted,
        // and it is what sets the accepted dimension.
        index.Add([1f, 0f], "первая");
        Assert.Equal(1, index.Count);
        Assert.Equal("первая", index.Search([1f, 0f], topK: 1)[0].id);
    }

    // ── A query of another length: a refusal before the first comparison ─────

    [Fact]
    public void SearchRejectsQueryOfAnotherLength()
    {
        // An empty index answers a query of any length with an empty list:
        // the former behaviour is kept, the early return stands before the check.
        Assert.Empty(new BruteForceIndex().Search([1f, 0f, 0f], topK: 5));

        // An index with an accepted dimension of two.
        var index = new BruteForceIndex();
        index.Add([1f, 0f], "первая");
        index.Add([0f, 1f], "вторая");

        // The shorter query stands first deliberately: this is the quietest case. Formerly
        // it was computed over the beginning of the vector and answered "первая" ("first") with a score of 1,
        // not giving any sign, so with the protection removed there will be
        // no exception here at all, and this is visible right in the log of the control.
        var shorter = Assert.Throws<ArgumentException>(() => index.Search([1f], topK: 1));
        Assert.Contains("QUERY_DIMENSION_MISMATCH: expected 2, actual 1", shorter.Message);

        // A longer query formerly failed by going beyond the bounds of an array already inside
        // the comparison; now it is rejected before the first comparison.
        var longer = Assert.Throws<ArgumentException>(() => index.Search([1f, 0f, 0f], topK: 1));
        Assert.Contains("QUERY_DIMENSION_MISMATCH: expected 2, actual 3", longer.Message);

        // An absent query is rejected in the same place, before the first comparison.
        Assert.Throws<ArgumentNullException>(() => index.Search(null!, 1));

        // A query of the needed length answers as before.
        Assert.Equal("первая", index.Search([1f, 0.1f], topK: 1)[0].id);
    }

    // ── An attack on the array from the input side ───────────────────────────

    [Fact]
    public void StoredVectorKeepsItsOwnMemory_WhenCallerChangesTheSameArray()
    {
        // The array of the calling side: it is exactly its cells that will be changed later.
        var callerVector = new[] { 1f, 0f };

        // Two rows: the first matches the query, the second is noticeably off to the side,
        // so the order of the answer is unambiguous and stable.
        var index = new BruteForceIndex();
        index.Add(callerVector, "совпадает");
        index.Add([0.6f, 0.8f], "в-стороне");

        // The first reading: an ordinary answer before any attack. The expectation is written out
        // literally: first an exact match with a score of 1, then the distant
        // row with a score of 0.6.
        var before = Answer(index, [1f, 0f]);
        Assert.Equal("совпадает:1;в-стороне:0.6", before);
        var exactBefore = ExactAnswer(index, [1f, 0f]);

        // An attack from the input side: the calling side turns its
        // array in another direction, right in the same cells.
        callerVector[0] = 0f;
        callerVector[1] = 1f;

        // The second reading: between the attack and this reading there was neither an addition
        // nor a rebuilding of the index.
        var after = Answer(index, [1f, 0f]);

        // The answer must be the former one both in form and in bits. With a shared array
        // the first row would become perpendicular to the query, its score would fall
        // from 1 to 0, and "в-стороне" ("off to the side") would come first, that is, both
        // the order and the numbers would change.
        Assert.Equal(before, after);
        Assert.Equal("совпадает:1;в-стороне:0.6", after);
        Assert.Equal(exactBefore, ExactAnswer(index, [1f, 0f]));

        // And what lies right in the storage is no longer the array that
        // the calling side holds.
        Assert.NotSame(callerVector, StoredEntry(index, 0).Vector);
        Assert.Equal([1f, 0f], StoredEntry(index, 0).Vector);
    }

    // ── An attack on the dictionary of annotations from the input side ───────

    [Fact]
    public void StoredMetadataKeepsItsOwnValues_WhenCallerChangesTheSameDictionary()
    {
        // The calling side's dictionary with its own key comparer: it is what will be
        // changed after the intake. The comparer is chosen case-insensitive
        // deliberately: this way it is visible that the calling side's choice travelled together with
        // the copy and was not replaced with the default comparer.
        var callerMetadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["source"] = "original",
            ["lock"] = "original"
        };

        var index = new BruteForceIndex();
        index.Add([1f, 0f], "строка", callerMetadata);

        // The only door to the annotations in this class is the private storage:
        // the answer to a query does not give them out, and saving refuses by design.
        var stored = StoredEntry(index, 0).Metadata;

        // The values are in place before the attack.
        Assert.Equal("original", stored["source"]);
        Assert.Equal("original", stored["lock"]);

        // The calling side's key comparer travelled together with the copy: a search
        // by a key in another case finds the same entry.
        Assert.Same(StringComparer.OrdinalIgnoreCase, stored.Comparer);
        Assert.Equal("original", stored["SOURCE"]);

        // An attack from the input side: the former value is changed, and a key
        // that was not there at the intake is added.
        callerMetadata["source"] = "BROKEN";
        callerMetadata["added-key"] = "BROKEN";

        // The reading after the attack: between them there was neither an addition nor
        // a rebuilding of the index.
        var storedAfter = StoredEntry(index, 0).Metadata;

        // Neither the changed value nor the new key got inside. The check
        // of the value stands first deliberately: with a shared dictionary it will show the
        // shifted value itself, "original" against "BROKEN", and not only the
        // fact that the object is one and the same.
        Assert.Equal("original", storedAfter["source"]);
        Assert.Equal("original", storedAfter["lock"]);
        Assert.Equal(2, storedAfter.Count);
        Assert.False(storedAfter.ContainsKey("added-key"));
        Assert.DoesNotContain(
            "BROKEN",
            string.Join(";", storedAfter.Select(pair => pair.Key + "=" + pair.Value)));

        // And only now the supporting comparison: what lies in the storage is not the very
        // dictionary that the calling side holds.
        Assert.NotSame(callerMetadata, stored);

        // An absent dictionary still means empty annotations, not a refusal.
        index.Add([0f, 1f], "без-пометок");
        Assert.Empty(StoredEntry(index, 1).Metadata);
    }

    // ── Output: nothing of the index's memory goes out ───────────────────────

    [Fact]
    public void AnswerIsNotTheIndexOwnState_AndPublicSurfaceIsLocked()
    {
        // A small index of two rows.
        var index = new BruteForceIndex();
        index.Add([1f, 0f], "первая");
        index.Add([0f, 1f], "вторая");

        // An ordinary answer: this is a list of pairs "identifier and score".
        var hits = index.Search([1f, 0f], topK: 2);
        Assert.Equal(2, hits.Count);

        // An attack from the output side: the calling side disposes
        // of the received list as its own: it changes and empties it.
        hits[0] = ("СЛОМАНО", -1f);
        hits.Clear();

        // A repeated reading without a rebuilding gives the former answer: the list given out
        // was the calling side's own list, not the internal
        // state of the index.
        Assert.Equal("первая:1;вторая:0", Answer(index, [1f, 0f]));

        // Two different answers do not share one and the same list between them.
        Assert.NotSame(index.Search([1f, 0f], topK: 2), index.Search([1f, 0f], topK: 2));

        // Nothing more of the index goes out. There are exactly four public
        // members: intake, query, saving and loading. The intake does not return
        // anything; a query returns a new list of immutable strings and
        // numbers; saving and loading refuse by design. None of them
        // gives out either the stored array, or the dictionary of annotations, or the internal
        // list, so there is nothing to close on the output.
        var surface = typeof(BruteForceIndex)
            .GetMethods(BindingFlags.Public
                | BindingFlags.Instance
                | BindingFlags.Static
                | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        // If the class gets a new public member, this check will stop
        // the work and require the question of ownership on output to be decided anew.
        Assert.Equal(["Add", "Load", "Save", "Search"], surface);

        // There is exactly one public property, and it is a number: the counter of stored rows.
        var properties = typeof(BruteForceIndex)
            .GetProperties(BindingFlags.Public
                | BindingFlags.Instance
                | BindingFlags.Static
                | BindingFlags.DeclaredOnly);
        Assert.Equal(["Count"], properties.Select(property => property.Name).ToArray());
        Assert.Equal(typeof(int), properties[0].PropertyType);

        // The class has no public fields at all: the whole memory is hidden.
        Assert.Empty(typeof(BruteForceIndex).GetFields(BindingFlags.Public
            | BindingFlags.Instance
            | BindingFlags.Static
            | BindingFlags.DeclaredOnly));
    }

    // ── There is no saving by design, so there is nothing to check in it ─────

    [Fact]
    public void PersistenceRefusesByDesign_SoThereIsNoStoredShapeToCheck()
    {
        // For the neighbour the shape check also closed loading from disk: a saved
        // index with vectors of different length is not given out. Here there is no such
        // work and there cannot be: both operations refuse by design, and
        // this check fixes exactly this, so that the divergence of the two implementations
        // is a named decision, not a forgotten gap.
        var index = new BruteForceIndex();
        index.Add([1f, 0f], "первая");

        var save = Assert.Throws<NotImplementedException>(() => index.Save("не-используется.json"));
        Assert.Contains("in-memory only", save.Message);

        var load = Assert.Throws<NotImplementedException>(() => BruteForceIndex.Load("не-используется.json"));
        Assert.Contains("in-memory only", load.Message);

        // The refusal of the storage did not touch the state.
        Assert.Equal(1, index.Count);
    }

    // ── Auxiliary ────────────────────────────────────────────────────────────

    // One answer of the index as a string: the identifiers and the scores. The score
    // is printed to the fifth digit and always with a dot as the separator, so that
    // the record is readable by a human and does not depend on the machine's language.
    private static string Answer(BruteForceIndex index, float[] query) =>
        string.Join(
            ";",
            index.Search(query, topK: 3)
                .Select(hit => hit.id + ":" + hit.score.ToString(
                    "0.#####", System.Globalization.CultureInfo.InvariantCulture)));

    // The same answer but with the scores in exact bits: a shift in the last digit, which
    // printing to the fifth digit would hide, is visible here.
    private static string ExactAnswer(BruteForceIndex index, float[] query) =>
        string.Join(
            ";",
            index.Search(query, topK: 3)
                .Select(hit => $"{hit.id}:{BitConverter.SingleToInt32Bits(hit.score)}"));

    // Reading the private storage: the only door to the annotations in this class.
    // This is an internal state, not a product surface, and it is named so
    // honestly: the annotations here simply have no other observable output.
    private static IndexEntry StoredEntry(BruteForceIndex index, int position)
    {
        var field = typeof(BruteForceIndex).GetField(
            "_entries", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("BRUTE_FORCE_ENTRIES_FIELD_NOT_FOUND");
        var entries = (List<IndexEntry>)field.GetValue(index)!;
        return entries[position];
    }
}
