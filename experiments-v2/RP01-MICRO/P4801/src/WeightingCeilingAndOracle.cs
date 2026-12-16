// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

// The second attempt of the forty-eighth experiment: "the weight and the training sequence without a change
// of the targets", the subcase "a relative gradient weight with the same targets".
//
// Why a second attempt. The audit of the ninth of November strengthened the contract of the card by eleven
// lines and at the same time recorded the former result as recomputed over saved
// data WITHOUT a native execution. The strengthened contract requires four things that were not in
// the former record: the numerical validity of both arms, an independent oracle
// of the derivative presented BEFORE deriving the ceiling of the available input and an honest
// non-discriminating comparison.
//
// What is copied here, and only this. The forward pass is copied to compute the loss.
// The independent oracle needs it: the product does not let the loss be computed at a disturbed weight,
// and the oracle must be independent of the product backward pass, otherwise it would check
// itself. Nothing else is copied: the training goes by the real product step
// `ProbeNeuralNetwork.TrainStep`, the answers are read by the product `Evaluate`.
//
// What is deliberately NOT here. There is no weight parameter in the training step: its absence in the product
// is the measured obstacle of this experiment, and adding it is forbidden by a separate decision.
// There are no changes of the panel: the composition of the data is set by the author of the card.
//
// The product code, the first attempt, the cards and the index are not changed by this file.
namespace P4801WeightingCeiling;

// The envelope of the result is taken from the assembly in which the contracts of the experiments of the second
// series are declared: the project has thirteen different declarations of this envelope, and they are not interchangeable.
// Here this is the declaration of the experiments of the second series, next to the product probe network.
using ExperimentsV2;

// FrozenPair is one training pair of the frozen set.
public sealed record FrozenPair(
    int Order, string File, int Input, string InputName, int Gold, string GoldName, bool InWeightedGroup);

// PanelRow is one row of the frozen check panel.
public sealed record PanelRow(
    string RowId, string Kind, string Group, int Input, string InputName, int Gold, string GoldName);

// InputGroupVote is how many times every target occurs at one actual input of the model.
public sealed record InputGroupVote(int Input, string InputName, int Rows, int TopTargetCount, bool Conflicting);

// CeilingVerdict is the ceilings of the panel computed by the actual input of the model.
public sealed record CeilingVerdict(
    int PanelRows,
    int ConstantAnswerCeiling,
    int ConstantAnswerLabel,
    int DeterministicInputOnlyCeiling,
    InputGroupVote[] Groups);

// OverlapVerdict is the intersection of the exam with the training by the input AND the target.
public sealed record OverlapVerdict(int ExamRows, int ExamRowsAlsoInTrain, bool EveryExamRowIsRecall);

// OracleVerdict is the comparison of the product derivative with an independent central difference.
public sealed record OracleVerdict(
    int ComparedCoordinates, double MaxAbsoluteDifference, double Tolerance, bool WithinTolerance);

// NumericHealth is the finiteness of the trained state by blocks of weights.
public sealed record NumericHealth(
    string Block, int Total, int NotNumber, int Infinite, int Finite);

// WeightingCeilingAndOracle computes the ceilings, the intersection, the oracle of the derivative and the finiteness.
public static class WeightingCeilingAndOracle
{
    // The vocabulary of predicates of the frozen set: six significant tokens of a closed set.
    private static readonly string[] Dictionary =
        ["NULL_CHECK", "RETURN", "LOAD", "SAVE", "CALL", "AWAIT"];

    // The name of a token by its number; outside the vocabulary a name is not invented.
    private static string Name(int token) =>
        token >= 0 && token < Dictionary.Length ? Dictionary[token] : $"ТОКЕН_{token}";

    // TrainPairs is the twelve training pairs of the frozen set, verbatim from the first attempt.
    // The order of the pairs is unchanged: the card requires the same order in all arms.
    public static FrozenPair[] TrainPairs() =>
    [
        new FrozenPair(0,  "f1", 0, Name(0), 1, Name(1), true),
        new FrozenPair(1,  "f1", 1, Name(1), 0, Name(0), true),
        new FrozenPair(2,  "f1", 0, Name(0), 1, Name(1), true),
        new FrozenPair(3,  "f2", 2, Name(2), 3, Name(3), false),
        new FrozenPair(4,  "f2", 3, Name(3), 2, Name(2), false),
        new FrozenPair(5,  "f2", 2, Name(2), 3, Name(3), false),
        new FrozenPair(6,  "f3", 0, Name(0), 3, Name(3), true),
        new FrozenPair(7,  "f3", 3, Name(3), 0, Name(0), true),
        new FrozenPair(8,  "f3", 0, Name(0), 3, Name(3), true),
        new FrozenPair(9,  "f4", 4, Name(4), 5, Name(5), false),
        new FrozenPair(10, "f4", 5, Name(5), 4, Name(4), false),
        new FrozenPair(11, "f4", 4, Name(4), 5, Name(5), false)
    ];

    // PanelRows is the sixteen rows of the frozen panel: four examination ones and
    // twelve control ones over the training rows themselves.
    public static PanelRow[] PanelRows() =>
    [
        new PanelRow("exam-t1", "EXAM", "weighted", 0, Name(0), 1, Name(1)),
        new PanelRow("exam-t2", "EXAM", "rest",     2, Name(2), 3, Name(3)),
        new PanelRow("exam-t3", "EXAM", "weighted", 0, Name(0), 3, Name(3)),
        new PanelRow("exam-t4", "EXAM", "rest",     4, Name(4), 5, Name(5)),
        new PanelRow("train-f1-00", "TRAIN_CONTROL", "weighted", 0, Name(0), 1, Name(1)),
        new PanelRow("train-f1-01", "TRAIN_CONTROL", "weighted", 1, Name(1), 0, Name(0)),
        new PanelRow("train-f1-02", "TRAIN_CONTROL", "weighted", 0, Name(0), 1, Name(1)),
        new PanelRow("train-f2-03", "TRAIN_CONTROL", "rest",     2, Name(2), 3, Name(3)),
        new PanelRow("train-f2-04", "TRAIN_CONTROL", "rest",     3, Name(3), 2, Name(2)),
        new PanelRow("train-f2-05", "TRAIN_CONTROL", "rest",     2, Name(2), 3, Name(3)),
        new PanelRow("train-f3-06", "TRAIN_CONTROL", "weighted", 0, Name(0), 3, Name(3)),
        new PanelRow("train-f3-07", "TRAIN_CONTROL", "weighted", 3, Name(3), 0, Name(0)),
        new PanelRow("train-f3-08", "TRAIN_CONTROL", "weighted", 0, Name(0), 3, Name(3)),
        new PanelRow("train-f4-09", "TRAIN_CONTROL", "rest",     4, Name(4), 5, Name(5)),
        new PanelRow("train-f4-10", "TRAIN_CONTROL", "rest",     5, Name(5), 4, Name(4)),
        new PanelRow("train-f4-11", "TRAIN_CONTROL", "rest",     4, Name(4), 5, Name(5))
    ];

    // ComputeCeilings computes both ceilings of the panel grouping the rows by the ACTUAL input
    // of the model, by the number of the input token that the model really sees. The names of files
    // and the external numbers of pairs do not enter the grouping at all: the model does not receive them.
    public static OperationResult<CeilingVerdict> ComputeCeilings(IReadOnlyList<PanelRow> panel)
    {
        // There is nothing to measure an empty panel with, and this is a refusal and not a zero ceiling.
        if (panel is null || panel.Count == 0)
            return OperationResult<CeilingVerdict>.Fail("Панель пуста.", "EMPTY_PANEL");

        // The rows are grouped by the input token: this is the whole input of the model.
        var groups = panel
            .GroupBy(row => row.Input)
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                // How many times the most frequent target occurs inside one input.
                var topTargetCount = group
                    .GroupBy(row => row.Gold)
                    .Max(targets => targets.Count());

                // An input is conflicting when it has more than one different target.
                var conflicting = group.Select(row => row.Gold).Distinct().Count() > 1;

                // The observation over this group is given as a whole.
                return new InputGroupVote(group.Key, group.First().InputName, group.Count(), topTargetCount, conflicting);
            })
            .ToArray();

        // The ceiling of the available input: for every input one can guess not more than its
        // most frequent target. A deterministic answer to one and the same input is one.
        var inputOnlyCeiling = groups.Sum(group => group.TopTargetCount);

        // The ceiling of a constant answer: the most frequent target over the whole panel.
        var constantGroup = panel
            .GroupBy(row => row.Gold)
            .OrderByDescending(targets => targets.Count())
            .ThenBy(targets => targets.Key)
            .First();

        // Both ceilings are given together with the analysis by groups.
        return OperationResult<CeilingVerdict>.Ok(new CeilingVerdict(
            PanelRows: panel.Count,
            ConstantAnswerCeiling: constantGroup.Count(),
            ConstantAnswerLabel: constantGroup.Key,
            DeterministicInputOnlyCeiling: inputOnlyCeiling,
            Groups: groups));
    }

    // ComputeExamTrainOverlap counts how many examination rows already occurred in
    // the training AT THE SAME TIME by the input and by the target. Such rows check an exact recall
    // and not a generalization.
    public static OperationResult<OverlapVerdict> ComputeExamTrainOverlap(
        IReadOnlyList<PanelRow> panel, IReadOnlyList<FrozenPair> trainPairs)
    {
        // Without a panel or without training pairs the intersection is not defined.
        if (panel is null || trainPairs is null || panel.Count == 0 || trainPairs.Count == 0)
            return OperationResult<OverlapVerdict>.Fail(
                "Нужны и панель, и учебные пары.", "PANEL_AND_PAIRS_REQUIRED");

        // The set of training pairs by the pair "input and target".
        var trained = trainPairs.Select(pair => (pair.Input, pair.Gold)).ToHashSet();

        // The examination rows of the panel.
        var exam = panel.Where(row => string.Equals(row.Kind, "EXAM", StringComparison.Ordinal)).ToArray();

        // How many of them were already in the training by the input and the target.
        var alsoTrained = exam.Count(row => trained.Contains((row.Input, row.Gold)));

        // If all examination rows were in the training, there are no held-out rows at all.
        return OperationResult<OverlapVerdict>.Ok(new OverlapVerdict(
            ExamRows: exam.Length,
            ExamRowsAlsoInTrain: alsoTrained,
            EveryExamRowIsRecall: exam.Length > 0 && alsoTrained == exam.Length));
    }

    // CrossEntropyLoss is an INDEPENDENT copy of the forward pass to compute the loss. Only
    // the oracle needs it: the product does not let the loss be computed at a disturbed weight, and an oracle
    // that uses the product backward pass would check itself.
    public static double CrossEntropyLoss(
        float[,] embed, float[,] w1, float[] b1, float[,] w2, float[] b2,
        int vocabSize, int hiddenSize, int currentToken, int nextToken)
    {
        // The embedding of the input token: a row of the table of embeddings.
        var emb = new double[hiddenSize];
        for (var j = 0; j < hiddenSize; j++)
            emb[j] = embed[currentToken, j];

        // The hidden layer before the cut of negative values.
        var hidden = new double[hiddenSize];
        for (var i = 0; i < hiddenSize; i++)
        {
            // The accumulator begins with the bias of this neuron.
            var sum = (double)b1[i];
            // Then every coordinate of the embedding is added with its weight.
            for (var j = 0; j < hiddenSize; j++)
                sum += w1[i, j] * emb[j];
            // The cut of negative values: below zero the neuron is silent.
            hidden[i] = sum > 0 ? sum : 0.0;
        }

        // The output scores over all tokens of the vocabulary.
        var logits = new double[vocabSize];
        for (var i = 0; i < vocabSize; i++)
        {
            // The accumulator begins with the bias of this token.
            var sum = (double)b2[i];
            // Then every coordinate of the hidden state is added with its weight.
            for (var j = 0; j < hiddenSize; j++)
                sum += w2[i, j] * hidden[j];
            // The score of this token is ready.
            logits[i] = sum;
        }

        // Subtracting the greatest score makes the exponentiation stable.
        var maxLogit = logits.Max();

        // The sum of the exponentiated shifted scores is the denominator of the probabilities.
        var sumExp = logits.Sum(value => Math.Exp(value - maxLogit));

        // The probability of the right target.
        var probability = Math.Exp(logits[nextToken] - maxLogit) / sumExp;

        // The cross-entropy loss with the same lower limit as in the product.
        return -Math.Log(Math.Max(probability, 1e-7));
    }

    // CompareAppliedUpdateWithFiniteDifference compares the derivative that the product
    // actually applied with an independent central difference by the state BEFORE the step.
    //
    // How the applied derivative is computed: the product moves every weight by the value
    // "learning rate × derivative", so the difference "before minus after" divided by
    // the learning rate is the applied derivative. The product comment itself
    // describes it the same way.
    public static OperationResult<OracleVerdict> CompareAppliedUpdateWithFiniteDifference(
        float[,] beforeW2, float[,] afterW2,
        float[,] embed, float[,] w1, float[] b1, float[] b2,
        int vocabSize, int hiddenSize, float learningRate, int currentToken, int nextToken,
        double epsilon, double tolerance)
    {
        // A zero learning rate divides by zero: this is a refusal of the measurement and not a zero of the difference.
        if (learningRate == 0f)
            return OperationResult<OracleVerdict>.Fail(
                "Скорость обучения равна нулю: применённую производную не восстановить.",
                "ZERO_LEARNING_RATE");

        // The greatest divergence between the applied derivative and the central difference.
        var maxDifference = 0.0;

        // How many coordinates are compared.
        var compared = 0;

        // The weights of the second layer are compared: their derivative depends on the hidden state.
        for (var i = 0; i < vocabSize; i++)
        {
            // Inside is each coordinate of the hidden state.
            for (var j = 0; j < hiddenSize; j++)
            {
                // The applied derivative is restored from the actual shift of the weight.
                var applied = (beforeW2[i, j] - afterW2[i, j]) / learningRate;

                // A copy of the weights before the step in which one coordinate is disturbed upwards.
                var plus = (float[,])beforeW2.Clone();
                plus[i, j] = (float)(beforeW2[i, j] + epsilon);

                // And the same kind of copy disturbed downwards.
                var minus = (float[,])beforeW2.Clone();
                minus[i, j] = (float)(beforeW2[i, j] - epsilon);

                // The losses at both disturbances are computed by an independent forward pass.
                var lossPlus = CrossEntropyLoss(embed, w1, b1, plus, b2, vocabSize, hiddenSize, currentToken, nextToken);
                var lossMinus = CrossEntropyLoss(embed, w1, b1, minus, b2, vocabSize, hiddenSize, currentToken, nextToken);

                // The central difference is an independent estimate of the same derivative.
                var numeric = (lossPlus - lossMinus) / (2 * epsilon);

                // The greatest divergence is remembered.
                maxDifference = Math.Max(maxDifference, Math.Abs(applied - numeric));

                // The coordinate is compared.
                compared++;
            }
        }

        // The verdict of the oracle is given with the number, the tolerance and the judgement.
        return OperationResult<OracleVerdict>.Ok(new OracleVerdict(
            ComparedCoordinates: compared,
            MaxAbsoluteDifference: maxDifference,
            Tolerance: tolerance,
            WithinTolerance: maxDifference <= tolerance));
    }

    // CountNumericHealth counts the finite, the non-numeric and the infinite values of one block
    // of weights. A not-a-number is not replaced by a zero: it is called a not-a-number.
    public static OperationResult<NumericHealth> CountNumericHealth(string block, Array values)
    {
        // Without a block of values there is nothing to count.
        if (values is null)
            return OperationResult<NumericHealth>.Fail($"Блок '{block}' пуст.", "EMPTY_BLOCK");

        // The counters over the three states of a number.
        var notNumber = 0;
        var infinite = 0;
        var finite = 0;

        // Every value of the block is considered separately.
        foreach (var item in values)
        {
            // The blocks of weights of this network store single-precision numbers.
            var value = Convert.ToSingle(item);

            // A not-a-number is a numerical refusal, it is counted separately from infinity.
            if (float.IsNaN(value))
                notNumber++;
            // Infinity is a refusal too but of another kind.
            else if (float.IsInfinity(value))
                infinite++;
            // The rest is finite.
            else
                finite++;
        }

        // The state of the block is given as a whole.
        return OperationResult<NumericHealth>.Ok(new NumericHealth(block, finite + notNumber + infinite, notNumber, infinite, finite));
    }
}
