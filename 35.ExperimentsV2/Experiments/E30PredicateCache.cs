// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ExperimentsV2;

// E30: PredicateCache is a cache of semantically similar predicate vectors.
// Baseline:  a bigram model without a cache
// Enhanced:  a cache (cosine similarity of 44-position addresses: 22 positions of the file
//            portrait and 22 positions of the block of the current action) + a bigram as a fallback
// Metric:    pred_accuracy + cache_hit_rate
public sealed class E30PredicateCache
{
    public OperationResult<ExperimentV2Result> Run(
        IReadOnlyList<(string Path, string Text)> files,
        int tier = 1)
    {
        if (files.Count < 4)
            return OperationResult<ExperimentV2Result>.Fail("Need >= 4 files");

        int split      = (int)(files.Count * 0.7);
        var trainFiles = files.Take(split).ToList();
        var testFiles  = files.Skip(split).ToList();

        var trainPairs = ExtractPairsWithVecs(trainFiles);
        var testPairs  = ExtractPairsWithVecs(testFiles);

        if (trainPairs.Count < 5 || testPairs.Count < 3)
            return OperationResult<ExperimentV2Result>.Fail("Too few predicate pairs");

        // The numbers of the current action outside the range of the address block are counted explicitly.
        // They must not be discarded silently: in such pairs the block stays zero, that is,
        // they differ only by the portrait of the file; this is exactly the former behaviour, and
        // it must be seen in the notes of the result.
        int currentOutOfRange = trainPairs.Count(p => !p.CurrentEncoded)
                              + testPairs.Count(p => !p.CurrentEncoded);

        // The human message about such numbers: with zero of them simply a zero, otherwise
        // a warning with the count and the named reason.
        string currentOutOfRangeNote = currentOutOfRange == 0
            ? "currentOutOfRange=0"
            : $"currentOutOfRange={currentOutOfRange} (ВНИМАНИЕ: номер текущего предиката "
              + $"вне диапазона 0..{CurrentPredicateDimensions - 1}; у таких пар блок текущего "
              + "действия нулевой, и они различаются только портретом файла)";

        // ── Baseline: pure bigram model ────────────────────────────────
        var t0 = Stopwatch();
        var bigram = BuildBigram(trainPairs.Select(x => (x.Current, x.Next)));
        int baseOk = testPairs.Count(p =>
        {
            if (!bigram.TryGetValue(p.Current, out var d) || d.Count == 0) return false;
            return d.MaxBy(kv => kv.Value).Key == p.Next;
        });
        double baseAcc    = baseOk / (double)testPairs.Count;
        double baselineMs = ElapsedMs(t0);

        // ── Enhanced: cache + bigram as fallback ──────────────────────────────
        var t1 = Stopwatch();
        var cache = new PredicateCache(threshold: 0.85f);
        foreach (var p in trainPairs) cache.Add(p.Vec, p.Next);

        int hits = 0, cacheOk = 0, enhOk = 0;
        foreach (var p in testPairs)
        {
            var (found, cached) = cache.Lookup(p.Vec);
            int prediction;
            if (found)
            {
                hits++;
                prediction = cached;
                if (cached == p.Next) cacheOk++;
            }
            else
            {
                prediction = bigram.TryGetValue(p.Current, out var d) && d.Count > 0
                    ? d.MaxBy(kv => kv.Value).Key : -1;
            }
            if (prediction == p.Next) enhOk++;
        }
        double enhAcc     = enhOk / (double)testPairs.Count;
        double hitRate    = hits / (double)testPairs.Count;
        double cacheAcc   = hits > 0 ? cacheOk / (double)hits : 0;
        double enhancedMs = ElapsedMs(t1);

        return OperationResult<ExperimentV2Result>.Ok(new ExperimentV2Result
        {
            ExperimentId      = "E30-PREDICATE-CACHE",
            Tier              = tier,
            BaselinePrimary   = baseAcc,
            EnhancedPrimary   = enhAcc,
            PrimaryMetricName = "pred_accuracy",
            LowerIsBetter     = false,
            ScalingSignal     = hitRate,
            ScalingSignalNote = "cache_hit_rate (выше = больше пар кэшируется)",
            ShouldScaleUp     = testPairs.Count < 10,
            BaselineTimeMs    = baselineMs,
            EnhancedTimeMs    = enhancedMs,
            // The length of the address and the record of the numbers of the current
            // action outside the range are added to the former notes: they show that the memory is addressed by the pair
            // "the file and the current action" and not by the portrait of the file alone.
            Notes = $"trainPairs={trainPairs.Count}, testPairs={testPairs.Count}, " +
                    $"cacheSize={cache.StoreCount}, hits={hits}({hitRate:P1}), " +
                    $"cacheAcc={cacheAcc:P1}, baseAcc={baseAcc:P1}, enhAcc={enhAcc:P1}, " +
                    $"addressDims={TransitionAddressDimensions}, {currentOutOfRangeNote}"
        });
    }

    // ── The address of the transition memory ────────────────────────────────────
    // Formerly only the portrait of the file served as the address: the shares of the kinds of actions in this
    // file. There is one portrait for the whole file, while there are many questions to the file: "what comes after
    // a null reference check?" and "what comes after a return of a value?" got
    // into ONE row of the memory. Several answers were written, but it was always
    // the earliest record that answered: with an equal similarity the read keeps the one
    // it met earlier. The others became unreachable.
    //
    // Now the block of the current action is appended to the portrait of the file: a one at the position
    // of the current predicate and zeros at the others. The action being predicted does not enter
    // the address: otherwise the memory would read the answer from the question itself.
    //
    // The basis: the experiment "the memory address of the cache that predicts the next predicate"
    // (the experiment number P47-PRIMARY-01, the subcase P47.1). On its control panel
    // the training answers rose from 8 out of 12 to 12 out of 12, the destructive address
    // collisions went down from 4 to 0, and not a single right row was lost.

    // The number of positions of the file portrait. Exactly this many positions are built by the product
    // assembly of the portrait `PredicateCache.BuildVector`, and it must not be changed here.
    public const int FileVectorDimensions = 22;

    // The width of the block of the current action. This is the mechanism's own established
    // range: the code parser numbers predicates from 0 to 21, so a block
    // of width 22 covers them all. A narrower block would silently lose the higher
    // numbers, while the number "6" from the experiment's set is the size of the dictionary of THAT set and not
    // the size of the product's dictionary of predicates, and it is forbidden to carry it over here.
    public const int CurrentPredicateDimensions = 22;

    // The full length of an address. All the addresses of one run must have this length:
    // the similarity measure `PredicateCache.CosineSim` loops over the length of the FIRST
    // vector, so an address of another length in the same store would give a read beyond
    // the bounds of the array.
    public const int TransitionAddressDimensions =
        FileVectorDimensions + CurrentPredicateDimensions;

    // Whether the number of the current action fits into the block of the address. It is needed by the caller
    // to count and show the numbers outside the range and not lose them silently.
    public static bool IsCurrentPredicateEncodable(int currentPredicate)
        => currentPredicate >= 0 && currentPredicate < CurrentPredicateDimensions;

    // Assembles the address of the transition memory: the portrait of the file plus the block of the current action.
    // The portrait is computed once per file and is passed here as it is; a new array
    // is created for each pair, so two pairs of one file no longer share
    // one address.
    public static float[] BuildTransitionAddress(float[] fileVector, int currentPredicate)
    {
        // The address always has one and the same full length, both when the current action
        // fits into the block and when it does not.
        var address = new float[TransitionAddressDimensions];

        // The portrait of the file takes the first positions unchanged. Exactly
        // as many are copied as there are at the input, but no more than the place allotted: a short
        // or a long portrait must not go beyond its own part of the address.
        int copied = Math.Min(fileVector.Length, FileVectorDimensions);
        Array.Copy(fileVector, address, copied);

        // A one at the position of the current action inside its block. It is precisely this that
        // separates different questions to one file into different rows of the memory.
        if (IsCurrentPredicateEncodable(currentPredicate))
            address[FileVectorDimensions + currentPredicate] = 1f;

        // A number outside the range 0..21 leaves the block zero: the row is not lost, but
        // no false distinction appears either. Such a case must be counted
        // by the caller through `IsCurrentPredicateEncodable`.
        return address;
    }

    // A training pair. The field `CurrentEncoded` says whether the number of the current
    // action fitted into the address block: by it the caller counts the numbers outside the range.
    private sealed record PairWithVec(float[] Vec, int Current, int Next, bool CurrentEncoded);

    private static List<PairWithVec> ExtractPairsWithVecs(
        IReadOnlyList<(string Path, string Text)> files)
    {
        var result = new List<PairWithVec>();
        foreach (var (_, text) in files)
        {
            var r = LogicExtractor.Extract(text);
            if (!r.IsSuccess || r.Value!.Count < 2) continue;
            var preds = r.Value!;

            // The portrait of the file is still computed once per file: it describes
            // the file as a whole and does not depend on the current action.
            var vec   = PredicateCache.BuildVector(text);

            for (int i = 0; i < preds.Count - 1; i++)
                // The address is built FOR EACH pair, with the current action inside.
                // It is here that the loss of the transition condition was: formerly one and the same portrait
                // went to all the pairs of the file.
                result.Add(new PairWithVec(
                    BuildTransitionAddress(vec, preds[i]),
                    preds[i],
                    preds[i + 1],
                    IsCurrentPredicateEncodable(preds[i])));
        }
        return result;
    }

    private static Dictionary<int, Dictionary<int, int>> BuildBigram(
        IEnumerable<(int, int)> pairs)
    {
        var m = new Dictionary<int, Dictionary<int, int>>();
        foreach (var (c, n) in pairs)
        {
            if (!m.TryGetValue(c, out var d)) m[c] = d = new();
            d[n] = d.GetValueOrDefault(n, 0) + 1;
        }
        return m;
    }

    private static long   Stopwatch()   => System.Diagnostics.Stopwatch.GetTimestamp();
    private static double ElapsedMs(long t)
        => (System.Diagnostics.Stopwatch.GetTimestamp() - t)
           / (double)System.Diagnostics.Stopwatch.Frequency * 1000.0;
}
