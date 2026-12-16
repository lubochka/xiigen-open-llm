// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace LlmFromScratch.Tests.ExperimentFixes;

using ExperimentsV2;

// What is checked here, in human terms.
//
// This is the repair section about the file boundary and the provenance of the ends of a pair (the fifth in the order
// of sections in the file codex-139-post117-addressed-repair-plan-2026-11-03.md).
//
// What was wrong. The slicing of training pairs put the predicates of ALL files into one list and
// took neighbouring elements. At each file boundary this gave a seam pair: the last predicate
// of one file became "previous" for the first predicate of the next file. There is no such pair in
// the material at all: the concatenation invented it, while training considered it a legitimate transition. The pair
// had neither a project, nor a file, nor a position, so there was nothing by which to tell a legitimate pair from a seam or
// from a pair of another project: a match of the number of pairs and of the values was considered enough.
//
// What it became. Each file is declared a trusted stream with its own project and file key and
// a fingerprint recomputed from the actual identifiers; pairs are taken only inside a stream, and
// each has a verifiable provenance: the key, the position and both values. All the refusals are named
// with codes and are returned as a result, not as an exception.
//
// The former rule is reproduced below as a function OF THE INPUT (PriorFlattenedPairs): it accepts the
// same file streams and computes the former answer. Each red assertion is double: on the same input the former
// rule gives a wrong answer and the current one the right one. The dependence on the input is shown
// by a second input.
//
// There was no run: direct build and test run commands are forbidden by the permission policy of this
// environment; I did not launch them and do not call them green.
public sealed class E43PairProvenanceTests
{
    /// <summary>The project that owns both files of the legitimate case.</summary>
    private const string ProjectA = "projectAlpha";

    /// <summary>A neighbouring project with THE SAME file label.</summary>
    private const string ProjectB = "projectBeta";

    /// <summary>The label of the first file.</summary>
    private const string FileOne = "src/One.cs";

    /// <summary>The label of the second file.</summary>
    private const string FileTwo = "src/Two.cs";

    // ── The former rule, reproduced to prove the red state ──────────────────────

    /// <summary>
    /// The FORMER slicing rule: the predicates of all files were put into one list, and pairs
    /// were taken from neighbouring elements of this list. A real function of the input: the answer is computed
    /// from the given file streams. Reproduced here only for comparison.
    /// </summary>
    private static List<(int Current, int Next)> PriorFlattenedPairs(
        IReadOnlyList<IReadOnlyList<int>> perFileTokens)
    {
        var flattened = new List<int>();                 // One list for all files: that very defect.
        foreach (var file in perFileTokens) flattened.AddRange(file); // The file boundaries are erased here.
        return flattened.Zip(flattened.Skip(1))          // Neighbouring elements of the concatenated list.
            .Select(pair => (pair.First, pair.Second))    // A pair of two neighbours.
            .ToList();
    }

    /// <summary>
    /// A DEGENERATE checker "by the count only": it compares only the number of pairs. It is needed
    /// to show that such a checker does not pass the full set of cases.
    /// </summary>
    private static bool CountOnlyVerifierAccepts(int expectedCount, int actualCount)
        => expectedCount == actualCount; // The count matched, and that is enough for it.

    /// <summary>
    /// A DEGENERATE checker "by the values only": it compares only the sets of the end values,
    /// without looking at the project, the file or the position.
    /// </summary>
    private static bool ValueOnlyVerifierAccepts(
        IReadOnlyList<(int Current, int Next)> expected,
        IReadOnlyList<(int Current, int Next)> actual)
        => expected.Count == actual.Count &&
           expected.OrderBy(p => p.Current).ThenBy(p => p.Next)
               .SequenceEqual(actual.OrderBy(p => p.Current).ThenBy(p => p.Next));

    // ── Case 1: a legitimate pair inside a file, and no more seam at the file boundary ──

    [Fact]
    public void WithinFilePairsAreLawful_AndThePriorRuleInventedACrossFileSeam()
    {
        // Two files of one project. The seam of the former rule would be the pair (3, 10): three is the last
        // predicate of the first file, ten is the first predicate of the second.
        var fileOne = new[] { 1, 2, 3 };
        var fileTwo = new[] { 10, 11 };

        // The former rule answers WRONGLY on the same input: among its pairs there is (3, 10), which
        // is in neither file.
        var prior = PriorFlattenedPairs([fileOne, fileTwo]);
        Assert.Contains((3, 10), prior);
        Assert.Equal(4, prior.Count); // Three legitimate pairs plus one seam.

        // The current rule answers correctly: there is no seam at all, and there are exactly as many pairs as there are
        // inside the files.
        var streams = BuiltStreams((ProjectA, FileOne, fileOne), (ProjectA, FileTwo, fileTwo));
        var extracted = E43PairProvenance.ExtractPairsWithinStreams(streams);
        Assert.True(extracted.IsSuccess, extracted.ErrorMessage);
        var pairs = extracted.Value!;
        Assert.Equal(3, pairs.Count);
        Assert.DoesNotContain(pairs, pair => pair.Current == 3 && pair.Next == 10);

        // Each pair carries its provenance: the project, the file, the position and both values, and each
        // passes the check against the actual stream.
        foreach (var pair in pairs)
        {
            var belongs = E43PairProvenance.RequirePairBelongsToStream(streams, pair);
            Assert.True(belongs.IsSuccess, belongs.ErrorMessage);
        }

        // And the former rule really does depend on the input: on one file it has no seam either,
        // so its wrong answer comes precisely from the file boundary, not from the concatenation itself.
        var priorSingleFile = PriorFlattenedPairs([fileOne]);
        Assert.DoesNotContain((3, 10), priorSingleFile);
        Assert.NotEqual(prior.Count, priorSingleFile.Count);
    }

    // ── Case 2: a pair across the file boundary is rejected with a named code ───

    [Fact]
    public void CrossFilePairIsRefusedByPosition_WhileThePriorRuleAcceptedItSilently()
    {
        var fileOne = new[] { 1, 2, 3 };
        var fileTwo = new[] { 10, 11 };
        var streams = BuiltStreams((ProjectA, FileOne, fileOne), (ProjectA, FileTwo, fileTwo));

        // The former rule silently considered such a pair legitimate: it is in its list.
        Assert.Contains((3, 10), PriorFlattenedPairs([fileOne, fileTwo]));

        // The current check rejects it with its own code: the second end is not the next element
        // of the same stream. Position 2 is the last in the first file, there is no next element there.
        var seam = new E43TrustedPair(ProjectA, FileOne, 2, 3, 10);
        var refused = E43PairProvenance.RequirePairBelongsToStream(streams, seam);
        Assert.False(refused.IsSuccess);
        Assert.Equal(E43PairProvenance.WrongPositionCode, refused.ErrorCode);
    }

    // ── Case 3: the same file label in another project is other material ────────

    [Fact]
    public void SameFileLabelInAnotherProject_IsADifferentStream()
    {
        var tokens = new[] { 1, 2, 3 };

        // One and the same file label in two projects gives DIFFERENT fingerprints: the project is part of the key.
        var inA = E43PairProvenance.ComputeStreamHash(ProjectA, FileOne, tokens);
        var inB = E43PairProvenance.ComputeStreamHash(ProjectB, FileOne, tokens);
        Assert.NotEqual(inA, inB);

        // A pair named on behalf of another project is rejected as an unknown stream.
        var streams = BuiltStreams((ProjectA, FileOne, tokens));
        var foreign = new E43TrustedPair(ProjectB, FileOne, 0, 1, 2);
        var refused = E43PairProvenance.RequirePairBelongsToStream(streams, foreign);
        Assert.False(refused.IsSuccess);
        Assert.Equal(E43PairProvenance.UnknownStreamCode, refused.ErrorCode);

        // The degenerate checker "by the values only" LETS this case THROUGH: the end values
        // are the same in both projects. This is exactly the reason why it is unfit.
        var sameValues = new[] { (1, 2), (2, 3) };
        Assert.True(ValueOnlyVerifierAccepts(sameValues, sameValues));
    }

    // ── Case 4: only the project changed, the tokens are the former ones ────────

    [Fact]
    public void ProjectSwapAloneChangesIdentity_EvenWithUnchangedTokens()
    {
        var tokens = new[] { 7, 8, 9 };

        // The tokens are the same, only the project changed: the identification of the stream must differ.
        var before = E43PairProvenance.BuildStream(ProjectA, FileOne, tokens);
        var after = E43PairProvenance.BuildStream(ProjectB, FileOne, tokens);
        Assert.True(before.IsSuccess, before.ErrorMessage);
        Assert.True(after.IsSuccess, after.ErrorMessage);
        Assert.NotEqual(before.Value!.ContentHash, after.Value!.ContentHash);

        // The number of pairs is the same here, so the degenerate checker "by the count only" does not notice
        // such a substitution at all.
        Assert.True(CountOnlyVerifierAccepts(2, 2));
    }

    // ── Case 5: the content is replaced with the same number of tokens ──────────

    [Fact]
    public void SameCountContentReplacement_IsDetectedByTheRecomputedHash()
    {
        // Three tokens before and three after: the count matches, the values are different.
        var original = E43PairProvenance.BuildStream(ProjectA, FileOne, [1, 2, 3]);
        var replaced = E43PairProvenance.BuildStream(ProjectA, FileOne, [1, 2, 4]);
        Assert.True(original.IsSuccess, original.ErrorMessage);
        Assert.True(replaced.IsSuccess, replaced.ErrorMessage);
        Assert.NotEqual(original.Value!.ContentHash, replaced.Value!.ContentHash);

        // The degenerate checker "by the count only" lets the substitution through: the number of pairs is the same.
        Assert.True(CountOnlyVerifierAccepts(2, 2));

        // But a pair named with the old value is rejected by the value at this position.
        var streams = new[] { replaced.Value! };
        var stalePair = new E43TrustedPair(ProjectA, FileOne, 1, 2, 3);
        var refused = E43PairProvenance.RequirePairBelongsToStream(streams, stalePair);
        Assert.False(refused.IsSuccess);
        Assert.Equal(E43PairProvenance.WrongPositionCode, refused.ErrorCode);
    }

    // ── Case 6: a double key and a corrupted fingerprint are named refusals ─────

    [Fact]
    public void DuplicateKeyMalformedAndShortHash_AreTypedRefusalsNotExceptions()
    {
        var first = E43PairProvenance.BuildStream(ProjectA, FileOne, [1, 2, 3]);
        Assert.True(first.IsSuccess, first.ErrorMessage);

        // Two streams with one key: the provenance would become ambiguous.
        var duplicate = E43PairProvenance.RequireTrustedStreams([first.Value!, first.Value!]);
        Assert.False(duplicate.IsSuccess);
        Assert.Equal(E43PairProvenance.DuplicateStreamKeyCode, duplicate.ErrorCode);

        // A short fingerprint: a fragment must not be compared.
        var shortHash = new E43TrustedStream(ProjectA, FileOne, [1, 2, 3], "abc123");
        var shortRefused = E43PairProvenance.RequireTrustedStreams([shortHash]);
        Assert.False(shortRefused.IsSuccess);
        Assert.Equal(E43PairProvenance.ShortHashCode, shortRefused.ErrorCode);

        // A corrupted fingerprint form with the right length: not a hexadecimal notation.
        var malformed = new E43TrustedStream(ProjectA, FileOne, [1, 2, 3], new string('z', 64));
        var malformedRefused = E43PairProvenance.RequireTrustedStreams([malformed]);
        Assert.False(malformedRefused.IsSuccess);
        Assert.Equal(E43PairProvenance.MalformedHashCode, malformedRefused.ErrorCode);

        // The right form and length, but the fingerprint is not of this material: the judge is
        // the recomputed fingerprint, not the declared one.
        var wrongHash = new E43TrustedStream(ProjectA, FileOne, [1, 2, 3], new string('a', 64));
        var wrongRefused = E43PairProvenance.RequireTrustedStreams([wrongHash]);
        Assert.False(wrongRefused.IsSuccess);
        Assert.Equal(E43PairProvenance.HashMismatchCode, wrongRefused.ErrorCode);

        // An empty key is a refusal too, not an exception.
        var emptyKey = E43PairProvenance.BuildStream(string.Empty, FileOne, [1, 2]);
        Assert.False(emptyKey.IsSuccess);
        Assert.Equal(E43PairProvenance.EmptyStreamKeyCode, emptyKey.ErrorCode);
    }

    // ── Case 7: the degenerate checkers do not pass the full set ────────────────

    [Fact]
    public void DegenerateVerifiersFailTheFullSet_WhileTheProvenanceVerifierPassesIt()
    {
        var tokens = new[] { 1, 2, 3 };
        var streams = BuiltStreams((ProjectA, FileOne, tokens));
        var samePairs = new[] { (1, 2), (2, 3) };

        // A project substitution with the same tokens: both degenerate checkers ACCEPT it.
        Assert.True(CountOnlyVerifierAccepts(samePairs.Length, samePairs.Length));
        Assert.True(ValueOnlyVerifierAccepts(samePairs, samePairs));

        // The checker by provenance rejects it with a named code.
        var foreign = new E43TrustedPair(ProjectB, FileOne, 0, 1, 2);
        var refused = E43PairProvenance.RequirePairBelongsToStream(streams, foreign);
        Assert.False(refused.IsSuccess);
        Assert.Equal(E43PairProvenance.UnknownStreamCode, refused.ErrorCode);

        // The same checker accepts a legitimate pair of the same material: the refusal is not a blanket one.
        var lawful = new E43TrustedPair(ProjectA, FileOne, 0, 1, 2);
        var accepted = E43PairProvenance.RequirePairBelongsToStream(streams, lawful);
        Assert.True(accepted.IsSuccess, accepted.ErrorMessage);
    }

    // ── Case 8: one fingerprint rule in two places ──────────────────────────────

    [Fact]
    public void LocalStreamDigestAgreesWithTheSingleOwnerOfTheEncodingRule()
    {
        // The rule for encoding the fields is declared by its owner in the capability training project, but it is
        // declared internal, and the experiments assembly has no reference to that assembly, so a second
        // implementation of the same rule lives in the experiments. This check pins down their agreement: one and
        // the same input, computed both ways, must give one fingerprint. If the
        // implementations diverge, it is this check that will fail.
        var tokens = new[] { 5, 6, 7 };

        var local = E43PairProvenance.ComputeStreamHash(ProjectA, FileOne, tokens);

        var owner = new AgentInfrastructure.Logical.UnambiguousFieldEncoding.Writer(
            E43PairProvenance.StreamDigestPurpose);
        owner.WriteField(ProjectA);              // The stream's project is the third field.
        owner.WriteField(FileOne);               // The stream's file is the fourth field.
        owner.WriteCount(tokens.Length);         // The number of identifiers comes before the identifiers themselves.
        foreach (var token in tokens) owner.WriteCount(token); // Each identifier as its own value.

        Assert.Equal(owner.Digest(), local);

        // And the rule version is the same in both: a divergence of versions would also be a divergence of rules.
        Assert.Equal(
            AgentInfrastructure.Logical.UnambiguousFieldEncoding.EncodingVersion,
            E43PairProvenance.StreamEncodingVersion);
    }

    // ── Harness ──────────────────────────────────────────────────────────────

    /// <summary>Assembles trusted streams and checks that the assembly of each succeeded.</summary>
    private static E43TrustedStream[] BuiltStreams(
        params (string ProjectId, string FilePath, int[] Tokens)[] declared)
    {
        var streams = new List<E43TrustedStream>();   // Ready streams for the check.
        foreach (var (projectId, filePath, tokens) in declared)
        {
            var built = E43PairProvenance.BuildStream(projectId, filePath, tokens);
            Assert.True(built.IsSuccess, built.ErrorMessage); // The assembly must succeed.
            streams.Add(built.Value!);                        // The stream is accepted.
        }

        return [.. streams];
    }
}
