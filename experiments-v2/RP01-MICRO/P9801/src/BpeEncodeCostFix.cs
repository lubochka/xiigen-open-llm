// The only new logic of the ninety-eighth experiment.
//
// There are TWO things here, and they must not be confused.
//
// 1. "An exact copy of the product parsing with counters" (class ProductEncodeReplica).
//    The price of the product parsing of text into tokens cannot be measured from inside:
//    this experiment does not change the product code, and there are no counters in it. Therefore
//    the sequence of calls is carried over as a copy VERBATIM, with counters
//    of the work. The honesty of the copy is not promised by words: it is proven by the fact that
//    the copy must give byte for byte the same sequences of tokens as
//    the real product parsing, on all lines of both arms. If it did not,
//    the counters are invalid, and the experiment must record this.
//
//    The source of the copy: C:/Projects/llm_mvp_core/01.Tokenizer/BpeTokenizer.cs
//      lines 125-135: the parsing method, we cut the text into pieces, turn every piece into
//                        bytes, apply the merges, join the result;
//      lines 653-659: applying the merges, a pass over the WHOLE table of merges;
//      lines 618-651: one merge inside a piece, first the search for the first
//                        occurrence with an early exit, then the rebuilding of the list.
//
// 2. "The correction of the found price defect" (class FixedEncode).
//    The defect: applying the merges passes the WHOLE table of merges for EVERY
//    piece (line 656 of the source), so the price of the parsing grows together with
//    the size of the learned vocabulary even for a piece of one byte.
//    The correction: for every piece take only the merge with the smallest
//    number that really occurs in the current piece, and repeat while
//    there are such.
//    Why the result must match: the merge with number r creates the token
//    256 + r, and a pair containing this token can take part only in a merge
//    with a number greater than r; this is fixed by the check that the table is canonical
//    (BpeTokenizer.cs, lines 370-377: both operands of a merge are strictly less than its
//    result). So after number r is processed, a pair with a number not greater than r
//    can no longer appear, and "all in order" and "every time the smallest of
//    those present" give one and the same parsing.
//
// The relaxation for experimental code (card P98, line 121) is applied:
// simple types, exceptions instead of the product result envelope, an own format of
// the counters. This file does not change the data, the factor and the budget of the experiment.

using System.Text;
using System.Text.Json;
using Tokenizer;

namespace P9801Experiment;

/// <summary>
/// Counters of the parsing work. Three different kinds of operations are counted separately,
/// because they cost differently: comparing two integers is cheaper than an access
/// to a dictionary. Adding them into one number would be a fraud.
/// </summary>
public sealed class EncodeWorkCounters
{
    /// <summary>How many times one merge inside a piece was called.</summary>
    public long MergePassCalls;

    /// <summary>How many times one neighbouring pair was checked for equality (a cheap operation).</summary>
    public long PairComparisons;

    /// <summary>How many times the table of merges was accessed (an expensive operation).</summary>
    public long TableLookups;

    /// <summary>How many times a pair was really replaced by a new token (useful work).</summary>
    public long MergesApplied;

    /// <summary>How many pieces were processed.</summary>
    public long ChunksProcessed;

    public EncodeWorkCounters Clone() => new()
    {
        MergePassCalls = MergePassCalls,
        PairComparisons = PairComparisons,
        TableLookups = TableLookups,
        MergesApplied = MergesApplied,
        ChunksProcessed = ChunksProcessed
    };
}

/// <summary>
/// The learned table of merges read from the trained vocabulary ONLY through
/// the public save of the state. The private fields of the product are not opened
/// by reflection: the public save (BpeTokenizer.cs, lines 162-173) writes
/// the canonical form, where the merges are ordered by their result
/// (lines 567-569), so the order of the training is restored exactly.
/// </summary>
public sealed class LearnedMergeTable
{
    private readonly Dictionary<(int, int), (int Rank, int Result)> _byPair = new();

    /// <summary>The merges in the same order in which they were learned.</summary>
    public List<(int A, int B, int Result)> InLearnedOrder { get; } = new();

    public int Count => InLearnedOrder.Count;

    /// <summary>How many tokens are in the vocabulary (including the 256 base single-byte ones).</summary>
    public int VocabularySize { get; private set; }

    /// <summary>
    /// Reads the table from the trained vocabulary. There is not a single access to training
    /// here: only saving the state into memory and parsing its form.
    /// </summary>
    public static LearnedMergeTable ReadFrom(BpeTokenizer tokenizer)
    {
        using var buffer = new MemoryStream();
        tokenizer.Save(buffer);
        buffer.Position = 0;

        using var document = JsonDocument.Parse(buffer);
        var table = new LearnedMergeTable();

        var merges = document.RootElement.GetProperty("Merges");
        foreach (var merge in merges.EnumerateArray())
        {
            int a = merge.GetProperty("A").GetInt32();
            int b = merge.GetProperty("B").GetInt32();
            int result = merge.GetProperty("Result").GetInt32();
            table._byPair[(a, b)] = (table.InLearnedOrder.Count, result);
            table.InLearnedOrder.Add((a, b, result));
        }

        table.VocabularySize = document.RootElement.GetProperty("Vocab").EnumerateObject().Count();
        return table;
    }

    public bool TryFind((int, int) pair, out int rank, out int result)
    {
        if (_byPair.TryGetValue(pair, out var found))
        {
            rank = found.Rank;
            result = found.Result;
            return true;
        }
        rank = int.MaxValue;
        result = -1;
        return false;
    }
}

/// <summary>
/// A verbatim copy of the sequence of calls of the product parsing, with
/// counters of the work. The source of every step is given in the header of the file.
/// </summary>
public static class ProductEncodeReplica
{
    /// <summary>A copy of the parsing method, BpeTokenizer.cs lines 125-135.</summary>
    public static List<int> Encode(string text, LearnedMergeTable table, EncodeWorkCounters counters)
    {
        var result = new List<int>();
        foreach (var chunk in RegexSplitter.Split(text))
        {
            counters.ChunksProcessed++;
            var ids = Encoding.UTF8.GetBytes(chunk).Select(b => (int)b).ToList();
            ids = ApplyMerges(ids, table, counters);
            result.AddRange(ids);
        }
        return result;
    }

    /// <summary>
    /// A copy of applying the merges, BpeTokenizer.cs lines 653-659: a pass over the WHOLE
    /// table of merges in the order of the training, one merging call per merge,
    /// regardless of whether it occurs in this piece or not. This is
    /// the measured price defect.
    /// </summary>
    private static List<int> ApplyMerges(List<int> ids, LearnedMergeTable table, EncodeWorkCounters counters)
    {
        foreach (var (a, b, result) in table.InLearnedOrder)
            ids = MergeChunk(ids, (a, b), result, counters);
        return ids;
    }

    /// <summary>
    /// A copy of one merge, BpeTokenizer.cs lines 618-651. The peculiarity of
    /// ownership is kept too: when the pair does not occur, the SAME
    /// list is returned and not a copy (lines 632-633 of the source).
    /// </summary>
    internal static List<int> MergeChunk(List<int> ids, (int, int) pair, int newToken, EncodeWorkCounters counters)
    {
        counters.MergePassCalls++;

        int first = -1;
        for (int scan = 0; scan < ids.Count - 1; scan++)
        {
            counters.PairComparisons++;
            if (ids[scan] == pair.Item1 && ids[scan + 1] == pair.Item2)
            {
                first = scan;
                break;
            }
        }

        if (first < 0)
            return ids;

        var output = new List<int>(ids.Count);
        int i = 0;
        while (i < ids.Count)
        {
            counters.PairComparisons++;
            if (i < ids.Count - 1 && ids[i] == pair.Item1 && ids[i + 1] == pair.Item2)
            {
                output.Add(newToken);
                counters.MergesApplied++;
                i += 2;
            }
            else
            {
                output.Add(ids[i]);
                i++;
            }
        }
        return output;
    }
}

/// <summary>
/// The correction of the found price defect of the parsing. The result must match
/// the product parsing byte for byte; a divergence means that the correction
/// is wrong, and this is recorded as a miss and not as a win.
/// </summary>
public static class FixedEncode
{
    public static List<int> Encode(string text, LearnedMergeTable table, EncodeWorkCounters counters)
    {
        var result = new List<int>();
        foreach (var chunk in RegexSplitter.Split(text))
        {
            counters.ChunksProcessed++;
            var ids = Encoding.UTF8.GetBytes(chunk).Select(b => (int)b).ToList();
            ids = ApplyLowestRankFirst(ids, table, counters);
            result.AddRange(ids);
        }
        return result;
    }

    /// <summary>
    /// While the piece has at least one applicable merge, we take the one with
    /// the smallest training number and merge all its occurrences. The pass over the whole
    /// table of merges is not performed even once.
    /// </summary>
    private static List<int> ApplyLowestRankFirst(List<int> ids, LearnedMergeTable table, EncodeWorkCounters counters)
    {
        while (ids.Count > 1)
        {
            int bestRank = int.MaxValue;
            (int, int) bestPair = default;
            int bestToken = -1;

            for (int i = 0; i < ids.Count - 1; i++)
            {
                counters.TableLookups++;
                if (table.TryFind((ids[i], ids[i + 1]), out int rank, out int result) && rank < bestRank)
                {
                    bestRank = rank;
                    bestPair = (ids[i], ids[i + 1]);
                    bestToken = result;
                }
            }

            if (bestToken < 0)
                break;

            ids = ProductEncodeReplica.MergeChunk(ids, bestPair, bestToken, counters);
        }
        return ids;
    }
}
