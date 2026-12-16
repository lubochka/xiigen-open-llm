// The host of experiment one hundred and ten. The independent double-precision reference.
//
// WHY. The passport requires comparing the honest output with an independent computation over
// THE SAME trained weights and not counting the match of one class (one answer of the network)
// as a proof of the equality of the function. Therefore the full
// numeric output is computed here in double precision, by its own code that does NOT call
// the product multiplication kernel in a single line.
//
// The tolerance is derived from the width of the numbers and the bound of the summation error BEFORE
// the actual outputs of the arms are obtained: it depends only on the weights and the input.

namespace P11001;

// The reference and its declared tolerance for one presentation of the panel.
internal sealed record OracleRow(
    double[] Logits,          // the full numeric output of the reference
    double[] AbsTolerance,    // the declared tolerance for each coordinate of the output
    double[] Hidden,          // the hidden state of the reference (to check the cut of negative values)
    int Argmax);              // the answer of the reference: the coordinate of the largest value

// An independent computation of the network's output in double precision.
internal static class ScalarProjectionOracle
{
    // The machine precision of single-precision numbers: 2 to the power of minus 24.
    public const double Eps32 = 5.9604644775390625e-8;

    // The classical bound of the relative error of a sum of n terms
    // in single precision: n*eps/(1-n*eps).
    private static double SumBound(int n) => n * Eps32 / (1.0 - n * Eps32);

    // The reference for the projection under check only.
    // The hidden state taken is EXACTLY the one that the arm computed: in this way the difference
    // from the reference stays the difference of the one factor under study, the order
    // of summation in the multiplication kernel, and does not mix with the error of the first layer.
    public static OracleRow ProjectionOnly(LearnedSnapshot state, float[] hiddenFromArm)
    {
        // The dimensions of the projection are taken from the trained state itself.
        int rows = state.W2Rows, cols = state.W2Cols;
        // The hidden state is converted to double precision without changing the numbers.
        var hidden = new double[cols];
        for (int c = 0; c < cols; c++) hidden[c] = hiddenFromArm[c];
        // The accumulators of the output and of the tolerance.
        var logits = new double[rows];
        var tolerance = new double[rows];
        // The bound of the summation error for the length of a projection row.
        double bound = SumBound(cols);
        // Each row of the projection is processed separately.
        for (int r = 0; r < rows; r++)
        {
            // The accumulator of the scalar product of the row and the hidden state.
            double dot = 0.0;
            // The accumulator of the sum of the absolute values of the products: it is part of the error bound.
            double magnitude = 0.0;
            // The addition goes over all the coordinates of the hidden state.
            for (int c = 0; c < cols; c++)
            {
                // The weight is taken from the flat row-major form: the same address that the kernel sees.
                double w = state.W2[r * cols + c];
                // The product is added to the scalar product.
                dot += w * hidden[c];
                // The absolute value of the product is added to the sum of the absolute values.
                magnitude += Math.Abs(w) * Math.Abs(hidden[c]);
            }
            // The bias of the projection is added last, as the arm does.
            logits[r] = dot + state.B2[r];
            // The tolerance: the summation error plus one rounding in the addition with the bias.
            tolerance[r] = bound * magnitude + Eps32 * (Math.Abs(state.B2[r]) + magnitude);
        }
        return new OracleRow(logits, tolerance, hidden, ArgmaxOf(logits));
    }

    // The reference for the FULL pass of the network: from one one-hot input to the output.
    // This is a separate, wider conclusion: it checks the whole answer of the trained
    // consumer and not only the projection under study, and therefore carries the accumulated
    // error of both layers.
    public static OracleRow FullForward(LearnedSnapshot state, int token, out int reluGateRisk)
    {
        // The dimensions of the layers are taken from the trained state itself.
        int hiddenSize = state.W1Rows, embedCols = state.EmbedCols;
        int rows = state.W2Rows, cols = state.W2Cols;
        // The embedding of the input step: the table row by the number of the step.
        var emb = new double[embedCols];
        for (int j = 0; j < embedCols; j++) emb[j] = state.Embed[token * embedCols + j];
        // The hidden state before the cut of negative values and its error bound.
        var hiddenPre = new double[hiddenSize];
        var hiddenErr = new double[hiddenSize];
        // The bound of the summation error for the length of a row of the first layer.
        double bound1 = SumBound(embedCols);
        // How many coordinates of the hidden state stand so close to zero that
        // single and double precision may diverge in the cut of negative values.
        reluGateRisk = 0;
        // Each neuron of the first layer is computed separately.
        for (int i = 0; i < hiddenSize; i++)
        {
            // The accumulator starts from the bias, as in the product code.
            double sum = state.B1[i];
            // The accumulator of the sum of the absolute values for the error bound.
            double magnitude = Math.Abs(state.B1[i]);
            // The addition goes over all the coordinates of the embedding.
            for (int j = 0; j < embedCols; j++)
            {
                // The weight of the first layer from the flat row-major form.
                double w = state.W1[i * embedCols + j];
                // The product is added to the accumulator.
                sum += w * emb[j];
                // The absolute value of the product is added to the sum of the absolute values.
                magnitude += Math.Abs(w) * Math.Abs(emb[j]);
            }
            // The value before the cut of negative values.
            hiddenPre[i] = sum;
            // The error bound of this coordinate.
            hiddenErr[i] = bound1 * magnitude;
            // If the absolute value is smaller than its own error bound, the cut may diverge.
            if (Math.Abs(sum) <= hiddenErr[i]) reluGateRisk++;
        }
        // The cut of negative values: negative values are zeroed.
        var hidden = new double[hiddenSize];
        for (int i = 0; i < hiddenSize; i++) hidden[i] = hiddenPre[i] > 0 ? hiddenPre[i] : 0.0;
        // The projection and its tolerance with regard to the accumulated error of the first layer.
        var logits = new double[rows];
        var tolerance = new double[rows];
        double bound2 = SumBound(cols);
        // Each row of the projection is computed separately.
        for (int r = 0; r < rows; r++)
        {
            // The accumulator of the scalar product.
            double dot = 0.0;
            // The accumulator of the sum of the absolute values of the products.
            double magnitude = 0.0;
            // The accumulator of the transfer of the hidden state's error into the output.
            double carried = 0.0;
            // The addition goes over all the coordinates of the hidden state.
            for (int c = 0; c < cols; c++)
            {
                // The weight of the projection from the flat row-major form.
                double w = state.W2[r * cols + c];
                // The product is added to the scalar product.
                dot += w * hidden[c];
                // The absolute value of the product is added to the sum of the absolute values.
                magnitude += Math.Abs(w) * Math.Abs(hidden[c]);
                // The error of a hidden coordinate is transferred into the output through its weight.
                carried += Math.Abs(w) * (hiddenPre[c] > 0 ? hiddenErr[c] : 0.0);
            }
            // The bias of the projection is added last.
            logits[r] = dot + state.B2[r];
            // The final tolerance: its own summation error, the transferred error and the rounding of the bias.
            tolerance[r] = bound2 * magnitude + carried + Eps32 * (Math.Abs(state.B2[r]) + magnitude);
        }
        return new OracleRow(logits, tolerance, hidden, ArgmaxOf(logits));
    }

    // The answer of the network: the coordinate of the largest value, at a tie the smaller coordinate.
    // The rule matches the product Predict, where the comparison is a strict "greater than".
    public static int ArgmaxOf(double[] values)
    {
        // The best answer and its value.
        int best = 0;
        double bestValue = double.MinValue;
        // All the coordinates are gone through in order.
        for (int i = 0; i < values.Length; i++)
            // A strict comparison keeps the first coordinate at a tie.
            if (values[i] > bestValue) { bestValue = values[i]; best = i; }
        return best;
    }

    // The same answer rule for single-precision numbers.
    public static int ArgmaxOf(float[] values)
    {
        // The best answer and its value.
        int best = 0;
        float bestValue = float.MinValue;
        // All the coordinates are gone through in order.
        for (int i = 0; i < values.Length; i++)
            // A strict comparison keeps the first coordinate at a tie.
            if (values[i] > bestValue) { bestValue = values[i]; best = i; }
        return best;
    }
}
