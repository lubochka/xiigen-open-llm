namespace P7701Experiment;

// An exact mechanical copy of the product split of the set by classes.
// The origin: 35.ExperimentsV2/Infrastructure/StratifiedSplit.cs, lines 12-37,
// the method StratifiedSplit.Split. The copy is needed because the experiment must perform
// a real computation and not an expected answer and at the same time not change the product code.
// There are no changes of meaning: only the outer wrapper type is renamed.
//
// In plain words: the set is split by classes, inside every class the rows
// are shuffled, and the first 0.8 of the number of rows of the class go into the training.
// The key detail for this experiment is the lower cut-off Math.Max(1, ...): a class
// that has only one example gives this example to the training and LEAVES NOT
// A SINGLE example to the check. Exactly from here comes the blind spot of the denominator.
public static class P7701StratifiedSplitSeam
{
    public static (List<T> Train, List<T> Val) Split<T, TKey>(
        IReadOnlyList<T> examples,
        Func<T, TKey>    keySelector,
        double           trainRatio = 0.8,
        int              seed       = 42)
        where TKey : notnull
    {
        var rng   = new Random(seed);
        var train = new List<T>();
        var val   = new List<T>();

        var byClass = examples
            .GroupBy(keySelector)
            .ToDictionary(g => g.Key, g => g.OrderBy(_ => rng.Next()).ToList());

        foreach (var (_, items) in byClass)
        {
            int nTrain = Math.Max(1, (int)(items.Count * trainRatio));
            train.AddRange(items.Take(nTrain));
            val.AddRange(items.Skip(nTrain));
        }

        train = [.. train.OrderBy(_ => rng.Next())];
        val   = [.. val.OrderBy(_ => rng.Next())];
        return (train, val);
    }
}
