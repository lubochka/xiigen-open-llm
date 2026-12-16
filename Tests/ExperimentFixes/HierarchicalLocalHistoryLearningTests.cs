// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Experiments;

namespace LlmFromScratch.Tests.ExperimentFixes;

// Acceptance of the transfer "a hierarchical lesson contains the right last target"
// (the queue row at address R04, file line 200 of the register of fixes from the experiments;
// the measurement block is near line 444; card 53-hierarchical-local-history.md).
//
// What is proven here, in human words. A two-level predictor
// trains one transition table for each event cluster. To read
// the table of the target cluster, the number of an event FROM THIS SAME cluster is needed. The former
// code fed the local number of the current event there, while that event belongs to another
// cluster: the same integer there does not mean the same event.
// The fix addresses the target's table by the last event that was really observed
// in this target. The counters do not change: only the address changes.
//
// The historical panel of the experiment: seven orchestration events, one hundred and fifty-two
// training tokens, sixteen exam queries. The fixed
// readings of the experiment: the former address gives ten right answers out of sixteen and
// a match of the answers under a permutation of the cluster members in only four out of
// sixteen; the corrected address gives sixteen out of sixteen and a full
// match, sixteen out of sixteen.
//
// The check calls the native seam of project 34, not its own copy of the algorithm: training
// goes by the same BigramMarkov, reading by the same E05HierarchyReader that
// E05HierarchicalPrediction.Run calls. The expected values are taken from
// the fixed readings of the experiment and from the meaning of the contract, and are not fitted to
// the actual output of the code.
public sealed class HierarchicalLocalHistoryLearningTests
{
    // Seven orchestration events from the original data of the experiment; the names are needed only for
    // a human reading of a failure.
    private const int EventCount = 7;

    // The number of clusters: input validation, persisting and heartbeat.
    private const int ClusterCount = 3;

    // The fingerprints of the whole files of the fixture from the passport: bytes on disk.
    private const string TrainWholeFileSha256 = "02ed0917a36c20346fbec7df62625eabc685a59ad777f09e207e2b110ac74520";
    private const string ExamWholeFileSha256 = "0c4aa79ee1720c071e775d89810d3b784a1944e8993f14b48cfaff13bf8272eb";

    // The fingerprints of the content from the readings of the experiment: another canonical notation,
    // so they are not compared with the fingerprints of the files.
    private const string TrainBeforeContentSha256 = "67526de56dd834bdf5471b63fe283a2320c9cc10d8eed94c4356e2880586fd8c";
    private const string TrainAfterContentSha256 = "c26d1b8d463e948992e2753da6963ddbfd7c38e4c0d3dcd1832793f1f804f102";
    private const string ExamContentSha256 = "ddb65bdec57b5553e97887c1b9ad1c8467085d0c8334ab9e18799367c2b2a237";

    // A fixed reading: the only row of the trained heartbeat
    // table before training on the full set and after it.
    private static readonly int[] HeartbeatRowBeforeTraining = [15];
    private static readonly int[] HeartbeatRowAfterTraining = [31];

    [Fact]
    public void FixedClusters_ReusesTrainedStatesAndPreservesSemanticPermutation()
    {
        // ── Step 0. The provenance of the source and of the fixture before the first training ──

        // The assembly in which the reader being checked lies: the acceptance must name
        // which binary file exactly it checked.
        var nativeAssembly = typeof(BigramMarkov).Assembly;
        // The assembly name is fixed so that an accidental copy of the same name from another
        // project does not pass for the native seam of project 34.
        Assert.Equal("Experiments", nativeAssembly.GetName().Name);
        // The unique number of the assembly is recorded as the provenance of the readings.
        var nativeModuleVersionId = nativeAssembly.ManifestModule.ModuleVersionId;
        Assert.NotEqual(Guid.Empty, nativeModuleVersionId);
        // The path to the built file confirms that the result of the current build was read.
        Assert.False(string.IsNullOrWhiteSpace(nativeAssembly.Location));

        // The fixture directory with the exact saved data of the experiment.
        var fixtureDirectory = FixtureDirectory();
        var trainPath = Path.Combine(fixtureDirectory, "train.json");
        var examPath = Path.Combine(fixtureDirectory, "exam.json");
        var membersPath = Path.Combine(fixtureDirectory, "members.json");

        // The bytes of the files are compared with the passport: data drift is a defect of the setup,
        // not a reason to assemble a new set.
        Assert.Equal(TrainWholeFileSha256, WholeFileSha256(trainPath));
        Assert.Equal(ExamWholeFileSha256, WholeFileSha256(examPath));

        // ── Step 1. The unchanging input data ───────────────────────────────────────

        using var trainDocument = JsonDocument.Parse(File.ReadAllBytes(trainPath));
        using var examDocument = JsonDocument.Parse(File.ReadAllBytes(examPath));
        using var membersDocument = JsonDocument.Parse(File.ReadAllBytes(membersPath));
        var trainRoot = trainDocument.RootElement;
        var examRoot = examDocument.RootElement;
        var membersRoot = membersDocument.RootElement;

        // The training sequence before training on the full set: sixteen heartbeats.
        var trainBefore = ReadIntArray(trainRoot.GetProperty("train_before"));
        // The training sequence of the full set: one hundred and fifty-two tokens.
        var trainAfter = ReadIntArray(trainRoot.GetProperty("train_after"));

        // That very historical panel that the queue row requires.
        Assert.Equal(EventCount, trainRoot.GetProperty("event_names").GetArrayLength());
        Assert.Equal(16, trainBefore.Length);
        Assert.Equal(152, trainAfter.Length);

        // The fingerprints of the content are compared in their own, separate notation.
        Assert.Equal(TrainBeforeContentSha256, SequenceSha256(trainBefore));
        Assert.Equal(TrainAfterContentSha256, SequenceSha256(trainAfter));

        // The mapping of a token to a cluster is the same in all the arms of the check.
        var tokenToCluster = ReadIntMap(trainRoot.GetProperty("token_to_cluster"));
        // The canonical and the permuted composition of the cluster members.
        var canonicalMembers = ReadMembers(membersRoot.GetProperty("canonical_members"));
        var permutedMembers = ReadMembers(membersRoot.GetProperty("permuted_members"));
        // The local numbering is derived from the composition in the same way as training does it.
        var canonicalLocals = LocalNumbering(canonicalMembers);
        var permutedLocals = LocalNumbering(permutedMembers);

        // Exactly one cluster is permuted, persisting; the others are not touched.
        Assert.Equal(new[] { 3, 4, 5 }, canonicalMembers[1].ToArray());
        Assert.Equal(new[] { 5, 3, 4 }, permutedMembers[1].ToArray());
        Assert.Equal(canonicalMembers[0].ToArray(), permutedMembers[0].ToArray());
        Assert.Equal(canonicalMembers[2].ToArray(), permutedMembers[2].ToArray());

        // Two independent exam streams: the cross-cluster one and the heartbeat.
        var crossStream = ReadStream(examRoot, "cross_cluster");
        var heartbeatStream = ReadStream(examRoot, "same_cluster_control");
        // Sixteen queries in total: twelve cross-cluster ones and four heartbeats.
        Assert.Equal(12, crossStream.QueryCount);
        Assert.Equal(4, heartbeatStream.QueryCount);
        Assert.Equal(16, examRoot.GetProperty("total_queries").GetInt32());
        Assert.Equal(ExamContentSha256, ExamSha256(examRoot));

        // The examiner's right answers: the next event after the queried one.
        var crossGold = GoldAnswers(crossStream);
        var heartbeatGold = GoldAnswers(heartbeatStream);
        // The cross-cluster stream alternates input validation and persisting.
        Assert.Equal(new[] { 0, 3, 1, 4, 2, 5, 0, 3, 1, 4, 2, 5 }, crossGold);
        Assert.Equal(new[] { 6, 6, 6, 6 }, heartbeatGold);

        // ── Step 2. The state before training on the full set and two readings of it ──

        // One training on sixteen heartbeats.
        var stateBefore = E05LocalHierarchy.Fit(trainBefore, tokenToCluster, canonicalMembers, ClusterCount);

        // The preconditions for substituting the passport: the state before training has no tables
        // of input validation and persisting, and the heartbeat numbering does not change.
        // Only for this reason is it permissible to make the permuted reading with the same
        // trained state without training again.
        Assert.Null(stateBefore.WithinFor(0));
        Assert.Null(stateBefore.WithinFor(1));
        Assert.NotNull(stateBefore.WithinFor(2));
        Assert.Equal(canonicalLocals[6], permutedLocals[6]);

        // The only row of the trained heartbeat table before training on the full set.
        Assert.Equal(HeartbeatRowBeforeTraining, NativeCounts(stateBefore.WithinFor(2)!)[0]);

        // A permuted view of the same trained state: the same instances
        // of the tables, another map of members and local numbers, there is no training.
        var stateBeforePermutedView = new E05HierarchyState(
            stateBefore.ClusterBigram,
            stateBefore.WithinBigrams,
            tokenToCluster,
            permutedLocals,
            permutedMembers);

        // Four readings of the state before training: two streams in two numberings.
        var beforeCanonicalCross = RunStream(stateBefore, crossStream);
        var beforeCanonicalHeartbeat = RunStream(stateBefore, heartbeatStream);
        var beforePermutedCross = RunStream(stateBeforePermutedView, crossStream);
        var beforePermutedHeartbeat = RunStream(stateBeforePermutedView, heartbeatStream);

        // ── Step 3. Training on the full set in canonical order ─────────────────────

        var stateAfterCanonical = E05LocalHierarchy.Fit(trainAfter, tokenToCluster, canonicalMembers, ClusterCount);
        // After training on the full set there is a table for each cluster.
        Assert.NotNull(stateAfterCanonical.WithinFor(0));
        Assert.NotNull(stateAfterCanonical.WithinFor(1));
        Assert.NotNull(stateAfterCanonical.WithinFor(2));
        // The heartbeat row grew from fifteen transitions to thirty-one.
        Assert.Equal(HeartbeatRowAfterTraining, NativeCounts(stateAfterCanonical.WithinFor(2)!)[0]);

        var afterCanonicalCross = RunStream(stateAfterCanonical, crossStream);
        var afterCanonicalHeartbeat = RunStream(stateAfterCanonical, heartbeatStream);

        // ── Step 4. Training on the same set with the permuted numbering ────────────

        // This is a separate needed training, not a substitution of the passport: tables with
        // non-empty counters must not be renumbered this way.
        var stateAfterPermuted = E05LocalHierarchy.Fit(trainAfter, tokenToCluster, permutedMembers, ClusterCount);
        Assert.Equal(HeartbeatRowAfterTraining, NativeCounts(stateAfterPermuted.WithinFor(2)!)[0]);

        var afterPermutedCross = RunStream(stateAfterPermuted, crossStream);
        var afterPermutedHeartbeat = RunStream(stateAfterPermuted, heartbeatStream);

        // ── Step 5. Two limited contracts on the ready canonical state ──────────────

        // The fingerprints of the tables are taken before and after these readings: the counters must not
        // change, because a reading trains nothing.
        var tablesBeforeContracts = TableFingerprints(stateAfterCanonical);

        // There is no history of the target cluster yet: the former native behaviour is kept.
        var noTargetHistoryReader = new E05HierarchyReader(stateAfterCanonical);
        noTargetHistoryReader.Reset();
        noTargetHistoryReader.Observe(0);
        var noTargetHistoryRead = ReadOrFail(noTargetHistoryReader);

        // History does not leak between independent streams.
        var resetBetweenStreamsReader = new E05HierarchyReader(stateAfterCanonical);
        resetBetweenStreamsReader.Reset();
        resetBetweenStreamsReader.Observe(5);
        resetBetweenStreamsReader.Reset();
        resetBetweenStreamsReader.Observe(0);
        var resetBetweenStreamsRead = ReadOrFail(resetBetweenStreamsReader);

        var tablesAfterContracts = TableFingerprints(stateAfterCanonical);

        // ── Step 6. Acceptance by the recorded readings ─────────────────────────────

        // Before training on the full set: the cross-cluster answers always fall back
        // to the first member of the input validation cluster, so only two
        // queries are right, those where input validation was itself the right answer.
        Assert.Equal(new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, Answers(beforeCanonicalCross));
        Assert.Equal(2, CorrectCount(beforeCanonicalCross, crossGold));
        // The heartbeat is a really memorised lesson: four out of four.
        Assert.Equal(new[] { 6, 6, 6, 6 }, Answers(beforeCanonicalHeartbeat));
        Assert.Equal(4, CorrectCount(beforeCanonicalHeartbeat, heartbeatGold));
        // The total before training: six out of sixteen, and this is not an acquired skill.
        Assert.Equal(6, CorrectCount(beforeCanonicalCross, crossGold) + CorrectCount(beforeCanonicalHeartbeat, heartbeatGold));
        // Before training the permutation changes nothing: a match of sixteen out of sixteen.
        Assert.Equal(16, InvarianceCount(beforeCanonicalCross, beforePermutedCross) + InvarianceCount(beforeCanonicalHeartbeat, beforePermutedHeartbeat));

        // After training, the canonical order: all twelve cross-cluster
        // answers are right, row by row, not only by the overall share.
        Assert.Equal(crossGold, Answers(afterCanonicalCross));
        Assert.Equal(12, CorrectCount(afterCanonicalCross, crossGold));
        // The former memorised lesson is not broken: four out of four.
        Assert.Equal(heartbeatGold, Answers(afterCanonicalHeartbeat));
        Assert.Equal(4, CorrectCount(afterCanonicalHeartbeat, heartbeatGold));

        // After training, the permuted order: the same right answers.
        Assert.Equal(crossGold, Answers(afterPermutedCross));
        Assert.Equal(12, CorrectCount(afterPermutedCross, crossGold));
        Assert.Equal(heartbeatGold, Answers(afterPermutedHeartbeat));
        Assert.Equal(4, CorrectCount(afterPermutedHeartbeat, heartbeatGold));

        // Sixteen out of sixteen in each numbering and a full match of
        // the global answers between the numberings: this is exactly the preservation of meaning.
        Assert.Equal(16, CorrectCount(afterCanonicalCross, crossGold) + CorrectCount(afterCanonicalHeartbeat, heartbeatGold));
        Assert.Equal(16, CorrectCount(afterPermutedCross, crossGold) + CorrectCount(afterPermutedHeartbeat, heartbeatGold));
        Assert.Equal(16, InvarianceCount(afterCanonicalCross, afterPermutedCross) + InvarianceCount(afterCanonicalHeartbeat, afterPermutedHeartbeat));

        // A guard against an empty permutation: the trained persisting table must
        // really differ between the numberings, otherwise the match of the answers
        // would prove nothing.
        Assert.NotEqual(
            TableFingerprint(stateAfterCanonical.WithinFor(1)),
            TableFingerprint(stateAfterPermuted.WithinFor(1)));
        // And the clusters that were not permuted and the transitions between clusters must match.
        Assert.Equal(
            TableFingerprint(stateAfterCanonical.WithinFor(0)),
            TableFingerprint(stateAfterPermuted.WithinFor(0)));
        Assert.Equal(
            TableFingerprint(stateAfterCanonical.WithinFor(2)),
            TableFingerprint(stateAfterPermuted.WithinFor(2)));
        Assert.Equal(
            TableFingerprint(stateAfterCanonical.ClusterBigram),
            TableFingerprint(stateAfterPermuted.ClusterBigram));

        // The main feature under examination: in the main window each cross-cluster
        // query reads the target's table by the last event observed precisely
        // in this target. An independent record of observations computes this address itself, without
        // repeating the trained table.
        AssertTargetHistoryAddressing(afterCanonicalCross, crossStream, tokenToCluster, canonicalLocals);
        AssertTargetHistoryAddressing(afterPermutedCross, crossStream, tokenToCluster, permutedLocals);
        AssertTargetHistoryAddressing(afterCanonicalHeartbeat, heartbeatStream, tokenToCluster, canonicalLocals);
        AssertTargetHistoryAddressing(afterPermutedHeartbeat, heartbeatStream, tokenToCluster, permutedLocals);

        // The main window contains no case of an absent target history: otherwise
        // a branch not checked by the experiment would silently get into the measured quality.
        Assert.Equal(0, MissingTargetHistoryCount(afterCanonicalCross, crossStream, tokenToCluster));
        Assert.Equal(0, MissingTargetHistoryCount(afterPermutedCross, crossStream, tokenToCluster));

        // The first limited contract: there is no target history, the address stays the former one,
        // the answer is persisting the schema, as in the former native behaviour.
        Assert.Equal(1, noTargetHistoryRead.PredictedCluster);
        Assert.True(noTargetHistoryRead.WithinPredictCalled);
        Assert.Equal(0, noTargetHistoryRead.ReaderInputLocal);
        Assert.True(noTargetHistoryRead.HasGlobal);
        Assert.Equal(4, noTargetHistoryRead.Global);

        // The second limited contract: an earlier persisting of the policy does not leak
        // into a new stream. A leak would give persisting the input instead of the schema.
        Assert.Equal(1, resetBetweenStreamsRead.PredictedCluster);
        Assert.Equal(0, resetBetweenStreamsRead.ReaderInputLocal);
        Assert.True(resetBetweenStreamsRead.HasGlobal);
        Assert.Equal(4, resetBetweenStreamsRead.Global);
        Assert.NotEqual(3, resetBetweenStreamsRead.Global);

        // Reading trains nothing: the fingerprints of the tables before and after the contracts are equal.
        Assert.Equal(tablesBeforeContracts, tablesAfterContracts);
    }

    // ── Running one exam stream ──────────────────────────────────────────────

    // One independent stream is read by a new reader and always starts with
    // a reset. The predictor is given neither the right answer nor
    // the future part of the sequence: only a token that has arrived is observed.
    private static List<ReaderObservation> RunStream(E05HierarchyState state, ExamStream stream)
    {
        var reader = new E05HierarchyReader(state);
        reader.Reset();
        var records = new List<ReaderObservation>();
        for (var index = 0; index < stream.Tokens.Length && records.Count < stream.QueryCount; index++)
        {
            // An event has happened: the reader learns of it, and only of it.
            reader.Observe(stream.Tokens[index]);
            // Before the assigned first query position the examiner asks nothing.
            if (index < stream.FirstQueryIndex) continue;
            var read = ReadOrFail(reader);
            records.Add(new ReaderObservation(
                index,
                stream.Tokens[index],
                read.HasGlobal,
                read.Global,
                read.SourceCluster,
                read.PredictedCluster,
                read.ReaderInputLocal,
                read.WithinPredictCalled));
        }

        // The assigned number of queries must be performed in full.
        Assert.Equal(stream.QueryCount, records.Count);
        return records;
    }

    // One call of the reader; a failure is shown with the native refusal message.
    private static E05HierarchyRead ReadOrFail(E05HierarchyReader reader)
    {
        var read = reader.PredictNext();
        Assert.True(read.IsSuccess, read.ErrorMessage);
        return read.Value!;
    }

    // ── An independent record of observations instead of a second copy of the algorithm ──

    // Checks that the address fed into the target's table equals the local number
    // of the last event observed in the predicted cluster. This record
    // uses only the composition of the clusters and the tokens already observed; it does not
    // recompute the trained table.
    private static void AssertTargetHistoryAddressing(
        List<ReaderObservation> records,
        ExamStream stream,
        IReadOnlyDictionary<int, int> tokenToCluster,
        IReadOnlyDictionary<int, int> tokenToLocal)
    {
        foreach (var record in records)
        {
            // If the predicted cluster has no table, no address was chosen.
            if (!record.WithinPredictCalled) continue;
            var expected = LastObservedLocalInCluster(stream, record.LastObservedIndex, record.PredictedCluster, tokenToCluster, tokenToLocal)
                           ?? tokenToLocal[record.LastObservedToken];
            Assert.Equal(expected, record.ReaderInputLocal);
        }
    }

    // How many queries of the window passed without a history of the predicted cluster.
    private static int MissingTargetHistoryCount(
        List<ReaderObservation> records,
        ExamStream stream,
        IReadOnlyDictionary<int, int> tokenToCluster)
    {
        var missing = 0;
        foreach (var record in records)
        {
            // We look for at least one event of the target cluster in the already observed segment.
            var seen = false;
            for (var index = record.LastObservedIndex; index >= 0; index--)
                if (tokenToCluster[stream.Tokens[index]] == record.PredictedCluster) { seen = true; break; }
            if (!seen) missing++;
        }

        return missing;
    }

    // The local number of the last observed event of the given cluster.
    private static int? LastObservedLocalInCluster(
        ExamStream stream,
        int lastObservedIndex,
        int cluster,
        IReadOnlyDictionary<int, int> tokenToCluster,
        IReadOnlyDictionary<int, int> tokenToLocal)
    {
        for (var index = lastObservedIndex; index >= 0; index--)
        {
            var token = stream.Tokens[index];
            if (tokenToCluster[token] == cluster) return tokenToLocal[token];
        }

        return null;
    }

    // ── Counting the right answers and the matches between numberings ───────

    // The global answers given, in the order of the queries; a failed answer is marked with a minus.
    private static int[] Answers(List<ReaderObservation> records)
        => records.Select(record => record.HasGlobal ? record.Global : -1).ToArray();

    // The comparison with the right answers happens only after the answer is received.
    private static int CorrectCount(List<ReaderObservation> records, int[] gold)
    {
        var correct = 0;
        for (var index = 0; index < records.Count; index++)
            if (records[index].HasGlobal && records[index].Global == gold[index]) correct++;
        return correct;
    }

    // How many answers matched by global event between the two numberings.
    private static int InvarianceCount(List<ReaderObservation> canonical, List<ReaderObservation> permuted)
    {
        var same = 0;
        for (var index = 0; index < canonical.Count; index++)
        {
            var left = canonical[index];
            var right = permuted[index];
            if (left.HasGlobal && right.HasGlobal && left.Global == right.Global) same++;
        }

        return same;
    }

    // ── Reading the trained tables only to take readings ────────────────────

    // A reading of the private counter field, assigned in advance, as in the experiment's
    // program. There is no write into the state here; the rows are copied independently.
    // The absence of the field or another type of it is an incompatibility, not a soft skip.
    private static int[][] NativeCounts(BigramMarkov model)
    {
        var field = typeof(BigramMarkov).GetField("_counts", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        var raw = field!.GetValue(model);
        var jagged = Assert.IsType<int[][]>(raw);
        return jagged.Select(row => row.ToArray()).ToArray();
    }

    // The fingerprint of a trained table: it shows whether the counters changed.
    private static string TableFingerprint(BigramMarkov? model)
    {
        // An untrained cluster may be absent from the state altogether.
        if (model is null) return "none";
        var text = string.Join("|", NativeCounts(model).Select(row => string.Join(",", row)));
        return Sha256Hex(Encoding.UTF8.GetBytes(text));
    }

    // The fingerprints of all the tables of the state: the transitions between clusters and inside them.
    private static string TableFingerprints(E05HierarchyState state)
        => string.Join(
            ";",
            new[] { TableFingerprint(state.ClusterBigram) }
                .Concat(Enumerable.Range(0, ClusterCount).Select(cluster => TableFingerprint(state.WithinFor(cluster)))));

    // ── Reading the fixture ──────────────────────────────────────────────────

    // The climb from the build folder to the repository root: the path does not depend on the place of launch.
    private static string FixtureDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln")))
                return Path.Combine(current.FullName, "Tests", "Fixtures", "ExperimentFixes", "v1", "HierarchicalLocalHistory01");
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("HIERARCHICAL_LOCAL_HISTORY_FIXTURE_ROOT_NOT_FOUND");
    }

    // A sequence of integers from an array of the readings.
    private static int[] ReadIntArray(JsonElement element)
        => element.EnumerateArray().Select(item => item.GetInt32()).ToArray();

    // A "token to number" map from an object of the readings.
    private static Dictionary<int, int> ReadIntMap(JsonElement element)
        => element.EnumerateObject().ToDictionary(pair => int.Parse(pair.Name), pair => pair.Value.GetInt32());

    // The composition of the members of each cluster in the given order.
    private static Dictionary<int, List<int>> ReadMembers(JsonElement element)
        => element.EnumerateObject().ToDictionary(pair => int.Parse(pair.Name), pair => ReadIntArray(pair.Value).ToList());

    // The local numbering: the number of an event equals its place in the list of its own cluster.
    private static Dictionary<int, int> LocalNumbering(Dictionary<int, List<int>> members)
    {
        var locals = new Dictionary<int, int>();
        foreach (var (_, clusterMembers) in members)
            for (var index = 0; index < clusterMembers.Count; index++)
                locals[clusterMembers[index]] = index;
        return locals;
    }

    // One named exam stream with its query window.
    private static ExamStream ReadStream(JsonElement examRoot, string name)
    {
        foreach (var sequence in examRoot.GetProperty("sequences").EnumerateArray())
        {
            if (sequence.GetProperty("name").GetString() != name) continue;
            return new ExamStream(
                name,
                ReadIntArray(sequence.GetProperty("tokens")),
                sequence.GetProperty("first_query_index").GetInt32(),
                sequence.GetProperty("query_count").GetInt32());
        }

        throw new InvalidDataException($"HIERARCHICAL_LOCAL_HISTORY_EXAM_STREAM_NOT_FOUND:{name}");
    }

    // The examiner's right answers: the event that follows the queried one.
    private static int[] GoldAnswers(ExamStream stream)
        => Enumerable.Range(0, stream.QueryCount)
            .Select(offset => stream.Tokens[stream.FirstQueryIndex + offset + 1])
            .ToArray();

    // ── Fingerprints ─────────────────────────────────────────────────────────

    // The fingerprint of a file's bytes as they lie on disk.
    private static string WholeFileSha256(string path) => Sha256Hex(File.ReadAllBytes(path));

    // The fingerprint of the content of a sequence: the numbers separated by commas, then UTF-8.
    private static string SequenceSha256(int[] tokens)
        => Sha256Hex(Encoding.UTF8.GetBytes(string.Join(",", tokens)));

    // The fingerprint of the content of an exam: the stream name, a colon, the numbers separated by commas,
    // the streams separated by a vertical bar. This is the notation of the experiment's program, not of the file.
    private static string ExamSha256(JsonElement examRoot)
    {
        var parts = examRoot.GetProperty("sequences").EnumerateArray()
            .Select(sequence => sequence.GetProperty("name").GetString()
                                + ":"
                                + string.Join(",", ReadIntArray(sequence.GetProperty("tokens"))));
        return Sha256Hex(Encoding.UTF8.GetBytes(string.Join("|", parts)));
    }

    // A hexadecimal fingerprint in lower case.
    private static string Sha256Hex(byte[] bytes)
        => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    // ── The records of the readings ──────────────────────────────────────────

    // What exactly one reading did: the observation position, the answer given,
    // the clusters and the address actually fed into the table.
    private sealed record ReaderObservation(
        int LastObservedIndex,
        int LastObservedToken,
        bool HasGlobal,
        int Global,
        int SourceCluster,
        int PredictedCluster,
        int ReaderInputLocal,
        bool WithinPredictCalled);

    // One exam stream and its query window.
    private sealed record ExamStream(string Name, int[] Tokens, int FirstQueryIndex, int QueryCount);
}
