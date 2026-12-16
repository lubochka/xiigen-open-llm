// AN INDEPENDENT ORACLE OF THE DERIVATIVE. Added by the second attempt of experiment P49.1.
//
// Why it is needed, in plain words. The question of the experiment is not "which number came out" but
// "does the conclusion of the experiment stand on a right derivative". To answer this one must not
// ask the trained class itself: it is the suspect. Therefore
// here the backward pass is written ANEW and INDEPENDENTLY, in double precision, directly
// by the snapshot of the weights before the step, and not a single line of it calls TrainStep.
//
// Three independent checks, from the strictest to the most vivid:
//
//   Oracle 1 is a separate derivative. An own formula of the derivative over every weight,
//   computed from the state BEFORE the step. The actual step of the class is divided by the learning
//   rate and compared with it. This is an exact check: for the right order
//   the match must be at the level of single-precision rounding.
//
//   Oracle 2 is the central difference over the loss function itself. A weight is shifted by
//   plus and minus a small value, the losses are computed by an own forward pass, and
//   the derivative is taken as the difference. This check knows nothing about the formulas
//   of the backward pass at all. At the cut of negative values the derivative is
//   discontinuous, so the coordinates where the shift carries a neuron through zero
//   are marked and taken out of the verdict of this oracle: oracle 1 checks them.
//
//   Oracle 3 is the linearity of the step over the learning rate. With the right order the step equals
//   "minus the learning rate multiplied by the derivative", that is, when divided by
//   the learning rate the result does not depend on it. The former order mixes into
//   the derivative a term proportional to the learning rate itself, so in it
//   this ratio changes noticeably. This is the deciding number: it tells "not that
//   derivative" from "the same derivative, another rounding".
//
// There is no training in this mode: the weights change only inside the one step
// being checked, not a single state of the experiment is written here.

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace P4901Experiment;

internal static class DerivativeOracle
{
    // The shape of the network and the conditions are exactly the same as in the experiment: the vocabulary 22, the hidden layer 32,
    // the learning rate 0.05, the initial state 42.
    private const int   V    = 22;
    private const int   H    = 32;
    private const float Lr   = 0.05f;
    private const int   Seed = 42;

    // The pair of steps being checked: the first lesson of the preparation, "after a check for an empty
    // value a return goes" (token 0 -> token 1).
    private const int Cur  = 0;
    private const int Next = 1;

    // The offsets of the blocks in the flat snapshot of the weights; the order is set by SnapshotWeights.
    private const int OffEmbed = 0;
    private const int OffW1    = V * H;
    private const int OffB1    = OffW1 + H * H;
    private const int OffW2    = OffB1 + H;
    private const int OffB2    = OffW2 + V * H;
    private const int Total    = OffB2 + V;

    // The settings of writing: a non-numeric value must be visible as a word and not as a zero.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public static int Run(string outDir)
    {
        // The directory of the result of the check is created in advance: nowhere to write means no experiment.
        Directory.CreateDirectory(outDir);
        Console.WriteLine("независимая проверка производной: два порядка, три оракула");

        // Two points of the check: the initial state and the state after the preparation.
        // The second point is important because in the initial state the biases equal zero,
        // and the defect could stay unnoticed on a degenerate state.
        var points = new List<object>();
        foreach (var warmUpdates in new[] { 0, 600 })
            foreach (var preStep in new[] { false, true })
                points.Add(CheckPoint(warmUpdates, preStep));

        // The deciding comparison is brought out as a separate line at the top of the result.
        var result = new
        {
            oracle = "независимая проверка производной одного шага обучения",
            experiment = "P49-PRIMARY-01", subcase = "P49.1", attempt = "attempt-0002",
            shape = $"{V} -> {H} -> {V}", learning_rate = Lr, seed = Seed,
            checked_pair = new { current_token = Cur, next_token = Next },
            points,
        };
        var path = Path.Combine(outDir, "derivative-oracle.json");
        File.WriteAllText(path, JsonSerializer.Serialize(result, JsonOptions), new UTF8Encoding(false));
        Console.WriteLine($"результат проверки записан: {path}");
        return 0;
    }

    // One point of the check: the state (after a given number of updates of the preparation)
    // and one of the two orders of the backward pass.
    private static object CheckPoint(int warmUpdates, bool preStep)
    {
        // The network is created in the order being checked; the initial arrangement does not depend
        // on the order, so the state before the preparation is the same in both orders.
        var net = new ProbeNeuralNetworkCopy(V, H, Lr, Seed, preStep);

        // The preparation, if the point of the check is a trained state. The six pairs of the lesson
        // are repeated as many times as needed for the given number of updates.
        var warmPairs = new[] { (0, 1), (1, 0), (0, 1), (2, 3), (3, 2), (2, 3) };
        for (int done = 0; done < warmUpdates; done++)
            net.TrainStep(warmPairs[done % warmPairs.Length].Item1, warmPairs[done % warmPairs.Length].Item2);

        // A snapshot of the weights BEFORE the step being checked: it is the point at which the derivative
        // must be computed.
        var before = net.SnapshotWeights();
        // All weights are converted to double precision: further on the oracle computes only in it.
        var w = before.Select(x => (double)x).ToArray();

        // Oracle 1: an own formula of the derivative computed anew by the snapshot.
        var (lossTrue, gTrue, hPre, probNext) = Gradient(w, Cur, Next);

        // The actual step of the class on the same pair; the returned loss is compared
        // with the own one as a first rough comparison of the forward pass.
        var lossActual = net.TrainStep(Cur, Next);
        var after = net.SnapshotWeights();

        // From the actual step the derivative is restored by which the class
        // really went: the step equals "minus the rate multiplied by it".
        var gEffective = new double[Total];
        for (int k = 0; k < Total; k++)
            gEffective[k] = ((double)before[k] - after[k]) / Lr;

        // The comparison by blocks of weights: in the former order not all blocks are spoiled, and
        // one common number would hide this.
        var blocks = new (string Name, int Off, int Count)[]
        {
            ("эмбеддинги входных токенов", OffEmbed, V * H),
            ("веса первого слоя",          OffW1,    H * H),
            ("сдвиги первого слоя",        OffB1,    H),
            ("веса второго слоя",          OffW2,    V * H),
            ("сдвиги второго слоя",        OffB2,    V),
        };
        var blockReport = blocks.Select(b =>
        {
            // The greatest divergence and the greatest value of the derivative itself: without
            // the second the first number means nothing.
            double maxDiff = 0, maxTrue = 0;
            for (int k = b.Off; k < b.Off + b.Count; k++)
            {
                maxDiff = Math.Max(maxDiff, Math.Abs(gEffective[k] - gTrue[k]));
                maxTrue = Math.Max(maxTrue, Math.Abs(gTrue[k]));
            }
            return (object)new
            {
                block = b.Name,
                values = b.Count,
                max_abs_true_derivative = maxTrue,
                max_abs_difference = maxDiff,
                // The relative divergence: the share of the foreign term in the derivative.
                relative_difference = maxTrue > 0 ? maxDiff / maxTrue : (double?)null,
            };
        }).ToArray();

        // The total relative divergence over the whole network, one summary number.
        double allMaxDiff = 0, allMaxTrue = 0;
        for (int k = 0; k < Total; k++)
        {
            allMaxDiff = Math.Max(allMaxDiff, Math.Abs(gEffective[k] - gTrue[k]));
            allMaxTrue = Math.Max(allMaxTrue, Math.Abs(gTrue[k]));
        }

        // Oracle 2: the central difference over the loss function itself.
        var numeric = CentralDifference(w, gTrue, hPre);

        // Oracle 3: the linearity of the step over the learning rate in the same order.
        // The snapshot of the state BEFORE the step is passed inside: otherwise every learning
        // rate would lead the preparation into its own state, and different points
        // would be compared and not different rates at one point. The first edition
        // of this oracle allowed exactly such an error; the saved result of that
        // edition lies next to it under the name derivative-oracle-01-invalid-linearity.json.
        var linearity = Linearity(before, preStep, gTrue);

        // A human output into the journal of the run so that the numbers are visible at once.
        Console.WriteLine($"  точка: подготовка {warmUpdates} обновлений, порядок {(preStep ? "prestep" : "inplace")}");
        Console.WriteLine($"    расхождение с отдельной производной: {allMaxDiff:0.###e+00}" +
                          $" при величине производной {allMaxTrue:0.###e+00}" +
                          $" (относительно {(allMaxTrue > 0 ? allMaxDiff / allMaxTrue : 0):0.###e+00})");
        Console.WriteLine($"    нелинейность шага по скорости обучения: {linearity.MaxNonLinearity:0.###e+00}");


        return new
        {
            warm_updates_before_check = warmUpdates,
            backward_order = preStep ? "prestep" : "inplace",
            loss_from_class = lossActual,
            loss_from_oracle_double = lossTrue,
            loss_absolute_difference = Math.Abs(lossActual - lossTrue),
            gold_probability = probNext,
            // The clipping of the logarithm of the loss did not occur, otherwise the central difference
            // would compute a constant, and this would have to be known.
            loss_clamp_reached = probNext <= 1e-7,
            oracle_1_separate_derivative = new
            {
                max_abs_true_derivative = allMaxTrue,
                max_abs_difference = allMaxDiff,
                relative_difference = allMaxTrue > 0 ? allMaxDiff / allMaxTrue : (double?)null,
                by_block = blockReport,
            },
            oracle_2_central_difference = numeric,
            oracle_3_step_linearity_in_learning_rate = linearity.Report,
        };
    }

    // An independent forward pass in double precision: only a reading of the weights.
    private static (double Loss, double[] Probs, double[] HPre, double[] HRelu) Forward(double[] w, int cur, int next)
    {
        // The embedding of the input token is the row of its number.
        var emb = new double[H];
        for (int j = 0; j < H; j++) emb[j] = w[OffEmbed + cur * H + j];

        // The input of the hidden layer: the bias plus the weighted sum of the embedding.
        var hPre = new double[H];
        for (int i = 0; i < H; i++)
        {
            double sum = w[OffB1 + i];
            for (int j = 0; j < H; j++) sum += w[OffW1 + i * H + j] * emb[j];
            hPre[i] = sum;
        }

        // The cut of negative values: a negative one is zeroed.
        var h = new double[H];
        for (int i = 0; i < H; i++) h[i] = hPre[i] > 0 ? hPre[i] : 0;

        // The logits of the vocabulary: the bias plus the weighted sum of the hidden state.
        var logits = new double[V];
        for (int i = 0; i < V; i++)
        {
            double sum = w[OffB2 + i];
            for (int j = 0; j < H; j++) sum += w[OffW2 + i * H + j] * h[j];
            logits[i] = sum;
        }

        // The softmax with a shift by the maximum, as in the class being checked.
        double maxLogit = logits.Max();
        var exp = logits.Select(x => Math.Exp(x - maxLogit)).ToArray();
        double sumExp = exp.Sum();
        var probs = exp.Select(x => x / sumExp).ToArray();

        // The cross entropy on the right token, with the same limit from below.
        double loss = -Math.Log(Math.Max(probs[next], 1e-7));
        return (loss, probs, hPre, h);
    }

    // An independent backward pass: all derivatives from ONE state of the weights.
    private static (double Loss, double[] G, double[] HPre, double ProbNext) Gradient(double[] w, int cur, int next)
    {
        var (loss, probs, hPre, h) = Forward(w, cur, next);

        // The derivative of the loss over the logits: the probability minus one on the right one.
        var dLogits = probs.ToArray();
        dLogits[next] -= 1.0;

        var g = new double[Total];

        // The derivatives of the second layer: the bias is the derivative over the logit itself, the weight is
        // the derivative multiplied by the hidden state.
        for (int i = 0; i < V; i++)
        {
            g[OffB2 + i] = dLogits[i];
            for (int j = 0; j < H; j++) g[OffW2 + i * H + j] = dLogits[i] * h[j];
        }

        // The derivative over the hidden state: a sum over all output tokens.
        var dH = new double[H];
        for (int i = 0; i < V; i++)
            for (int j = 0; j < H; j++) dH[j] += w[OffW2 + i * H + j] * dLogits[i];

        // The clipping lets the derivative through only where the input of the layer was positive.
        var dHPre = new double[H];
        for (int i = 0; i < H; i++) dHPre[i] = hPre[i] > 0 ? dH[i] : 0;

        // The embedding of the input token, which is also the input of the first layer.
        var emb = new double[H];
        for (int j = 0; j < H; j++) emb[j] = w[OffEmbed + cur * H + j];

        // The derivatives of the first layer.
        for (int i = 0; i < H; i++)
        {
            g[OffB1 + i] = dHPre[i];
            for (int j = 0; j < H; j++) g[OffW1 + i * H + j] = dHPre[i] * emb[j];
        }

        // The derivative over the embedding: only the row of the input token, the others are zeros.
        for (int i = 0; i < H; i++)
            for (int j = 0; j < H; j++) g[OffEmbed + cur * H + j] += w[OffW1 + i * H + j] * dHPre[i];

        return (loss, g, hPre, probs[next]);
    }

    // Oracle 2: the derivative from the loss function itself, without the formulas of the backward pass.
    private static object CentralDifference(double[] w, double[] gTrue, double[] hPreBase)
    {
        // The step of the shift: small enough for the precision and large enough so that
        // the difference does not drown in the rounding of double precision.
        const double delta = 1e-5;

        int compared = 0, kinks = 0;
        double maxRel = 0, maxAbsTrue = 0;
        string worst = "нет";

        for (int k = 0; k < Total; k++)
        {
            // The coordinates with a zero derivative are skipped: the relative error
            // is not defined on them, and the absolute one adds nothing.
            if (Math.Abs(gTrue[k]) < 1e-9) continue;

            // The shift up and down over one coordinate.
            var up = (double[])w.Clone(); up[k] += delta;
            var dn = (double[])w.Clone(); dn[k] -= delta;
            var fUp = Forward(up, Cur, Next);
            var fDn = Forward(dn, Cur, Next);

            // The kink of the cut: if the shift carried some neuron through zero, at this
            // point the derivative is discontinuous, and the numerical oracle is inapplicable here.
            bool kink = false;
            for (int i = 0; i < H; i++)
                if ((fUp.HPre[i] > 0) != (hPreBase[i] > 0) || (fDn.HPre[i] > 0) != (hPreBase[i] > 0))
                    kink = true;
            if (kink) { kinks++; continue; }

            // The central difference and the relative divergence from the formula.
            double numeric = (fUp.Loss - fDn.Loss) / (2 * delta);
            double rel = Math.Abs(numeric - gTrue[k]) / Math.Abs(gTrue[k]);
            compared++;
            if (Math.Abs(gTrue[k]) > maxAbsTrue) maxAbsTrue = Math.Abs(gTrue[k]);
            if (rel > maxRel) { maxRel = rel; worst = BlockName(k); }
        }

        return new
        {
            method = "центральная разность по функции потерь, двойная точность",
            delta,
            compared_coordinates = compared,
            excluded_kink_coordinates = kinks,
            max_relative_difference = maxRel,
            worst_block = worst,
            note = "сравнивается с отдельной производной оракула 1, а не с шагом класса: " +
                   "это проверка самой формулы производной, независимо от порядка обновлений",
        };
    }

    // Oracle 3: the deciding number is whether the restored derivative depends on the
    // learning rate itself. With the right order it must not depend at all.
    private static (object Report, double MaxNonLinearity) Linearity(float[] stateBeforeStep, bool preStep, double[] gTrue)
    {
        var rates = new[] { 0.05f, 0.025f, 0.0125f, 0.00625f, 0.003125f };
        var rows = new List<object>();
        double maxNonLinearity = 0;

        foreach (var lr in rates)
        {
            // Every rate has its own network, but the state before the step is ONE AND THE SAME:
            // it is loaded from the passed snapshot and is not trained anew. So
            // exactly one value changes, the learning rate of the step being checked.
            var net = new ProbeNeuralNetworkCopy(V, H, lr, Seed, preStep);
            net.LoadWeights(stateBeforeStep);

            // The step being checked and the derivative restored from it.
            var b = net.SnapshotWeights();
            net.TrainStep(Cur, Next);
            var a = net.SnapshotWeights();

            // The derivative by which the class went at this learning rate.
            double maxDiff = 0, maxTrue = 0;
            for (int k = 0; k < Total; k++)
            {
                double gEff = ((double)b[k] - a[k]) / lr;
                maxDiff = Math.Max(maxDiff, Math.Abs(gEff - gTrue[k]));
                maxTrue = Math.Max(maxTrue, Math.Abs(gTrue[k]));
            }
            // The nonlinearity: the share of the foreign term proportional to the rate.
            double nonLin = maxTrue > 0 ? maxDiff / maxTrue : 0;
            if (nonLin > maxNonLinearity) maxNonLinearity = nonLin;
            rows.Add(new { learning_rate = lr, relative_deviation_from_true_derivative = nonLin });
        }

        // The report and the deciding number are returned separately: the number is also needed for
        // the human line in the journal of the run.
        var report = (object)new
        {
            method = "шаг делится на скорость обучения; у верного порядка результат от неё не зависит",
            max_relative_deviation = maxNonLinearity,
            by_learning_rate = rows,
            note = "состояние до шага одно и то же для всех скоростей: оно загружается из снимка, " +
                   "а не обучается заново. Меняется ровно одна величина — скорость обучения шага.",
        };
        return (report, maxNonLinearity);
    }

    // The human name of a block by the number of a weight: it is needed so that the worst coordinate is
    // named by words and not by a number in a flat array.
    private static string BlockName(int k) =>
        k < OffW1 ? "эмбеддинги входных токенов"
        : k < OffB1 ? "веса первого слоя"
        : k < OffW2 ? "сдвиги первого слоя"
        : k < OffB2 ? "веса второго слоя"
        : "сдвиги второго слоя";
}
