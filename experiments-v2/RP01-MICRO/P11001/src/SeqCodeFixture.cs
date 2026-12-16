// The host of experiment one hundred and ten. The training and exam set SEQ-CODE.
//
// The source of the numbers is the common file of the sets of the experiments of series P:
//   docs/plans/replanning-possible-diffs/experimets/35-P-fixture-packs.md,
//   the section "SEQ-CODE: real transitions with file/project boundaries", lines 124-135.
// The executor only carries these numbers over, it neither chooses nor changes them.
//
// What this task is, in human terms: the network learns to predict which next
// step of a method in the C# language follows the current one. The steps are named with words, and in the network they
// are represented by the numbers of the set's local codec; this is NOT a promise of a match with
// the numbers of the product enumeration.

namespace P11001;

// One training pair or one question of the panel.
internal sealed record SeqItem(
    string Origin,       // where the pair is taken from: the name of the training file or the name of the panel question
    string Project,       // the project boundary, A or B
    int CurrentToken,     // the current step of the method, which is also the input of the network
    int NextToken,        // the next step of the method, which is also the right answer
    string Kind);         // the kind: TRAIN, GOLD_QUERY or TRAIN_CONTROL

// The set SEQ-CODE: the vocabulary, the training pairs, the panel of questions and the thresholds of degeneration.
internal static class SeqCodeFixture
{
    // The vocabulary of the set's local codec: number -> human name of the step of a method.
    public static readonly string[] TokenNames =
    {
        "NULL_CHECK", // 0: a null reference check
        "RETURN",     // 1: the return from a method
        "LOAD",       // 2: reading data
        "SAVE",       // 3: writing data
        "CALL",       // 4: a call of another method
        "AWAIT"       // 5: awaiting an asynchronous operation
    };

    // The size of the input and output of the network by the passport: the native Probe has 22 places,
    // only the first 6 are taken, the remaining coordinates are filled with zeros.
    public const int VocabSize = 22;
    // The hidden layer by the passport.
    public const int HiddenSize = 32;
    // The learning rate by the passport.
    public const float LearningRate = 0.05f;
    // The initial seed of the random assignment of the weights by the passport.
    public const int Seed = 42;
    // The number of passes over the training set by the passport.
    public const int Epochs = 200;

    // The training files of the set: f1/A:[0,1,0,1]; f2/A:[2,3,2,3]; f3/B:[0,3,0,3]; f4/B:[4,5,4,5].
    // The order of the files is pinned by the set: f1, f2, f3, f4.
    private static readonly (string File, string Project, int[] Sequence)[] TrainFiles =
    {
        ("f1", "A", new[] { 0, 1, 0, 1 }),
        ("f2", "A", new[] { 2, 3, 2, 3 }),
        ("f3", "B", new[] { 0, 3, 0, 3 }),
        ("f4", "B", new[] { 4, 5, 4, 5 })
    };

    // The training pairs: only neighbouring transitions inside one file, 12 pairs in all.
    public static List<SeqItem> TrainPairs()
    {
        // The accumulator of the training pairs in the pinned order.
        var pairs = new List<SeqItem>();
        // The files are gone through exactly in the order f1, f2, f3, f4.
        foreach (var (file, project, sequence) in TrainFiles)
            // Inside a file only neighbouring steps are taken: there are no transitions between files.
            for (int i = 0; i < sequence.Length - 1; i++)
                // A pair remembers its file, its project, the input and the right answer.
                pairs.Add(new SeqItem(file, project, sequence[i], sequence[i + 1], "TRAIN"));
        // The set promises exactly 12 pairs; a divergence would mean an error in carrying the numbers over.
        if (pairs.Count != 12) throw new InvalidOperationException($"Учебных пар должно быть 12, получено {pairs.Count}.");
        return pairs;
    }

    // The four check questions of the set: (A,0)->1; (A,2)->3; (B,0)->3; (B,4)->5.
    private static readonly SeqItem[] GoldQueries =
    {
        new("gold-1", "A", 0, 1, "GOLD_QUERY"),
        new("gold-2", "A", 2, 3, "GOLD_QUERY"),
        new("gold-3", "B", 0, 3, "GOLD_QUERY"),
        new("gold-4", "B", 4, 5, "GOLD_QUERY")
    };

    // The panel of 16 questions: 4 check questions and 12 training pairs as the retention control.
    // The passport assigns 16 presentations for each arm, the set assigns precisely
    // «Gold 4 queries + 12 TRAIN-control».
    public static List<SeqItem> Panel()
    {
        // First the four check questions.
        var panel = new List<SeqItem>(GoldQueries);
        // Then the twelve training pairs, marked as the retention control.
        foreach (var pair in TrainPairs())
            panel.Add(pair with { Kind = "TRAIN_CONTROL" });
        // The panel promises exactly 16 presentations.
        if (panel.Count != 16) throw new InvalidOperationException($"Панель должна содержать 16 вопросов, получено {panel.Count}.");
        return panel;
    }

    // The representation of the input that the network really sees: a one-hot vector
    // over 22 coordinates. The native Probe takes the row of the embedding table by
    // the number of the step, which arithmetically equals the multiplication of such a vector by the table.
    public static float[] ModelVisibleInput(int token)
    {
        // A vector of length 22 is filled with zeros.
        var vector = new float[VocabSize];
        // The one stands exactly at the coordinate of the current step of the method.
        vector[token] = 1f;
        return vector;
    }

    // The ceiling of the panel with a deterministic answer by the largest logit.
    // One and the same input 0 occurs with different right answers
    // (1 in file f1 and 3 in file f3): this is a deliberate conflict of the set.
    // A network that does not tell the projects apart must answer the input 0 with one number,
    // so a part of the panel is unreachable in principle.
    public static (int Ceiling, Dictionary<int, Dictionary<int, int>> Conflicts) DeterministicCeiling(List<SeqItem> panel)
    {
        // For each input it is counted how many times which answer is declared right.
        var byInput = new Dictionary<int, Dictionary<int, int>>();
        // The panel is gone through as a whole.
        foreach (var item in panel)
        {
            // For a new input a counter of answers of its own is created.
            if (!byInput.TryGetValue(item.CurrentToken, out var counts))
                byInput[item.CurrentToken] = counts = new Dictionary<int, int>();
            // The counter of the needed answer is increased by one presentation.
            counts[item.NextToken] = counts.GetValueOrDefault(item.NextToken) + 1;
        }
        // The ceiling is the sum of the most frequent right answers for each input.
        int ceiling = byInput.Values.Sum(counts => counts.Values.Max());
        return (ceiling, byInput);
    }

    // The control of a constant answer: how many questions of the panel are closed by a network
    // that always answers with one and the same number. A result not higher than this
    // value does not prove that the routes are told apart.
    public static (int Best, int Token) ConstantAnswerCeiling(List<SeqItem> panel)
    {
        // It is counted how many times each number is the right answer.
        var counts = new Dictionary<int, int>();
        // The panel is gone through as a whole.
        foreach (var item in panel)
            counts[item.NextToken] = counts.GetValueOrDefault(item.NextToken) + 1;
        // The most frequent right number is taken.
        var best = counts.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).First();
        return (best.Value, best.Key);
    }
}
