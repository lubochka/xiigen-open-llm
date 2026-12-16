// Experiment one hundred and twenty. The checker of the origin of the transitions and the threshold of degeneration.
//
// WHY THIS FILE, IN HUMAN WORDS. The card requires not to take the declared
// transitions on trust. One can write "I have the pair not→empty", silently
// throw out the negation and add another pair instead of it: the total number
// of transitions will not change, but the law will be lost. Therefore the declared transitions
// are compared not with their own number but with the actual streams of words from
// which they must be derived.
//
// WHY THE CHECKER IS BLIND. Its input record physically has no field with the name
// of the arm, no name of the corruption and no expected outcome. It sees only the streams of words
// by files and the declared transitions. It derives the decision from the data and not from
// a hint about whom it is checking now.

namespace P12001Experiment;

// One declared transition: the key word, the answer word, how many times it was observed.
public sealed record DeclaredTransition(string Previous, string Next, int Count);

// The input record of the checker. The name of the arm and the name of the corruption are deliberately not here.
public sealed record LineageClaim(
    IReadOnlyList<IReadOnlyList<string>> PerFileTokenStreams,
    IReadOnlyList<DeclaredTransition> DeclaredTransitions);

// The outcome of the check: accepted or not, the reason, and the numbers by which the decision is visible.
public sealed record LineageVerdict(
    bool Accepted,
    string Reason,
    int DeclaredTotalCount,
    int RecomputedTotalCount,
    int DeclaredDistinctCount,
    int RecomputedDistinctCount,
    string FirstDisagreement);

public static class PairLineageVerifier
{
    // Recompute the legitimate transitions directly from the streams of words: only neighbouring pairs
    // INSIDE one file. A transition across the boundary of a file is not a law:
    // this is the requirement of the passport about file-local training.
    public static Dictionary<string, int> RecomputeFileLocalPairs(
        IReadOnlyList<IReadOnlyList<string>> perFileTokenStreams)
    {
        var pairs = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var stream in perFileTokenStreams)
            for (var i = 0; i + 1 < stream.Count; i++)
            {
                var key = stream[i] + "\u0001" + stream[i + 1];
                pairs[key] = pairs.GetValueOrDefault(key, 0) + 1;
            }
        return pairs;
    }

    // The comparison of the declared transitions with the recomputed ones. A match of the total number
    // of transitions is not enough: every key and every answer is compared.
    public static LineageVerdict Verify(LineageClaim claim)
    {
        var recomputed = RecomputeFileLocalPairs(claim.PerFileTokenStreams);

        var declared = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var transition in claim.DeclaredTransitions)
        {
            var key = transition.Previous + "\u0001" + transition.Next;
            declared[key] = declared.GetValueOrDefault(key, 0) + transition.Count;
        }

        var declaredTotal = declared.Values.Sum();
        var recomputedTotal = recomputed.Values.Sum();

        // The first divergence is sought over the union of the keys in a stable order
        // so that the reason of a refusal is reproducible and not accidental.
        var allKeys = declared.Keys.Union(recomputed.Keys, StringComparer.Ordinal)
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();

        foreach (var key in allKeys)
        {
            var declaredCount = declared.GetValueOrDefault(key, 0);
            var recomputedCount = recomputed.GetValueOrDefault(key, 0);
            if (declaredCount == recomputedCount)
                continue;

            var human = key.Replace("\u0001", "→");
            var reason = recomputedCount == 0
                ? "объявлен переход, который не выводится из потоков слов"
                : declaredCount == 0
                    ? "в потоках слов есть переход, который не объявлен"
                    : "число наблюдений перехода не совпадает с потоками слов";

            return new LineageVerdict(
                Accepted: false,
                Reason: reason,
                DeclaredTotalCount: declaredTotal,
                RecomputedTotalCount: recomputedTotal,
                DeclaredDistinctCount: declared.Count,
                RecomputedDistinctCount: recomputed.Count,
                FirstDisagreement: $"{human}: объявлено {declaredCount}, пересчитано {recomputedCount}");
        }

        return new LineageVerdict(
            Accepted: true,
            Reason: "каждый объявленный переход выводится из потоков слов, и ни один наблюдаемый переход не пропущен",
            DeclaredTotalCount: declaredTotal,
            RecomputedTotalCount: recomputedTotal,
            DeclaredDistinctCount: declared.Count,
            RecomputedDistinctCount: recomputed.Count,
            FirstDisagreement: "нет");
    }
}

// The threshold of degeneration: what share of the tasks "a constant answerer" will take, the one that
// always answers by one and the same word without having learned anything. A match
// of the result with this threshold is not called an improvement.
public static class DegeneracyThreshold
{
    public static (double Share, string ConstantAnswer, int Hits, int Total)
        ConstantAnswerer(IReadOnlyList<string> goldAnswers)
    {
        if (goldAnswers.Count == 0)
            return (0.0, "нет", 0, 0);

        var byAnswer = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var gold in goldAnswers)
            byAnswer[gold] = byAnswer.GetValueOrDefault(gold, 0) + 1;

        var best = byAnswer.OrderByDescending(p => p.Value)
            .ThenBy(p => p.Key, StringComparer.Ordinal)
            .First();

        return (best.Value / (double)goldAnswers.Count, best.Key, best.Value, goldAnswers.Count);
    }
}
