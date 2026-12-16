// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>
//
// Permanent coverage of the BACKWARD PASS of the probe neural network
// (35.ExperimentsV2/Core/ProbeNeuralNetwork.cs): the work "fix the whole
// backward pass of the probe network" (section C04 of the targeted correction plan,
// number 105 in the folder docs/plans/replanning-possible-diffs/
// fixes-based-on-experiments).
//
// What is checked here, in human terms. The probe network learns to predict
// the next token: it is shown the pair "current token → next token", and
// one step moves all the weights towards the right answer. The size and
// the direction of the shift are derived analytically, by the formulas of the backward pass.
// For such a step to make sense, these formulas must give exactly the same
// value as a direct brute-force recomputation: we take one weight, move it by a
// tiny amount up and down, compute the loss twice and divide
// the difference by the actual width of the step. If the two numbers match, training
// really goes down the loss; if they diverge, the network does not move
// where it thinks it does, and any conclusion about the "learning rate" on it
// is unreliable.
//
// What exactly was broken. All the derivatives must be computed relative to
// ONE state of the weights, the one that was BEFORE the step. In the former code the order
// was violated in two places at once: the derivative with respect to the hidden state
// read the weights of the second layer already AFTER their update, and the derivative with respect to
// the embedding read the weights of the first layer already AFTER their update. Into both
// derivatives was mixed an extraneous term from the update that had just been
// applied. Repairing one place would have left the second one, so the check
// is split by families of parameters (the embeddings, the first layer, the second layer)
// and separately the full vector of one step as a whole.
//
// Where the reference is taken from. From the audit harness
// experiments-v2/_audits/2026-10-30-transfer-execution-audit/native-probes:
// the same fixed small network (vocabulary 3, hidden layer 2, learning
// rate 0.1), the same pair of tokens (1 → 2), the same perturbation step 0.001 and
// the same central differences. On the unrepaired code the audit measured
// the largest absolute error of the gradient: the embeddings 0.02029646, the first layer
// 0.01132778, the second layer 1.57e-7. The second layer was already right; the embeddings and
// the first layer must drop to the same order after the repair.
//
// Why the reference of the loss is computed anew here. The loss for the finite difference
// is computed by a separate function in double precision: the product training step
// must not be used as a meter of the loss, because it changes the weights
// at the same time. So that this separate meter does not diverge from the product
// forward pass unnoticed, it is separately compared with the value of the loss
// that the product step itself returns on the same state "before the step".
//
// The budget of this check. Exactly ONE real training step on the fixed
// set; all the rest is loss computations without a weight update (twenty-one
// parameters with two computations each). The former 2400 updates of the old experiment
// are not repeated here. The separate check of not-a-number values uses
// its own small set and no more than eight steps.
//
// What this coverage does NOT prove. One fixed small
// network is checked on one pair of tokens with one perturbation step. This is not a law about all
// network sizes, not a check of the optimizer and of the learning rate (this
// repair deliberately does not touch them), not a check of multi-step convergence and not
// a statement that the network has learned something useful. A match of the gradients
// says only one thing: the training step goes in the direction and by the amount
// that the loss function sets.

using System.Reflection;
using System.Text.Json;
using ExperimentsV2;

namespace LlmFromScratch.Tests.ExperimentFixes;

// The class fixture below gives this test an early claim of the attempt: the harness creates it BEFORE
// the constructor of the test class and before any preparation of the data, and releases it ONCE after
// the last test of the class.
//
// The honest limit of this test. It takes the path of the receipt from the sink, but writes the bytes themselves by its
// own raw write call. So exactly two ownership gaps are closed here, the early claim and
// the explicit completion of the attempt; moving the write itself onto the sink remains separate work and is not
// performed by this slice.
public sealed class ProbeNeuralNetworkGradientTests
    : IClassFixture<ProbeNeuralNetworkGradientTests.AttemptScopeFixture>
{
    // The vocabulary size of the fixed small network: three tokens, as in the audit.
    private const int VocabularySize = 3;

    // The size of the hidden layer of the fixed small network: two neurons, as in the audit.
    private const int HiddenSize = 2;

    // The learning rate of the fixed network: the analytic gradient is obtained
    // by dividing the applied update by exactly this number.
    private const float LearningRate = 0.1f;

    // The input token of the training pair.
    private const int CurrentToken = 1;

    // The target token of the training pair: it is its probability that must grow.
    private const int NextToken = 2;

    // The perturbation step for the central finite difference, as in the audit.
    private const float PerturbationStep = 0.001f;

    // The acceptance threshold: above this absolute error the gradient counts as wrong.
    // It is taken from the precision of floating-point numbers (about 1e-7 relative) and
    // the truncation remainder of the central difference at a step of 0.001 (about 1e-7 too).
    private const double CorrectGradientTolerance = 1e-5;

    // The "broken" threshold: on the unrepaired code the audit saw errors of the order of 1e-2.
    // It is needed so that a red run fails on substance and not on random noise.
    private const double BrokenGradientThreshold = 1e-3;

    // The tolerance for comparing the separate loss meter with the product forward
    // pass: the product one computes in single precision, the meter in double precision.
    private const double LossAgreementTolerance = 1e-5;

    // The limit of steps in the check of not-a-number values: no more are needed, the breakdown
    // at such a learning rate comes at the third step.
    private const int NonFiniteStepBudget = 8;

    // The human-readable names of the parameter families: they also get into the receipt.
    private const string EmbeddingFamily = "эмбеддинги";
    private const string FirstLayerFamily = "первый слой";
    private const string SecondLayerFamily = "второй слой";

    // MAIN CASE ONE. The update of the embeddings must match
    // the derivative of the loss with respect to the embeddings, computed on the state BEFORE the step.
    // It is here that the former code read the weights of the first layer already after the update.
    [Fact]
    public void EmbeddingUpdate_MatchesTheDerivativeTakenBeforeTheStep()
    {
        // One training step and the full set of comparisons over all the parameters.
        var measurement = MeasureOneStep();

        // The largest absolute error over the family of embeddings only.
        double worst = WorstAbsoluteError(measurement, EmbeddingFamily);

        // The error must drop to the order of the precision of the numbers and not stay at 1e-2.
        Assert.True(
            worst <= CorrectGradientTolerance,
            $"Обновление эмбеддингов не совпало с производной до шага: наибольшая абсолютная ошибка {worst:G9} при допуске {CorrectGradientTolerance:G9}. {FamilyDetail(measurement, EmbeddingFamily)}");
    }

    // MAIN CASE TWO. The update of the first layer (weights and biases) must
    // match the derivative of the loss with respect to it on the state BEFORE the step.
    [Fact]
    public void FirstLayerUpdate_MatchesTheDerivativeTakenBeforeTheStep()
    {
        // One training step and the full set of comparisons over all the parameters.
        var measurement = MeasureOneStep();

        // The largest absolute error over the family of the first layer only.
        double worst = WorstAbsoluteError(measurement, FirstLayerFamily);

        // Before the repair the audit saw 0.01132778 here; after the repair it must become about 1e-7.
        Assert.True(
            worst <= CorrectGradientTolerance,
            $"Обновление первого слоя не совпало с производной до шага: наибольшая абсолютная ошибка {worst:G9} при допуске {CorrectGradientTolerance:G9}. {FamilyDetail(measurement, FirstLayerFamily)}");
    }

    // THE CONTROL. The second layer was right already before the repair: its derivative does not
    // read anything updated. This check must be green IN BOTH
    // runs, before the change and after it. If it turns red on the unrepaired
    // code, then the meter catches the wrong defect, and its conclusions must not be trusted.
    [Fact]
    public void SecondLayerUpdate_MatchesTheDerivativeTakenBeforeTheStep()
    {
        // One training step and the full set of comparisons over all the parameters.
        var measurement = MeasureOneStep();

        // The largest absolute error over the family of the second layer only.
        double worst = WorstAbsoluteError(measurement, SecondLayerFamily);

        // The audit measured 1.57e-7 here even before the repair: the order of the precision of the numbers.
        Assert.True(
            worst <= CorrectGradientTolerance,
            $"Обновление второго слоя не совпало с производной до шага: наибольшая абсолютная ошибка {worst:G9} при допуске {CorrectGradientTolerance:G9}. {FamilyDetail(measurement, SecondLayerFamily)}");
    }

    // MAIN CASE THREE. The full vector of one step as a whole: all twenty-one
    // parameters at once. A check by families would not catch a skew in which
    // each family separately is close, while the step as a whole points the wrong way.
    [Fact]
    public void WholeOneStepVector_MatchesTheGradientTakenBeforeTheStep()
    {
        // One training step and the full set of comparisons over all the parameters.
        var measurement = MeasureOneStep();

        // The largest absolute error over the whole update vector.
        double worst = measurement.Probes.Max(probe => probe.AbsoluteError);

        // The length of the divergence relative to the whole length of the gradient: a common measure of the skew.
        double relative = RelativeVectorError(measurement);

        // Both measures must be at the level of the precision of the numbers and not at the level of 1e-2.
        Assert.True(
            worst <= CorrectGradientTolerance && relative <= CorrectGradientTolerance,
            $"Полный вектор одного шага не совпал с градиентом до шага: наибольшая абсолютная ошибка {worst:G9}, относительная ошибка вектора {relative:G9}, допуск {CorrectGradientTolerance:G9}.");
    }

    // THE SUPPORT OF THE METER. The separate loss function in double precision, by which
    // the finite differences are computed, must give the same number as the product
    // forward pass on the same state "before the step". Without this comparison one could
    // "prove" that the gradients match a foreign loss function.
    [Fact]
    public void LossUsedForFiniteDifferences_AgreesWithTheProductionForwardPass()
    {
        // One training step: it also returns the product loss before the update.
        var measurement = MeasureOneStep();

        // The divergence of two ways of computing one and the same loss.
        double gap = Math.Abs(measurement.OracleLossAtPreStep - measurement.NativeLoss);

        // A divergence is permissible only at the level of single-precision rounding.
        Assert.True(
            gap <= LossAgreementTolerance,
            $"Измеритель потерь разошёлся с продуктовым прямым проходом: продуктовые потери {measurement.NativeLoss:G9}, измеритель {measurement.OracleLossAtPreStep:G9}, расхождение {gap:G9}.");
    }

    // THE RECEIPT. Separate work without an acceptance assertion: to save to disk
    // the perturbation step and both errors, the absolute and the relative one, for each
    // parameter and for each family. The receipt is written BEFORE any of the acceptance
    // checks above, so it exists in a red run too.
    [Fact]
    public void GradientComparisonReceipt_IsWrittenForBothTheRedAndTheGreenRun()
    {
        // One training step and the full set of comparisons over all the parameters.
        var measurement = MeasureOneStep();

        // The path of the receipt: the launcher sets the name so that the red and the green runs do not overwrite each other.
        string receiptPath = ReceiptPath();

        // The evidence folder of this work is created if it does not exist yet.
        Directory.CreateDirectory(Path.GetDirectoryName(receiptPath)!);

        // The content of the receipt: the fixed set, the perturbation step, the summary by families and each parameter.
        var receipt = new
        {
            work = "C04. Исправить весь обратный проход пробной сети",
            owner = "35.ExperimentsV2/Core/ProbeNeuralNetwork.cs",
            fixture = new { vocabularySize = VocabularySize, hiddenSize = HiddenSize, learningRate = LearningRate, currentToken = CurrentToken, nextToken = NextToken },
            method = "центральная конечная разность на состоянии до шага против применённого обновления, делённого на скорость обучения",
            perturbationStep = PerturbationStep,
            trainStepsExecuted = 1,
            lossEvaluationsWithoutUpdate = measurement.Probes.Count * 2,
            nativeLossAtPreStep = measurement.NativeLoss,
            oracleLossAtPreStep = measurement.OracleLossAtPreStep,
            tolerance = CorrectGradientTolerance,
            families = new[] { EmbeddingFamily, FirstLayerFamily, SecondLayerFamily }.Select(family => new
            {
                family,
                worstAbsoluteError = WorstAbsoluteError(measurement, family),
                worstRelativeError = measurement.Probes.Where(probe => probe.Family == family).Max(probe => probe.RelativeError),
                verdict = WorstAbsoluteError(measurement, family) <= CorrectGradientTolerance ? "совпадает" : "не совпадает",
            }).ToArray(),
            wholeVector = new
            {
                worstAbsoluteError = measurement.Probes.Max(probe => probe.AbsoluteError),
                relativeVectorError = RelativeVectorError(measurement),
            },
            parameters = measurement.Probes.Select(probe => new
            {
                probe.Family,
                probe.Name,
                analyticUpdateOverLearningRate = probe.Analytic,
                finiteDifferenceDerivative = probe.Finite,
                absoluteError = probe.AbsoluteError,
                relativeError = probe.RelativeError,
            }).ToArray(),
        };

        // The receipt is saved with an LF line break, as the text rules of the repository require.
        string json = JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }).Replace("\r\n", "\n");

        // Writing without a byte order mark: the same rule as for the run logs.
        File.WriteAllText(receiptPath, json + "\n", new System.Text.UTF8Encoding(false));

        // The only assertion of this work: the receipt really ended up on disk.
        Assert.True(File.Exists(receiptPath), $"Расписка сравнения градиентов не записана по пути {receiptPath}.");
    }

    // SEPARATE WORK, NOT ABOUT THE CORRECTNESS OF THE DERIVATIVES. With a knowingly
    // destructive learning rate the weights sooner or later stop being
    // numbers. What matters is not that they got corrupted but that it is visible WHEN:
    // the number of the first not-a-number step is recorded, and the last
    // finite state and the current one are saved. From the last snapshot alone the conclusion
    // "it broke down earlier" must not be drawn; the last finite state directly
    // shows that one step earlier everything was still in order.
    [Fact]
    public void FirstNonFiniteStep_IsLocatedAndTheLastFiniteStateIsKept()
    {
        // The same small network, but with a knowingly destructive learning rate.
        var network = BuildFixtureNetwork(1e9f, out _, out _, out _, out _, out _);

        // The number of the first step after which at least one weight stopped being a number.
        int firstNonFiniteStep = -1;

        // The last state in which all the weights were still numbers; before the first step this is the initial one.
        float[] lastFiniteState = Snapshot(network);

        // The current state: on leaving the loop it is either a not-a-number one or the last finite one.
        float[] currentState = lastFiniteState;

        // The steps go round the pairs of tokens until the budget is exhausted or until something breaks.
        for (int step = 1; step <= NonFiniteStepBudget; step++)
        {
            // One training step on the next pair of adjacent tokens of the vocabulary.
            network.TrainStep(step % VocabularySize, (step + 1) % VocabularySize);

            // A snapshot of all the weights right after the step.
            currentState = Snapshot(network);

            // The very first appearance of a not-a-number weight remembers the step number and ends the loop.
            if (currentState.Any(value => !float.IsFinite(value))) { firstNonFiniteStep = step; break; }

            // While everything is numeric, this snapshot becomes the last finite state.
            lastFiniteState = currentState;
        }

        // The breakdown must be detected and localised by the step number, otherwise there is nothing to measure.
        Assert.True(firstNonFiniteStep >= 1, $"За {NonFiniteStepBudget} шагов нечисловое состояние не наступило: проверка не измеряет то, что заявляет.");

        // The last finite state must be entirely numeric: this is the proof that "one step earlier everything was in order".
        Assert.All(lastFiniteState, value => Assert.True(float.IsFinite(value), "Последнее конечное состояние содержит нечисловой вес: граница разрушения определена неверно."));

        // The current state must contain a not-a-number weight: otherwise the number of the first bad step is recorded wrongly.
        Assert.Contains(currentState, value => !float.IsFinite(value));
    }

    // SEPARATE WORK. The finiteness of the numbers does not replace a useful answer: a network with
    // entirely numeric weights may answer everything with one and the same token.
    // So "all the weights are numbers" is never an acceptance of training.
    [Fact]
    public void AllWeightsFinite_IsNotEvidenceThatTheAnswerIsUseful()
    {
        // A network with fixed weights; further on the second layer is made degenerate.
        var network = BuildFixtureNetwork(LearningRate, out _, out _, out _, out var secondLayerWeights, out var secondLayerBias);

        // All the weights of the second layer are zeroed: the contribution of the hidden layer to the answer disappears.
        for (int i = 0; i < VocabularySize; i++) for (int j = 0; j < HiddenSize; j++) secondLayerWeights[i, j] = 0f;

        // The bias of the zeroth token is made the largest: the network now always answers with token 0.
        secondLayerBias[0] = 1f;

        // A short control sequence: the pairs 0→1, 1→2, 2→0.
        var controlSequence = new[] { 0, 1, 2, 0 };

        // The share of right answers on this sequence: only the last transition is right.
        double accuracy = network.Evaluate(controlSequence);

        // All the weights stay numbers meanwhile: the formal check of finiteness passes.
        Assert.All(Snapshot(network), value => Assert.True(float.IsFinite(value)));

        // And nevertheless the answer is useless: the share of right ones is strictly less than one.
        Assert.True(accuracy < 1.0, $"Вырожденная сеть неожиданно ответила верно на всё: доля верных {accuracy:G9}.");
    }

    // One training step on the fixed set plus all the finite differences for it.
    private static OneStepMeasurement MeasureOneStep()
    {
        // A network with fixed weights; live arrays are handed out, which the training step will change in place.
        var network = BuildFixtureNetwork(LearningRate, out var embedding, out var firstWeights, out var firstBias, out var secondWeights, out var secondBias);

        // The snapshots "before the step": it is on them that all the finite differences are computed.
        var embeddingBefore = (float[,])embedding.Clone();
        var firstWeightsBefore = (float[,])firstWeights.Clone();
        var firstBiasBefore = (float[])firstBias.Clone();
        var secondWeightsBefore = (float[,])secondWeights.Clone();
        var secondBiasBefore = (float[])secondBias.Clone();

        // The loss on the state "before the step", computed by the separate meter in double precision.
        double oracleLoss = Loss(embeddingBefore, firstWeightsBefore, firstBiasBefore, secondWeightsBefore, secondBiasBefore);

        // The central difference for one cell of a matrix: the perturbation is applied to the snapshot "before the step".
        double DerivativeOfMatrix(float[,] matrix, int row, int column)
        {
            // The original value of the cell is remembered in order to put it back.
            float original = matrix[row, column];

            // A shift up; the actual value is read back, because single precision rounds.
            matrix[row, column] = original + PerturbationStep;
            float high = matrix[row, column];
            double lossHigh = Loss(embeddingBefore, firstWeightsBefore, firstBiasBefore, secondWeightsBefore, secondBiasBefore);

            // A shift down by the same amount.
            matrix[row, column] = original - PerturbationStep;
            float low = matrix[row, column];
            double lossLow = Loss(embeddingBefore, firstWeightsBefore, firstBiasBefore, secondWeightsBefore, secondBiasBefore);

            // The cell returns to its original state so that the next differences start from the same set.
            matrix[row, column] = original;

            // We divide by the actual width of the step and not by the declared one: this removes the rounding error of the step.
            return (lossHigh - lossLow) / (high - low);
        }

        // The central difference for one cell of the bias vector: the same scheme as for a matrix.
        double DerivativeOfVector(float[] vector, int index)
        {
            // The original value of the cell is remembered in order to put it back.
            float original = vector[index];

            // A shift up and the value actually obtained.
            vector[index] = original + PerturbationStep;
            float high = vector[index];
            double lossHigh = Loss(embeddingBefore, firstWeightsBefore, firstBiasBefore, secondWeightsBefore, secondBiasBefore);

            // A shift down by the same amount.
            vector[index] = original - PerturbationStep;
            float low = vector[index];
            double lossLow = Loss(embeddingBefore, firstWeightsBefore, firstBiasBefore, secondWeightsBefore, secondBiasBefore);

            // Returning the cell to its original state.
            vector[index] = original;

            // Dividing by the actual width of the step.
            return (lossHigh - lossLow) / (high - low);
        }

        // The derivatives with respect to all twenty-one parameters are collected BEFORE the single training step.
        var finiteEmbedding = new double[VocabularySize, HiddenSize];
        for (int i = 0; i < VocabularySize; i++) for (int j = 0; j < HiddenSize; j++) finiteEmbedding[i, j] = DerivativeOfMatrix(embeddingBefore, i, j);

        // The derivatives with respect to the weights of the first layer.
        var finiteFirstWeights = new double[HiddenSize, HiddenSize];
        for (int i = 0; i < HiddenSize; i++) for (int j = 0; j < HiddenSize; j++) finiteFirstWeights[i, j] = DerivativeOfMatrix(firstWeightsBefore, i, j);

        // The derivatives with respect to the biases of the first layer.
        var finiteFirstBias = new double[HiddenSize];
        for (int i = 0; i < HiddenSize; i++) finiteFirstBias[i] = DerivativeOfVector(firstBiasBefore, i);

        // The derivatives with respect to the weights of the second layer.
        var finiteSecondWeights = new double[VocabularySize, HiddenSize];
        for (int i = 0; i < VocabularySize; i++) for (int j = 0; j < HiddenSize; j++) finiteSecondWeights[i, j] = DerivativeOfMatrix(secondWeightsBefore, i, j);

        // The derivatives with respect to the biases of the second layer.
        var finiteSecondBias = new double[VocabularySize];
        for (int i = 0; i < VocabularySize; i++) finiteSecondBias[i] = DerivativeOfVector(secondBiasBefore, i);

        // EXACTLY ONE real training step: it changes the live arrays in place and returns the loss before the update.
        float nativeLoss = network.TrainStep(CurrentToken, NextToken);

        // The comparisons are collected into one flat list: the family, the parameter name, the analytic value, the finite difference.
        var probes = new List<ParameterProbe>();

        // The analytic gradient is obtained by dividing the applied update by the learning rate.
        for (int i = 0; i < VocabularySize; i++)
            for (int j = 0; j < HiddenSize; j++)
                probes.Add(new ParameterProbe(EmbeddingFamily, $"_embed[{i},{j}]", (embeddingBefore[i, j] - embedding[i, j]) / LearningRate, finiteEmbedding[i, j]));

        // The weights of the first layer.
        for (int i = 0; i < HiddenSize; i++)
            for (int j = 0; j < HiddenSize; j++)
                probes.Add(new ParameterProbe(FirstLayerFamily, $"_w1[{i},{j}]", (firstWeightsBefore[i, j] - firstWeights[i, j]) / LearningRate, finiteFirstWeights[i, j]));

        // The biases of the first layer.
        for (int i = 0; i < HiddenSize; i++)
            probes.Add(new ParameterProbe(FirstLayerFamily, $"_b1[{i}]", (firstBiasBefore[i] - firstBias[i]) / LearningRate, finiteFirstBias[i]));

        // The weights of the second layer.
        for (int i = 0; i < VocabularySize; i++)
            for (int j = 0; j < HiddenSize; j++)
                probes.Add(new ParameterProbe(SecondLayerFamily, $"_w2[{i},{j}]", (secondWeightsBefore[i, j] - secondWeights[i, j]) / LearningRate, finiteSecondWeights[i, j]));

        // The biases of the second layer.
        for (int i = 0; i < VocabularySize; i++)
            probes.Add(new ParameterProbe(SecondLayerFamily, $"_b2[{i}]", (secondBiasBefore[i] - secondBias[i]) / LearningRate, finiteSecondBias[i]));

        // The finished measurement of one step as a whole.
        return new OneStepMeasurement(nativeLoss, oracleLoss, probes);
    }

    // The loss on an arbitrary state of the weights, computed in double precision and
    // WITHOUT any update: embedding → first layer → clipping of negatives →
    // second layer → cross entropy on the target token.
    private static double Loss(float[,] embedding, float[,] firstWeights, float[] firstBias, float[,] secondWeights, float[] secondBias)
    {
        // The hidden layer: the weighted sum of the input token's embedding with a clipping of negative values.
        var hidden = new double[HiddenSize];
        for (int i = 0; i < HiddenSize; i++)
        {
            // The sum begins with the bias of the first layer.
            double sum = firstBias[i];

            // To it are added the products of the weights and the coordinates of the INPUT token's embedding.
            for (int j = 0; j < HiddenSize; j++) sum += firstWeights[i, j] * (double)embedding[CurrentToken, j];

            // Negative values are clipped to zero: the same nonlinearity as in the product code.
            hidden[i] = Math.Max(0.0, sum);
        }

        // The output layer: one number for each token of the vocabulary.
        var logits = new double[VocabularySize];
        for (int i = 0; i < VocabularySize; i++)
        {
            // The sum begins with the bias of the second layer.
            logits[i] = secondBias[i];

            // To it are added the products of the second layer's weights and the hidden state.
            for (int j = 0; j < HiddenSize; j++) logits[i] += secondWeights[i, j] * hidden[j];
        }

        // The largest output number is subtracted before exponentiation: otherwise the exponential overflows.
        double max = logits.Max();

        // The cross entropy on the target token in a stable form.
        return Math.Log(logits.Sum(value => Math.Exp(value - max))) + max - logits[NextToken];
    }

    // A network with the audit's fixed weights: what is handed out is the same live arrays
    // that lie inside the network, so the training step will change exactly them.
    private static ProbeNeuralNetwork BuildFixtureNetwork(
        float learningRate,
        out float[,] embedding,
        out float[,] firstWeights,
        out float[] firstBias,
        out float[,] secondWeights,
        out float[] secondBias)
    {
        // The network is created by the ordinary product constructor; the random weights are at once replaced by the fixed ones.
        var network = new ProbeNeuralNetwork(VocabularySize, HiddenSize, learningRate, seed: 42);

        // The fixed values from the audit harness: three tokens with two coordinates each.
        embedding = new float[,] { { .1f, .2f }, { .2f, .4f }, { .3f, .1f } };

        // The weights of the first layer, two by two.
        firstWeights = new float[,] { { .6f, .2f }, { .3f, .5f } };

        // The biases of the first layer.
        firstBias = new float[] { .1f, .2f };

        // The weights of the second layer, three by two.
        secondWeights = new float[,] { { .1f, .2f }, { .3f, .1f }, { .2f, .4f } };

        // The biases of the second layer are zero.
        secondBias = new float[VocabularySize];

        // The fixed arrays are put in the place of the network's internal fields.
        SetPrivateField(network, "_embed", embedding);
        SetPrivateField(network, "_w1", firstWeights);
        SetPrivateField(network, "_b1", firstBias);
        SetPrivateField(network, "_w2", secondWeights);
        SetPrivateField(network, "_b2", secondBias);

        // A ready network with a predictable initial state.
        return network;
    }

    // Substituting a value into an internal field of the network: there is nothing else to fix the weights with.
    private static void SetPrivateField(ProbeNeuralNetwork network, string fieldName, object value)
    {
        // The field is looked for among the internal fields of the instance.
        var field = typeof(ProbeNeuralNetwork).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException($"PROBE_NETWORK_FIELD_NOT_FOUND:{fieldName}");

        // The value is substituted directly.
        field.SetValue(network, value);
    }

    // Reading the value of an internal field of the network for a snapshot of the state.
    private static object GetPrivateField(ProbeNeuralNetwork network, string fieldName)
    {
        // The field is looked for among the internal fields of the instance.
        var field = typeof(ProbeNeuralNetwork).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingFieldException($"PROBE_NETWORK_FIELD_NOT_FOUND:{fieldName}");

        // The value is returned as it is.
        return field.GetValue(network)!;
    }

    // A flat snapshot of all the network's weights as one array: it is needed to check the finiteness of the numbers.
    private static float[] Snapshot(ProbeNeuralNetwork network)
    {
        // We collect the values of all five sets of parameters in a row.
        var values = new List<float>();

        // The matrices are laid out by rows, the vectors as they are.
        foreach (var name in new[] { "_embed", "_w1", "_b1", "_w2", "_b2" })
        {
            // The value of a field may be a two-dimensional matrix or a one-dimensional vector.
            object raw = GetPrivateField(network, name);

            // Either of these forms is enumerated in the same way as a sequence of numbers.
            foreach (float value in (System.Collections.IEnumerable)raw) values.Add(value);
        }

        // The flat snapshot is ready.
        return values.ToArray();
    }

    // The largest absolute error inside one family of parameters.
    private static double WorstAbsoluteError(OneStepMeasurement measurement, string family) =>
        measurement.Probes.Where(probe => probe.Family == family).Max(probe => probe.AbsoluteError);

    // The length of the divergence relative to the whole length of the gradient: a measure of the skew of the whole step.
    private static double RelativeVectorError(OneStepMeasurement measurement)
    {
        // The squared length of the vector of divergences between the analytic values and the finite differences.
        double errorSquared = measurement.Probes.Sum(probe => (probe.Analytic - probe.Finite) * (probe.Analytic - probe.Finite));

        // The squared length of the gradient itself, computed by finite differences.
        double gradientSquared = measurement.Probes.Sum(probe => probe.Finite * probe.Finite);

        // A zero gradient would mean that there is nothing to compare; then the length of the divergence itself is returned.
        return gradientSquared > 1e-24 ? Math.Sqrt(errorSquared / gradientSquared) : Math.Sqrt(errorSquared);
    }

    // A human-readable breakdown by family for the text of a failed check.
    private static string FamilyDetail(OneStepMeasurement measurement, string family) =>
        "Худшие пары (аналитика против конечной разности): " + string.Join("; ", measurement.Probes
            .Where(probe => probe.Family == family)
            .OrderByDescending(probe => probe.AbsoluteError)
            .Take(3)
            .Select(probe => $"{probe.Name} {probe.Analytic:G9} против {probe.Finite:G9}"))
        + $". Порог «сломано» {BrokenGradientThreshold:G9}.";

    // The assigned evidence folder of this work, next to the run logs.
    private static string DeclaredReceiptDirectory() => Path.Combine(
        RepositoryRoot(), "experiments-v2", "_runners", "C04-PROBENN-BACKWARD-attempt-0001");

    // Where this run is allowed to write the receipt. The decision is made by the shared evidence
    // sink on a single fact: whether the repository tracks files of the assigned evidence folder.
    //
    // Why this is needed here. The default name of the receipt is `gradient-receipt.json`, and this
    // file in the assigned folder is already tracked by the repository. So each ordinary run
    // of the check was overwriting the published receipt. While the folder is not published, the run
    // writes into it and stays in the repository. After publication the same run becomes
    // a verification run and visibly moves to the ignored test results directory.
    //
    // Why the lazy field is replaced by a class fixture. The lazy field created the sink at the FIRST
    // request for the path of the receipt, that is, already after the measured work. The class fixture is created
    // before the test constructor, so claiming the address became the first action of the attempt, and the completion
    // of the attempt is written exactly once.
    public sealed class AttemptScopeFixture : ExperimentAttemptScope
    {
        /// <summary>Claims the attempt of this test and puts it into the class field.</summary>
        public AttemptScopeFixture()
            : base(RepositoryRoot(), DeclaredReceiptDirectory(), nameof(ProbeNeuralNetworkGradientTests))
            // The class field is filled only after a successful claim: otherwise the scope does not exist.
            => AttemptScope = this;
    }

    /// <summary>The claimed attempt of this class: the fixture sets it before the first test.</summary>
    private static AttemptScopeFixture? AttemptScope;

    /// <summary>The evidence sink of this class's claimed attempt.</summary>
    private static ExperimentEvidenceSink Evidence =>
        (AttemptScope ?? throw new InvalidOperationException(
            "Область попытки не захвачена: фикстура класса " +
            nameof(ProbeNeuralNetworkGradientTests) + " не была создана.")).Evidence;

    // The path of the receipt: the launcher sets the file name through an environment variable.
    private static string ReceiptPath()
    {
        // The default name is used when the check is not launched through the launcher.
        string name = Environment.GetEnvironmentVariable("C04_PROBENN_RECEIPT_NAME") is { Length: > 0 } fromRunner
            ? fromRunner
            : "gradient-receipt.json";

        // The path is given out by the sink: it also reports whether this is a recording of the experiment or a verification run.
        return Evidence.ResolvePath(name);
    }

    // The repository root: it is found by climbing from the folder of the built tests to the solution file.
    private static string RepositoryRoot()
    {
        // We begin from the folder where the tests are built.
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        // We climb up until we find the solution file.
        while (current is not null)
        {
            // The solution file lies exactly in the repository root.
            if (File.Exists(Path.Combine(current.FullName, "LlmFromScratch.sln"))) return current.FullName;

            // Otherwise we go one level higher.
            current = current.Parent;
        }

        // Without the root there is nowhere to put the receipt: this is an error of the environment and not of the product.
        throw new DirectoryNotFoundException("PROBE_NETWORK_GRADIENT_REPOSITORY_ROOT_NOT_FOUND");
    }

    // One comparison for one parameter: the analytic value against the finite difference.
    private sealed record ParameterProbe(string Family, string Name, double Analytic, double Finite)
    {
        // The absolute error: how much the analytic gradient differs from the direct recomputation.
        public double AbsoluteError => Math.Abs(Analytic - Finite);

        // The relative error: the same difference in fractions of the derivative itself.
        public double RelativeError => Math.Abs(Finite) > 1e-12 ? AbsoluteError / Math.Abs(Finite) : AbsoluteError;
    }

    // The result of one measured step: the loss by two ways and all the comparisons.
    private sealed record OneStepMeasurement(float NativeLoss, double OracleLossAtPreStep, IReadOnlyList<ParameterProbe> Probes);
}
