// Experiment one hundred and sixteen: "Artificial bigrams between files".
// This is a narrow copy of the sequence of calls of the closed product methods from
// the file 35.ExperimentsV2/Experiments/E43ReplayBuffer.cs with ONE factor:
// the place of building the pairs (inside a file or over the glued stream).
//
// The origin of every piece is named directly at the code. The copy is needed because
// the original methods are declared closed (private static) and an external host of an experiment
// cannot call them, and the contract of execution forbids opening the product API.

using System.Text.Json.Serialization;

namespace P11601Experiment;

// One training file of the data set: which project it belongs to, its
// own name, the sequence of predicates and the fingerprint of its bytes.
// The fingerprint is needed by the negative control "the content was replaced and the
// old fingerprint left": the checker recomputes the fingerprint from the bytes anew.
public sealed record FixtureFile(
    string ProjectId,
    string FileId,
    int[] Tokens,
    string ContentSha256);

// One pair of transitions with THE FULL origin of both ends.
// The requirement of the passport (the sections of strengthening after experiments 88, 102, 107 and the merge):
// for every really consumed transition keep the file and the position of EVERY
// end, the values of the tokens and the own number of the pair. The sums of the counters
// do not keep the origin of a transition, so one field "file" is not enough.
public sealed record PairRow(
    string PairId,
    int CurrentToken,
    int NextToken,
    string CurrentProjectId,
    string CurrentFileId,
    int CurrentPosition,
    string NextProjectId,
    string NextFileId,
    int NextPosition)
{
    // A pair is legitimate by the origin if both ends lie in one file and
    // stand next to each other: the next position is exactly one more than the current one.
    //
    // This property is EXCLUDED from the serialization deliberately. The first physical
    // launch of the experiment failed its own obligatory control of blindness exactly
    // because of it: the computed property got into the JSON of the input record of the blind
    // checker and directly gave it the ready answer to the main check.
    // The checker must compute the legitimacy itself, from the names of the files, the positions,
    // the recorded sequences and their fingerprints.
    [JsonIgnore]
    public bool LooksFileLocal =>
        CurrentFileId == NextFileId && NextPosition == CurrentPosition + 1;
}

// The counting memory of transitions: for every current predicate, how many times every
// next one was met after it. This is the trained unit of the experiment.
// The order of the first appearance of an inner key is remembered separately because
// the choice of the maximum in the original code returns THE FIRST maximum in the order
// of enumerating the dictionary, that is, in the order of insertion. Without this record a tie
// between equal counters would be inexplicable.
public sealed class CountMemory
{
    private readonly Dictionary<int, Dictionary<int, int>> _counts = new();
    private readonly Dictionary<int, List<int>> _insertionOrder = new();

    // How many times the memory was changed by recording a lesson. There are and can be no neural steps over
    // weights here: this is a counter and not parameters.
    public int MemoryUpdates { get; private set; }

    public IReadOnlyDictionary<int, Dictionary<int, int>> Counts => _counts;
    public IReadOnlyDictionary<int, List<int>> InsertionOrder => _insertionOrder;

    // A copy of building the counting memory.
    // The source: 35.ExperimentsV2/Experiments/E43ReplayBuffer.cs, lines 89-99,
    // the method BuildBigram. Verbatim there:
    //     if (!m.TryGetValue(c, out var d)) m[c] = d = new();
    //     d[n] = d.GetValueOrDefault(n, 0) + 1;
    // The difference of the copy: the accounting of the order of insertion and a counter of the changes of the memory are added.
    // The arithmetic of the counters itself is not changed.
    public void Learn(int current, int next)
    {
        if (!_counts.TryGetValue(current, out var inner))
        {
            _counts[current] = inner = new Dictionary<int, int>();
            _insertionOrder[current] = new List<int>();
        }

        if (!inner.ContainsKey(next))
        {
            _insertionOrder[current].Add(next);
        }

        inner[next] = inner.GetValueOrDefault(next, 0) + 1;
        MemoryUpdates++;
    }

    // The total number of the different transitions kept is the volume of the trained state.
    public int DistinctTransitions => _counts.Values.Sum(d => d.Count);

    // The total sum of the counters is how many presentations the memory absorbed.
    public long TotalCount => _counts.Values.Sum(d => (long)d.Values.Sum());
}

// The answer of the ordinary reader of the trained memory.
public sealed record ConsumerAnswer(int PredictedNext, bool Hit, string Route, int WinningCount);

public static class E43PairExtractionCopy
{
    // The share of the repeated presentation of old pairs. The source: the same file, line 14:
    //     private const float ReplayRatio = 0.3f;
    public const float ReplayRatio = 0.3f;

    // ARM A is the original behaviour of the product: the predicates of all files are first
    // put into one common list, and only then the pairs are built.
    // The source: the same file, lines 78-87, the method ExtractPairs. Verbatim there:
    //     var preds = new List<int>();
    //     foreach (var (_, text) in files) { ... preds.AddRange(r.Value!); }
    //     return preds.Zip(preds.Skip(1)).Select(p => (p.First, p.Second)).ToList();
    // Exactly the putting into one list before building the pairs creates the pairs at the seam
    // between the files. The copy keeps this order and adds the origin.
    public static List<PairRow> ExtractPairsConcatenated(IReadOnlyList<FixtureFile> files)
    {
        // The common stream: for every token we remember from which file and from which
        // position it came. This is an addition of the copy needed to prove
        // the origin; it does not affect the order of the tokens itself.
        var flatTokens = new List<int>();
        var flatProject = new List<string>();
        var flatFile = new List<string>();
        var flatPosition = new List<int>();

        foreach (var file in files)
        {
            for (int position = 0; position < file.Tokens.Length; position++)
            {
                flatTokens.Add(file.Tokens[position]);
                flatProject.Add(file.ProjectId);
                flatFile.Add(file.FileId);
                flatPosition.Add(position);
            }
        }

        // The neighbouring elements of the common stream: exactly what Zip does in the source.
        var rows = new List<PairRow>();
        for (int i = 0; i + 1 < flatTokens.Count; i++)
        {
            rows.Add(new PairRow(
                // The name of a pair is neutral by the arm: the input record of the blind
                // checker must not have a hint which arm this is.
                PairId: $"pair-{i:D2}",
                CurrentToken: flatTokens[i],
                NextToken: flatTokens[i + 1],
                CurrentProjectId: flatProject[i],
                CurrentFileId: flatFile[i],
                CurrentPosition: flatPosition[i],
                NextProjectId: flatProject[i + 1],
                NextFileId: flatFile[i + 1],
                NextPosition: flatPosition[i + 1]));
        }

        return rows;
    }

    // ARM B is the correction being checked: the pairs are built inside every file,
    // the stream between the files is not glued. This is the only change of the copy.
    // Everything else is the same files, the same order, the same counting memory, the same
    // share of the repeated presentation.
    public static List<PairRow> ExtractPairsFileLocal(IReadOnlyList<FixtureFile> files)
    {
        var rows = new List<PairRow>();
        int ordinal = 0;

        foreach (var file in files)
        {
            for (int position = 0; position + 1 < file.Tokens.Length; position++)
            {
                rows.Add(new PairRow(
                    PairId: $"pair-{ordinal:D2}",
                    CurrentToken: file.Tokens[position],
                    NextToken: file.Tokens[position + 1],
                    CurrentProjectId: file.ProjectId,
                    CurrentFileId: file.FileId,
                    CurrentPosition: position,
                    NextProjectId: file.ProjectId,
                    NextFileId: file.FileId,
                    NextPosition: position + 1));
                ordinal++;
            }
        }

        return rows;
    }

    // The repeated presentation of a part of the pairs that already exist.
    // The source: the same file, lines 50-52. Verbatim there:
    //     int replayCount  = (int)(newPairs.Count * ReplayRatio / (1 - ReplayRatio));
    //     var replayBuffer = oldTrain.OrderBy(_ => rng.Next()).Take(replayCount).ToList();
    //     var mixedPairs   = newPairs.Concat(replayBuffer).OrderBy(_ => rng.Next()).ToList();
    // The difference of the setup of the experiment: the passport has no division into the old and the new domain,
    // there is one training set, so the repeated sample is taken from the own pairs
    // of the arm. The procedure, the formula of the share and the seed are the same in both arms, so
    // the repeated presentation is NOT a factor.
    // A named source of randomness: System.Random with the seed 42, exactly as in
    // the source, line 23: var rng = new Random(42). The platform
    // string hashing that is random from process to process is not used here.
    public static (List<PairRow> Presented, List<PairRow> Replay) MixWithReplay(
        List<PairRow> ownPairs)
    {
        var rng = new Random(42);
        int replayCount = (int)(ownPairs.Count * ReplayRatio / (1 - ReplayRatio));
        var replay = ownPairs.OrderBy(_ => rng.Next()).Take(replayCount).ToList();
        var presented = ownPairs.Concat(replay).OrderBy(_ => rng.Next()).ToList();
        return (presented, replay);
    }

    // The training of the counting memory: every presentation of a pair increases its counter.
    // This is the assigned training section. There are zero steps over weights because
    // the passport assigns a counting memory and not a neural model.
    public static CountMemory Train(IEnumerable<PairRow> presented)
    {
        var memory = new CountMemory();
        foreach (var row in presented)
        {
            memory.Learn(row.CurrentToken, row.NextToken);
        }
        return memory;
    }

    // The ordinary reader of the trained memory: by the current predicate it returns the most
    // frequent next one. The source: the same file, lines 101-110, the method Evaluate.
    // Verbatim there:
    //     if (!model.TryGetValue(p.Item1, out var d) || d.Count == 0) return false;
    //     return d.MaxBy(kv => kv.Value).Key == p.Item2;
    // The difference of the copy: instead of "right or not" the answer itself is returned so that
    // the answers come from the memory itself and not from a table of expected transitions.
    // The rule of a tie is kept the original one: MaxBy returns THE FIRST maximum in
    // the order of enumerating the dictionary, that is, in the order of the first insertion of the key.
    public static ConsumerAnswer Ask(CountMemory memory, int currentToken)
    {
        if (!memory.Counts.TryGetValue(currentToken, out var inner) || inner.Count == 0)
        {
            // An empty memory predicts nothing. This is an observation
            // of the infrastructure "there is no trained instance" and not an error of training.
            return new ConsumerAnswer(-1, false, "no_trained_transition", 0);
        }

        var best = inner.MaxBy(kv => kv.Value);
        return new ConsumerAnswer(best.Key, true, "count_argmax_first_max_wins", best.Value);
    }
}
