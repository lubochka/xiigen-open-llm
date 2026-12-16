// The set of eight cases of experiment P40-PRIMARY-01, subcase P40.1, profile D08.
//
// Eight pairs of tasks are given by the passport verbatim. The original format of the tasks is set by
// the historical detector `35.ExperimentsV2/Experiments/E35DependencyDetector.cs`:
// a pair of texts of tasks plus the expected class, where the class is encoded by its own
// public constants SEQUENTIAL = 0 and PARALLEL = 1. These constants are taken
// from the product by a reference to the project, their values are not repeated here as numbers.
//
// The Fisher–Yates shuffle is written here explicitly and in the canonical reverse
// form so that the split is reproducible by the seed: arm A is the seed 42,
// arm B the seed 314159. The first six cases after the shuffle go into
// the training, the last two into the check.

namespace P4001Experiment.Fixtures;

using ExperimentsV2;

// One case: a pair of tasks and its reference class in the format of the historical detector.
public sealed record DependencyCase(string CaseId, string TaskA, string TaskB, int ExpectedClass)
{
    // The text that the trained unit sees: two tasks in a row, as in the passport.
    public string Text => TaskA + " " + TaskB;

    // The human name of the reference class for the report and the comparison of the answers.
    public string ExpectedClassName => Classes.Name(ExpectedClass);
}

// The names of the two classes of the task: there are only two of them, and they do not mix with the five labels of another mechanism.
public static class Classes
{
    // "one after the other": the second task must not be started earlier than the first.
    public const string Sequential = "sequential";

    // "together is allowed": the tasks are independent and are performed at the same time.
    public const string Parallel = "parallel";

    // The translation of the numeric code of the historical detector into the name of the class.
    public static string Name(int classCode)
        => classCode == E35DependencyDetector.PARALLEL ? Parallel : Sequential;
}

// Eight cases of the passport and the split by the seed.
public static class P4001Fixtures
{
    // A neutral feature: it is the same in all eight cases and therefore distinguishes
    // nothing. It is done so on purpose, so that not a single feature derived
    // from the reference gets into the geometry of the search.
    public const string NeutralPredicate = "ORCHESTRATION_DEPENDENCY";

    // The domain label: the subject topic of the training is orchestration, the order of actions.
    public const string DomainTag = "orchestration-dependency";

    // Eight pairs of tasks verbatim from the passport, in the order of the passport.
    public static IReadOnlyList<DependencyCase> EightCases { get; } =
    [
        new("c1", "Validate", "Save",      E35DependencyDetector.SEQUENTIAL),
        new("c2", "ReadA",    "ReadB",     E35DependencyDetector.PARALLEL),
        new("c3", "Load",     "Transform", E35DependencyDetector.SEQUENTIAL),
        new("c4", "LogA",     "LogB",      E35DependencyDetector.PARALLEL),
        new("c5", "Transform","Persist",   E35DependencyDetector.SEQUENTIAL),
        new("c6", "InspectA", "InspectB",  E35DependencyDetector.PARALLEL),
        new("c7", "Parse",    "Validate",  E35DependencyDetector.SEQUENTIAL),
        new("c8", "HashA",    "HashB",     E35DependencyDetector.PARALLEL)
    ];

    // The Fisher–Yates shuffle in the canonical reverse form: we go from the end
    // of the set to the beginning and swap the current element with one chosen with equal probability from
    // the part not yet fixed. The source of randomness is `System.Random`
    // with the seed assigned by the passport.
    public static List<DependencyCase> FisherYatesShuffle(IReadOnlyList<DependencyCase> source, int seed)
    {
        // We work on an own copy: we do not touch the original order of the passport.
        var items = new List<DependencyCase>(source);
        var random = new Random(seed);
        for (var i = items.Count - 1; i > 0; i--)
        {
            // We choose a position among the first i + 1 elements and swap.
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }

        return items;
    }

    // The split: the first six after the shuffle are the training, the last two the check.
    public static (List<DependencyCase> Train, List<DependencyCase> Exam, List<DependencyCase> Shuffled) Split(int seed)
    {
        var shuffled = FisherYatesShuffle(EightCases, seed);
        var train = shuffled.Take(6).ToList();
        var exam = shuffled.Skip(6).ToList();
        return (train, exam, shuffled);
    }

    // How many rows of every class got into the passed set.
    public static (int Sequential, int Parallel) ClassSupport(IEnumerable<DependencyCase> rows)
    {
        var list = rows.ToList();
        var sequential = list.Count(row => row.ExpectedClassName == Classes.Sequential);
        return (sequential, list.Count - sequential);
    }
}
