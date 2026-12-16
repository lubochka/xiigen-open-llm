// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the vector shape check in the standard nearest-neighbour
// index (work R11 of repair plan 98 from the folder docs/plans/
// replanning-possible-diffs/fixes-based-on-experiments, finding §7 of audit 97).
//
// What is checked here, in human terms. The neighbour index stores learned
// vectors and answers a query with the nearest of them. All the vectors of one index
// must be of one length: the comparison goes component by component. The question is simple:
// what happens if a vector of another length comes to the input.
//
// What was broken. The first four lines of the add method appended
// the vector, the identifier and the metadata to three lists of its own and only after this
// called the random number generator for a level. There was no length check anywhere.
// So a foreign record already lay in the memory of the index, the counter had already grown,
// a draw of the generator had already been spent, while the failure of going beyond the bounds
// of an array happened later, during the walk, that is, already on top of a corrupted
// state. For a trained memory this is quiet corruption: there was nothing
// to return the former state with.
//
// How this is proved. The published frozen trained material
// of experiment twenty-one is taken: eight vectors of dimension 64 with the identifiers
// u1..u8 and twelve query vectors of the same dimension. The bytes of the material
// are fixed by a fingerprint right in this file, so a substitution of the input is visible at once.
// From these eight vectors ONE standard sample is built by eight ordinary
// additions and is saved by the standard saving. This is a restoration
// of the index, not a repetition of training the tokenizer or the embeddings: there is not a single fitting
// of the vocabulary and not a single weight update here. Further on the wrong and the right
// cases each receive one independent standard load of this sample.
//
// The reference of the answers is taken BEFORE the intervention: twelve queries before the wrong
// addition and the same twelve after. Between them there is neither a repeated load,
// nor a rebuilding, nor a saving and restoration: otherwise the check would simply hide
// the corruption.
//
// The budget of this check. Zero fittings of the tokenizer and the embeddings, zero weight
// updates; one sample of eight additions; two independent loads of the sample;
// twelve queries before and twelve after for the wrong case plus one
// membership search for the right one. The small indexes of two or three components in
// the checks of the query shape and of loading do not use the trained material and
// do not spend the budget of the trained material.
//
// What this coverage does NOT prove. It does not check non-numbers and infinities:
// a vector of the needed length made of such values is accepted here, and that is a separate
// contract. It does not prove that the index owns the passed array:
// the calling side still holds the same array. It does not prove
// a rollback in the middle of an addition: it is only proven that the refusal happens BEFORE the first
// changing line, not that an interruption in the middle can be rolled back.
// The consistency of the entry point and of the graph with the number of nodes on loading is not
// checked: what is checked is the vector lengths and the equality of the number of rows in the four
// main sets.
//
// Note 01.11.2026 (executor), the ninth work of the repair. The phrase given above
// is the limit of the FORMER work R11, it is kept as it was. Now this
// limit is closed: loading checks the entry point, the levels and the neighbours, and below in
// this same file the section "Loading: the entry point, the levels and the neighbours" is added, with
// seven refusal cases and one case of accepting a real saved
// state. What is still NOT checked on loading: a node deeper than the top
// level, a node's reference to itself, repeated neighbours, the mutuality of edges,
// the reachability of all the nodes by the walk, the positivity of the number of neighbours and of the search
// widths, non-numbers and infinities in the saved coordinates, repeated
// identifiers. These are separate contracts, not a part of this work.
//
// Note 01.11.2026, the second (executor), the ninth work of the repair: its
// gaps found by the audit after experiment eighty-eight (plan 116 and
// the analysis RF02/RF09 of the same date). The phrase above "the positivity of the number of neighbours and
// of the search widths is not checked" is kept as the limit of the FORMER work, but
// is partly closed: the BUILD width is now checked both on loading and in
// the constructor, because with zero the next addition does not find a single
// neighbour and the new node stays detached from the old knowledge. The number of neighbours
// and the SEARCH width are still not checked: the search width has no defect
// (the public search takes the larger of it and the requested number of answers), while
// the number of neighbours needs its own policy of permissible values.
//
// The second closed gap is the oracle of the acceptance case. The former case
// `LoadAcceptsRealSavedStateWithTwoLevelsUnchanged` is called a two-level one but
// reads a sample that is assembled anew by eight random additions, and
// asserts only the count of eight and one self-hit; neither the entry point, nor
// the top level, nor the graph is compared, so it would pass even on
// a single-level graph. This case is left as it was, and next to it
// `LoadPreservesFrozenNavigationAndAnswers` is added, which loads the verified bytes
// DIRECTLY, without a rebuilding, and compares structurally the entry point, the top
// level, the graph, the coordinates, the identifiers and the settings, and then twelve
// nearest answers of its own on the second frozen set. The new cases do not touch
// the former lazy sample.
//
// Note 01.11.2026, the third (executor), the ninth work of the repair: its two
// remaining inter-node checks (the refined contract of repair 114 and
// the published audit of execution boundaries 116 of the same date; the versions of
// the published tip were read, because the copy of the contract on disk diverges from it).
// The phrase of the first note above "what is still NOT checked on loading: a node
// deeper than the top level …" is kept as the limit of the FORMER work and is now
// partly closed: two checks are added, a neighbour must live up to the level
// of the reference, and the declared top must equal the depth of the deepest node,
// not only the depth of the entry point. The third check of the contract, that the entry point
// belongs to the global top level, deliberately has no separate line: from
// the equality of the entry point's depth to the declared top and the equality to the same top
// of the global maximum the third equality follows, and a separate refusal code would be
// unreachable.
//
// What of the same phrase is NOT closed and stays as separate contracts: a node's reference
// to itself (it is legitimate and is checked by a positive control), repeated
// neighbours, the mutuality of edges, the reachability of all the nodes by the walk, non-numbers and
// infinities in the saved coordinates, repeated identifiers.
//
// Why the former accuracy panel did not catch this defect is measured by
// the published evidence of the audit, not assumed: the former loading accepted both
// corrupted copies, and on both of them all twelve check queries
// returned the expected identifiers. The zero level of this state is complete,
// each of the eight nodes is linked with all the others, so going through the lower
// level finds the right answer regardless of the damage above.
//
// What the new cases do NOT prove. The native acceptance quota of the plan (three additions,
// three savings, six loads, twenty-two searches and a reading by a fresh process
// with a receipt) is NOT fulfilled here: the build and the run of the platform are closed by the rights
// of the session, so this part is marked as not performed, not as passed.
// A reading by a fresh process is not done in the permanent check at all: that is the work
// of the native experiment host.

namespace LlmFromScratch.Tests.ExperimentFixes;

using System.Security.Cryptography;
using System.Text.Json;
using VectorSearch;

public sealed class NativeHnswShapePreflightTests
{
    // The fingerprints of the frozen material, recorded before the run. If the bytes
    // change, the check will stop on them and will not quietly give another answer.
    private const string FrozenIndexSha = "f9fc76519f366d13e81925e77c9e47966beb934bf948feea9d67726a29544c4f";
    private const string FrozenArmSha = "2bdcf0745f34f64bbbcab561a2b4c92b0450b786eccf83f69d39eabf3eacc3a1";

    // The second frozen set of queries of the same experiment: its twelve answers
    // check the preservation of the navigation below. The fingerprint is fixed in the same way as for
    // the two neighbouring sets.
    private const string FrozenArmBSha = "253eba7b0231d2164a776397ea6fe1ed9ab8f91cba5cb9aae6d4f9a4fe8d89a6";

    // The accepted dimension of the frozen trained material.
    private const int FrozenDimensions = 64;

    // One sample for the whole run: eight additions of frozen vectors and
    // one standard saving. After that each case loads it anew.
    private static readonly Lazy<string> NativeFixture = new(BuildNativeFixtureOnce);

    // ── A wrong shape: a refusal before any change of the state ─────────────

    [Fact]
    public void InvalidVectorIsRejectedBeforeAnyStateChange()
    {
        // An independent standard load of the sample, number one.
        var index = HnswIndex.Load(NativeFixture.Value);
        // The sample contains exactly eight trained rows.
        Assert.Equal(8, index.Count);

        // The reference of the answers is taken BEFORE the intervention: twelve queries.
        var queries = FrozenQueryVectors();
        Assert.Equal(12, queries.Count);
        var answersBefore = queries.Select(q => Answer(index, q.Vector)).ToList();

        // A full snapshot of the state before the intervention: it includes the counter,
        // the identifiers, the metadata, the graph, the entry point and the top level.
        var stateBefore = SaveToBytes(index, "before");

        // The wrong case of the experiment: the trained row u1 truncated from 64 to 63.
        var source = FrozenStoredVectors().Single(row => row.Id == "u1").Vector;
        var truncated = source.Take(63).ToArray();
        Assert.Equal(63, truncated.Length);

        // The refusal comes as a violation of the call contract with a named reason.
        var rejection = Assert.Throws<ArgumentException>(() => index.Add(truncated, "bad"));
        Assert.Contains("VECTOR_DIMENSION_MISMATCH: expected 64, actual 63", rejection.Message);

        // The counter did not move.
        Assert.Equal(8, index.Count);

        // Byte for byte the same snapshot: the identifiers, the metadata, the graph, the entry
        // point and the top level stayed the same. The new identifier "bad"
        // is absent from the state.
        var stateAfter = SaveToBytes(index, "after");
        Assert.Equal(stateBefore, stateAfter);
        Assert.DoesNotContain("\"bad\"", System.Text.Encoding.UTF8.GetString(stateAfter));

        // The same twelve queries after the intervention: between the refusal and this
        // reading there was neither a load, nor a rebuilding, nor a restoration.
        var answersAfter = queries.Select(q => Answer(index, q.Vector)).ToList();
        Assert.Equal(answersBefore, answersAfter);
    }

    // ── A right shape: it is accepted and found ─────────────────────────────

    [Fact]
    public void ValidVectorWithNewIdIsAcceptedAndFound()
    {
        // An independent standard load of the sample, number two.
        var index = HnswIndex.Load(NativeFixture.Value);
        Assert.Equal(8, index.Count);

        // A right vector of the needed dimension from the same frozen material,
        // with a new identifier: there is no such vector among the eight stored ones.
        var admitted = FrozenQueryVectors().Single(q => q.Id == "e1").Vector;
        Assert.Equal(FrozenDimensions, admitted.Length);

        // An ordinary addition passes.
        index.Add(admitted, "valid-64");
        Assert.Equal(9, index.Count);

        // One membership search: the added vector itself returns itself.
        var hits = index.Search(admitted, topK: 1);
        Assert.Single(hits);
        Assert.Equal("valid-64", hits[0].id);
        Assert.Equal(1f, hits[0].score, precision: 5);
    }

    // ── An empty vector: a refusal even for the very first one ──────────────

    [Fact]
    public void EmptyVectorIsRejectedEvenAsTheVeryFirstOne()
    {
        // An empty index: there is no accepted dimension yet.
        var index = new HnswIndex();

        // An absent array is also a violation of the call contract, not an answer.
        Assert.Throws<ArgumentNullException>(() => index.Add(null!, "missing"));
        Assert.Equal(0, index.Count);

        // An empty vector as the first one would fix a dimension of zero and lock
        // the index forever, so it is rejected here too.
        var rejection = Assert.Throws<ArgumentException>(() => index.Add([], "empty"));
        Assert.Contains("VECTOR_EMPTY", rejection.Message);
        Assert.Equal(0, index.Count);

        // The refusal did not spoil the index: an ordinary first vector is still accepted,
        // and it is what sets the accepted dimension.
        index.Add([1f, 0f], "first");
        Assert.Equal(1, index.Count);
        Assert.Equal("first", index.Search([1f, 0f], topK: 1)[0].id);
    }

    // ── A query of another length ───────────────────────────────────────────

    [Fact]
    public void SearchRejectsQueryOfAnotherLength()
    {
        // An empty index answers a query of any length with an empty list:
        // the former behaviour is kept, the early return stands before the check.
        Assert.Empty(new HnswIndex().Search([1f, 0f, 0f], topK: 5));

        // An index with an accepted dimension of two.
        var index = new HnswIndex(m: 4, efConstruction: 10, efSearch: 10);
        index.Add([1f, 0f], "a");
        index.Add([0f, 1f], "b");

        // A query of three components is rejected before the first comparison.
        var rejection = Assert.Throws<ArgumentException>(() => index.Search([1f, 0f, 0f], topK: 1));
        Assert.Contains("QUERY_DIMENSION_MISMATCH: expected 2, actual 3", rejection.Message);

        // An absent query is rejected in the same place, before the first comparison.
        Assert.Throws<ArgumentNullException>(() => index.Search(null!, 1));

        // A query of the needed length answers as before.
        Assert.Equal("a", index.Search([1f, 0.1f], topK: 1)[0].id);
    }

    // ── Loading: an absent set and a saved vector without components ────────

    [Fact]
    public void LoadRejectsMissingCollectionAndEmptyStoredVector()
    {
        // The vector set is absent as a whole: the mandatory field is not there.
        var missing = WriteIndexJson(vectors: "null", ids: "[]", meta: "[]", graph: "[]");
        Assert.Contains(
            "INDEX_COLLECTION_MISSING",
            Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(missing)).Message);

        // A saved vector without components would set an accepted dimension of zero
        // and lock the index: not a single query of such a length comes.
        var empty = WriteIndexJson(vectors: "[[]]", ids: "[\"a\"]", meta: "[{}]", graph: "[[[]]]");
        Assert.Contains(
            "INDEX_VECTOR_EMPTY: stored vector 0",
            Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(empty)).Message);

        // An absent saved vector is rejected in the same place, not by a crash
        // on an empty reference when its length is read.
        var hole = WriteIndexJson(vectors: "[[1.0,0.0],null]", ids: "[\"a\",\"b\"]", meta: "[{},{}]", graph: "[[[1]],[[0]]]");
        Assert.Contains(
            "INDEX_VECTOR_EMPTY: stored vector 1",
            Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(hole)).Message);
    }

    // ── Loading: different lengths of the saved vectors ─────────────────────

    [Fact]
    public void LoadRejectsStoredVectorsOfDifferentLength()
    {
        // A saved index where the second vector is one component longer.
        var path = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0,0.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[[1]],[[0]]]");

        // An unfit instance is not given out.
        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(path));
        Assert.Contains("INDEX_VECTOR_DIMENSION_MISMATCH", rejection.Message);
    }

    // ── Loading: diverged counters of the main sets ─────────────────────────

    [Fact]
    public void LoadRejectsInconsistentCollectionCounts()
    {
        // Two vectors but only one identifier: the sets have diverged.
        var path = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\"]",
            meta: "[{},{}]",
            graph: "[[[1]],[[0]]]");

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(path));
        Assert.Contains("INDEX_COUNT_MISMATCH", rejection.Message);
    }

    // ── Loading: the entry point, the levels and the neighbours ─────────────
    //
    // The ninth work of the repair. Before it loading copied the entry point, the top
    // level and the whole neighbour graph without a check, so a substituted or truncated
    // file became a usable index and broke later: an entry point beyond the
    // number of nodes by an index exception on the very first walk, a neighbour beyond the number
    // of nodes by the same exception but only when a query reached this node,
    // an absent list of levels by an unclear access to an empty reference in
    // the copying loop, while the two quietest states (an entry point of −1 with
    // saved vectors and a node without the zero level) did not give an exception at all
    // and simply answered wrongly. Each case below is named by its own refusal code on
    // loading; each has a twin with one corrected field, which
    // is still loaded and answers: this way it is visible that the refusal is about the field, not about
    // the file as a whole.

    [Fact]
    public void LoadRejectsEntryPointOutsideStoredNodes()
    {
        // Two saved nodes, while the entry point names the seventh.
        var broken = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[[1]],[[0]]]",
            entryPoint: 7);

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_ENTRY_POINT_OUT_OF_RANGE: entry point 7 is not one of the 2 stored nodes.", rejection.Message);

        // The same file with the only field corrected is loaded and answers.
        var repaired = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[[1]],[[0]]]",
            entryPoint: 0);
        Assert.Equal("a", HnswIndex.Load(repaired).Search([1f, 0f], topK: 1)[0].id);
    }

    [Fact]
    public void LoadRejectsMissingEntryPointOverStoredNodes()
    {
        // The quietest state: the vectors are saved, but there is no entry point. The former
        // loading accepted such a file, and after that any query received an empty
        // list with a non-empty counter, a confidently wrong answer without an exception.
        var broken = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[[1]],[[0]]]",
            entryPoint: -1);

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_ENTRY_POINT_OUT_OF_RANGE: entry point -1 is not one of the 2 stored nodes.", rejection.Message);
    }

    [Fact]
    public void LoadRejectsNavigationStateOnAnIndexWithNoVectors()
    {
        // An empty set of vectors, but the navigation asserts a zero node. The former
        // loading accepted this, and then any query received a complaint about the length
        // of the query, a message not about the real reason.
        var broken = WriteIndexJson(vectors: "[]", ids: "[]", meta: "[]", graph: "[]", entryPoint: 0, maxLevel: 0);

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_EMPTY_STATE_INCONSISTENT", rejection.Message);

        // A real empty saved index is still loaded and answers
        // with an empty list: this work does not forbid the empty case.
        var empty = WriteIndexJson(vectors: "[]", ids: "[]", meta: "[]", graph: "[]", entryPoint: -1, maxLevel: -1);
        var loaded = HnswIndex.Load(empty);
        Assert.Equal(0, loaded.Count);
        Assert.Empty(loaded.Search([1f, 0f], topK: 3));
    }

    [Fact]
    public void LoadRejectsNodeWithoutItsListOfLevels()
    {
        // The first node has no list of levels. The former loading crashed here
        // with an access to an empty reference in the copying loop, without a named reason.
        var broken = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[null,[[0]]]");

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_GRAPH_NODE_MISSING: node 0 has no list of levels.", rejection.Message);
    }

    [Fact]
    public void LoadRejectsNodeWithoutLevelZero()
    {
        // The first node's list of levels is empty. The former loading accepted such
        // a file, and the node became barren: the walk through it does not lead anywhere.
        var broken = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[],[[0]]]");

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_GRAPH_NODE_EMPTY: node 0 has no level zero", rejection.Message);
    }

    [Fact]
    public void LoadRejectsLevelWithoutItsListOfNeighbours()
    {
        // There is a level, but there is no list of neighbours on it: the same access to an empty
        // reference in the former copying loop.
        var broken = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[null],[[0]]]");

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_GRAPH_LEVEL_MISSING: node 0 level 0 has no list of neighbours.", rejection.Message);
    }

    [Fact]
    public void LoadRejectsNeighbourOutsideStoredNodes()
    {
        // The first node refers to the fifth with two saved. The former loading
        // accepted this, while the index exception came later and only
        // when a query reached this reference.
        var broken = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[[5]],[[0]]]");

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_NEIGHBOUR_OUT_OF_RANGE: node 0 level 0 points at node 5", rejection.Message);

        // A negative reference is rejected with the same code.
        var negative = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[[-1]],[[0]]]");
        Assert.Contains(
            "INDEX_NEIGHBOUR_OUT_OF_RANGE: node 0 level 0 points at node -1",
            Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(negative)).Message);
    }

    [Fact]
    public void LoadRejectsTopLevelThatDisagreesWithTheEntryPoint()
    {
        // The entry point has one level, while the top level in the file is the third. The former
        // loading accepted this, and the descent silently did nothing: the walk started
        // from a level that the entry point does not have.
        var broken = WriteIndexJson(
            vectors: "[[1.0,0.0],[0.0,1.0]]",
            ids: "[\"a\",\"b\"]",
            meta: "[{},{}]",
            graph: "[[[1]],[[0]]]",
            entryPoint: 0,
            maxLevel: 3);

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains("INDEX_MAX_LEVEL_MISMATCH: top level 3 disagrees with the 1 levels of entry point 0.", rejection.Message);
    }

    [Fact]
    public void LoadAcceptsRealSavedStateWithTwoLevelsUnchanged()
    {
        // The main protection against a false refusal: the real saved state
        // of experiment twenty-one, assembled by ordinary additions, has the fifth node as its entry
        // point and the first level as its top level with eight nodes. The new
        // checks must accept it without changes.
        var index = HnswIndex.Load(NativeFixture.Value);
        Assert.Equal(8, index.Count);

        // A stored vector finds itself: the graph is copied in full and the walk works.
        var stored = FrozenStoredVectors().Single(row => row.Id == "u1").Vector;
        var hits = index.Search(stored, topK: 1);
        Assert.Single(hits);
        Assert.Equal("u1", hits[0].id);
        Assert.Equal(1f, hits[0].score, precision: 5);
    }

    // ── Loading: a continuation parameter, not the state ────────────────────
    //
    // The ninth work of the repair, the second gap (plan 116, the analysis RF02/RF09 of
    // 1 November 2026). The former ninth work closed the state of the navigation and did NOT
    // close its parameters: the build width is stored as an ordinary integer, so
    // an absent field gives zero on parsing, and loading passed this zero
    // to the constructor as it is. With a zero width the next addition does not find
    // a single neighbour, the new node stays unlinked, while the index is considered
    // valid and answers. The three cases below are exactly the three copies of the
    // verified initial state assigned by the plan: the field removed, zero, minus one.

    [Fact]
    public void LoadRejectsMissingOrNonPositiveConstructionBeam()
    {
        // The field is removed as a whole: parsing leaves zero, and the refusal names this zero.
        var removed = WriteFrozenIndexWithBeam(null);
        Assert.Contains(
            "INDEX_CONSTRUCTION_BEAM_INVALID: construction beam 0 is not positive",
            Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(removed)).Message);

        // The field is written as zero explicitly: the same refusal, the same named value.
        var zero = WriteFrozenIndexWithBeam("0");
        Assert.Contains(
            "INDEX_CONSTRUCTION_BEAM_INVALID: construction beam 0 is not positive",
            Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(zero)).Message);

        // A negative value is rejected with the same code with its value.
        var negative = WriteFrozenIndexWithBeam("-1");
        Assert.Contains(
            "INDEX_CONSTRUCTION_BEAM_INVALID: construction beam -1 is not positive",
            Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(negative)).Message);

        // The main protection against a false refusal: the same verified state with an explicit
        // width of 64 is still loaded and answers. The refusal is about the field, not about the file.
        var untouched = CopyFrozenIndexToTemp();
        var index = HnswIndex.Load(untouched);
        Assert.Equal(8, index.Count);

        // And a direct creation of an instance rejects an unfit width in the same place where
        // it gets into the instance: this is a call contract, not an answer.
        var direct = Assert.Throws<ArgumentOutOfRangeException>(
            () => new HnswIndex(m: 8, efConstruction: 0, efSearch: 32));
        Assert.Contains("INDEX_CONSTRUCTION_BEAM_INVALID", direct.Message);
    }

    // ── Loading: inter-node agreements of the levels ────────────────────────
    //
    // The ninth work of the repair, the two remaining inter-node checks (the refined
    // contract of repair 114-post88-addressed-repair-plan-2026-11-01, the section
    // on a consistent graph; the published audit of execution boundaries
    // 116-post89-execution-boundary-audit-2026-11-01, the section on two separate
    // loading contracts).
    //
    // The former checks saw that each neighbour is one of the saved nodes and
    // that the declared top matches the depth of the ENTRY POINT. They did not see two
    // things: that a neighbour named at level l itself lives up to level l, and that
    // the declared top equals the depth of the DEEPEST node. Both kinds of damage
    // are quiet: both branches of the navigation ask whether the current node has the level,
    // so an edge to an absent level does not fail with an error but shortens
    // the descent, while a node deeper than the declared top is not visited at all.
    //
    // Why the accuracy panel did not catch this is measured, not assumed. In
    // the published evidence of the audit the former loading ACCEPTED both corrupted
    // copies, and on both of them all twelve check queries returned
    // the expected identifiers: the zero level of this state is complete, each of
    // the eight nodes is linked with all the others, so going through the lower level
    // finds the right answer regardless of the damage above.

    [Fact]
    public void LoadRejectsUpperEdgeToNodeWithoutThatLevel()
    {
        // Exactly one change of the verified state: the top level of the entry
        // point, which is empty in a sound state, begins to refer to node
        // 0, while that node has only the zero level.
        var broken = WriteFrozenIndexWithGraphEdit("[[4,0,1,2,3,6,7],[]]", "[[4,0,1,2,3,6,7],[0]]");

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains(
            "INDEX_NEIGHBOUR_LEVEL_MISSING: node 5 level 1 points at node 0, which has only 1 levels and therefore no level 1",
            rejection.Message);

        // The main protection against a false refusal: the same state without this change
        // is still loaded and answers. The refusal is about the edge, not about the file.
        var index = HnswIndex.Load(CopyFrozenIndexToTemp());
        Assert.Equal(8, index.Count);
        var stored = FrozenStoredVectors().Single(row => row.Id == "u1").Vector;
        Assert.Equal("u1", index.Search(stored, topK: 1)[0].id);
    }

    [Fact]
    public void LoadRejectsNodeDeeperThanTheDeclaredTopLevel()
    {
        // Exactly one change: node 0, which is not the entry point, receives two
        // additional empty levels, and its depth becomes the second with
        // the first as the declared top level. The former check did not see this:
        // it compares the top only with the depth of the entry point, and that did not change.
        var broken = WriteFrozenIndexWithGraphEdit("[[1,2,3,4,5,6,7]]", "[[1,2,3,4,5,6,7],[],[]]");

        var rejection = Assert.Throws<InvalidOperationException>(() => HnswIndex.Load(broken));
        Assert.Contains(
            "INDEX_MAX_LEVEL_NOT_GLOBAL: top level 1 disagrees with the deepest stored node 0, whose top level is 2",
            rejection.Message);

        // The same protection against a false refusal on the unchanged state.
        Assert.Equal(8, HnswIndex.Load(CopyFrozenIndexToTemp()).Count);
    }

    [Fact]
    public void LoadAcceptsEmptyAndSingleNodeIndexes()
    {
        // The positive controls named by the contract separately: the new checks must accept
        // an empty and a single-node index.
        //
        // A real empty saved index: the policy of the empty value,
        // an entry point of minus one and a top of minus one, is kept without changes.
        var empty = HnswIndex.Load(WriteIndexJson(vectors: "[]", ids: "[]", meta: "[]", graph: "[]", entryPoint: -1, maxLevel: -1));
        Assert.Equal(0, empty.Count);
        Assert.Empty(empty.Search([1f, 0f], topK: 3));

        // A single-node index with one level: the global maximum of the depths, zero,
        // equals the declared top, and there are no neighbours at all.
        var flat = HnswIndex.Load(WriteIndexJson(vectors: "[[1.0,0.0]]", ids: "[\"a\"]", meta: "[{}]", graph: "[[[]]]", entryPoint: 0, maxLevel: 0));
        Assert.Equal(1, flat.Count);
        Assert.Equal("a", flat.Search([1f, 0f], topK: 1)[0].id);

        // A single-node index with two levels: the only node is itself
        // the deepest one, so the equality holds here too.
        var tall = HnswIndex.Load(WriteIndexJson(vectors: "[[1.0,0.0]]", ids: "[\"a\"]", meta: "[{}]", graph: "[[[],[]]]", entryPoint: 0, maxLevel: 1));
        Assert.Equal(1, tall.Count);
        Assert.Equal("a", tall.Search([1f, 0f], topK: 1)[0].id);

        // A node's reference to itself at the top level is legitimate: it has that level.
        // This work does not require mutuality or the absence of self-references.
        var self = HnswIndex.Load(WriteIndexJson(vectors: "[[1.0,0.0]]", ids: "[\"a\"]", meta: "[{}]", graph: "[[[],[0]]]", entryPoint: 0, maxLevel: 1));
        Assert.Equal(1, self.Count);
        Assert.Equal("a", self.Search([1f, 0f], topK: 1)[0].id);
    }

    // ── Loading: the preservation of the frozen navigation and of its answers ──
    //
    // The ninth work of the repair, the third gap of the same analysis: the former acceptance
    // case is called a two-level one but reads a sample that is assembled anew
    // by eight random additions, so neither the entry point, nor the top
    // level, nor the graph is compared at all, and the case passes even on
    // a single-level graph. Here the saved state is loaded DIRECTLY, without
    // a rebuilding, and is compared structurally. This case does not touch the former
    // lazy sample.

    [Fact]
    public void LoadPreservesFrozenNavigationAndAnswers()
    {
        // The frozen bytes are copied into a temporary folder: the experiment's file itself is not
        // edited under any circumstances.
        var frozenText = System.Text.Encoding.UTF8.GetString(ReadFrozen("S0/index.json", FrozenIndexSha));
        var source = CopyFrozenIndexToTemp();

        // One standard load and one standard saving: not a single addition.
        var index = HnswIndex.Load(source);
        var savedPath = Path.Combine(TempDirectory(), $"frozen-roundtrip-{Guid.NewGuid():N}.json");
        index.Save(savedPath);

        using var before = JsonDocument.Parse(frozenText);
        using var after = JsonDocument.Parse(File.ReadAllText(savedPath));

        // The original values of the navigation and of the settings are written out literally, not taken
        // from the same file: a substitution of the harness is visible at once.
        Assert.Equal(5, before.RootElement.GetProperty("EntryPoint").GetInt32());
        Assert.Equal(1, before.RootElement.GetProperty("MaxLevel").GetInt32());
        Assert.Equal(8, before.RootElement.GetProperty("M").GetInt32());
        Assert.Equal(64, before.RootElement.GetProperty("EfConstruction").GetInt32());
        Assert.Equal(32, before.RootElement.GetProperty("EfSearch").GetInt32());

        // The same five fields after loading and saving equal the original ones.
        foreach (var field in new[] { "EntryPoint", "MaxLevel", "M", "EfConstruction", "EfSearch" })
            Assert.Equal(
                before.RootElement.GetProperty(field).GetInt32(),
                after.RootElement.GetProperty(field).GetInt32());

        // The identifiers, the coordinates and the whole neighbour graph are compared structurally,
        // not by the condition "the count stayed eight".
        Assert.Equal(ReadIds(before), ReadIds(after));
        Assert.Equal(ReadVectors(before), ReadVectors(after));
        Assert.Equal(ReadGraph(before), ReadGraph(after));

        // Twelve nearest answers of its own on the second frozen set:
        // the expected identifier is taken from the saved observations, not from
        // the current answer of the index.
        var expected = FrozenQueryAnswersB();
        Assert.Equal(12, expected.Count);
        foreach (var (id, query, expectedFirst) in expected)
        {
            var hits = index.Search(query, topK: 1);
            Assert.Single(hits);
            Assert.Equal(expectedFirst, hits[0].id);
        }
    }

    // ── A continued addition on top of a restored state ─────────────────────
    //
    // A separate case, as the plan requires: it checks another mechanism than
    // the preservation of the frozen navigation and so is not merged with it.

    [Fact]
    public void SaveLoadPreservesFurtherNativeAdd()
    {
        // A small index with the settings assigned by the plan.
        var index = new HnswIndex(m: 4, efConstruction: 20, efSearch: 10);

        // Before the additions both queries do not find anything.
        Assert.Empty(index.Search([1f, 0f, 0f], topK: 1));
        Assert.Empty(index.Search([0f, 1f, 0f], topK: 1));

        // Two ordinary additions and two self-hits.
        index.Add([1f, 0f, 0f], "a");
        index.Add([0f, 1f, 0f], "b");
        Assert.Equal("a", index.Search([1f, 0f, 0f], topK: 1)[0].id);
        Assert.Equal("b", index.Search([0f, 1f, 0f], topK: 1)[0].id);

        // Saving and a standard load: the state survives the round trip.
        var first = Path.Combine(TempDirectory(), $"further-first-{Guid.NewGuid():N}.json");
        index.Save(first);
        var restored = HnswIndex.Load(first);

        // A continued addition on top of the restored state.
        restored.Add([0f, 0f, 1f], "c");
        Assert.Equal(3, restored.Count);

        // All three self-hits are right: the old knowledge and the new are linked.
        Assert.Equal("a", restored.Search([1f, 0f, 0f], topK: 1)[0].id);
        Assert.Equal("b", restored.Search([0f, 1f, 0f], topK: 1)[0].id);
        Assert.Equal("c", restored.Search([0f, 0f, 1f], topK: 1)[0].id);

        // A second saving: the continued state is written in the standard way too.
        var second = Path.Combine(TempDirectory(), $"further-second-{Guid.NewGuid():N}.json");
        restored.Save(second);
        Assert.True(new FileInfo(second).Length > 0);
    }

    // ── Auxiliary ────────────────────────────────────────────────────────────

    // One answer of the index as a string: the identifiers and the exact bits of the scores.
    // The comparison goes by bits so that a shift in the last digit does not pass silently.
    private static string Answer(HnswIndex index, float[] query) =>
        string.Join(
            ";",
            index.Search(query, topK: 3)
                .Select(hit => $"{hit.id}:{BitConverter.SingleToInt32Bits(hit.score)}"));

    // A full snapshot of the state through the standard saving.
    private static byte[] SaveToBytes(HnswIndex index, string label)
    {
        var path = Path.Combine(TempDirectory(), $"state-{label}-{Guid.NewGuid():N}.json");
        index.Save(path);
        return File.ReadAllBytes(path);
    }

    // The eight frozen trained vectors of experiment twenty-one.
    private static List<(string Id, float[] Vector)> FrozenStoredVectors()
    {
        using var document = JsonDocument.Parse(ReadFrozen("S0/index.json", FrozenIndexSha));
        var root = document.RootElement;
        var ids = root.GetProperty("Ids").EnumerateArray().Select(id => id.GetString()!).ToList();
        var vectors = root.GetProperty("Vectors").EnumerateArray()
            .Select(vector => vector.EnumerateArray().Select(value => value.GetSingle()).ToArray())
            .ToList();
        // The material must be the very one: eight rows of dimension 64.
        Assert.Equal(8, ids.Count);
        Assert.Equal(8, vectors.Count);
        Assert.All(vectors, vector => Assert.Equal(FrozenDimensions, vector.Length));
        return ids.Zip(vectors, (id, vector) => (id, vector)).ToList();
    }

    // The twelve frozen query vectors of the same experiment.
    private static List<(string Id, float[] Vector)> FrozenQueryVectors()
    {
        using var document = JsonDocument.Parse(ReadFrozen("A.arm.json", FrozenArmSha));
        var rows = document.RootElement.GetProperty("Observations").EnumerateArray()
            .Select(observation => (
                Id: observation.GetProperty("Id").GetString()!,
                Vector: observation.GetProperty("QueryVector").EnumerateArray()
                    .Select(value => value.GetSingle()).ToArray()))
            .ToList();
        Assert.Equal(12, rows.Count);
        Assert.All(rows, row => Assert.Equal(FrozenDimensions, row.Vector.Length));
        return rows;
    }

    // A copy of the frozen initial state in a temporary folder. The experiment's
    // file itself is not edited: all the loading cases read the copy.
    private static string CopyFrozenIndexToTemp()
    {
        var path = Path.Combine(TempDirectory(), $"frozen-copy-{Guid.NewGuid():N}.json");
        File.WriteAllBytes(path, ReadFrozen("S0/index.json", FrozenIndexSha));
        return path;
    }

    // A copy of the same state with exactly one field changed, the build
    // width. An empty value means "the field is removed as a whole". The other
    // fields are not touched, so the refusal refers to this field, not to the file.
    private static string WriteFrozenIndexWithBeam(string? beamLiteral)
    {
        var text = System.Text.Encoding.UTF8.GetString(ReadFrozen("S0/index.json", FrozenIndexSha));

        // The sample of the field is written out literally. If the saving format ever
        // changes, this check will fail here instead of silently
        // checking an unchanged file and passing this off as a passed case.
        const string marker = "\"EfConstruction\":64";
        Assert.Contains(marker, text);

        var changed = beamLiteral is null
            // The field together with its comma is deleted: on parsing zero remains.
            ? text.Replace(marker + ",", string.Empty)
            // Or the value is replaced with the one assigned by the case.
            : text.Replace(marker, "\"EfConstruction\":" + beamLiteral);

        // The replacement must have happened: otherwise the case does not check anything.
        Assert.NotEqual(text, changed);

        var path = Path.Combine(TempDirectory(), $"frozen-beam-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, changed);
        return path;
    }

    // A copy of the same state with exactly one section of the graph changed. The sample
    // of the text is written out literally and is checked for uniqueness: if the saving
    // format or the frozen graph itself ever changes, the case
    // will fail here instead of silently checking an unchanged file and
    // passing this off as a passed case.
    private static string WriteFrozenIndexWithGraphEdit(string marker, string replacement)
    {
        var text = System.Text.Encoding.UTF8.GetString(ReadFrozen("S0/index.json", FrozenIndexSha));

        // The sample must be there and must be the only one: otherwise the replacement would not get
        // to the right place, and the case would check damage other than the one named.
        Assert.Contains(marker, text);
        Assert.Equal(1, CountOccurrences(text, marker));

        var changed = text.Replace(marker, replacement);
        // The replacement must have happened: otherwise the case does not check anything.
        Assert.NotEqual(text, changed);

        var path = Path.Combine(TempDirectory(), $"frozen-graph-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, changed);
        return path;
    }

    // How many times the sample occurs in the text: needed for checking the uniqueness
    // of the sample above, not for the replacement itself.
    private static int CountOccurrences(string text, string marker)
    {
        int count = 0;
        int at = text.IndexOf(marker, StringComparison.Ordinal);
        while (at >= 0)
        {
            count++;
            at = text.IndexOf(marker, at + marker.Length, StringComparison.Ordinal);
        }
        return count;
    }

    // The twelve queries of the second frozen set together with the expected
    // first hit taken from the saved observations of the same experiment.
    private static List<(string Id, float[] Query, string ExpectedFirstId)> FrozenQueryAnswersB()
    {
        using var document = JsonDocument.Parse(ReadFrozen("B.arm.json", FrozenArmBSha));
        var rows = document.RootElement.GetProperty("Observations").EnumerateArray()
            .Select(observation => (
                Id: observation.GetProperty("Id").GetString()!,
                Query: observation.GetProperty("QueryVector").EnumerateArray()
                    .Select(value => value.GetSingle()).ToArray(),
                ExpectedFirstId: observation.GetProperty("Hits")[0].GetProperty("Id").GetString()!))
            .ToList();

        // The material must be the very one: twelve rows of the needed dimension.
        Assert.All(rows, row => Assert.Equal(FrozenDimensions, row.Query.Length));
        return rows;
    }

    // The identifiers of the saved state in their original order.
    private static List<string> ReadIds(JsonDocument document) =>
        document.RootElement.GetProperty("Ids").EnumerateArray()
            .Select(id => id.GetString()!)
            .ToList();

    // The coordinates of the saved state row by row.
    private static List<List<float>> ReadVectors(JsonDocument document) =>
        document.RootElement.GetProperty("Vectors").EnumerateArray()
            .Select(vector => vector.EnumerateArray().Select(value => value.GetSingle()).ToList())
            .ToList();

    // The whole neighbour graph: the node, the level, the list of neighbours, in the original order.
    private static List<List<List<int>>> ReadGraph(JsonDocument document) =>
        document.RootElement.GetProperty("Graph").EnumerateArray()
            .Select(node => node.EnumerateArray()
                .Select(level => level.EnumerateArray().Select(value => value.GetInt32()).ToList())
                .ToList())
            .ToList();

    // Reading a frozen file with a fingerprint check: a substitution of the input is visible at once.
    private static byte[] ReadFrozen(string relativePath, string expectedSha)
    {
        var full = Path.Combine(
            FindRepositoryRoot(),
            "experiments-v2", "RP01-MICRO", "P2101", "results", "attempt-0001",
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        var bytes = File.ReadAllBytes(full);
        var actual = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        Assert.Equal(expectedSha, actual);
        return bytes;
    }

    // One sample: eight ordinary additions of frozen vectors and one
    // standard saving. Neither the vocabulary nor the weights are touched here.
    private static string BuildNativeFixtureOnce()
    {
        var index = new HnswIndex(m: 8, efConstruction: 64, efSearch: 32);
        foreach (var (id, vector) in FrozenStoredVectors())
            index.Add(vector, id);

        var path = Path.Combine(TempDirectory(), "native-fixture.json");
        index.Save(path);
        return path;
    }

    // A small saved index, assembled literally, for the loading cases.
    // The entry point and the top level are zero and zero by default, exactly what
    // the former cases of this file had, so their calls did not change. The ninth
    // work of the repair added the ability to set these two fields, because it is
    // exactly they that are checked.
    private static string WriteIndexJson(
        string vectors,
        string ids,
        string meta,
        string graph,
        int entryPoint = 0,
        int maxLevel = 0)
    {
        var path = Path.Combine(TempDirectory(), $"saved-{Guid.NewGuid():N}.json");
        File.WriteAllText(
            path,
            $"{{\"Vectors\":{vectors},\"Ids\":{ids},\"Meta\":{meta},\"Graph\":{graph}," +
            $"\"EntryPoint\":{entryPoint},\"MaxLevel\":{maxLevel}," +
            "\"M\":4,\"EfConstruction\":10,\"EfSearch\":10}");
        return path;
    }

    // A separate temporary folder of the run: this check does not write anything into the repository.
    private static readonly Lazy<string> RunDirectory = new(() =>
    {
        var path = Path.Combine(Path.GetTempPath(), $"xiigen-r11-hnsw-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    });

    private static string TempDirectory() => RunDirectory.Value;

    // Climbs from the build folder to the repository root so that the paths do not depend
    // on the launch location.
    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return current.FullName;

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("NATIVE_HNSW_SHAPE_PREFLIGHT_TESTS_REPOSITORY_ROOT_NOT_FOUND");
    }
}
