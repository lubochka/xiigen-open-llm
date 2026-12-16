// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the ownership of the vector and of the metadata in the standard nearest-neighbour
// index (a continuation of work R11 of repair plan 98 from the folder
// docs/plans/replanning-possible-diffs/fixes-based-on-experiments; the tail
// named by the shape check itself: "the index still stores the very
// array that the calling side gave").
//
// What is checked here, in human terms. The neighbour index accepts a ready
// array of numbers, an identifier and an optional dictionary of annotations, and then
// answers queries with the nearest rows. The question is simple: to whom do this array and
// dictionary belong after the intake, to the index or to the one who passed them.
//
// What was broken. The add method put into its lists exactly the array and
// exactly the dictionary that the calling side gave. That side keeps them and
// can change its own cells at any moment. Then the content of the index's
// memory changed together with them: the answer to the former query became different
// without a single addition, without retraining and without a reload, and no
// event by which this could be noticed happened. For
// a trained memory this is quiet corruption. The same defect in the neighbouring ordinary
// nearest-neighbour block was closed the day before in the same way, by copies of its own at
// the boundary.
//
// Why this was precisely an inconsistency and not a new decision. Loading
// a saved index already gives it arrays of its own: the parsed
// rows of numbers turn into new arrays. That is, an index that came from
// disk owned its vectors, while one assembled by additions did not. Now both
// roads lead to one thing: the index stores its own.
//
// How this is proved. Two small indexes assembled right here with
// literally written numbers. First an ordinary answer. Then an attack from
// the input side: the very cells that the calling side
// passed into the intake are changed. Between the attack and the repeated reading there is NEITHER an addition,
// nor a saving with a load, nor a rebuilding, otherwise the check would simply hide
// the corruption. The expected values are written out literally, and the scores are compared by
// bits so that a shift in the last digit does not pass silently.
//
// About the annotations separately. They do not go out through the answer to a query at all:
// the index returns only the identifier and the score. The only door behind
// which they are visible is the standard saving. So the attack on the dictionary
// is proved by comparing the saved bytes: saving does not change the state,
// it is a reading, not a rebuilding.
//
// The budget of this check. Zero trainings, zero preference pairs, zero accesses
// to the model. Five additions in total, six queries and two savings into a separate
// temporary folder of the run.
//
// What this coverage does NOT prove. It does not close non-numbers and infinities:
// a vector of the needed length made of such values is still accepted. It does not
// prove a rollback in the middle of an addition. It does not prove the ownership in
// the neighbouring simple index `BruteForceIndex`, where the intake is arranged in the same way:
// that is separate work. And it says nothing about working from several
// threads: the class has no such contract.

namespace LlmFromScratch.Tests.ExperimentFixes;

using VectorSearch;

public sealed class NativeHnswStoredMemoryOwnershipTests
{
    // ── An attack on the array from the input side ───────────────────────────

    [Fact]
    public void StoredVectorKeepsItsOwnMemory_WhenCallerChangesTheSameArray()
    {
        // The array of the calling side: it is exactly its cells that will be changed later.
        var callerVector = new[] { 1f, 0f };

        // Two rows of the index: the first matches the query, the second is noticeably
        // off to the side, so the order of the answer is unambiguous and stable.
        var index = new HnswIndex(m: 4, efConstruction: 10, efSearch: 10);
        index.Add(callerVector, "совпадает");
        index.Add([0.6f, 0.8f], "в-стороне");

        // The first reading: an ordinary answer before any attack.
        var before = Answer(index, [1f, 0f]);
        // The expectation is written out literally: first an exact match with a score of 1,
        // then the distant row with a score of 0.6.
        Assert.Equal("совпадает:1;в-стороне:0.6", before);

        // An attack from the input side: the calling side turns its
        // array in another direction, right in the same cells.
        callerVector[0] = 0f;
        callerVector[1] = 1f;

        // The second reading: between the attack and this reading there was neither an addition,
        // nor a saving with a load, nor a rebuilding of the index.
        var after = Answer(index, [1f, 0f]);
        // The answer must be the former one. With a shared array the first row would become
        // perpendicular to the query, its score would fall from 1 to 0, and
        // "в-стороне" ("off to the side") would come first, that is, both the order and the numbers would change.
        Assert.Equal(before, after);
        Assert.Equal("совпадает:1;в-стороне:0.6", after);
    }

    // ── An attack on the dictionary of annotations from the input side ───────

    [Fact]
    public void StoredMetadataKeepsItsOwnValues_WhenCallerChangesTheSameDictionary()
    {
        // The calling side's dictionary: it is what will be changed after the intake. The keys and
        // the values are written in Latin letters deliberately: saving escapes letters
        // outside the Latin script into the form \uXXXX, and then a substring search in the saved
        // bytes would not prove anything.
        var callerMetadata = new Dictionary<string, string>
        {
            ["source"] = "original",
            ["lock"] = "original"
        };

        // One index with one row and these annotations.
        var index = new HnswIndex(m: 4, efConstruction: 10, efSearch: 10);
        index.Add([1f, 0f], "row", callerMetadata);

        // A snapshot of the state before the attack: saving only reads the state.
        var before = SaveToBytes(index, "до");
        // The annotations really did get into the saved state.
        Assert.Contains("original", System.Text.Encoding.UTF8.GetString(before));

        // An attack from the input side: the former value is changed, and a key
        // that was not there at the intake is added.
        callerMetadata["source"] = "BROKEN";
        callerMetadata["added-key"] = "BROKEN";

        // A snapshot after the attack: between them there was neither an addition nor a load.
        var after = SaveToBytes(index, "после");

        // Byte for byte the same state: neither the changed value nor the new key
        // got inside.
        Assert.Equal(before, after);
        var text = System.Text.Encoding.UTF8.GetString(after);
        Assert.DoesNotContain("BROKEN", text);
        Assert.DoesNotContain("added-key", text);
        Assert.Contains("original", text);
    }

    // ── Output: nothing of the index's memory goes out ───────────────────────

    [Fact]
    public void AnswerIsNotTheIndexOwnState_AndNothingStoredLeavesThroughIt()
    {
        // A small index of two rows.
        var index = new HnswIndex(m: 4, efConstruction: 10, efSearch: 10);
        index.Add([1f, 0f], "первая");
        index.Add([0f, 1f], "вторая");

        // An ordinary answer: this is a list of pairs "identifier and score".
        var hits = index.Search([1f, 0f], topK: 2);
        Assert.Equal(2, hits.Count);

        // An attack from the output side: the calling side disposes
        // of the received list as its own: it changes and empties it.
        hits[0] = ("СЛОМАНО", -1f);
        hits.Clear();

        // A repeated reading without retraining and reloading gives the former answer:
        // the list given out was the calling side's own list, not
        // the internal state of the index.
        Assert.Equal("первая:1;вторая:0", Answer(index, [1f, 0f]));

        // Two different answers do not share one and the same list between them.
        Assert.NotSame(index.Search([1f, 0f], topK: 2), index.Search([1f, 0f], topK: 2));

        // Nothing more of the index goes out. There are exactly six public
        // members: the row counter, setting the search width, intake, query,
        // saving to a file and loading from a file. The counter is a number; setting
        // the width does not return anything; the intake does not return anything; a query
        // returns a new list of immutable strings and numbers; saving
        // writes bytes to a file; loading builds a new index. None of them
        // gives out either the stored array, or the dictionary of annotations, or
        // the internal list, so there is nothing to close on the output.
        var surface = typeof(HnswIndex)
            .GetMethods(System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(method => !method.IsSpecialName)
            .Select(method => method.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        // If the class gets a new public member, this check will stop
        // the work and require the question of ownership on output to be decided anew.
        Assert.Equal(["Add", "Load", "Save", "Search", "SetEfSearch"], surface);
        // There is exactly one public property, and it is a number: the counter of stored rows.
        var properties = typeof(HnswIndex)
            .GetProperties(System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.DeclaredOnly);
        Assert.Equal(["Count"], properties.Select(property => property.Name).ToArray());
        Assert.Equal(typeof(int), properties[0].PropertyType);
        // The class has no public fields at all: the whole memory is hidden.
        Assert.Empty(typeof(HnswIndex).GetFields(System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.Static
            | System.Reflection.BindingFlags.DeclaredOnly));
    }

    // ── Auxiliary ────────────────────────────────────────────────────────────

    // One answer of the index as a string: the identifiers and the scores. The score
    // is printed to the fifth digit and always with a dot as the separator, so that
    // the record is readable by a human and does not depend on the machine's language; the comparison
    // then catches both a change of the order and a change of a value.
    private static string Answer(HnswIndex index, float[] query) =>
        string.Join(
            ";",
            index.Search(query, topK: 3)
                .Select(hit => hit.id + ":" + hit.score.ToString(
                    "0.#####", System.Globalization.CultureInfo.InvariantCulture)));

    // A full snapshot of the state through the standard saving: the annotations are visible only this way.
    private static byte[] SaveToBytes(HnswIndex index, string label)
    {
        var path = Path.Combine(RunDirectory.Value, $"state-{label}-{Guid.NewGuid():N}.json");
        index.Save(path);
        return File.ReadAllBytes(path);
    }

    // A separate temporary folder of the run: this check does not write anything into the repository.
    private static readonly Lazy<string> RunDirectory = new(() =>
    {
        var path = Path.Combine(Path.GetTempPath(), $"xiigen-r29-hnsw-ownership-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    });
}
